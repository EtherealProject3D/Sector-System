using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using SectorSystem.Models;
using Windows.Storage;
using Windows.Storage.FileProperties;
namespace SectorSystem.Services;

public static class PreviewService
{
    private static readonly SemaphoreSlim workers = new(2);
    private static readonly Dictionary<(string Path, bool Photo, int Pixels), Task<ImageSource?>> cache = [];
    public static void Clear() => cache.Clear();
    public static Task<ImageSource?> GetAsync(string path, bool photo, int pixels = 160)
    {
        if (string.IsNullOrWhiteSpace(path) || (photo && !AppearanceSettings.IsPhoto(path))) return Task.FromResult<ImageSource?>(null);
        var key = (path, photo, pixels);
        if (cache.TryGetValue(key, out var value)) return value;
        if (cache.Count >= 64) cache.Clear();
        return cache[key] = ReadAsync(path, photo, pixels);
    }
    private static async Task<ImageSource?> ReadAsync(string path, bool photo, int pixels = 160)
    {
        await workers.WaitAsync();
        try
        {
            if (path.Contains('|')) return await ShellIconService.GetAsync(path, false, false, pixels);
            var attributes = await Task.Run(() => File.GetAttributes(path));
            if (((uint)attributes & 0x441000) != 0) return null; // offline / recall-on-open / recall-on-data-access
            if (!photo && System.IO.Path.GetExtension(path).Equals(".ico", StringComparison.OrdinalIgnoreCase))
                return await ShellIconService.GetAsync(path, false, false, pixels);
            var file = await StorageFile.GetFileFromPathAsync(path);
            var bitmap = new BitmapImage { DecodePixelWidth = pixels };
            if (photo)
            {
                try
                {
                    using var thumbnail = await file.GetThumbnailAsync(ThumbnailMode.PicturesView, (uint)pixels, ThumbnailOptions.UseCurrentScale);
                    if (thumbnail is not null && thumbnail.Type == ThumbnailType.Image)
                    { await bitmap.SetSourceAsync(thumbnail); return bitmap; }
                }
                catch (Exception ex) when (ex is IOException or System.Runtime.InteropServices.COMException) { }
                // Some Windows editions/codecs expose no Shell thumbnail provider. Decode a local image at preview size.
                using var stream = await file.OpenReadAsync();
                await bitmap.SetSourceAsync(stream);
            }
            else
            {
                using var stream = await file.OpenReadAsync();
                await bitmap.SetSourceAsync(stream);
            }
            return bitmap;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or System.Runtime.InteropServices.COMException)
        { return null; }
        finally { workers.Release(); }
    }
}
