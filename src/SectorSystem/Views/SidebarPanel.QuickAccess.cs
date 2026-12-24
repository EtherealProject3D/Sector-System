using System.Runtime.InteropServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using SectorSystem.Models;
using SectorSystem.Services;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;

namespace SectorSystem.Views;

public sealed partial class SidebarPanel
{
    // Reordering uses a process-local payload, never file paths or a move of storage items.
    private static readonly string PinFormat = "Sector.QuickAccess." + Guid.NewGuid().ToString("N");
    private ListViewItem? highlightedPin;

    internal void EnablePinning(nint owner, Action<string[]> pin, Action<Guid, Guid, bool> reorder,
        DragEventHandler transferOver, DragEventHandler transferDrop)
    {
        Items.CanDragItems = true;
        Items.DragItemsStarting += (_, args) =>
        {
            if (args.Items.Count != 1 || GetLocation(args.Items[0])?.Folder is not { } source)
            {
                args.Cancel = true;
                return;
            }
            args.Data.SetData(PinFormat, source.Id.ToString());
            args.Data.RequestedOperation = DataPackageOperation.Move;
        };
        Items.DragItemsCompleted += (_, args) =>
        {
            Highlight(null);
            try
            {
                if (args.DropResult == DataPackageOperation.None && args.Items.Count == 1 &&
                    GetLocation(args.Items[0])?.Folder is { } source &&
                    ReleasedRow(owner, out bool after)?.Location?.Folder is { } target)
                    reorder(source.Id, target.Id, after);
            }
            catch (Exception ex) when (ImageErrors.IsRecoverable(ex)) { StatusChanged?.Invoke(ex.Message); }
        };
        Items.DragLeave += (_, _) => Highlight(null);
        Items.DragEnter += Feedback;
        Items.DragOver += Feedback;
        void Feedback(object sender, DragEventArgs args)
        {
            var (row, container) = Target(args);
            if (args.DataView.Contains(PinFormat))
            {
                args.Handled = true;
                bool valid = row?.Location?.Folder is not null;
                Highlight(valid ? container : null);
                args.AcceptedOperation = valid ? DataPackageOperation.Move : DataPackageOperation.None;
                if (valid)
                    Caption(args, (Below(args, container!) ? "Place after " : "Place before ") + row!.Name);
                return;
            }
            if (row is { Group: SidebarGroup.QuickAccess, Location: null })
            {
                args.Handled = true;
                var action = PinOperation(args);
                Highlight(action != DataPackageOperation.None ? container : null);
                args.AcceptedOperation = action;
                if (action != DataPackageOperation.None) Caption(args, "Pin to Quick access");
                return;
            }

            Highlight(null);
            transferOver(sender, args);
        }
        Items.Drop += async (sender, args) =>
        {
            var (row, container) = Target(args);
            Highlight(null);
            bool movingPin = args.DataView.Contains(PinFormat);
            if (!movingPin && row is not { Group: SidebarGroup.QuickAccess, Location: null })
            {
                transferDrop(sender, args);
                return;
            }
            args.Handled = true;
            args.AcceptedOperation = DataPackageOperation.None;
            var deferral = args.GetDeferral();
            try
            {
                if (movingPin)
                {
                    if (row?.Location?.Folder is not { } target) return;
                    bool after = Below(args, container!);
                    if (await args.DataView.GetDataAsync(PinFormat) is string value && Guid.TryParse(value, out var id))
                    {
                        reorder(id, target.Id, after);
                        args.AcceptedOperation = DataPackageOperation.Move;
                    }
                    return;
                }

                var action = PinOperation(args);
                if (action == DataPackageOperation.None) return;
                var paths = await FolderPathsAsync(args.DataView);
                if (paths.Length == 0) return;
                pin(paths);
                args.AcceptedOperation = action;
            }
            catch (Exception ex) when (ImageErrors.IsRecoverable(ex))
            {
                StatusChanged?.Invoke("Could not update Quick access. " + ex.Message);
            }
            finally { deferral.Complete(); }
        };
    }

    internal static async Task<string[]> FolderPathsAsync(DataPackageView view)
    {
        var items = await view.GetStorageItemsAsync();
        if (items.Any(item => !item.IsOfType(StorageItemTypes.Folder) || string.IsNullOrWhiteSpace(item.Path)))
            throw new ArgumentException("Select only filesystem folders to pin.");
        return items.Select(item => item.Path).ToArray();
    }

