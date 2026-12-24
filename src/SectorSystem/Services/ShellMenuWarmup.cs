using Windows.System;

namespace SectorSystem.Services;

// Build and discard one folder menu and one file menu after initial navigation. No menu handles,
// item identifiers or extension objects move between apartments.
internal static class ShellMenuWarmup
{
    private static int started;
    private static volatile bool cancelled;
    private static volatile string status = "Pending";
    internal static string Status => status;

    internal static void CancelPending() => cancelled = true;

    internal static async Task AfterNavigationAsync()
    {
        if (Interlocked.Exchange(ref started, 1) != 0) return;
        if (Environment.GetEnvironmentVariable("SECTOR_DISABLE_MENU_WARMUP") == "1")
        {
            status = "Disabled";
            return;
        }

        // Give first render and initial icon loading a head start. A real menu
        // request always proceeds immediately, even if preparation is underway.
        await Task.Delay(250).ConfigureAwait(false);
        if (cancelled) { status = "Skipped"; return; }
        try
        {
            string assets = Path.Combine(AppContext.BaseDirectory, "Assets");
            if (assets.StartsWith(@"\\", StringComparison.Ordinal) ||
                new DriveInfo(Path.GetPathRoot(assets)!).DriveType != DriveType.Fixed ||
                (File.GetAttributes(assets) & FileAttributes.ReparsePoint) != 0)
            {
                status = "Skipped";
                return;
            }

            var queue = DispatcherQueueController.CreateOnDedicatedThread();
            try
            {
                var complete = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
                if (!queue.DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, () =>
                {
                    try
                    {
                        if (cancelled || Thread.CurrentThread.GetApartmentState() != ApartmentState.STA)
                            complete.TrySetResult("Skipped");
                        else
                        {
                            // Folder and file extensions have different first-use costs. Never
                            // query the user's selection or reuse a command on the UI thread.
                            var folderCount = ShellContextMenu.CountCommands(assets);
                            if (cancelled) { complete.TrySetResult("Skipped"); return; }
                            var sample = Path.Combine(assets, "SectorFolder.png");
                            if ((File.GetAttributes(sample) & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0)
                            {
                                complete.TrySetResult("Skipped");
                                return;
                            }
                            var fileCount = ShellContextMenu.CountCommands(sample);
                            complete.TrySetResult(folderCount > 0 && fileCount > 0 ? "Ready" : "Empty");
                        }
                    }
                    catch (Exception ex) { complete.TrySetException(ex); }
                })) { status = "Skipped"; return; }
                status = await complete.Task.ConfigureAwait(false);
            }
            finally { await queue.ShutdownQueueAsync(); }
        }
        catch (Exception ex)
        {
            // Preparation is optional. A failed query must not disable the real menu.
            status = ex.GetType().Name;
        }
    }
}
