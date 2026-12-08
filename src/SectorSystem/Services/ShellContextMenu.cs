using System.Runtime.InteropServices;
using System.Text;
namespace SectorSystem.Services;

// Classic Windows Shell menu (the menu exposed by Explorer's "Show more options").
public static class ShellContextMenu
{
    public static int CountCommands(string path) => WithMenu(0, path, (_, menu) => GetMenuItemCount(menu));
    public static bool Show(nint owner, string path) => WithMenu(owner, path, (context, menu) =>
    {
        IContextMenu2? extended = context as IContextMenu2;
        IContextMenu3? extended3 = context as IContextMenu3;
        SubclassProc callback = (hwnd, message, wparam, lparam, _, _) =>
        {
            if (extended3 is not null && message is 0x117 or 0x2B or 0x2C or 0x120)
            { try { if (extended3.HandleMenuMsg2(message, wparam, lparam, out var result) >= 0) return result; } catch (COMException) { } }
            if (extended is not null && message is 0x117 or 0x2B or 0x2C)
            {
                try { if (extended.HandleMenuMsg(message, wparam, lparam) >= 0) return 0; }
                catch (COMException) { }
            }
            return DefSubclassProc(hwnd, message, wparam, lparam);
        };
        var hooked = SetWindowSubclass(owner, callback, 0x53454354, 0);
        try
        {
            GetCursorPos(out var point);
            var command = TrackPopupMenuEx(menu, 0x100 | 2, point.X, point.Y, owner, 0);
            if (command == 0) return false;
            var verb = new StringBuilder(256);
            context.GetCommandString((nuint)(command - 1), 4, 0, verb, verb.Capacity);
            if (verb.ToString().Equals("rename", StringComparison.OrdinalIgnoreCase)) return true;
            var invoke = new InvokeInfo { Size = Marshal.SizeOf<InvokeInfo>(), Owner = owner, Verb = (nint)(command - 1), Show = 1 };
            Marshal.ThrowExceptionForHR(context.InvokeCommand(ref invoke));
            return false;
        }
        finally { if (hooked) RemoveWindowSubclass(owner, callback, 0x53454354); GC.KeepAlive(callback); }
    });
    private static T WithMenu<T>(nint owner, string path, Func<IContextMenu, nint, T> action)
    {
        if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException();
        nint pidl = 0, menu = 0, pointer = 0;
        IShellFolder? folder = null; IContextMenu? context = null;
        var com = CoInitializeEx(0, 2);
        try
        {
            Marshal.ThrowExceptionForHR(SHParseDisplayName(path, 0, out pidl, 0, out _));
            var folderId = typeof(IShellFolder).GUID;
            Marshal.ThrowExceptionForHR(SHBindToParent(pidl, ref folderId, out folder, out var child));
            var contextId = typeof(IContextMenu).GUID;
            Marshal.ThrowExceptionForHR(folder.GetUIObjectOf(owner, 1, new[] { child }, ref contextId, 0, out pointer));
            context = (IContextMenu)Marshal.GetObjectForIUnknown(pointer);
            menu = CreatePopupMenu();
            if (menu == 0) throw new InvalidOperationException("Windows could not create the context menu.");
            Marshal.ThrowExceptionForHR(context.QueryContextMenu(menu, 0, 1, 0x7FFF, 0x10));
            return action(context, menu);
        }
        finally
        {
            if (menu != 0) DestroyMenu(menu);
            if (context is not null) Marshal.ReleaseComObject(context);
            if (pointer != 0) Marshal.Release(pointer);
            if (folder is not null) Marshal.ReleaseComObject(folder);
            if (pidl != 0) Marshal.FreeCoTaskMem(pidl);
            if (com >= 0) CoUninitialize();
        }
    }
    [ComImport, Guid("000214E6-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellFolder
    {
        [PreserveSig] int Parse(nint hwnd,nint bind,nint name,nint eaten,nint item,nint attributes);
        [PreserveSig] int Enum(nint hwnd,uint flags,out nint result);
        [PreserveSig] int Bind(nint item,nint bind,ref Guid iid,out nint result);
        [PreserveSig] int Storage(nint item,nint bind,ref Guid iid,out nint result);
        [PreserveSig] int Compare(nint flags,nint first,nint second);
        [PreserveSig] int View(nint hwnd,ref Guid iid,out nint result);
        [PreserveSig] int Attributes(uint count,nint items,ref uint attributes);
        [PreserveSig] int GetUIObjectOf(nint hwnd,uint count,[MarshalAs(UnmanagedType.LPArray,SizeParamIndex=1)] nint[] items,ref Guid iid,nint reserved,out nint result);
    }
    [ComImport, Guid("000214E4-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IContextMenu
    {
        [PreserveSig] int QueryContextMenu(nint menu,uint position,uint first,uint last,uint flags);
        [PreserveSig] int InvokeCommand(ref InvokeInfo info);
        [PreserveSig] int GetCommandString(nuint id,uint flags,nint reserved,[Out,MarshalAs(UnmanagedType.LPWStr)] StringBuilder verb,int count);
    }
    [ComImport, Guid("000214F4-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IContextMenu2
    {
        [PreserveSig] int QueryContextMenu(nint menu,uint position,uint first,uint last,uint flags);
        [PreserveSig] int InvokeCommand(ref InvokeInfo info);
        [PreserveSig] int GetCommandString(nuint id,uint flags,nint reserved,[Out,MarshalAs(UnmanagedType.LPWStr)] StringBuilder verb,int count);
        [PreserveSig] int HandleMenuMsg(uint message,nuint wparam,nint lparam);
    }
    [StructLayout(LayoutKind.Sequential)] private struct InvokeInfo { public int Size; public uint Mask; public nint Owner,Verb,Parameters,Directory; public int Show; public uint HotKey; public nint Icon; }
    [ComImport, Guid("BCFCE0A0-EC17-11D0-8D10-00A0C90F2719"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IContextMenu3
    {
        [PreserveSig] int QueryContextMenu(nint menu,uint position,uint first,uint last,uint flags);
        [PreserveSig] int InvokeCommand(ref InvokeInfo info);
        [PreserveSig] int GetCommandString(nuint id,uint flags,nint reserved,[Out,MarshalAs(UnmanagedType.LPWStr)] StringBuilder verb,int count);
        [PreserveSig] int HandleMenuMsg(uint message,nuint wparam,nint lparam);
        [PreserveSig] int HandleMenuMsg2(uint message,nuint wparam,nint lparam,out nint result);
    }
    [StructLayout(LayoutKind.Sequential)] private struct Point { public int X,Y; }
    private delegate nint SubclassProc(nint hwnd,uint message,nuint wparam,nint lparam,nuint id,nuint data);
    [DllImport("shell32.dll",CharSet=CharSet.Unicode)] private static extern int SHParseDisplayName(string path,nint bind,out nint pidl,uint attributes,out uint result);
    [DllImport("shell32.dll")] private static extern int SHBindToParent(nint pidl,ref Guid iid,[MarshalAs(UnmanagedType.Interface)] out IShellFolder folder,out nint child);
    [DllImport("ole32.dll")] private static extern int CoInitializeEx(nint reserved,uint mode);
    [DllImport("ole32.dll")] private static extern void CoUninitialize();
    [DllImport("user32.dll")] private static extern nint CreatePopupMenu();
    [DllImport("user32.dll")] private static extern bool DestroyMenu(nint menu);
    [DllImport("user32.dll")] private static extern int GetMenuItemCount(nint menu);
    [DllImport("user32.dll")] private static extern uint TrackPopupMenuEx(nint menu,uint flags,int x,int y,nint hwnd,nint parameters);
    [DllImport("user32.dll")] private static extern bool GetCursorPos(out Point point);
    [DllImport("comctl32.dll")] private static extern bool SetWindowSubclass(nint hwnd,SubclassProc callback,nuint id,nuint data);
    [DllImport("comctl32.dll")] private static extern bool RemoveWindowSubclass(nint hwnd,SubclassProc callback,nuint id);
    [DllImport("comctl32.dll")] private static extern nint DefSubclassProc(nint hwnd,uint message,nuint wparam,nint lparam);
}
