using Microsoft.UI.Xaml;
namespace SectorSystem;
public partial class App : Application
{
    private Window? window;
    public App() => InitializeComponent();
    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        window = new MainWindow();
        window.Activate();
        var report = Environment.GetEnvironmentVariable("SECTOR_VERIFY_PREVIEWS");
        if (!string.IsNullOrEmpty(report) && Path.GetDirectoryName(Path.GetFullPath(report)) == Path.TrimEndingDirectorySeparator(Path.GetTempPath())
            && Path.GetFileName(report).StartsWith("SectorSystem-Preview-", StringComparison.Ordinal)) _ = VerifyPreviewsAsync(report);
    }
    private static async Task VerifyPreviewsAsync(string report)
    {
        try
        {
            var asset = Path.Combine(AppContext.BaseDirectory, "Assets", "SectorFolder.png");
            var custom = await Services.PreviewService.GetAsync(asset, false);
            var photo = await Services.PreviewService.GetAsync(asset, true);
            var blue = await Services.ShellIconService.GetAsync(AppContext.BaseDirectory, true, true);
            var json = System.Text.Json.JsonSerializer.Serialize(new
            {
                CustomPng = custom is not null, PhotoThumbnail = photo is not null,
                BlueFolder = blue is Microsoft.UI.Xaml.Media.Imaging.BitmapImage
            });
            File.WriteAllText(report + ".tmp", json);
            File.Move(report + ".tmp", report, true);
        }
        catch (Exception ex) { File.WriteAllText(report, System.Text.Json.JsonSerializer.Serialize(new { Error = ex.Message })); }
    }
}
