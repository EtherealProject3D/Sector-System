using System.Text.Json.Serialization;

namespace SectorSystem.Models;

[Flags]
public enum FileGroup
{
    None = 0, Folders = 1, Images = 2, Videos = 4, Audio = 8, Documents = 16,
    Pdf = 32, Archives = 64, Applications = 128, Shortcuts = 256, Other = 512, Custom = 1024
}

// A blank include set accepts every category. Exclusions always take precedence.
public sealed record ViewFilter(FileGroup Include = FileGroup.None, FileGroup Exclude = FileGroup.None,
    string Extensions = "")
{
    public static readonly ViewFilter All = new();
    private static readonly FileGroup Known = Enum.GetValues<FileGroup>().Aggregate((a, b) => a | b);
    private static readonly Dictionary<string, FileGroup> Groups = BuildGroups();
    [JsonIgnore] public bool Active => (Include | Exclude) != 0;

    internal static FileGroup GroupOf(string path) =>
        Groups.GetValueOrDefault(Path.GetExtension(path), FileGroup.Other);

    internal static bool SupportsThumbnail(string? path) => !string.IsNullOrEmpty(path) &&
        GroupOf(path) is FileGroup.Images or FileGroup.Videos or FileGroup.Audio or FileGroup.Pdf;

    private static Dictionary<string, FileGroup> BuildGroups()
    {
        var groups = new Dictionary<string, FileGroup>(StringComparer.OrdinalIgnoreCase);
        void Add(FileGroup group, string list)
        {
            foreach (var extension in list.Split(' ')) groups.Add("." + extension, group);
        }
        Add(FileGroup.Images, "jpg jpeg jpe jfif png gif bmp webp svg ico tif tiff heic heif avif jxl raw dng cr2 cr3 nef arw psd");
        Add(FileGroup.Videos, "mp4 m4v mov mkv avi webm wmv mpg mpeg m2ts mts flv 3gp ogv vob");
        Add(FileGroup.Audio, "mp3 m4a wav flac ogg opus aac wma aiff aif alac mid midi");
        Add(FileGroup.Documents, "doc docx docm dotx xls xlsx xlsm ppt pptx pptm odt ods odp rtf txt csv tsv md epub");
        Add(FileGroup.Pdf, "pdf");
        Add(FileGroup.Archives, "zip 7z rar tar gz gzip bz2 xz tgz tbz2 txz zst cab iso jar lz lzma");
        Add(FileGroup.Applications, "exe msi msp msix msixbundle appx appxbundle com bat cmd");
        Add(FileGroup.Shortcuts, "lnk url website appref-ms");
        return groups;
    }

    public ViewFilter Normalize()
    {
        if (((Include | Exclude) & ~Known) != 0 || (Include & Exclude) != 0)
            throw new ArgumentException("Choose one state per file type.");
        if (((Include | Exclude) & FileGroup.Custom) == 0)
            return this with { Extensions = "" };

        var tokens = (Extensions ?? "").Split([',', ';', ' ', '\t'], StringSplitOptions.RemoveEmptyEntries)
            .Select(value => value.TrimStart('.').ToLowerInvariant()).Distinct().ToArray();
        if (tokens.Length is 0 or > 32 || tokens.Any(t => t.Length is 0 or > 64 ||
                t.Contains('.') || t.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0))
            throw new ArgumentException("Enter extensions like .jpg, .png or .7z without wildcards.");
        return this with { Extensions = string.Join(", ", tokens.Select(t => "." + t)) };
    }

    public IEnumerable<FileEntry> Apply(IEnumerable<FileEntry> source)
    {
        if (!Active) return source;
        var custom = Extensions.Split(", ", StringSplitOptions.RemoveEmptyEntries)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        return source.Where(entry =>
        {
            var matches = FileGroup.Folders;
            if (!entry.IsDirectory)
            {
                var extension = Path.GetExtension(entry.Name);
                matches = Groups.GetValueOrDefault(extension, FileGroup.Other);
                if (custom.Contains(extension)) matches |= FileGroup.Custom;
            }
            return (matches & Exclude) == 0 && (Include == 0 || (matches & Include) != 0);
        });
    }
}
