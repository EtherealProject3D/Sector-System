using Microsoft.UI.Xaml;
using SectorSystem.Services;
namespace SectorSystem;
public partial class App : Application
{
    private Window? window;
    private readonly StartupLocation? explorerStartup;

    public App(StartupLocation? explorerStartup = null)
    {
        this.explorerStartup = explorerStartup;
        DiagnosticLog.StartCapture();
        UnhandledException += (_, e) => DiagnosticLog.Unexpected("XAML unhandled", e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            if (e.ExceptionObject is Exception error) DiagnosticLog.Unexpected("Runtime unhandled", error);
        };
        InitializeComponent();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        DiagnosticLog.Capture("launch");
        var benchmark = PerformanceBaseline.FromEnvironment();
        benchmark?.MarkStartup("OnLaunched");
        var report = Environment.GetEnvironmentVariable("SECTOR_VERIFY_PREVIEWS");
        bool smoke = benchmark is null && !string.IsNullOrEmpty(report) &&
            Path.GetDirectoryName(Path.GetFullPath(report)) == Path.TrimEndingDirectorySeparator(Path.GetTempPath()) &&
            Path.GetFileName(report).StartsWith("SectorSystem-Preview-", StringComparison.Ordinal);
        var testSettings = smoke ? Path.Combine(Path.GetTempPath(), Path.GetRandomFileName()) : null;
        var main = new MainWindow(benchmark?.SettingsPath ?? testSettings,
            benchmark is null ? null : benchmark.MarkStartup, explorerStartup);
        window = main;
        main.Closed += (_, _) => DiagnosticLog.Capture("window-closed");
        benchmark?.MarkStartup("BeforeActivate");
        main.Activate();
        benchmark?.MarkStartup("AfterActivate");
        DiagnosticLog.Capture("window-activated");

        if (benchmark is not null)
        {
            _ = benchmark.RunAsync(main);
            return;
        }

        if (testSettings != null)
        {
            main.Closed += (_, _) =>
            {
                try { File.Delete(testSettings); }
                catch (Exception ex) when (ImageErrors.IsRecoverable(ex)) { }
            };
            _ = VerifyPreviewsAsync(report!, main);
        }
    }
    private static async Task<bool> VerifyFolderArtworkAsync(string assets)
    {
        // The build output can carry Shell artwork of its own. Exercise the
        // ordinary-folder preference on a controlled directory in both modes.
        var folder = Directory.CreateTempSubdirectory("Sector-Icon-");
        try
        {
            var blue = await ShellIconService.GetAsync(folder.FullName, true, true);
            var native = await ShellIconService.GetAsync(folder.FullName, true, false);
            if (blue is not Microsoft.UI.Xaml.Media.Imaging.BitmapImage ||
                native is not Microsoft.UI.Xaml.Media.Imaging.SoftwareBitmapSource)
                throw new InvalidOperationException($"Empty folder artwork failed. Blue {blue?.GetType().Name ?? "missing"}, native {native?.GetType().Name ?? "missing"}.");

            var actual = await ShellIconService.GetAsync(assets, true, true);
            var resource = Path.Combine(Environment.SystemDirectory, "imageres.dll") + "|2";
            var custom = await ShellIconService.GetAsync(resource, true, true);
            return actual is not null && custom is Microsoft.UI.Xaml.Media.Imaging.SoftwareBitmapSource;
        }
        finally { folder.Delete(); }
    }

    private static async Task VerifyPreviewsAsync(string report, MainWindow main)
    {
        bool hiddenItems = false;
        bool searchViews = false;
        bool pass4Inspector = false;
        try
        {
            var assetDirectory = Path.Combine(AppContext.BaseDirectory, "Assets");
            var asset = Path.Combine(assetDirectory, "SectorFolder.png");
            var custom = await Services.PreviewService.GetAsync(asset, false);
            var photo = await Services.PreviewService.GetAsync(asset, true);
            var folderArtwork = await VerifyFolderArtworkAsync(assetDirectory);
            var iconRefresh = await main.VerifyIconRefreshAsync(asset, report + ".mp4");
            var navigationStress = await main.VerifyNavigationStressAsync();
            await Task.Delay(150);
            var driveBars=main.VerifyDriveBars(out var heights);
            var dragData=await Views.DragDropSupport.VerifyStorageDataAsync(asset);
            await main.VerifyHiddenItemsAsync();
            hiddenItems = true;
            await main.VerifySearchViewsAsync();
            searchViews = true;
            await main.VerifyPass4InspectorAsync(asset);
            pass4Inspector = true;
            var json = System.Text.Json.JsonSerializer.Serialize(new
            {
                CustomPng = custom is not null, PhotoThumbnail = photo is not null, IconRefresh = iconRefresh,
                BlueFolder = folderArtwork, ViewTemplates = main.VerifyViewTemplates(), NavigationStress = navigationStress,
                NavigationSymbols=main.VerifyNavigationSymbols(), DriveBars=driveBars, BarHeights=heights, DragData=dragData, UiPolish=await main.VerifyUiPolishAsync(),
                HiddenItems = hiddenItems, SearchViews = searchViews, Pass4Inspector = pass4Inspector, SettingsWindow = await main.VerifySettingsWindowAsync(),
                TitleBar = await main.VerifyTitleBarAsync()
            });
            File.WriteAllText(report + ".tmp", json);
            File.Move(report + ".tmp", report, true);
        }
        catch (Exception ex) { File.WriteAllText(report, System.Text.Json.JsonSerializer.Serialize(new { HiddenItems = hiddenItems, SearchViews = searchViews, Pass4Inspector = pass4Inspector, Error = ex.Message, StackTrace = ex.StackTrace })); }
    }
}
