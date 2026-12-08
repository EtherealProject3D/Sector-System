using System.Runtime.InteropServices;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Graphics.Imaging;
using Windows.Security.Cryptography;
using Microsoft.UI.Xaml.Media;

namespace SectorSystem.Services;

// Called from the UI thread; native Shell work is bounded and runs off-thread.
public static class ShellIconService
{
    private static readonly Dictionary<(string Path, bool Directory, bool Blue, int Pixels), Task<ImageSource?>> cache = [];
    private static Task<byte[]?>? ordinaryFolder;
    private static readonly SemaphoreSlim workers = new(4);
    public static Task<ImageSource?> GetAsync(string path, bool directory, bool blueFolders = false, int pixels = 32)
    {
        if (string.IsNullOrWhiteSpace(path))
            return Task.FromResult<ImageSource?>(null);
        var key = (path.ToUpperInvariant(), directory, blueFolders, pixels);
        if (cache.TryGetValue(key, out var found)) return found;
        if (cache.Count >= 256) cache.Clear();
        return cache[key] = LoadAsync(path, directory, blueFolders, pixels);
    }
    private static async Task<ImageSource?> LoadAsync(string path, bool directory, bool blueFolders, int pixelSize)
    {
        try
        {
            await workers.WaitAsync();
            byte[]? pixels;
            try { pixels = await Task.Run(() => ShellIconPixels.Read(path, directory, false, path.Contains('|') ? pixelSize : 32)); }
            finally { workers.Release(); }
            if (pixels is null) return null;
            if (directory && blueFolders && path != FileSystemBrowser.ThisPc)
            {
                ordinaryFolder ??= Task.Run(() => ShellIconPixels.Read("Sector-generic-folder", true, true));
                var standard = await ordinaryFolder;
                if (standard is not null && pixels.AsSpan().SequenceEqual(standard))
                    return new BitmapImage(new Uri("ms-appx:///Assets/SectorFolder.png"));
            }
            IconPixels? large = null;
            if (pixelSize > 32 && !path.Contains('|'))
            {
                await workers.WaitAsync();
                try { large = await Task.Run(() => ShellImageFactory.Read(path, pixelSize)); }
                finally { workers.Release(); }
            }
            if (path.Contains('|')) large = new(pixels, pixelSize, pixelSize);
            using var bitmap = SoftwareBitmap.CreateCopyFromBuffer(CryptographicBuffer.CreateFromByteArray(large?.Pixels ?? pixels),
                BitmapPixelFormat.Bgra8, large?.Width ?? 32, large?.Height ?? 32, BitmapAlphaMode.Premultiplied);
            var source = new SoftwareBitmapSource();
            await source.SetBitmapAsync(bitmap);
            return source;
        }
        catch (Exception ex) when (ex is COMException or ArgumentException or InvalidOperationException)
        { return null; }
    }
}
