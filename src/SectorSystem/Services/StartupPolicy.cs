using SectorSystem.ViewModels;
namespace SectorSystem.Services;
public enum StartupMode { ThisPc, CustomFolder }
public sealed record StartupLocation(string Location, string? Warning = null);
public static class StartupPolicy
{
    public static bool TryNormalizeFolder(string? path, out string normalized)
    {
        normalized = "";
        if (string.IsNullOrWhiteSpace(path) || !Path.IsPathFullyQualified(path)) return false;
        try { normalized = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path)); return true; }
        catch (Exception ex) when (ex is ArgumentException or IOException or NotSupportedException) { return false; }
    }
    public static async Task<string?> OpenAsync(PaneViewModel pane, StartupLocation startup, Func<bool>? stillActive = null)
    {
        await pane.NavigateAsync(startup.Location);
        if (stillActive?.Invoke() == false) return null;
        if (pane.Location.Length > 0 || pane.IsBusy || startup.Location == FileSystemBrowser.ThisPc) return startup.Warning;
        var error = pane.Message;
        await pane.NavigateAsync(FileSystemBrowser.ThisPc);
        if (stillActive?.Invoke() == false) return null;
        return pane.Location == FileSystemBrowser.ThisPc
            ? "Startup folder unavailable. This PC opened instead. " + error
            : "Startup folder and This PC could not be opened. " + pane.Message;
    }
    public static StartupLocation Resolve(AppSettings settings)
    {
        if (settings.Startup == StartupMode.ThisPc) return new(FileSystemBrowser.ThisPc);
        if (settings.Startup == StartupMode.CustomFolder && TryNormalizeFolder(settings.StartupFolder, out var path))
            return new(path);
        return new(FileSystemBrowser.ThisPc, "The startup folder is invalid. This PC opened instead.");
    }
}
