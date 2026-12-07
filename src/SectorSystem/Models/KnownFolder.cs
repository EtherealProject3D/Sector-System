namespace SectorSystem.Models;
public enum FolderLocationMode { FollowWindows, OriginalLocal, Custom }
public sealed class KnownFolder
{
    public string Name { get; set; } = "";
    public Guid Id { get; set; }
    public string LocalRelativePath { get; set; } = "";
    public FolderLocationMode Mode { get; set; }
    public string CustomPath { get; set; } = "";
    public bool Visible { get; set; } = true;
}
public sealed record FileEntry(string Name, string FullPath, bool IsDirectory, string Kind,
    string Detail = "", double UsedPercent = 0, bool IsDrive = false);
