using System.Text.Json;
using SectorSystem.Models;
namespace SectorSystem.Services;
public sealed class AppSettings
{
    public bool DualPane { get; set; }
    public List<KnownFolder> Folders { get; set; } = KnownFolderService.Defaults();
    public StartupMode Startup { get; set; } = StartupMode.ThisPc;
    public string StartupFolder { get; set; } = "";
    public bool RememberWindow { get; set; } = true;
    public WindowPlacement? Window { get; set; }
}
public sealed class SettingsService
{
    private readonly string path;
    private bool preserveExistingOnSave;
    public SettingsService(string? path = null) => this.path = Path.GetFullPath(path ??
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SectorSystem", "settings.json"));
    public string? Warning { get; private set; }
    public AppSettings Load()
    {
        Warning = null;
        try
        {
            if (!File.Exists(path)) return new();
            var settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path))
                ?? throw new JsonException("Settings document is null.");
            var repaired = false;
            if (!Enum.IsDefined(settings.Startup)) { settings.Startup = StartupMode.ThisPc; repaired = true; }
            if (settings.Folders is null) { settings.Folders = KnownFolderService.Defaults(); repaired = true; }
            else if (settings.Folders.Any(f => f is null)) { settings.Folders = settings.Folders.Where(f => f is not null).ToList(); repaired = true; }
            settings.StartupFolder ??= "";
            if (settings.Window is not null && !WindowLayout.IsUsable(settings.Window)) { settings.Window = null; repaired = true; }
            if (!settings.RememberWindow) settings.Window = null;
            if (repaired)
            {
                Warning = "Some saved preferences were invalid and have been reset.";
                preserveExistingOnSave = true;
            }
            return settings;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            Warning = "Settings could not be loaded. Defaults are in use. " + ex.Message;
            preserveExistingOnSave = true;
            return new();
        }
    }
    public void Save(AppSettings settings)
    {
        if (!settings.RememberWindow) settings.Window = null;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        if (preserveExistingOnSave && File.Exists(path))
        {
            // Retain the original before a clean shutdown replaces damaged preferences.
            File.Copy(path, path + ".recovered-" + Guid.NewGuid().ToString("N") + ".bak", false);
            preserveExistingOnSave = false;
        }
        var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(temporary, path, true);
        }
        finally
        {
            // Only our uniquely named temporary file is eligible for cleanup.
            if (File.Exists(temporary)) File.Delete(temporary);
        }
    }
}
