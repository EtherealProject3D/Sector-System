using Microsoft.UI.Xaml.Media.Imaging;
using SectorSystem.Services;
using SectorSystem.Views;

namespace SectorSystem;

public sealed partial class MainWindow
{
    // Only the preview smoke runner uses this method and its temporary settings.
    internal async Task<bool> VerifyIconRefreshAsync(string asset, string video)
    {
        if (!associations.Registered) throw new InvalidOperationException("Shell association registration failed.");
        var icon = new ShellIcon { Width = 96, Height = 96, Path = asset, IsDirectory = false, PreviewPhotos = true };
        var initial = settings.Appearance.PhotoThumbnails;
        Root.Children.Add(icon);
        try
        {
            async Task WaitFor(Func<bool> ready, string failure)
            {
                var deadline = DateTime.UtcNow.AddSeconds(6);
                while (!ready())
                {
                    if (DateTime.UtcNow > deadline) throw new InvalidOperationException(failure);
                    await Task.Delay(25);
                }
            }

            ChangeThumbnails(true);
            await WaitFor(() => icon.CurrentImage is BitmapImage, "Photo thumbnail did not render.");
            ChangeThumbnails(false);
            var requests = PreviewService.ThumbnailRequests;
            await WaitFor(() => icon.CurrentImage is SoftwareBitmapSource, "File icon did not replace the photo.");
            if (settingsService.Load().Appearance.PhotoThumbnails ||
                paneViews.Keys.Any(tab => tab.Left.PhotoThumbnails || tab.Right.PhotoThumbnails))
                throw new InvalidOperationException("Icon-only preference did not propagate.");

            var previous = icon.CurrentImage;
            var label = ShellIconPixels.TypeFor(asset, false);
            var expected = label.Text;
            label.Text = "Stale test association";
            associations.Schedule();
            associations.Schedule();
            await WaitFor(() => label.Text == expected && icon.CurrentImage is SoftwareBitmapSource &&
                !ReferenceEquals(previous, icon.CurrentImage), "Shell icon or type label stayed stale.");
            if (File.Exists(video))
            {
                icon.Path = video;
                await WaitFor(() => icon.CurrentImage is SoftwareBitmapSource, "Video file icon did not render.");
            }
            if (requests != PreviewService.ThumbnailRequests)
                throw new InvalidOperationException("A disabled thumbnail was requested.");
            ChangeThumbnails(true);
            await WaitFor(() => icon.CurrentImage is BitmapImage, "Re-enabled media thumbnail did not render.");
            return settingsService.Load().Appearance.PhotoThumbnails && PreviewService.ThumbnailRequests > requests;
        }
        finally
        {
            Root.Children.Remove(icon);
            ChangeThumbnails(initial);
        }
    }
}
