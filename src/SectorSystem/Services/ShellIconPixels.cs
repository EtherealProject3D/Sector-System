using System.Runtime.InteropServices;
namespace SectorSystem.Services;
public static class ShellIconPixels
{
    public static byte[]? Read(string path, bool directory, bool attributesOnly = false)
    {
        var com = CoInitializeEx(0, 2);
        nint icon = 0, dc = 0, dib = 0, previous = 0, item = 0;
        try
        {
            var info = new ShellFileInfo();
            const uint iconFlag = 0x100;
            if (path == FileSystemBrowser.ThisPc)
            {
                if (SHParseDisplayName("::{20D04FE0-3AEA-1069-A2D8-08002B30309D}", 0, out item, 0, out _) < 0) return null;
                SHGetFileInfoPidl(item, 0, ref info, (uint)Marshal.SizeOf<ShellFileInfo>(), iconFlag | 8);
            }
            else if (SHGetFileInfo(path, directory ? 0x10u : 0x80u, ref info, (uint)Marshal.SizeOf<ShellFileInfo>(), iconFlag | (attributesOnly ? 0x10u : 0)) == 0)
                SHGetFileInfo(path, directory ? 0x10u : 0x80u, ref info,
                    (uint)Marshal.SizeOf<ShellFileInfo>(), iconFlag | 0x10);
            icon = info.Icon;
            if (icon == 0) return null;
            dc = CreateCompatibleDC(0);
            if (dc == 0) return null;
            var header = new BitmapInfo { Size = 40, Width = 32, Height = -32, Planes = 1, BitCount = 32 };
            dib = CreateDIBSection(dc, ref header, 0, out var bits, 0, 0);
            if (dib == 0 || bits == 0) return null;
            previous = SelectObject(dc, dib);
            var pixels = new byte[32 * 32 * 4];
            Marshal.Copy(pixels, 0, bits, pixels.Length);
            if (!DrawIconEx(dc, 0, 0, icon, 32, 32, 0, 0, 3)) return null;
            GdiFlush();
            Marshal.Copy(bits, pixels, 0, pixels.Length);
            // Legacy mask-based icons have no alpha channel. Preserve opaque black pixels too.
            if (!Enumerable.Range(0, 32 * 32).Any(i => pixels[i * 4 + 3] != 0))
            {
                if (!DrawIconEx(dc, 0, 0, icon, 32, 32, 0, 0, 1)) return null;
                GdiFlush();
                var mask = new byte[pixels.Length];
                Marshal.Copy(bits, mask, 0, mask.Length);
                for (var i = 0; i < pixels.Length; i += 4)
                {
                    pixels[i + 3] = mask[i] == 0 ? (byte)255 : (byte)0;
                    if (pixels[i + 3] == 0) pixels[i] = pixels[i + 1] = pixels[i + 2] = 0;
                }
            }
            return pixels;
        }
        finally
        {
            if (previous != 0 && dc != 0) SelectObject(dc, previous);
            if (dib != 0) DeleteObject(dib);
            if (dc != 0) DeleteDC(dc);
            if (icon != 0) DestroyIcon(icon);
            if (item != 0) Marshal.FreeCoTaskMem(item);
            if (com >= 0) CoUninitialize();
        }
    }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct ShellFileInfo
    {
        public nint Icon;
        public int IconIndex;
        public uint Attributes;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string DisplayName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)] public string TypeName;
    }
    [StructLayout(LayoutKind.Sequential)]
    private struct BitmapInfo
    {
        public uint Size;
        public int Width, Height;
        public ushort Planes, BitCount;
        public uint Compression, ImageSize;
        public int XPels, YPels;
        public uint ColorsUsed, ColorsImportant, Color;
    }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] private static extern nint SHGetFileInfo(string path, uint attributes, ref ShellFileInfo info, uint size, uint flags);
    [DllImport("shell32.dll", EntryPoint = "SHGetFileInfoW", CharSet = CharSet.Unicode)] private static extern nint SHGetFileInfoPidl(nint path, uint attributes, ref ShellFileInfo info, uint size, uint flags);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] private static extern int SHParseDisplayName(string path, nint bind, out nint item, uint attributes, out uint resultAttributes);
    [DllImport("ole32.dll")] private static extern int CoInitializeEx(nint reserved, uint mode);
    [DllImport("ole32.dll")] private static extern void CoUninitialize();
    [DllImport("gdi32.dll")] private static extern nint CreateCompatibleDC(nint dc);
    [DllImport("gdi32.dll")] private static extern nint CreateDIBSection(nint dc, ref BitmapInfo info, uint usage, out nint bits, nint section, uint offset);
    [DllImport("gdi32.dll")] private static extern nint SelectObject(nint dc, nint item);
    [DllImport("gdi32.dll")] private static extern bool DeleteObject(nint item);
    [DllImport("gdi32.dll")] private static extern bool DeleteDC(nint dc);
    [DllImport("gdi32.dll")] private static extern bool GdiFlush();
    [DllImport("user32.dll")] private static extern bool DrawIconEx(nint dc, int x, int y, nint icon, int width, int height, uint step, nint brush, uint flags);
    [DllImport("user32.dll")] private static extern bool DestroyIcon(nint icon);
}
