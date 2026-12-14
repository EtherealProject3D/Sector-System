using System.Runtime.InteropServices;
using System.Text;
namespace SectorSystem.Services;

internal enum ShellMenuResult { Dismissed, Invoked, Rename }

// Classic Windows Shell menu (the menu exposed by Explorer's "Show more options").
public static class ShellContextMenu
{
    public static int CountCommands(params string[] paths) => WithMenu(0, paths, (_, menu) => GetMenuItemCount(menu));

    internal static ShellMenuResult Show(nint owner, IReadOnlyList<string> paths, int clientX, int clientY, bool interceptRename) =>
        WithMenu(owner, paths, (context, menu) =>
    {
        var point = new Point { X = clientX, Y = clientY };
        if (!ClientToScreen(owner, ref point))
            throw new InvalidOperationException("Windows could not position the context menu.");

        var command = TrackCommand(owner, context, menu, point);
        if (command == 0) return ShellMenuResult.Dismissed;
        if (interceptRename)
        {
            var verb = new StringBuilder(256);
            if (context.GetCommandString((nuint)(command - 1), 4, 0, verb, verb.Capacity) == 0 &&
                verb.ToString().Equals("rename", StringComparison.OrdinalIgnoreCase))
                return ShellMenuResult.Rename;
        }

        var invoke = new InvokeInfo { Size = Marshal.SizeOf<InvokeInfo>(), Owner = owner, Verb = (nint)(command - 1), Show = 1 };
        Marshal.ThrowExceptionForHR(context.InvokeCommand(ref invoke));
        return ShellMenuResult.Invoked;
    });

    // Stop forwarding menu messages before an extension opens its own dialog or pumps messages.
    private static uint TrackCommand(nint owner, IContextMenu context, nint menu, Point point)
    {
        IContextMenu2? extended = context as IContextMenu2;
        IContextMenu3? extended3 = context as IContextMenu3;
        SubclassProc callback = (hwnd, message, wparam, lparam, _, _) =>
        {
            // WM_DRAWITEM and WM_MEASUREITEM also belong to controls. Only menus use a zero control ID.
            if (message is 0x2B or 0x2C && wparam != 0)
                return DefSubclassProc(hwnd, message, wparam, lparam);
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
            return TrackPopupMenuEx(menu, 0x100 | 2, point.X, point.Y, owner, 0);
        }
        finally
        {
            if (hooked) RemoveWindowSubclass(owner, callback, 0x53454354);
            GC.KeepAlive(callback);
        }
    }

    internal static void ShowProperties(nint owner, IReadOnlyList<string> paths)
    {
        WithMenu(owner, paths, (context, _) =>
        {
            var verb = Marshal.StringToCoTaskMemAnsi("properties");
            try
            {
                var invoke = new InvokeInfo { Size = Marshal.SizeOf<InvokeInfo>(), Owner = owner, Verb = verb, Show = 1 };
                Marshal.ThrowExceptionForHR(context.InvokeCommand(ref invoke));
                return true;
            }
            finally { Marshal.FreeCoTaskMem(verb); }
        });
    }

    private static T WithMenu<T>(nint owner, IReadOnlyList<string> paths, Func<IContextMenu, nint, T> action)
    {
        if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException();
        if (paths.Count == 0) throw new ArgumentException("Select at least one item.", nameof(paths));
        var identifiers = new nint[paths.Count];
        var children = new nint[paths.Count];
        nint parent = 0, menu = 0, pointer = 0;
        IShellFolder? folder = null; IContextMenu? context = null;
        var com = CoInitializeEx(0, 2);
        try
        {
            Marshal.ThrowExceptionForHR(SHParseDisplayName(paths[0], 0, out identifiers[0], 0, out _));
            var folderId = typeof(IShellFolder).GUID;
            Marshal.ThrowExceptionForHR(SHBindToParent(identifiers[0], ref folderId, out folder, out children[0]));
            if (paths.Count > 1)
            {
                parent = ILClone(identifiers[0]);
                if (parent == 0 || !ILRemoveLastID(parent))
                    throw new InvalidOperationException("Windows could not identify the selected items' folder.");
                for (int index = 1; index < paths.Count; index++)
                {
                    Marshal.ThrowExceptionForHR(SHParseDisplayName(paths[index], 0, out identifiers[index], 0, out _));
                    if (!ILIsParent(parent, identifiers[index], true))
                        throw new ArgumentException("The selected items must belong to the same Windows Shell folder.");
                    children[index] = ILFindLastID(identifiers[index]);
                }
            }

            var contextId = typeof(IContextMenu).GUID;
            Marshal.ThrowExceptionForHR(folder.GetUIObjectOf(owner, (uint)children.Length, children, ref contextId, 0, out pointer));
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
            if (parent != 0) ILFree(parent);
            foreach (var identifier in identifiers)
                if (identifier != 0) Marshal.FreeCoTaskMem(identifier);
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
    [DllImport("shell32.dll")] private static extern nint ILClone(nint pidl);
    [DllImport("shell32.dll")] private static extern bool ILRemoveLastID(nint pidl);
    [DllImport("shell32.dll")] private static extern bool ILIsParent(nint parent, nint child, bool immediate);
    [DllImport("shell32.dll")] private static extern nint ILFindLastID(nint pidl);
    [DllImport("shell32.dll")] private static extern void ILFree(nint pidl);
    [DllImport("ole32.dll")] private static extern int CoInitializeEx(nint reserved,uint mode);
    [DllImport("ole32.dll")] private static extern void CoUninitialize();
    [DllImport("user32.dll")] private static extern nint CreatePopupMenu();
    [DllImport("user32.dll")] private static extern bool DestroyMenu(nint menu);
    [DllImport("user32.dll")] private static extern int GetMenuItemCount(nint menu);
    [DllImport("user32.dll")] private static extern uint TrackPopupMenuEx(nint menu,uint flags,int x,int y,nint hwnd,nint parameters);
    [DllImport("user32.dll")] private static extern bool ClientToScreen(nint owner, ref Point point);
    [DllImport("comctl32.dll")] private static extern bool SetWindowSubclass(nint hwnd,SubclassProc callback,nuint id,nuint data);
    [DllImport("comctl32.dll")] private static extern bool RemoveWindowSubclass(nint hwnd,SubclassProc callback,nuint id);
    [DllImport("comctl32.dll")] private static extern nint DefSubclassProc(nint hwnd,uint message,nuint wparam,nint lparam);
}
