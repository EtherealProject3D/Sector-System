using Windows.System;

namespace SectorSystem.Services;

// Prepare shared Shell handlers on one STA while the first window is being built.
// Only query bundled items. No menu, extension or PIDL crosses apartments.
internal static class ShellMenuWarmup
{
    private static volatile bool cancelled;
    private static volatile string status = "Pending";
    internal static string Status => status;

    internal static void CancelPending() => cancelled = true;

    internal static void Start()
    {
        if (Environment.GetEnvironmentVariable("SECTOR_DISABLE_MENU_WARMUP") == "1")
        {
            status = "Disabled";
            return;
        }
        _ = Task.Run(PrepareAsync);
    }

    private static async Task PrepareAsync()
    {
        try
        {
            string root = AppContext.BaseDirectory;
            if (cancelled || root.StartsWith(@"\\", StringComparison.Ordinal) ||
                new DriveInfo(Path.GetPathRoot(root)!).DriveType != DriveType.Fixed ||
                (File.GetAttributes(root) & FileAttributes.ReparsePoint) != 0)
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
                    try { complete.TrySetResult(PrepareMenus(root)); }
                    catch (Exception ex) { complete.TrySetException(ex); }
                })) { status = "Skipped"; return; }
                status = await complete.Task.ConfigureAwait(false);
            }
            finally { await queue.ShutdownQueueAsync(); }
        }
        catch (Exception ex)
        {
            // A failing extension must not disable the real menu.
            status = ex.GetType().Name;
        }
    }

    private static string PrepareMenus(string root)
    {
        if (Thread.CurrentThread.GetApartmentState() != ApartmentState.STA) return "Skipped";
        var assets = Path.Combine(root, "Assets");
        if (cancelled || (File.GetAttributes(assets) & (FileAttributes.Directory | FileAttributes.ReparsePoint))
            != FileAttributes.Directory) return "Skipped";

        // The executable reaches common file handlers before the more expensive
        // image extensions. Run the folder query last, after shared handlers load.
        string[] samples = [Path.Combine(root, "SectorSystem.exe"), Path.Combine(assets, "SectorFolder.png"), assets];
        foreach (var path in samples)
        {
            if (cancelled) return "Skipped";
            var attributes = File.GetAttributes(path);
            if ((attributes & FileAttributes.ReparsePoint) != 0 ||
                attributes.HasFlag(FileAttributes.Directory) != (path == assets)) return "Skipped";

            // A real request never waits for this STA. Stop between queries, since
            // interrupting an extension already inside QueryContextMenu is unsafe.
            if (cancelled) return "Skipped";
            status = Path.GetFileName(path);
            if (ShellContextMenu.CountCommands(path) <= 0) return "Empty";
        }
        return "Ready";
    }
}
