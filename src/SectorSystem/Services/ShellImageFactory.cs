using System.Runtime.InteropServices;
namespace SectorSystem.Services;
public sealed record IconPixels(byte[] Pixels, int Width, int Height);
public static class ShellImageFactory
{
    public static IconPixels? Read(string path, int size)
    {
        if (!OperatingSystem.IsWindows()) return null;
        var com = CoInitializeEx(0, 2);
        nint bitmap = 0, dc = 0;
        IImageFactory? factory = null;
        try
        {
            if (path == FileSystemBrowser.ThisPc) path = "::{20D04FE0-3AEA-1069-A2D8-08002B30309D}";
            var iid = typeof(IImageFactory).GUID;
            if (SHCreateItemFromParsingName(path, 0, ref iid, out factory) < 0 || factory is null) return null;
            if (factory.GetImage(new Size { X = size, Y = size }, 4, out bitmap) < 0 || bitmap == 0) return null;
            if (GetObject(bitmap, Marshal.SizeOf<NativeBitmap>(), out var native) == 0 || native.Width <= 0 || native.Height <= 0
                || native.Width > 1024 || native.Height > 1024) return null;
            var data = new byte[native.Width * native.Height * 4];
            var info = new BitmapInfo { Size = 40, Width = native.Width, Height = -native.Height, Planes = 1, BitCount = 32 };
            dc = CreateCompatibleDC(0);
            if (dc == 0 || GetDIBits(dc, bitmap, 0, (uint)native.Height, data, ref info, 0) == 0) return null;
            if (!Enumerable.Range(0, native.Width * native.Height).Any(i => data[i * 4 + 3] > 0)) return null;
            return new(data, native.Width, native.Height);
        }
        finally
        {
            if (bitmap != 0) DeleteObject(bitmap);
            if (dc != 0) DeleteDC(dc);
            if (factory is not null) Marshal.ReleaseComObject(factory);
            if (com >= 0) CoUninitialize();
        }
    }
    [ComImport, Guid("BCC18B79-BA16-442F-80C4-8A59C30C463B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IImageFactory { [PreserveSig] int GetImage(Size size, uint flags, out nint bitmap); }
    [StructLayout(LayoutKind.Sequential)] private struct Size { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] private struct NativeBitmap { public int Type, Width, Height, WidthBytes; public ushort Planes, BitsPixel; public nint Bits; }
    [StructLayout(LayoutKind.Sequential)] private struct BitmapInfo { public uint Size; public int Width, Height; public ushort Planes, BitCount; public uint Compression, ImageSize; public int X, Y; public uint Used, Important, Color; }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] private static extern int SHCreateItemFromParsingName(string path, nint bind, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out IImageFactory factory);
    [DllImport("ole32.dll")] private static extern int CoInitializeEx(nint reserved, uint mode);
    [DllImport("ole32.dll")] private static extern void CoUninitialize();
    [DllImport("gdi32.dll")] private static extern int GetObject(nint bitmap, int count, out NativeBitmap value);
    [DllImport("gdi32.dll")] private static extern nint CreateCompatibleDC(nint dc);
    [DllImport("gdi32.dll")] private static extern bool DeleteDC(nint dc);
    [DllImport("gdi32.dll")] private static extern bool DeleteObject(nint bitmap);
    [DllImport("gdi32.dll")] private static extern int GetDIBits(nint dc, nint bitmap, uint start, uint lines, [Out] byte[] pixels, ref BitmapInfo info, uint usage);
}
