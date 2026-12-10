using Microsoft.UI.Xaml;
namespace SectorSystem;
public partial class App : Application
{
    private Window? window;
    public App() { InitializeComponent(); UnhandledException += (_, e) => Services.DiagnosticLog.Unexpected("XAML unhandled", e.Exception); AppDomain.CurrentDomain.UnhandledException += (_,e) => {if(e.ExceptionObject is Exception error)Services.DiagnosticLog.Unexpected("Runtime unhandled", error);}; }
    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        window = new MainWindow();
        window.Activate();
        var report = Environment.GetEnvironmentVariable("SECTOR_VERIFY_PREVIEWS");
        if (!string.IsNullOrEmpty(report) && Path.GetDirectoryName(Path.GetFullPath(report)) == Path.TrimEndingDirectorySeparator(Path.GetTempPath())
            && Path.GetFileName(report).StartsWith("SectorSystem-Preview-", StringComparison.Ordinal)) _ = VerifyPreviewsAsync(report, (MainWindow)window);
    }
    private static async Task VerifyPreviewsAsync(string report, MainWindow main)
    {
        try
        {
            var asset = Path.Combine(AppContext.BaseDirectory, "Assets", "SectorFolder.png");
            var custom = await Services.PreviewService.GetAsync(asset, false);
            var photo = await Services.PreviewService.GetAsync(asset, true);
            var blue = await Services.ShellIconService.GetAsync(AppContext.BaseDirectory, true, true);
            var navigationStress = await main.VerifyNavigationStressAsync();
            await Task.Delay(150);
            var driveBars=main.VerifyDriveBars(out var heights);
            var dragData=await Views.DragDropSupport.VerifyStorageDataAsync(asset);
            var json = System.Text.Json.JsonSerializer.Serialize(new
            {
                CustomPng = custom is not null, PhotoThumbnail = photo is not null,
                BlueFolder = blue is Microsoft.UI.Xaml.Media.Imaging.BitmapImage, ViewTemplates = main.VerifyViewTemplates(), NavigationStress = navigationStress,
                NavigationSymbols=main.VerifyNavigationSymbols(), DriveBars=driveBars, BarHeights=heights, DragData=dragData, UiPolish=await main.VerifyUiPolishAsync(),
                SettingsWindow = await main.VerifySettingsWindowAsync(),
                TitleBar = await main.VerifyTitleBarAsync()
            });
            File.WriteAllText(report + ".tmp", json);
            File.Move(report + ".tmp", report, true);
        }
        catch (Exception ex) { File.WriteAllText(report, System.Text.Json.JsonSerializer.Serialize(new { Error = ex.Message, StackTrace = ex.StackTrace })); }
    }
}
