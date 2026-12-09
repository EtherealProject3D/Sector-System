using SectorSystem.Models;
namespace SectorSystem.Services;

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
                bool directory = (attributes & FileAttributes.Directory) != 0;
                long? size = null;
                DateTime? modified = null;
                try
                {
                    modified = entry.LastWriteTime;
                    if (entry is FileInfo file) size = file.Length;
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
                result.Add(new(entry.Name, entry.FullName, directory,
                    ShellIconPixels.DescribeType(entry.FullName, directory), Bytes: size, Modified: modified)
                    { Attributes = attributes });
            }
            return result.OrderByDescending(e => e.IsDirectory).ThenBy(e => e.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        }, token);

    private static IReadOnlyList<FileEntry> ReadThisPc(CancellationToken token)
    {
        var entries = new List<FileEntry>();
        foreach (var drive in DriveInfo.GetDrives())
        {
            token.ThrowIfCancellationRequested();
            try
            {
                if (!drive.IsReady) { entries.Add(new(drive.Name, drive.Name, true, "Drive", "Not ready", 0, true)); continue; }
                var total = drive.TotalSize;
                var free = drive.AvailableFreeSpace;
                var label = string.IsNullOrEmpty(drive.VolumeLabel) ? drive.Name : $"{drive.VolumeLabel} ({drive.Name})";
                entries.Add(new(label, drive.Name, true, "Drive",
                    $"{FormatBytes(free)} free of {FormatBytes(total)}", total == 0 ? 0 : Math.Clamp(100d * (total - free) / total, 0, 100), true));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            { entries.Add(new(drive.Name, drive.Name, true, "Drive", ex.Message, 0, true)); }
        }
        return entries;
    }
    private static string FormatBytes(long bytes) => bytes >= 1L << 40 ? $"{bytes / (double)(1L << 40):N1} TB" : $"{bytes / (double)(1L << 30):N1} GB";
}
