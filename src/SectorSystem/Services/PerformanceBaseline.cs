using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using Microsoft.UI.Xaml.Media;
using SectorSystem.Models;

namespace SectorSystem.Services;

internal sealed class PerformanceBaseline(string root)
{
    private static readonly TimeSpan LayoutTimeout = TimeSpan.FromSeconds(15);
    private readonly Dictionary<string, DateTime> startupStages = [];
    public string SettingsPath => Path.Combine(root, "settings.json");
    private bool StartupOnly => File.Exists(Path.Combine(root, "startup-only"));

    public void MarkStartup(string stage) => startupStages.Add(stage, DateTime.UtcNow);

    public static PerformanceBaseline? FromEnvironment()
    {
        var value = Environment.GetEnvironmentVariable("SECTOR_PERF_ROOT");
        if (string.IsNullOrWhiteSpace(value) || !Path.IsPathFullyQualified(value)) return null;

        try
        {
            string path = Path.TrimEndingDirectorySeparator(Path.GetFullPath(value));
            return string.Equals(Path.GetDirectoryName(path), Path.TrimEndingDirectorySeparator(Path.GetTempPath()),
                       StringComparison.OrdinalIgnoreCase) &&
                   Path.GetFileName(path).StartsWith("SectorSystem-Perf-", StringComparison.Ordinal) &&
                   Directory.Exists(path) && (File.GetAttributes(path) & FileAttributes.ReparsePoint) == 0
                ? new(path) : null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException
            or NotSupportedException)
        {
            return null;
        }
    }

