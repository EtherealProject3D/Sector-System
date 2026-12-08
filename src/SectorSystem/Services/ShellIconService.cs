using System.Runtime.InteropServices;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Graphics.Imaging;
using Windows.Security.Cryptography;

namespace SectorSystem.Services;

// Called from the UI thread; native Shell work is bounded and runs off-thread.
public static class ShellIconService
{
    private static readonly Dictionary<(string Path, bool Directory), Task<SoftwareBitmapSource?>> cache = [];
    private static readonly SemaphoreSlim workers = new(4);
    public static Task<SoftwareBitmapSource?> GetAsync(string path, bool directory)
    {
        if (string.IsNullOrWhiteSpace(path))
            return Task.FromResult<SoftwareBitmapSource?>(null);
        var key = (path.ToUpperInvariant(), directory);
        if (cache.TryGetValue(key, out var found)) return found;
        if (cache.Count >= 256) cache.Clear();
        return cache[key] = LoadAsync(path, directory);
    }
    private static async Task<SoftwareBitmapSource?> LoadAsync(string path, bool directory)
    {
        try
        {
            await workers.WaitAsync();
            byte[]? pixels;
            try { pixels = await Task.Run(() => ShellIconPixels.Read(path, directory)); }
            finally { workers.Release(); }
            if (pixels is null) return null;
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
