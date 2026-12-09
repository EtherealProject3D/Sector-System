using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using SectorSystem.Models;
using Windows.Graphics.Imaging;
using Windows.Storage;
using Windows.Storage.FileProperties;
using Windows.Storage.Streams;
namespace SectorSystem.Services;
public static class PreviewService
{
    private static readonly SemaphoreSlim workers=new(2);
    private static readonly Dictionary<(string Path,bool Photo,int Pixels),Task<byte[]?>> cache=[];
    public static void Clear()=>cache.Clear();
    public static async Task<ImageSource?> GetAsync(string path,bool photo,int pixels=160)
    {
        if(string.IsNullOrWhiteSpace(path)||(photo&&!AppearanceSettings.IsPhoto(path)))return null;
        try {
            if(path.Contains('|')||(!photo&&Path.GetExtension(path).Equals(".ico",StringComparison.OrdinalIgnoreCase)))return await ShellIconService.GetAsync(path,false,false,pixels);
            var key=(path,photo,pixels);
            if(!cache.TryGetValue(key,out var task)){if(cache.Count>=64)cache.Clear();cache[key]=task=ReadAsync(path,photo,pixels);}
            var bytes=await task;if(bytes is null)return null;
            using var stream=new InMemoryRandomAccessStream();
            using(var writer=new DataWriter(stream)){writer.WriteBytes(bytes);await writer.StoreAsync();writer.DetachStream();}
            stream.Seek(0);var image=new BitmapImage {DecodePixelWidth=pixels};await image.SetSourceAsync(stream);return image;
        }catch(Exception ex)when(ImageErrors.IsRecoverable(ex)){return null;}
    }
    private static async Task<byte[]?> Bytes(IRandomAccessStream stream)
    {
        stream.Seek(0);using var reader=new DataReader(stream.GetInputStreamAt(0));
        var count=checked((uint)stream.Size);var loaded=await reader.LoadAsync(count);if(loaded!=count)return null;
        var bytes=new byte[count];reader.ReadBytes(bytes);return bytes;
    }
    private static async Task<byte[]?> ReadAsync(string path,bool photo,int pixels)
    {
        await workers.WaitAsync();
        try {
            var attributes=await Task.Run(()=>File.GetAttributes(path));if(((uint)attributes&0x441000)!=0)return null;
            var file=await StorageFile.GetFileFromPathAsync(path);
            if(photo){try{using var thumbnail=await file.GetThumbnailAsync(ThumbnailMode.PicturesView,(uint)pixels,ThumbnailOptions.UseCurrentScale);if(thumbnail is not null&&thumbnail.Type==ThumbnailType.Image)return await Bytes(thumbnail);}catch(Exception ex)when(ImageErrors.IsRecoverable(ex)) {}}
            using var input=await file.OpenReadAsync();var decoder=await BitmapDecoder.CreateAsync(input);
            var scale=Math.Min(1d,pixels/(double)Math.Max(decoder.PixelWidth,decoder.PixelHeight));
            var transform=new BitmapTransform {ScaledWidth=Math.Max(1u,(uint)(decoder.PixelWidth*scale)),ScaledHeight=Math.Max(1u,(uint)(decoder.PixelHeight*scale))};
            using var bitmap=await decoder.GetSoftwareBitmapAsync(BitmapPixelFormat.Bgra8,BitmapAlphaMode.Premultiplied,transform,ExifOrientationMode.RespectExifOrientation,ColorManagementMode.ColorManageToSRgb);
            using var output=new InMemoryRandomAccessStream();var encoder=await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId,output);encoder.SetSoftwareBitmap(bitmap);await encoder.FlushAsync();return await Bytes(output);
        }catch(Exception ex)when(ImageErrors.IsRecoverable(ex)){return null;}
        finally{workers.Release();}
    }
}