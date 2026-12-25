using System.Runtime.InteropServices;
using System.Text;
namespace SectorSystem.Services;

internal enum ShellMenuResult { Dismissed, Invoked, Rename, Viewed }

internal sealed record PaneMenuItem(string Label, Action? Run = null, bool Checked = false,
    bool Enabled = true, PaneMenuItem[]? Children = null);

// Classic Windows Shell menu (the menu exposed by Explorer's "Show more options").
public static class ShellContextMenu
{
    public static int CountCommands(params string[] paths) => WithMenu(0, paths, (_, menu, _) => GetMenuItemCount(menu));

    internal static int CountBackgroundCommands(string path) =>
        WithMenu(0, [path], (_, menu, _) => GetMenuItemCount(menu), background: true);

    // Windows owns 1..0x7fff. Pane commands and all their submenus use a separate range.
    private const uint FirstPaneCommand = 0x8000;

    internal static ShellMenuResult Show(nint owner, IReadOnlyList<string> paths, int clientX, int clientY,
        bool interceptRename, bool background, PaneMenuItem[] paneItems, Action<int>? measureReady = null,
        Action<long, long>? reportTiming = null)
    {
        List<Action> actions = [];
        Action? selected = null;
        var result = WithMenu(owner, paths, (context, menu, mergedProperties) =>
        {
            if (paneItems.Length > 0)
                InsertCommands(menu, [.. paneItems, new("")], actions);
            var point = new Point { X = clientX, Y = clientY };
            if (!ClientToScreen(owner, ref point))
                throw new InvalidOperationException("Windows could not position the context menu.");

            // In benchmark mode stop at the native popup boundary. Never track or invoke a command.
            if (measureReady is not null)
            {
                measureReady(GetMenuItemCount(menu));
                return ShellMenuResult.Dismissed;
            }
            var command = TrackCommand(owner, context, menu, point);
            if (command == 0) return ShellMenuResult.Dismissed;
            if (command >= FirstPaneCommand)
            {
                var index = (int)(command - FirstPaneCommand);
                if ((uint)index < actions.Count) selected = actions[index];
                return ShellMenuResult.Dismissed;
            }
            if (interceptRename || mergedProperties is not null)
            {
                var verb = new StringBuilder(256);
                if (context.GetCommandString((nuint)(command - 1), 4, 0, verb, verb.Capacity) == 0)
                {
                    if (interceptRename && verb.ToString().Equals("rename", StringComparison.OrdinalIgnoreCase))
                        return ShellMenuResult.Rename;
                    if (mergedProperties is not null && verb.ToString().Equals("properties", StringComparison.OrdinalIgnoreCase))
                    {
                        mergedProperties();
                        return ShellMenuResult.Viewed;
                    }
                }
            }

            var invoke = new InvokeInfo { Size = Marshal.SizeOf<InvokeInfo>(), Owner = owner, Verb = (nint)(command - 1), Show = 1 };
            Marshal.ThrowExceptionForHR(context.InvokeCommand(ref invoke));
            return ShellMenuResult.Invoked;
        }, background, interceptRename, reportTiming);
        // Release the Shell extension and its menu before opening another dialog.
        selected?.Invoke();
        return result;
    }

