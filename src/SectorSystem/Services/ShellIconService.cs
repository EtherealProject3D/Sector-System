using System.Runtime.InteropServices;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Graphics.Imaging;
using Windows.Security.Cryptography;
using Microsoft.UI.Xaml.Media;

namespace SectorSystem.Services;

// Called from the UI thread; native Shell work is bounded and runs off-thread.
public static class ShellIconService
{
    private static readonly Dictionary<(string Path, bool Directory, bool Blue), Task<ImageSource?>> cache = [];
    private static Task<byte[]?>? ordinaryFolder;
    private static readonly SemaphoreSlim workers = new(4);
    public static Task<ImageSource?> GetAsync(string path, bool directory, bool blueFolders = false)
    {
        if (string.IsNullOrWhiteSpace(path))
            return Task.FromResult<ImageSource?>(null);
        var key = (path.ToUpperInvariant(), directory, blueFolders);
        if (cache.TryGetValue(key, out var found)) return found;
        if (cache.Count >= 256) cache.Clear();
        return cache[key] = LoadAsync(path, directory, blueFolders);
    }
    private static async Task<ImageSource?> LoadAsync(string path, bool directory, bool blueFolders)
    {
        try
        {
            await workers.WaitAsync();
            byte[]? pixels;
            try { pixels = await Task.Run(() => ShellIconPixels.Read(path, directory)); }
            finally { workers.Release(); }
            if (pixels is null) return null;
            if (directory && blueFolders && path != FileSystemBrowser.ThisPc)
            {
                ordinaryFolder ??= Task.Run(() => ShellIconPixels.Read("Sector-generic-folder", true, true));
                var standard = await ordinaryFolder;
                if (standard is not null && pixels.AsSpan().SequenceEqual(standard))
                    return new BitmapImage(new Uri("ms-appx:///Assets/SectorFolder.png"));
            }
            using var bitmap = SoftwareBitmap.CreateCopyFromBuffer(CryptographicBuffer.CreateFromByteArray(pixels),
                BitmapPixelFormat.Bgra8, 32, 32, BitmapAlphaMode.Premultiplied);
            var source = new SoftwareBitmapSource();
            await source.SetBitmapAsync(bitmap);
            return source;
        }
        catch (Exception ex) when (ex is COMException or ArgumentException or InvalidOperationException)
        { return null; }
    }
}
