namespace SectorSystem.Models;
public enum FolderLocationMode { FollowWindows, OriginalLocal, Custom }
public sealed class KnownFolder : ObservableObject
{
    private string name = "";
    private bool visible = true;
    public string Name { get => name; set { if (Set(ref name, value)) Notify(nameof(VisibilityLabel)); } }
    public Guid Id { get; set; }
    public string LocalRelativePath { get; set; } = "";
    private FolderLocationMode mode;
    private string customPath = "";
    private string iconPath = "";
    public FolderLocationMode Mode
    {
        get => mode;
        set { if (Set(ref mode, value)) Notify(nameof(ResolvedIconPath)); }
    }
    public string CustomPath
    {
        get => customPath;
        set { if (Set(ref customPath, value)) Notify(nameof(ResolvedIconPath)); }
    }
    public bool Visible { get => visible; set => Set(ref visible, value); }
    public bool IsCustomShortcut { get; set; }
    public string IconPath { get => iconPath; set => Set(ref iconPath, value); }
    [System.Text.Json.Serialization.JsonIgnore]
    public string VisibilityLabel => "Show " + Name + " in sidebar";
    [System.Text.Json.Serialization.JsonIgnore]
    public string ResolvedIconPath
    {
        get
        {
            try { return new Services.KnownFolderService().Resolve(this); }
            catch (Exception ex) when (ex is IOException or ArgumentException or UnauthorizedAccessException or System.Runtime.InteropServices.COMException)
            { return ""; }
        }
    }
    public KnownFolder Clone() => new()
    {
        Name = Name, Id = Id, LocalRelativePath = LocalRelativePath, Mode = Mode,
        CustomPath = CustomPath, Visible = Visible, IsCustomShortcut = IsCustomShortcut, IconPath = IconPath
    };
}
public sealed class FileTypeLabel(string initial) : ObservableObject
{
    private string text = initial;
    public string Text { get => text; internal set => Set(ref text, value); }
}

public sealed record FileEntry(string Name, string FullPath, bool IsDirectory, string Kind,
    string Detail = "", double UsedPercent = 0, bool IsDrive = false, long? Bytes = null, DateTime? Modified = null)
{
    // A type label is shared by extension. Updates leave the record and its hash stable.
    private readonly string initialKind = Kind;
    internal FileTypeLabel? Association { get; init; }
    public FileTypeLabel TypeLabel => Association ?? new(initialKind);
    public string Kind => Association?.Text ?? initialKind;

    // WinUI requests an item's string representation for its automation name.
    // Avoid formatting every record property (including path, date and size) on the UI thread.
    public override string ToString() => Name;

    public string DescribeItem(bool includeLocation)
    {
        var details = $"{Kind}, {ModifiedText}, {SizeText}".TrimEnd(' ', ',');
        return includeLocation ? $"{FolderLocation}, {details}" : details;
    }

    public FileAttributes Attributes { get; init; }
    public bool IsHidden => (Attributes & FileAttributes.Hidden) != 0;
    public double IconOpacity => IsHidden ? 0.55 : 1.0;
    public string IconGlyph => IsDrive ? "\uEDA2" : IsDirectory ? "\uE8B7" : "\uE8A5";
    public bool HasDetail => Detail.Length > 0;
    public string FolderLocation => Path.GetDirectoryName(FullPath) ?? FullPath;
    public string SizeText => Bytes is null ? "" : $"{Math.Ceiling(Bytes.Value / 1024d):N0} KB";
    public string ModifiedText => Modified?.ToString("g") ?? "";
}
