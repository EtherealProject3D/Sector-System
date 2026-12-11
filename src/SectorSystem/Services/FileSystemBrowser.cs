using SectorSystem.Models;
namespace SectorSystem.Services;

public sealed record FolderSearchResult(IReadOnlyList<FileEntry> Entries, int SkippedFolders);

public static class FileSystemBrowser
{
    public const string ThisPc = "This PC";

    public static bool IsVisible(FileAttributes attributes, bool showHidden, bool showProtected) =>
        (attributes & FileAttributes.System) != 0 ? showProtected :
            (attributes & FileAttributes.Hidden) == 0 || showHidden;

    public static Task<(string Name, string Path, bool CanExpand)[]> ReadTreeFoldersAsync(
        string path, bool showHidden, bool showProtected, CancellationToken token) => Task.Run(() =>
    {
        var folders = new List<(string Name, string Path, bool CanExpand)>();
        var options = new EnumerationOptions { AttributesToSkip = 0, IgnoreInaccessible = false };
        foreach (var entry in new DirectoryInfo(path).EnumerateDirectories("*", options))
        {
            token.ThrowIfCancellationRequested();
            var attributes = entry.Attributes;
            if (IsVisible(attributes, showHidden, showProtected))
                folders.Add((entry.Name, entry.FullName, (attributes & FileAttributes.ReparsePoint) == 0));
        }
        return folders.OrderBy(folder => folder.Name, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(folder => folder.Name, StringComparer.Ordinal).ToArray();
    }, token);

    public static Task<IReadOnlyList<FileEntry>> ReadAsync(string location, CancellationToken token)
        => Task.Run<IReadOnlyList<FileEntry>>(() =>
        {
            token.ThrowIfCancellationRequested();
            if (location == ThisPc) return ReadThisPc(token);
            var result = new List<FileEntry>();
            var options = new EnumerationOptions { AttributesToSkip = 0, IgnoreInaccessible = false };
            foreach (var entry in new DirectoryInfo(location).EnumerateFileSystemInfos("*", options))
            {
                token.ThrowIfCancellationRequested();
                var attributes = entry.Attributes;
                result.Add(ReadEntry(entry, attributes));
            }
            return result.OrderByDescending(e => e.IsDirectory).ThenBy(e => e.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        }, token);

    public static Task<FolderSearchResult> SearchAsync(
        string location, string query, bool showHidden, bool showProtected, CancellationToken token,
        FolderSearchOptions? options = null) => Task.Run(() =>
    {
        const FileAttributes skipTraversal = FileAttributes.ReparsePoint | FileAttributes.Offline
            | (FileAttributes)0x40000 | (FileAttributes)0x400000; // Recall on open or data access.
        var enumeration = new EnumerationOptions { AttributesToSkip = 0, IgnoreInaccessible = false };
        options ??= new();
        string extension = options.NormalizedExtension;
        string suffix = extension.Length == 0 ? "" : "." + extension;
        var matches = new List<FileEntry>();
        var pending = new Stack<string>();
        pending.Push(location);
        int skipped = 0;
        while (pending.TryPop(out var folder))
        {
            token.ThrowIfCancellationRequested();
            try
            {
                foreach (var entry in new DirectoryInfo(folder).EnumerateFileSystemInfos("*", enumeration))
                {
                    token.ThrowIfCancellationRequested();
                    var attributes = entry.Attributes;
                    if (!IsVisible(attributes, showHidden, showProtected)) continue;
                    bool directory = entry is DirectoryInfo;
                    if (directory && options.IncludeSubfolders)
                    {
                        if ((attributes & skipTraversal) == 0) pending.Push(entry.FullName);
                        else skipped++;
                    }
                    if ((options.Kind == SearchItemKind.Files && directory) ||
                        (options.Kind == SearchItemKind.Folders && !directory) ||
                        (suffix.Length > 0 && (directory || !entry.Name.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))))
                        continue;

                    if (query.Length == 0 || entry.Name.Contains(query, StringComparison.OrdinalIgnoreCase))
                        matches.Add(ReadEntry(entry, attributes));
                }
            }
            catch (Exception ex) when (folder != location && ex is (IOException or UnauthorizedAccessException))
            {
                skipped++;
            }
        }
        token.ThrowIfCancellationRequested();
        return new FolderSearchResult(matches, skipped);
    }, token);

    private static FileEntry ReadEntry(FileSystemInfo entry, FileAttributes attributes)
    {
        bool directory = (attributes & FileAttributes.Directory) != 0;
        long? size = null;
        DateTime? modified = null;
        try
        {
            modified = entry.LastWriteTime;
            if (entry is FileInfo file) size = file.Length;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        return new(entry.Name, entry.FullName, directory,
            ShellIconPixels.DescribeType(entry.FullName, directory), Bytes: size, Modified: modified)
            { Attributes = attributes };
    }

    private static IReadOnlyList<FileEntry> ReadThisPc(CancellationToken token)
    {
        var entries = new List<FileEntry>();
        foreach (var drive in DriveInfo.GetDrives())
        {
            token.ThrowIfCancellationRequested();
            var letter = drive.Name.TrimEnd(Path.DirectorySeparatorChar);
            var fallback = $"Drive ({letter})";
            try
            {
                if (!drive.IsReady) { entries.Add(new(fallback, drive.Name, true, "Drive", "Not ready", 0, true)); continue; }
                var total = drive.TotalSize;
                var free = drive.AvailableFreeSpace;
                var volume = drive.VolumeLabel;
                var label = string.IsNullOrWhiteSpace(volume) ? fallback : $"{volume} ({letter})";
                entries.Add(new(label, drive.Name, true, "Drive",
                    $"{FormatBytes(free)} free of {FormatBytes(total)}", total == 0 ? 0 : Math.Clamp(100d * (total - free) / total, 0, 100), true));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            { entries.Add(new(fallback, drive.Name, true, "Drive", ex.Message, 0, true)); }
        }
        return entries;
    }
    private static string FormatBytes(long bytes) => bytes >= 1L << 40 ? $"{bytes / (double)(1L << 40):N1} TB" : $"{bytes / (double)(1L << 30):N1} GB";
}