    private static DataPackageOperation PinOperation(DragEventArgs args)
    {
        if (!args.DataView.Contains(StandardDataFormats.StorageItems)) return DataPackageOperation.None;
        // Explorer can offer Link. A copy-only source may also supply a reference.
        // Never report Move to a filesystem source.
        if (args.AllowedOperations.HasFlag(DataPackageOperation.Link)) return DataPackageOperation.Link;
        return args.AllowedOperations.HasFlag(DataPackageOperation.Copy) ? DataPackageOperation.Copy : DataPackageOperation.None;
    }

    private static bool Below(DragEventArgs args, ListViewItem container) =>
        args.GetPosition(container).Y >= container.ActualHeight / 2;

    private static void Caption(DragEventArgs args, string text)
    {
        args.DragUIOverride.Caption = text;
        args.DragUIOverride.IsCaptionVisible = true;
    }

    private (Row? Row, ListViewItem? Container) Target(DragEventArgs args)
    {
        for (var node = args.OriginalSource as DependencyObject; node is not null && node != Items;
            node = VisualTreeHelper.GetParent(node))
            if (node is ListViewItem { Content: Row item } container) return (item, container);
        // A handled drag can be routed to the list itself, including over a header button.
        if (Items.ItemsPanelRoot is Panel panel)
            foreach (var tile in panel.Children.OfType<ListViewItem>())
            {
                var p = args.GetPosition(tile);
                if (tile.Content is Row entry && p.X >= 0 && p.X < tile.ActualWidth && p.Y >= 0 && p.Y < tile.ActualHeight)
                    return (entry, tile);
            }
        return (null, null);
    }

    internal void ShowPinTarget(bool show)
    {
        if (!show) { Highlight(null); return; }
        var heading = headings.Single(row => row.Group == SidebarGroup.QuickAccess);
        if (Items.ContainerFromItem(heading) is ListViewItem tile)
        {
            Highlight(tile);
        }
    }

    internal bool ReleasedOnPinHeading(nint owner) =>
        ReleasedRow(owner, out _) is { Group: SidebarGroup.QuickAccess, Location: null };

    // Fast in-window drags can finish before WinUI routes a Drop. Only recover a
    // mouse release on our own visible sidebar. Never route a transfer from here.
    private Row? ReleasedRow(nint owner, out bool after)
    {
        after = false;
        if (!IsLoaded || XamlRoot?.Content is not UIElement root || Items.ItemsPanelRoot is not Panel panel ||
            owner == 0 || GetForegroundWindow() != owner || GetAsyncKeyState(1) < 0 || GetAsyncKeyState(27) < 0 ||
            !GetCursorPos(out var cursor) || GetAncestor(WindowFromPoint(cursor), 2) != owner ||
            !ScreenToClient(owner, ref cursor)) return null;
        var point = new Windows.Foundation.Point(cursor.X / XamlRoot.RasterizationScale, cursor.Y / XamlRoot.RasterizationScale);
        var local = root.TransformToVisual(Items).TransformPoint(point);
        if (local.X < 0 || local.X >= Items.ActualWidth || local.Y < 0 || local.Y >= Items.ActualHeight) return null;
        foreach (var tile in panel.Children.OfType<ListViewItem>())
        {
            var p = root.TransformToVisual(tile).TransformPoint(point);
            if (tile.Content is Row row && p.X >= 0 && p.X < tile.ActualWidth && p.Y >= 0 && p.Y < tile.ActualHeight)
            {
                after = p.Y >= tile.ActualHeight / 2;
                return row;
            }
        }
        return null;
    }

    [StructLayout(LayoutKind.Sequential)] private struct CursorPoint { public int X, Y; }
    [DllImport("user32.dll")] private static extern bool GetCursorPos(out CursorPoint point);
    [DllImport("user32.dll")] private static extern bool ScreenToClient(nint hwnd, ref CursorPoint point);
    [DllImport("user32.dll")] private static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] private static extern nint WindowFromPoint(CursorPoint point);
    [DllImport("user32.dll")] private static extern nint GetAncestor(nint hwnd, uint flags);
    [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int key);

    private void Highlight(ListViewItem? target)
    {
        if (target == highlightedPin) return;
        highlightedPin?.ClearValue(Control.BorderBrushProperty);
        highlightedPin?.ClearValue(Control.BorderThicknessProperty);
        highlightedPin = target;
        if (target is null) return;
        target.BorderBrush = (Brush)Application.Current.Resources["SectorAccentBrush"];
        target.BorderThickness = new Thickness(2);
    }
}