    private static void InsertCommands(nint menu, PaneMenuItem[] items, List<Action> actions)
    {
        const uint byPosition = 0x400, popup = 0x10, separator = 0x800, disabled = 3, check = 8;
        for (uint i = 0; i < items.Length; i++)
        {
            var item = items[i];
            var flags = byPosition | (item.Checked ? check : 0) | (item.Enabled ? 0 : disabled);
            nint child = 0;
            nuint id = 0;
            try
            {
                if (item.Children is { } children)
                {
                    child = CreatePopupMenu();
                    if (child == 0) throw new InvalidOperationException("Could not create the submenu.");
                    InsertCommands(child, children, actions);
                    flags |= popup;
                    id = (nuint)child;
                }
                else if (item.Run is { } action)
                {
                    id = FirstPaneCommand + (uint)actions.Count;
                    actions.Add(action);
                }
                else flags |= separator;
                if (!InsertMenu(menu, i, flags, id, item.Label))
                    throw new InvalidOperationException("Could not add a pane command.");
                child = 0; // Parent menu now owns this submenu.
            }
            finally { if (child != 0) DestroyMenu(child); }
        }
    }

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
            const uint returnCommand = 0x100, rightButton = 2, noAnimation = 0x4000;
            return TrackPopupMenuEx(menu, returnCommand | rightButton | noAnimation, point.X, point.Y, owner, 0);
        }
        finally
        {
            if (hooked) RemoveWindowSubclass(owner, callback, 0x53454354);
            GC.KeepAlive(callback);
        }
    }

    internal static void ShowProperties(nint owner, IReadOnlyList<string> paths)
    {
        WithMenu(owner, paths, (context, _, mergedProperties) =>
        {
            if (mergedProperties is not null) { mergedProperties(); return true; }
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

    // The desktop's properties verb can return success without displaying a combined sheet.
    // Request a Shell data object while the absolute identifiers are still alive.
    private static void ShowMergedProperties(nint owner, IShellFolder desktop, nint[] identifiers)
    {
        var dataId = typeof(System.Runtime.InteropServices.ComTypes.IDataObject).GUID;
        Marshal.ThrowExceptionForHR(desktop.GetUIObjectOf(owner, (uint)identifiers.Length, identifiers, ref dataId, 0, out var data));
        try { Marshal.ThrowExceptionForHR(SHMultiFileProperties(data, 0)); }
        finally { Marshal.Release(data); }
    }

    private static T WithMenu<T>(nint owner, IReadOnlyList<string> paths, Func<IContextMenu, nint, Action?, T> action, bool background = false, bool canRename = false,
        Action<long, long>? reportTiming = null)
    {
        if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException();
        if (paths.Count == 0) throw new ArgumentException("Select at least one item.", nameof(paths));
        var timing = reportTiming is not null ? System.Diagnostics.Stopwatch.StartNew() : null;
        var identifiers = new nint[paths.Count];
        nint parent = 0;
        nint menu = 0, pointer = 0;
        IShellFolder? folder = null; IContextMenu? context = null;
        var com = CoInitializeEx(0, 2);
        try
        {
            for (var index = 0; index < paths.Count; index++)
                Marshal.ThrowExceptionForHR(SHParseDisplayName(paths[index], 0, out identifiers[index], 0, out _));

            var folderId = typeof(IShellFolder).GUID;
            var contextId = typeof(IContextMenu).GUID;
            Action? mergedProperties = null;
            if (background)
            {
                Marshal.ThrowExceptionForHR(SHBindToObject(0, identifiers[0], 0, ref folderId, out folder));
                Marshal.ThrowExceptionForHR(folder.View(owner, ref contextId, out pointer));
            }
            else
            {
                var children = new nint[paths.Count];
                bool sameParent = true;
                if (paths.Count > 1)
                {
                    parent = ILClone(identifiers[0]);
                    if (parent == 0 || !ILRemoveLastID(parent))
                        throw new InvalidOperationException("Windows could not identify the selected items' folder.");
                    for (int index = 1; index < paths.Count; index++)
                    {
                        if (!ILIsParent(parent, identifiers[index], true)) { sameParent = false; break; }
                        children[index] = ILFindLastID(identifiers[index]);
                    }
                }
                if (sameParent)
                    Marshal.ThrowExceptionForHR(SHBindToParent(identifiers[0], ref folderId, out folder, out children[0]));
                else
                {
                    // Only the desktop can interpret all of these absolute PIDLs together.
                    Marshal.ThrowExceptionForHR(SHGetDesktopFolder(out folder));
                    children = identifiers;
                    mergedProperties = () => ShowMergedProperties(owner, folder, identifiers);
                }
                Marshal.ThrowExceptionForHR(folder.GetUIObjectOf(owner, (uint)children.Length, children, ref contextId, 0, out pointer));
            }
            context = (IContextMenu)Marshal.GetObjectForIUnknown(pointer);
            menu = CreatePopupMenu();
            if (menu == 0) throw new InvalidOperationException("Windows could not create the context menu.");
            const uint asyncVerbState = 0x400, allowRename = 0x10;
            var flags = (owner != 0 ? asyncVerbState : 0) | (canRename ? allowRename : 0);
            long binding = timing?.ElapsedMilliseconds ?? 0;
            Marshal.ThrowExceptionForHR(context.QueryContextMenu(menu, 0, 1, FirstPaneCommand - 1, flags));
            if (timing is not null)
                reportTiming?.Invoke(binding, timing.ElapsedMilliseconds - binding);
            return action(context, menu, mergedProperties);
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
    [DllImport("shell32.dll")] private static extern int SHMultiFileProperties(nint data, uint flags);
    [DllImport("shell32.dll")] private static extern int SHGetDesktopFolder(out IShellFolder folder);
    [DllImport("shell32.dll")] private static extern int SHBindToObject(nint parent, nint id, nint bind, ref Guid iid, out IShellFolder folder);
    [DllImport("shell32.dll")] private static extern nint ILClone(nint pidl);
    [DllImport("shell32.dll")] private static extern bool ILRemoveLastID(nint pidl);
    [DllImport("shell32.dll")] private static extern bool ILIsParent(nint parent, nint child, bool immediate);
    [DllImport("shell32.dll")] private static extern nint ILFindLastID(nint pidl);
    [DllImport("shell32.dll")] private static extern void ILFree(nint pidl);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern bool InsertMenu(nint menu, uint position, uint flags, nuint id, string label);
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