    public async Task RunAsync(MainWindow window)
    {
        try
        {
            using var process = Process.GetCurrentProcess();
            DateTime started = process.StartTime.ToUniversalTime();
            await NextFrameAsync();
            double firstFrameMs = (DateTime.UtcNow - started).TotalMilliseconds;

            var deadline = Stopwatch.StartNew();
            while (window.BenchmarkPane is not { HasBenchmarkItem: true } && deadline.Elapsed < LayoutTimeout)
                await NextFrameAsync();
            var pane = window.BenchmarkPane is { HasBenchmarkItem: true } readyPane
                ? readyPane : throw new TimeoutException("The initial browser contents did not render.");
            double startupReadyMs = (DateTime.UtcNow - started).TotalMilliseconds;
            var stagesMs = startupStages.ToDictionary(entry => entry.Key, entry => (entry.Value - started).TotalMilliseconds);
            string interactionRoot = Path.Combine(root, "Interactions");
            if (Directory.Exists(interactionRoot))
            {
                await pane.ViewModel.NavigateAsync(interactionRoot);
                if (pane.ViewModel.Location != interactionRoot) throw new IOException("Interaction listing failed.");
                var samples = await pane.MeasureInteractionsAsync(File.Exists(Path.Combine(root, "extended")));
                WriteReport(new { Build = BuildInformation.Current.Identity, StartupReadyMs = startupReadyMs, Count = pane.ViewModel.Entries.Count, Samples = samples });
                return;
            }
            string menuRoot = Path.Combine(root, "Menu");
            if (Directory.Exists(menuRoot))
            {
                await pane.ViewModel.NavigateAsync(menuRoot);
                deadline.Restart();
                while (!pane.HasBenchmarkItem && deadline.Elapsed < LayoutTimeout) await NextFrameAsync();
                if (!pane.HasBenchmarkItem || pane.ViewModel.Location != menuRoot)
                    throw new InvalidOperationException("The menu fixture did not render.");
                bool immediate = File.Exists(Path.Combine(root, "immediate"));
                if (!immediate) await Task.Delay(1500);
                double requestMs = (DateTime.UtcNow - started).TotalMilliseconds;
                string warmup = ShellMenuWarmup.Status;
                var first = await pane.MeasureItemMenuAsync();
                await Task.Delay(200);
                var repeat = await pane.MeasureItemMenuAsync();
                WriteReport(new
                {
                    Build = BuildInformation.Current.Identity,
                    FirstFrameMs = firstFrameMs, StartupReadyMs = startupReadyMs,
                    MenuTarget = pane.ViewModel.Entries.Single().IsDirectory ? "Folder" : "File",
                    Warmup = warmup, Immediate = immediate, RequestMs = requestMs,
                    MenuExtension = Path.GetExtension(pane.ViewModel.Entries.Single().FullPath),
                    HighContrast = new Windows.UI.ViewManagement.AccessibilitySettings().HighContrast,
                    MenuTheme = NativeMenuTheme.Applied?.ToString() ?? "System",
                    FirstMenuMs = first.Ms, FirstCommands = first.Commands,
                    RepeatMenuMs = repeat.Ms, RepeatCommands = repeat.Commands
                });
                return;
            }

            if (StartupOnly)
            {
                WriteReport(new
                {
                    Build = BuildInformation.Current.Identity,
                    FirstFrameMs = firstFrameMs,
                    StartupReadyMs = startupReadyMs,
                    StartupStagesMs = stagesMs,
                    InitialView = pane.ViewModel.IsThisPc ? FileSystemBrowser.ThisPc : pane.ViewModel.View.ToString(),
                    Scale = pane.XamlRoot.RasterizationScale,
                    PaneWidth = pane.ActualWidth,
                    PaneHeight = pane.ActualHeight
                });
                return;
            }

            var listings = new List<ListingSample>();
            string listingsRoot = Path.Combine(root, "Listings");
            foreach (var directory in Directory.EnumerateDirectories(listingsRoot).OrderBy(Path.GetFileName))
            {
                int expected = int.Parse(Path.GetFileName(directory), CultureInfo.InvariantCulture);
                foreach (var view in new[] { ItemView.MediumIcons, ItemView.List })
                {
                    if (!pane.ViewModel.IsThisPc) await pane.ViewModel.NavigateAsync(FileSystemBrowser.ThisPc);
                    pane.ViewModel.FolderView = _ => view;
                    var elapsed = Stopwatch.StartNew();
                    await pane.ViewModel.NavigateAsync(directory);
                    TimeSpan listingTime = elapsed.Elapsed;
                    double listingMs = listingTime.TotalMilliseconds;
                    if (pane.ViewModel.Location != directory || pane.ViewModel.Entries.Count != expected ||
                        pane.ViewModel.IsBusy || pane.ViewModel.View != view)
                        throw new InvalidOperationException($"The {expected}-item {view} listing was incomplete.");
                    while (!pane.HasBenchmarkItem && elapsed.Elapsed - listingTime < LayoutTimeout)
                        await Task.Delay(20);
                    if (!pane.HasBenchmarkItem) throw new TimeoutException($"The {view} view did not realize its first item.");
                    await NextFrameAsync();
                    listings.Add(new(expected, view.ToString(), listingMs, elapsed.Elapsed.TotalMilliseconds));
                }
            }
            if (listings.Count == 0) throw new InvalidOperationException("No listing fixtures were supplied.");

            await pane.ViewModel.NavigateAsync(FileSystemBrowser.ThisPc);
            string[] photos = Directory.GetFiles(Path.Combine(root, "Photos"), "*.png");
            if (photos.Length == 0) throw new InvalidOperationException("No thumbnail fixtures were supplied.");

            PreviewService.Clear();
            var cold = await ReadThumbnailsAsync(process, photos, "Empty process cache");
            var warm = await ReadThumbnailsAsync(process, photos, "Second pass");
            ThumbnailQueueSample? latest = photos.Length >= 4 ? await ReadLatestThumbnailAsync(photos) : null;
            foreach (var directory in Directory.EnumerateDirectories(listingsRoot))
            {
                foreach (var view in new[] { ItemView.MediumIcons, ItemView.List })
                {
                    pane.ViewModel.FolderView = _ => view;
                    await pane.ViewModel.NavigateAsync(FileSystemBrowser.ThisPc);
                    await pane.ViewModel.NavigateAsync(directory);
                    await pane.VerifyLargeListingAsync();
                }
            }
            var build = BuildInformation.Current;
            WriteReport(new
            {
                Build = build.Identity,
                FirstFrameMs = firstFrameMs,
                StartupReadyMs = startupReadyMs,
                StartupStagesMs = stagesMs,
                Scale = pane.XamlRoot.RasterizationScale,
                PaneWidth = pane.ActualWidth,
                PaneHeight = pane.ActualHeight,
                Listings = listings,
                Thumbnails = new[] { cold, warm },
                LatestThumbnail = latest,
                LargeListingInteraction = true
            });
        }
        catch (Exception error)
        {
            WriteReport(new { Error = error.Message, StackTrace = error.StackTrace });
        }
        finally
        {
            window.Close();
        }
    }

