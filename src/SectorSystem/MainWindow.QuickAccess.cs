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

    private Func<DragDropSupport.LocalDrag?>? folderSource;
    private DragDropSupport.LocalDrag? pendingFolder;
    private Windows.Foundation.Point pressPosition;

    // Observe handled mouse gestures too. Some ListView presses never reach
    // DragItemsStarting. Keep ordinary selection and transfer behavior until
    // the mouse actually reaches a pin target.
    private void TrackFolderPresses()
    {
        Root.AddHandler(UIElement.PointerPressedEvent, new PointerEventHandler((_, e) =>
        {
            StopWatchingFolder();
            pressedMouse = e.Pointer.PointerDeviceType == PointerDeviceType.Mouse ? e.Pointer : null;
            if (pressedMouse is null) return;
            var point = e.GetCurrentPoint(Root);
            if (point.Properties.PointerUpdateKind != PointerUpdateKind.LeftButtonPressed) return;
            pressPosition = point.Position;
            folderSource = BrowserPane.PressedFolder(e.OriginalSource);
        }), true);
        Root.AddHandler(UIElement.PointerMovedEvent, new PointerEventHandler((_, e) =>
        {
            if (folderSource is null || e.Pointer.PointerId != pressedMouse?.PointerId) return;
            var point = e.GetCurrentPoint(Root);
            if (!point.Properties.IsLeftButtonPressed) { StopWatchingFolder(); return; }
            if (pendingFolder is null)
            {
                if (Math.Abs(point.Position.X - pressPosition.X) < 4 && Math.Abs(point.Position.Y - pressPosition.Y) < 4) return;
                pendingFolder = folderSource();
                if (pendingFolder is null) { StopWatchingFolder(); return; }
                ShowPinTargets(true);
            }
            if (TryQuickDrop(pendingFolder)) e.Handled = true;
        }), true);
        var end = new PointerEventHandler((_, e) =>
        {
            if (e.Pointer.PointerId == pressedMouse?.PointerId) StopWatchingFolder();
        });
        Root.AddHandler(UIElement.PointerReleasedEvent, end, true);
        Root.AddHandler(UIElement.PointerCanceledEvent, end, true);
        Root.AddHandler(UIElement.PointerCaptureLostEvent, end, true);
        Root.PreviewKeyDown += (_, e) => { if (e.Key == VirtualKey.Escape) StopWatchingFolder(); };
    }

    private void StopWatchingFolder()
    {
        folderSource = null;
        if (pendingFolder is null) return;
        pendingFolder = null;
        ShowPinTargets(false);
    }

    private void ShowPinTargets(bool show)
    {
        LeftSidebar.SetPinHint(show);
        if (SelectedTab is { } tab) rightSidebars.GetValueOrDefault(tab.Right)?.SetPinHint(show);
    }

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
        if (!sidebar.TryQuickTarget(drag, Root, point, out _, out var initialAfter, out var hit))
        {
            if (right is null || !right.TryQuickTarget(drag, Root, point, out _, out initialAfter, out hit)) return false;
            sidebar = right;
        }
        if (!Root.CapturePointer(mouse)) return false;
        StopWatchingFolder();
        if (drag.FoldersOnly) sidebar.SetPinHint(true);
        sidebar.ShowPosition(hit, initialAfter);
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
            sidebar.SetPinHint(false);
            Root.ReleasePointerCapture(mouse);
        }
        void Move(object sender, PointerRoutedEventArgs args)
        {
            if (args.Pointer.PointerId != mouse.PointerId) return;
            var inside = sidebar.TryQuickTarget(drag, Root, args.GetCurrentPoint(Root).Position,
                out _, out var after, out var tile);
            sidebar.ShowPosition(inside ? tile : null, after);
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
            // Hit-test while the cue is still visible, including a scrolled header.
            bool inside = sidebar.TryQuickTarget(drag, Root, released.Position, out var final, out bool after, out _);
            End();
            args.Handled = true;
            if (GetForegroundWindow() != owner || released.Properties.PointerUpdateKind != PointerUpdateKind.LeftButtonReleased ||
                !inside) return;
            Root.DispatcherQueue.TryEnqueue(() =>
            {
                try
                {
                    if (drag.Pin is { } id && final is { } anchor) ReorderPin(id, anchor, after);
                    else PlaceFolders(drag.Paths, final, after);
                }
                catch (Exception ex) when (ImageErrors.IsRecoverable(ex)) { SetStatus(ex.Message); }
            });
        }
    }

    [DllImport("user32.dll")] private static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] private static extern bool GetCursorPos(out System.Drawing.Point point);
    [DllImport("user32.dll")] private static extern bool ScreenToClient(nint window, ref System.Drawing.Point point);
}
