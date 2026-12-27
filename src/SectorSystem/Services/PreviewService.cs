using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using SectorSystem.Models;
using Windows.Graphics.Imaging;
using Windows.Storage;
using Windows.Storage.FileProperties;
using Windows.Storage.Streams;
using PreviewKey = (string Path, bool Photo, int Pixels);
namespace SectorSystem.Services;
public static class PreviewService
{
    private const int MaxEntries = 128;
    private const int MaxBytes = 16 * 1024 * 1024;
    private static readonly SemaphoreSlim workers = new(2);
    private static readonly object cacheGate = new();
    private static readonly LinkedList<(PreviewKey Key, byte[]? Bytes)> recent = new();
    private static readonly Dictionary<PreviewKey, LinkedListNode<(PreviewKey Key, byte[]? Bytes)>> cache = [];
    private static readonly Dictionary<PreviewKey, Task<byte[]?>> active = [];
    private static int retainedBytes;
    private static int generation;
    internal static int ThumbnailRequests { get; private set; }

    public static void Clear()
    {
        lock (cacheGate)
        {
            generation++;
            cache.Clear();
            recent.Clear();
            active.Clear();
            retainedBytes = 0;
        }
    }

    public static async Task<ImageSource?> GetAsync(string path, bool photo, int pixels = 160,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(path) || (photo && !ViewFilter.SupportsThumbnail(path))) return null;
        cancellationToken.ThrowIfCancellationRequested();
        if (photo) ThumbnailRequests++;
        try
        {
            if (path.Contains('|') || (!photo && Path.GetExtension(path).Equals(".ico", StringComparison.OrdinalIgnoreCase)))
                return await ShellIconService.GetAsync(path, false, false, pixels).WaitAsync(cancellationToken);

            var bytes = await GetBytesAsync((path, photo, pixels), cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            if (bytes is null) return null;

            // Each realized control gets its own WinRT source. Cache only encoded bytes.
            using var stream = new InMemoryRandomAccessStream();
            using (var writer = new DataWriter(stream))
            {
                writer.WriteBytes(bytes);
                await writer.StoreAsync();
                writer.DetachStream();
            }
            cancellationToken.ThrowIfCancellationRequested();
            stream.Seek(0);
            var image = new BitmapImage { DecodePixelWidth = pixels };
            await image.SetSourceAsync(stream);
            cancellationToken.ThrowIfCancellationRequested();
            return image;
        }
        catch (Exception ex) when (ImageErrors.IsRecoverable(ex))
        {
            cancellationToken.ThrowIfCancellationRequested();
            return null;
        }
    }

    private static async Task<byte[]?> GetBytesAsync(PreviewKey key, CancellationToken cancellationToken)
    {
        Task<byte[]?>? request;
        lock (cacheGate)
        {
            if (TryReadCache(key, out var bytes)) return bytes;
            active.TryGetValue(key, out request);
        }
        if (request is not null) return await request.WaitAsync(cancellationToken);

        // A recycled tile leaves the queue before it can consume a decode slot.
        await workers.WaitAsync(cancellationToken);
        TaskCompletionSource<byte[]?>? owner = null;
        int requestGeneration;
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            lock (cacheGate)
            {
                if (TryReadCache(key, out var bytes)) return bytes;
                requestGeneration = generation;
                if (!active.TryGetValue(key, out request))
                {
                    owner = new(TaskCreationOptions.RunContinuationsAsynchronously);
                    active.Add(key, request = owner.Task);
                }
            }
        }
        finally
        {
            if (owner is null) workers.Release();
        }

