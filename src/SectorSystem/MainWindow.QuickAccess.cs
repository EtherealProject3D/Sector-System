using System.Runtime.InteropServices;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using SectorSystem.Services;
using SectorSystem.Views;
using Windows.System;

namespace SectorSystem;

public sealed partial class MainWindow
{
    private Pointer? pressedMouse;

    // A fast drag may cross the entire pane before DragItemsStarting, with
    // no subsequent motion for WinUI to route a DragOver. Take that gesture
    // only when the pointer is already on a valid local pin target.
    private bool TryQuickDrop(DragDropSupport.LocalDrag drag)
    {
        var owner = WinRT.Interop.WindowNative.GetWindowHandle(this);
        if (pressedMouse is not { } mouse || (!drag.FoldersOnly && drag.Pin is null) ||
            GetForegroundWindow() != owner || !GetCursorPos(out var cursor) || !ScreenToClient(owner, ref cursor))
            return false;
        double scale = Root.XamlRoot.RasterizationScale;
        var point = new Windows.Foundation.Point(cursor.X / scale, cursor.Y / scale);
        SidebarPanel? right = SelectedTab is { DualPane: true } tab ? rightSidebars.GetValueOrDefault(tab.Right) : null;
        var sidebar = LeftSidebar;
        if (!sidebar.TryQuickTarget(drag, Root, point, out var target, out _, out var hit))
        {
            if (right is null || !right.TryQuickTarget(drag, Root, point, out target, out _, out hit)) return false;
            sidebar = right;
        }
        if (!Root.CapturePointer(mouse)) return false;
        sidebar.Highlight(hit);
        Root.PointerMoved += Move;
        Root.PointerReleased += Release;
        Root.PointerCaptureLost += Cancel;
        Root.PointerCanceled += Cancel;
        Root.PreviewKeyDown += KeyDown;
        return true;

        void End()
        {
            Root.PointerMoved -= Move;
            Root.PointerReleased -= Release;
            Root.PointerCaptureLost -= Cancel;
            Root.PointerCanceled -= Cancel;
            Root.PreviewKeyDown -= KeyDown;
            sidebar.Highlight(null);
            Root.ReleasePointerCapture(mouse);
        }
        void Move(object sender, PointerRoutedEventArgs args)
        {
            if (args.Pointer.PointerId != mouse.PointerId) return;
            var inside = sidebar.TryQuickTarget(drag, Root, args.GetCurrentPoint(Root).Position,
                out var current, out _, out var tile);
            sidebar.Highlight(inside && target == current ? tile : null);
        }
        void KeyDown(object sender, KeyRoutedEventArgs args)
        {
            if (args.Key != VirtualKey.Escape) return;
            args.Handled = true;
            End();
        }
        void Cancel(object sender, PointerRoutedEventArgs args)
        {
            if (args.Pointer.PointerId == mouse.PointerId) End();
        }
        void Release(object sender, PointerRoutedEventArgs args)
        {
            if (args.Pointer.PointerId != mouse.PointerId) return;
            var released = args.GetCurrentPoint(Root);
            End();
            args.Handled = true;
            if (GetForegroundWindow() != owner || released.Properties.PointerUpdateKind != PointerUpdateKind.LeftButtonReleased ||
                !sidebar.TryQuickTarget(drag, Root, released.Position, out var final, out bool after, out _) ||
                final != target) return;
            Root.DispatcherQueue.TryEnqueue(() =>
            {
                try
                {
                    if (drag.Pin is { } id && final is { } anchor) ReorderPin(id, anchor, after);
                    else PinFolders(drag.Paths);
                }
                catch (Exception ex) when (ImageErrors.IsRecoverable(ex)) { SetStatus(ex.Message); }
            });
        }
    }

    [DllImport("user32.dll")] private static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] private static extern bool GetCursorPos(out System.Drawing.Point point);
    [DllImport("user32.dll")] private static extern bool ScreenToClient(nint window, ref System.Drawing.Point point);
}
