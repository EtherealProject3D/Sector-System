using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Graphics.Imaging;
using Windows.Security.Cryptography;
namespace SectorSystem.Services;
public static class ShellIconService
{
    private sealed record Payload(IconPixels? Pixels,bool Blue=false);
    // Cache CPU data only. A detached/recycled Image must never invalidate another Image's cached WinRT source.
    private static readonly Dictionary<(string Path,bool Directory,bool Blue,int Size),Task<Payload?>> cache=[];
    private static readonly Queue<(string Path,bool Directory,bool Blue,int Size)> insertionOrder = new();
    private static readonly SemaphoreSlim workers=new(4);
    private static Task<byte[]?>? ordinaryFolder;
    public static async Task<ImageSource?> GetAsync(string path,bool directory,bool blueFolders=false,int pixels=32)
    {
        if(string.IsNullOrWhiteSpace(path))return null;
        try {
            var key=(path.ToUpperInvariant(),directory,blueFolders,pixels);
            if (!cache.TryGetValue(key, out var task))
            {
                // Crossing the limit must not force a whole viewport to query the Shell again.
                if (cache.Count >= 128) cache.Remove(insertionOrder.Dequeue());
                insertionOrder.Enqueue(key);
                cache[key] = task = LoadAsync(path, directory, blueFolders, pixels);
            }
            var value=await task;
            if(value?.Blue==true)return new BitmapImage(new Uri("ms-appx:///Assets/SectorFolder.png"));
            if(value?.Pixels is not {} data)return null;
            using var bitmap=SoftwareBitmap.CreateCopyFromBuffer(CryptographicBuffer.CreateFromByteArray(data.Pixels),BitmapPixelFormat.Bgra8,data.Width,data.Height,BitmapAlphaMode.Premultiplied);
            var source=new SoftwareBitmapSource();await source.SetBitmapAsync(bitmap);return source;
        }catch(Exception ex)when(ImageErrors.IsRecoverable(ex)){return null;}
    }
    private static async Task<Payload?> LoadAsync(string path,bool directory,bool blue,int size)
    {
        await workers.WaitAsync();
        try {
            bool resource = path.Contains('|');
            int fallbackSize = resource ? size : 32;
            var pixels = await Task.Run(() => ShellIconPixels.Read(path, directory, false, fallbackSize));
            if (pixels is null) return null;

            bool genericFolder = false;
            if (directory && !resource && path != FileSystemBrowser.ThisPc)
            {
                ordinaryFolder ??= Task.Run(() => ShellIconPixels.Read("Sector-generic-folder", true, true));
                var generic = await ordinaryFolder;
                genericFolder = generic is not null && pixels.AsSpan().SequenceEqual(generic);
                if (genericFolder && blue) return new(null, true);
            }

            return await Task.Run(() =>
            {
                var result = size > 32 && !resource ? ShellImageFactory.Read(path, size) : null;
                result ??= new IconPixels(pixels, fallbackSize, fallbackSize);
                // The blue derivative already fills its frame. Match its visible bounds for the stock folder.
                return new Payload(genericFolder ? result.TrimTransparentPadding() : result);
            });
        }catch(Exception ex)when(ImageErrors.IsRecoverable(ex)){return null;}
        finally{workers.Release();}
    }
}