        // An active read can still supply another tile showing the same file.
        if (owner is not null) _ = ReadAndCacheAsync(key, requestGeneration, owner);
        return await request.WaitAsync(cancellationToken);
    }

    private static bool TryReadCache(PreviewKey key, out byte[]? bytes)
    {
        bytes = null;
        if (!cache.TryGetValue(key, out var entry)) return false;
        recent.Remove(entry);
        recent.AddFirst(entry);
        bytes = entry.Value.Bytes;
        return true;
    }

    private static async Task ReadAndCacheAsync(PreviewKey key, int requestGeneration, TaskCompletionSource<byte[]?> owner)
    {
        try
        {
            var bytes = await ReadAsync(key.Path, key.Photo, key.Pixels);
            lock (cacheGate)
            {
                if (requestGeneration == generation && (bytes?.Length ?? 0) <= MaxBytes)
                {
                    int length = bytes?.Length ?? 0;
                    while (cache.Count >= MaxEntries || retainedBytes + length > MaxBytes)
                    {
                        var oldest = recent.Last!;
                        cache.Remove(oldest.Value.Key);
                        retainedBytes -= oldest.Value.Bytes?.Length ?? 0;
                        recent.RemoveLast();
                    }
                    cache.Add(key, recent.AddFirst((key, bytes)));
                    retainedBytes += length;
                }
            }
            owner.TrySetResult(bytes);
        }
        catch (Exception error) { owner.TrySetException(error); }
        finally
        {
            lock (cacheGate)
            {
                if (requestGeneration == generation) active.Remove(key);
            }
            workers.Release();
        }
    }

    private static async Task<byte[]?> Bytes(IRandomAccessStream stream)
    {
        stream.Seek(0);using var reader=new DataReader(stream.GetInputStreamAt(0));
        var count=checked((uint)stream.Size);var loaded=await reader.LoadAsync(count);if(loaded!=count)return null;
        var bytes=new byte[count];reader.ReadBytes(bytes);return bytes;
    }
    private static async Task<byte[]?> ReadAsync(string path,bool photo,int pixels)
    {
        try {
            var attributes=await Task.Run(()=>File.GetAttributes(path));if(((uint)attributes&0x441000)!=0)return null;
            var file=await StorageFile.GetFileFromPathAsync(path);
            if (photo)
            {
                var mode = ViewFilter.GroupOf(path) switch
                {
                    FileGroup.Videos => ThumbnailMode.VideosView,
                    FileGroup.Audio => ThumbnailMode.MusicView,
                    FileGroup.Pdf => ThumbnailMode.DocumentsView,
                    _ => ThumbnailMode.PicturesView
                };
                try
                {
                    using var thumbnail = await file.GetThumbnailAsync(mode, (uint)pixels, ThumbnailOptions.UseCurrentScale);
                    if (thumbnail is { Type: ThumbnailType.Image, Size: > 0 and <= MaxBytes })
                        return await Bytes(thumbnail);
                }
                catch (Exception ex) when (ImageErrors.IsRecoverable(ex)) { }
                // Never try to decode an entire video or document as a bitmap.
                if (!AppearanceSettings.IsPhoto(path)) return null;
            }
            using var input=await file.OpenReadAsync();var decoder=await BitmapDecoder.CreateAsync(input);
            var scale=Math.Min(1d,pixels/(double)Math.Max(decoder.PixelWidth,decoder.PixelHeight));
            var transform=new BitmapTransform {ScaledWidth=Math.Max(1u,(uint)(decoder.PixelWidth*scale)),ScaledHeight=Math.Max(1u,(uint)(decoder.PixelHeight*scale))};
            using var bitmap=await decoder.GetSoftwareBitmapAsync(BitmapPixelFormat.Bgra8,BitmapAlphaMode.Premultiplied,transform,ExifOrientationMode.RespectExifOrientation,ColorManagementMode.ColorManageToSRgb);
            using var output=new InMemoryRandomAccessStream();var encoder=await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId,output);encoder.SetSoftwareBitmap(bitmap);await encoder.FlushAsync();return await Bytes(output);
        }catch(Exception ex)when(ImageErrors.IsRecoverable(ex)){return null;}
    }
}
