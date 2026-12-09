using System.Globalization;
namespace SectorSystem.Models;

public enum ThemeMode { System, Light, Dark }
public sealed class AppearanceSettings
{
    public ThemeMode Theme { get; set; }
    public string Accent { get; set; } = "";
    public string Background { get; set; } = "";
    public string Sidebar { get; set; } = "";
    public string Text { get; set; } = "";
    public bool BlueFolders { get; set; } = true;
    public bool RoundedSelection { get; set; } = true;
    public bool AlternateDetailsRows { get; set; }
    public bool PhotoThumbnails { get; set; } = true;
    public ItemView View { get; set; } = ItemView.LargeIcons;
    public AppearanceSettings Clone() => (AppearanceSettings)MemberwiseClone();
    public AppearanceSettings Normalize()
    {
        if (!Enum.IsDefined(Theme)) throw new ArgumentException("Choose System, Light or Dark theme.");
        if (!Enum.IsDefined(View)) throw new ArgumentException("Choose a supported item view.");
        var copy = Clone();
        copy.Accent = Color(Accent); copy.Background = Color(Background);
        copy.Sidebar = Color(Sidebar); copy.Text = Color(Text);
        return copy;
    }
    public static string Color(string? value)
    {
        value = value?.Trim() ?? "";
        if (value == "") return "";
        if (value.Length != 7 || value[0] != '#' || !uint.TryParse(value.AsSpan(1), NumberStyles.HexNumber,
            CultureInfo.InvariantCulture, out _)) throw new ArgumentException("Colors must use #RRGGBB, or be blank to follow the theme.");
        return value.ToUpperInvariant();
    }
    public static string IconFile(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return "";
        path = path.Trim();
        if (path.Contains('|'))
        {
            var parts = path.Split('|');
            if (parts.Length != 2 || !Path.IsPathFullyQualified(parts[0]) || !int.TryParse(parts[1], out var index)
                || index < -65535 || index > 65535 || !new[] { ".dll", ".exe", ".icl", ".ico", ".mun" }.Contains(Path.GetExtension(parts[0]), StringComparer.OrdinalIgnoreCase))
                throw new ArgumentException("Choose a Windows icon library and valid icon index.");
            return Path.GetFullPath(parts[0]) + "|" + index.ToString(CultureInfo.InvariantCulture);
        }
        if (!Path.IsPathFullyQualified(path) || !new[] { ".png", ".jpg", ".jpeg", ".bmp", ".ico" }
            .Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase))
            throw new ArgumentException("Use a full path to a PNG, JPEG, BMP or ICO icon, or leave it blank for the default.");
        return Path.GetFullPath(path);
    }
    public static bool IsPhoto(string path) => new[] { ".jpg", ".jpeg", ".png", ".bmp", ".gif", ".tif", ".tiff", ".webp", ".heic", ".avif" }
        .Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase);
}
