using SectorSystem.Models;
namespace SectorSystem.Services;

public static class FileSystemBrowser
{
    public const string ThisPc = "This PC";

    public static Task<IReadOnlyList<FileEntry>> ReadAsync(string location, CancellationToken token, IEnumerable<KnownFolder>? folders = null)
        => Task.Run<IReadOnlyList<FileEntry>>(() =>
        {
            token.ThrowIfCancellationRequested();
            if (location == ThisPc) return ReadThisPc(folders ?? KnownFolderService.Defaults(), token);
            var result = new List<FileEntry>();
            foreach (var path in Directory.EnumerateFileSystemEntries(location))
            {
                token.ThrowIfCancellationRequested();
                var directory = Directory.Exists(path);
                result.Add(new(Path.GetFileName(path), path, directory, directory ? "Folder" : Path.GetExtension(path)));
            }
            return result.OrderByDescending(e => e.IsDirectory).ThenBy(e => e.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        }, token);

    private static IReadOnlyList<FileEntry> ReadThisPc(IEnumerable<KnownFolder> folders, CancellationToken token)
    {
        var entries = new List<FileEntry>();
        var resolver = new KnownFolderService();
        foreach (var folder in folders.Where(f => f.Visible))
        {
            token.ThrowIfCancellationRequested();
            try
            {
                var path = resolver.Resolve(folder);
                entries.Add(new(folder.Name, path, true, folder.IsCustomShortcut ? "Shortcut" : "Known folder", path));
            }
            catch (Exception ex) when (ex is IOException or ArgumentException or UnauthorizedAccessException or System.Runtime.InteropServices.COMException)
            {
                // An unavailable Known Folder must not hide every drive on This PC.
                entries.Add(new(folder.Name, "", false, "Invalid shortcut", ex.Message + " Edit its path in Sidebar folders."));
            }
        }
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
