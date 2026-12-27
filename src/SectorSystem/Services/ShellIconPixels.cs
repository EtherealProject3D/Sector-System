using System.Runtime.InteropServices;
namespace SectorSystem.Services;
public static class ShellIconPixels
{
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, Models.FileTypeLabel> types =
        new(StringComparer.OrdinalIgnoreCase);
    private static readonly Models.FileTypeLabel folder = new("File folder");

    internal static Models.FileTypeLabel TypeFor(string path, bool directory)
    {
        if (directory) return folder;
        return types.GetOrAdd(Path.GetExtension(path), static extension => new(ReadType(extension)));
    }

    private static string ReadType(string extension)
    {
        if (!OperatingSystem.IsWindows()) return extension;
        var info = new ShellFileInfo();
        return SHGetFileInfo("Sector-file" + extension, 0x80, ref info, (uint)Marshal.SizeOf<ShellFileInfo>(), 0x410) != 0
            ? info.TypeName : extension.Length == 0 ? "File" : extension + " file";
    }

    // Resolve once per known extension on a worker. Keep label objects stable for
    // bindings in open folders and cached search results, including inactive tabs.
    internal static async Task RefreshTypesAsync(CancellationToken token)
    {
        var updates = await Task.Run(() =>
        {
            var changed = new List<(Models.FileTypeLabel Label, string Text)>();
            foreach (var (extension, label) in types)
            {
                token.ThrowIfCancellationRequested();
                var text = ReadType(extension);
                if (text != label.Text) changed.Add((label, text));
            }
            return changed;
        }, token);
        token.ThrowIfCancellationRequested();
        foreach (var (label, text) in updates) label.Text = text;
    }

    internal static void ResetFolderReference() => ordinaryFolder = CreateFolderReference();

    // Compare identifiers from the same system image list. Rasterizing twice can
    // yield different pixels for the very same Shell icon during startup.
    private const uint SystemIconIndex = 0x4000, UseFileAttributes = 0x10;
    private static volatile Lazy<(nint List, int Index)> ordinaryFolder = CreateFolderReference();
    private static Lazy<(nint List, int Index)> CreateFolderReference() => new(() =>
    {
        var info = new ShellFileInfo();
        var list = SHGetFileInfo("Sector-generic-folder", 0x10, ref info,
            (uint)Marshal.SizeOf<ShellFileInfo>(), SystemIconIndex | UseFileAttributes);
        return (list, info.IconIndex);
    });

    public static byte[]? Read(string path, bool directory, bool attributesOnly = false, int size = 32)
        => Read(path, directory, attributesOnly, size, out _);

    internal static byte[]? Read(string path, bool directory, bool attributesOnly, int size, out bool ordinary)
    {
        ordinary = false;
        var com = CoInitializeEx(0, 2);
        nint icon = 0, dc = 0, dib = 0, previous = 0, item = 0;
        try
        {
            var info = new ShellFileInfo();
            const uint iconFlag = 0x100;
            if (path.Contains('|'))
            {
                var parts = path.Split('|');
                if (parts.Length != 2 || !int.TryParse(parts[1], out var index)) return null;
                SHDefExtractIcon(parts[0], index, 0, out info.Icon, out var small, (uint)(size | (size << 16)));
                if (small != 0) DestroyIcon(small);
            }
            else if (path == FileSystemBrowser.ThisPc)
            {
                if (SHParseDisplayName("::{20D04FE0-3AEA-1069-A2D8-08002B30309D}", 0, out item, 0, out _) < 0) return null;
                SHGetFileInfoPidl(item, 0, ref info, (uint)Marshal.SizeOf<ShellFileInfo>(), iconFlag | 8);
            }
            else
            {
                uint flags = iconFlag | (directory ? SystemIconIndex : 0) | (attributesOnly ? UseFileAttributes : 0);
                var list = SHGetFileInfo(path, directory ? 0x10u : 0x80u, ref info,
                    (uint)Marshal.SizeOf<ShellFileInfo>(), flags);
                if (list == 0)
                    SHGetFileInfo(path, directory ? 0x10u : 0x80u, ref info,
                        (uint)Marshal.SizeOf<ShellFileInfo>(), iconFlag | UseFileAttributes);
                else if (directory && !attributesOnly)
                {
                    icon = info.Icon;
                    ordinary = ordinaryFolder.Value == (list, info.IconIndex);
                }
            }
            icon = info.Icon;
            if (icon == 0) return null;
            dc = CreateCompatibleDC(0);
            if (dc == 0) return null;
            var header = new BitmapInfo { Size = 40, Width = size, Height = -size, Planes = 1, BitCount = 32 };
            dib = CreateDIBSection(dc, ref header, 0, out var bits, 0, 0);
            if (dib == 0 || bits == 0) return null;
            previous = SelectObject(dc, dib);
            var pixels = new byte[size * size * 4];
            Marshal.Copy(pixels, 0, bits, pixels.Length);
            if (!DrawIconEx(dc, 0, 0, icon, size, size, 0, 0, 3)) return null;
            GdiFlush();
            Marshal.Copy(bits, pixels, 0, pixels.Length);
            // Legacy mask-based icons have no alpha channel. Preserve opaque black pixels too.
            if (!Enumerable.Range(0, size * size).Any(i => pixels[i * 4 + 3] != 0))
            {
                if (!DrawIconEx(dc, 0, 0, icon, size, size, 0, 0, 1)) return null;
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
    [DllImport("shell32.dll", EntryPoint="SHDefExtractIconW", CharSet=CharSet.Unicode)] private static extern int SHDefExtractIcon(string path,int index,uint flags,out nint large,out nint small,uint size);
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