    internal static async Task NextFrameAsync()
    {
        var rendered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        void OnRendering(object? sender, object args) => rendered.TrySetResult();
        CompositionTarget.Rendering += OnRendering;
        try { await rendered.Task.WaitAsync(LayoutTimeout); }
        finally { CompositionTarget.Rendering -= OnRendering; }
    }

    private static async Task<ThumbnailSample> ReadThumbnailsAsync(Process process, string[] photos, string pass)
    {
        process.Refresh();
        long before = process.PrivateMemorySize64;
        long peak = before;
        TimeSpan elapsed = TimeSpan.Zero;
        foreach (var photo in photos)
        {
            long started = Stopwatch.GetTimestamp();
            if (await PreviewService.GetAsync(photo, photo: true) is null)
                throw new InvalidOperationException("A benchmark thumbnail did not decode.");
            elapsed += Stopwatch.GetElapsedTime(started);
            process.Refresh();
            peak = Math.Max(peak, process.PrivateMemorySize64);
        }
        return new(photos.Length, pass, elapsed.TotalMilliseconds, before, peak, process.PrivateMemorySize64);
    }

    private static async Task<ThumbnailQueueSample> ReadLatestThumbnailAsync(string[] photos)
    {
        PreviewService.Clear();
        using var discarded = new CancellationTokenSource();
        Task<bool>[] previous = photos[..^1].Select(photo => ObserveCancellationAsync(photo, discarded.Token)).ToArray();
        discarded.Cancel();

        var elapsed = Stopwatch.StartNew();
        if (await PreviewService.GetAsync(photos[^1], photo: true) is null)
            throw new InvalidOperationException("The latest thumbnail did not decode after the previous requests were canceled.");
        double readyMs = elapsed.Elapsed.TotalMilliseconds;
        bool[] canceled = await Task.WhenAll(previous);
        int canceledCount = canceled.Count(value => value);
        if (canceledCount < previous.Length - 2)
            throw new InvalidOperationException("Queued thumbnail requests did not observe cancellation.");
        return new(previous.Length, canceledCount, readyMs);
    }

    private static async Task<bool> ObserveCancellationAsync(string photo, CancellationToken token)
    {
        try
        {
            await PreviewService.GetAsync(photo, photo: true, cancellationToken: token);
            return false;
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { return true; }
    }

    private void WriteReport<T>(T result)
    {
        string temporary = Path.Combine(root, "report.tmp");
        File.WriteAllText(temporary, JsonSerializer.Serialize(result));
        File.Move(temporary, Path.Combine(root, "report.json"), true);
    }

    private sealed record ThumbnailQueueSample(int EarlierRequests, int CanceledRequests, double LatestReadyMs);
    private sealed record ListingSample(int Items, string View, double ListingMs, double FirstItemFrameMs);
    private sealed record ThumbnailSample(int Photos, string Pass, double ElapsedMs,
        long PrivateBytesBefore, long PeakSampledPrivateBytes, long PrivateBytesAfter);
}
