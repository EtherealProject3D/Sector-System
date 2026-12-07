using System.Text.Json;
using SectorSystem.Models;
namespace SectorSystem.Services;
public sealed class AppSettings
{
    public bool DualPane { get; set; }
    public List<KnownFolder> Folders { get; set; } = KnownFolderService.Defaults();
}
public sealed class SettingsService
{
    private readonly string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SectorSystem", "settings.json");
    public string? Warning { get; private set; }
    public AppSettings Load()
    {
        try { return File.Exists(path) ? JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path)) ?? new() : new(); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        { Warning = "Settings could not be loaded. Defaults are in use. " + ex.Message; return new(); }
    }
    public void Save(AppSettings settings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temporary = path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true }));
        File.Move(temporary, path, true);
    }
}
