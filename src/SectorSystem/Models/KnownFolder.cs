namespace SectorSystem.Models;
public enum FolderLocationMode { FollowWindows, OriginalLocal, Custom }
public sealed class KnownFolder : ObservableObject
{
    private string name = "";
    private bool visible = true;
    public string Name { get => name; set => Set(ref name, value); }
    public Guid Id { get; set; }
    public string LocalRelativePath { get; set; } = "";
    public FolderLocationMode Mode { get; set; }
    public string CustomPath { get; set; } = "";
    public bool Visible { get => visible; set => Set(ref visible, value); }
    public bool IsCustomShortcut { get; set; }
    public string IconPath { get; set; } = "";
    public KnownFolder Clone() => new()
    {
        Name = Name, Id = Id, LocalRelativePath = LocalRelativePath, Mode = Mode,
        CustomPath = CustomPath, Visible = Visible, IsCustomShortcut = IsCustomShortcut, IconPath = IconPath
    };
}
public sealed record FileEntry(string Name, string FullPath, bool IsDirectory, string Kind,
    string Detail = "", double UsedPercent = 0, bool IsDrive = false, long? Bytes = null, DateTime? Modified = null)
{
    public string IconGlyph => IsDrive ? "\uEDA2" : IsDirectory ? "\uE8B7" : "\uE8A5";
    public bool HasDetail => Detail.Length > 0;
    public string SizeText => Bytes is null ? "" : $"{Math.Ceiling(Bytes.Value / 1024d):N0} KB";
    public string ModifiedText => Modified?.ToString("g") ?? "";
}
