using System.Diagnostics;
using SectorSystem.Models;

namespace SectorSystem.Services;

internal readonly record struct SearchScope(string Folder, bool ShowHidden, bool ShowProtected, bool IncludeSubfolders);

internal readonly struct SearchFilter(string query, FolderSearchOptions options)
{
    private readonly string? suffix = options.NormalizedExtension is { Length: > 0 } extension ? "." + extension : null;

    public bool MatchesName(string name, bool directory) =>
        (!directory || !options.HasSizeFilter) &&
        (options.Kind != SearchItemKind.Files || !directory) &&
        (options.Kind != SearchItemKind.Folders || directory) &&
        (suffix is null || (!directory && name.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))) &&
        (query.Length == 0 || name.Contains(query, StringComparison.OrdinalIgnoreCase));

    public bool MatchesMetadata(SearchEntry entry)
    {
        if (options.HasSizeFilter &&
            (entry.Size is not long size || size < options.MinimumBytes || size > options.MaximumBytes))
            return false;
        if (!options.HasModifiedFilter) return true;
        if (entry.Modified is not DateTime modified) return false;
        var date = DateOnly.FromDateTime(modified);
        return !(date < options.ModifiedFrom || date > options.ModifiedThrough);
    }
}

internal readonly record struct SearchEntry(string Name, string Path, FileAttributes Attributes, long? Size, DateTime? Modified)
{
    public bool IsDirectory => (Attributes & FileAttributes.Directory) != 0;

    public FileEntry ToFileEntry()
    {
        var label = ShellIconPixels.TypeFor(Path, IsDirectory);
        return new(Name, Path, IsDirectory, label.Text, Bytes: Size, Modified: Modified)
            { Attributes = Attributes, Association = label };
    }
}

internal sealed class FolderSearchIndex
{
    internal const int EntryLimit = 50_000;
    private readonly object gate = new();
    private Snapshot? current;
    private long searchRevision;

    public Task<FolderSearchResult> SearchAsync(SearchScope scope, string query, FolderSearchOptions options,
        bool refresh, CancellationToken token)
    {
        Snapshot? reusable;
        Snapshot? discarded = null;
        long revision;
        lock (gate)
        {
            revision = ++searchRevision;
            if (current is not null && (refresh || current.Scope != scope))
            {
                discarded = current;
                current = null;
            }
            reusable = current;
        }
        discarded?.Dispose();

        var filter = new SearchFilter(query, options);
        return Task.Run(() => Search(scope, filter, reusable, revision, token), token);
    }

    public void Clear()
    {
        Snapshot? discarded;
        lock (gate)
        {
            searchRevision++;
            discarded = current;
            current = null;
        }
        discarded?.Dispose();
    }

    private FolderSearchResult Search(SearchScope scope, SearchFilter filter, Snapshot? reusable, long revision,
        CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (reusable is not null)
        {
            if (reusable.IsCurrent())
            {
                var result = reusable.Find(filter, token);
                if (reusable.IsCurrent()) return result;
            }
            lock (gate)
            {
                if (ReferenceEquals(current, reusable)) current = null;
            }
            reusable.Dispose();
        }

        var replacement = Snapshot.TryWatch(scope);
        try
        {
            var result = FileSystemBrowser.ScanSearch(scope, filter, token, replacement?.Entries);
            if (replacement is null || !result.TraversalComplete || replacement.Entries.Count > EntryLimit ||
                !replacement.IsCurrent()) return result;

            lock (gate)
            {
                token.ThrowIfCancellationRequested();
                if (searchRevision == revision)
                {
                    replacement.SkippedFolders = result.SkippedFolders;
                    current = replacement;
                    replacement = null;
                }
            }
            return result;
        }
        finally { replacement?.Dispose(); }
    }

    private sealed class Snapshot : IDisposable
    {
        private static readonly TimeSpan MaximumAge = TimeSpan.FromSeconds(30);
        private readonly FileSystemWatcher watcher;
        private readonly (DateTime Created, DateTime Modified) rootStamp;
        private readonly long started = Stopwatch.GetTimestamp();
        private int invalidated;
        private int disposed;

        private Snapshot(SearchScope scope, FileSystemWatcher watcher, (DateTime Created, DateTime Modified) rootStamp)
        {
            Scope = scope;
            this.watcher = watcher;
            this.rootStamp = rootStamp;
            watcher.Changed += (_, _) => Invalidate();
            watcher.Created += (_, _) => Invalidate();
            watcher.Deleted += (_, _) => Invalidate();
            watcher.Renamed += (_, _) => Invalidate();
            watcher.Error += (_, _) => Invalidate();
        }

        public SearchScope Scope { get; }
        public List<SearchEntry> Entries { get; } = [];
        public int SkippedFolders { get; set; }

        public static Snapshot? TryWatch(SearchScope scope)
        {
            FileSystemWatcher? watcher = null;
            try
            {
                var driveRoot = Path.GetPathRoot(scope.Folder);
                if (driveRoot is null || (OperatingSystem.IsWindows() && driveRoot.StartsWith(@"\\", StringComparison.Ordinal)) ||
                    new DriveInfo(driveRoot).DriveType != DriveType.Fixed ||
                    ReadRootStamp(scope.Folder) is not { } stamp) return null;

                watcher = new FileSystemWatcher(scope.Folder)
                {
                    IncludeSubdirectories = scope.IncludeSubfolders,
                    NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.Attributes |
                        NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.Security
                };
                var snapshot = new Snapshot(scope, watcher, stamp);
                watcher.EnableRaisingEvents = true;
                watcher = null;
                return snapshot;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException or System.ComponentModel.Win32Exception)
            {
                return null;
            }
            finally { watcher?.Dispose(); }
        }

        public FolderSearchResult Find(SearchFilter filter, CancellationToken token)
        {
            var matches = new List<FileEntry>();
            foreach (var entry in Entries)
            {
                token.ThrowIfCancellationRequested();
                if (filter.MatchesName(entry.Name, entry.IsDirectory) && filter.MatchesMetadata(entry))
                    matches.Add(entry.ToFileEntry());
            }
            token.ThrowIfCancellationRequested();
            return new FolderSearchResult(matches, SkippedFolders) { FromIndex = true };
        }

        public bool IsCurrent() =>
            Volatile.Read(ref invalidated) == 0 &&
            Stopwatch.GetElapsedTime(started) < MaximumAge &&
            ReadRootStamp(Scope.Folder) == rootStamp &&
            Volatile.Read(ref invalidated) == 0;

        private static (DateTime Created, DateTime Modified)? ReadRootStamp(string path)
        {
            try
            {
                var directory = new DirectoryInfo(path);
                return directory.Exists && (directory.Attributes & FileSystemBrowser.SkipSearchTraversal) == 0
                    ? (directory.CreationTimeUtc, directory.LastWriteTimeUtc) : null;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; }
        }

        private void Invalidate() => Volatile.Write(ref invalidated, 1);

        public void Dispose()
        {
            Invalidate();
            if (Interlocked.Exchange(ref disposed, 1) == 0) watcher.Dispose();
        }
    }
}
