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
    private static readonly SemaphoreSlim workers=new(4);
    private static Task<byte[]?>? ordinaryFolder;
    public static async Task<ImageSource?> GetAsync(string path,bool directory,bool blueFolders=false,int pixels=32)
    {
        if(string.IsNullOrWhiteSpace(path))return null;
        try {
            var key=(path.ToUpperInvariant(),directory,blueFolders,pixels);
            if(!cache.TryGetValue(key,out var task)){if(cache.Count>=128)cache.Clear();cache[key]=task=LoadAsync(path,directory,blueFolders,pixels);}
            var value=await task;
            // Decode a fresh source for an Image that is being reattached after a tab move.
            if (value?.Blue == true)
                return await PreviewService.GetAsync(Path.Combine(AppContext.BaseDirectory, "Assets", "SectorFolder.png"), false, pixels);
            if(value?.Pixels is not {} data)return null;
            using var bitmap=SoftwareBitmap.CreateCopyFromBuffer(CryptographicBuffer.CreateFromByteArray(data.Pixels),BitmapPixelFormat.Bgra8,data.Width,data.Height,BitmapAlphaMode.Premultiplied);
            var source=new SoftwareBitmapSource();await source.SetBitmapAsync(bitmap);return source;
        }catch(Exception ex)when(ImageErrors.IsRecoverable(ex)){return null;}
    }
    private static async Task<Payload?> LoadAsync(string path,bool directory,bool blue,int size)
    {
        await workers.WaitAsync();
        try {
            var pixels=await Task.Run(()=>ShellIconPixels.Read(path,directory,false,path.Contains('|')?size:32));
            if(pixels is null)return null;
            if(directory&&blue&&path!=FileSystemBrowser.ThisPc){ordinaryFolder??=Task.Run(()=>ShellIconPixels.Read("Sector-generic-folder",true,true));var generic=await ordinaryFolder;if(generic is not null&&pixels.AsSpan().SequenceEqual(generic))return new(null,true);}
            var result=size>32&&!path.Contains('|')?await Task.Run(()=>ShellImageFactory.Read(path,size)):null;
            return new(result??new IconPixels(pixels,path.Contains('|')?size:32,path.Contains('|')?size:32));
        }catch(Exception ex)when(ImageErrors.IsRecoverable(ex)){return null;}
        finally{workers.Release();}
    }
}