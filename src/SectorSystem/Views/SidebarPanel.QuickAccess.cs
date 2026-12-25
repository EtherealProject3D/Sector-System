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
    private ListViewItem? highlightedPin;

    // The heading is a Button inside a virtualized ListView. During a local
    // folder drag give the entire row a single drop surface above both controls.
    // If it has scrolled out of view keep the cue at the nearest viewport edge.
    internal void SetPinHint(bool show)
    {
        if (!show)
        {
            PinSurface.Visibility = Visibility.Collapsed;
            PinTint.Opacity = 0.12;
            Highlight(null);
            return;
        }
        if (!IsLoaded || Items.ActualHeight < 1) return;
        var heading = headings.Single(row => row.Group == SidebarGroup.QuickAccess);
        var tile = Items.ContainerFromItem(heading) as ListViewItem;
        double height = Math.Min(Items.ActualHeight, Math.Max(48, tile?.ActualHeight ?? 0));
        double top = tile?.TransformToVisual(Items).TransformPoint(default).Y ?? 0;
        PinSurface.Height = height;
        PinSurface.Margin = new Thickness(0, Math.Clamp(top, 0, Items.ActualHeight - height), 0, 0);
        PinLabel.Visibility = Items.ActualWidth >= 116 ? Visibility.Visible : Visibility.Collapsed;
        PinSurface.Visibility = Visibility.Visible;
    }

    private bool OverPinSurface(Windows.Foundation.Point point) =>
        PinSurface.Visibility == Visibility.Visible && point.X >= 0 && point.X < Items.ActualWidth &&
        point.Y >= PinSurface.Margin.Top && point.Y < PinSurface.Margin.Top + PinSurface.Height;

    internal void EnablePinning(Func<DragDropSupport.LocalDrag, bool> quickDrop, Action<string[], Guid?, bool> pin, Action<Guid, Guid, bool> reorder,
        Action<DragEventArgs, string?> transferDrop)
    {
        PinSurface.DragEnter += PinOver;
        PinSurface.DragOver += PinOver;
        PinSurface.DragLeave += (_, _) => PinTint.Opacity = 0.12;
        PinSurface.Drop += (_, args) =>
        {
            args.Handled = true;
            args.AcceptedOperation = DataPackageOperation.None;
            if (DragDropSupport.Local(args.DataView) is not { FoldersOnly: true } drag) return;
            var action = PinOperation(args, drag);
            if (action == DataPackageOperation.None) return;
            drag.Commit = () => Apply(() => pin(drag.Paths, null, false));
            args.AcceptedOperation = action;
        };
        void PinOver(object sender, DragEventArgs args)
        {
            Highlight(null);
            args.Handled = true;
            var drag = DragDropSupport.Local(args.DataView);
            args.AcceptedOperation = drag is { FoldersOnly: true } ? PinOperation(args, drag) : DataPackageOperation.None;
            if (args.AcceptedOperation == DataPackageOperation.None) return;
            PinTint.Opacity = 0.32;
            Caption(args, "Pin to Quick access");
        }

        Items.CanDragItems = true;
        Items.DragItemsStarting += (_, args) =>
        {
            if (args.Items.Count != 1 || GetLocation(args.Items[0])?.Folder is not { } source)
            {
                args.Cancel = true;
                return;
            }
            var drag = new DragDropSupport.LocalDrag([], false, source.Id);
            if (quickDrop(drag)) { args.Cancel = true; return; }
            args.Data.RequestedOperation = DataPackageOperation.Move;
            DragDropSupport.Begin(args.Data, drag);
        };
        Items.DragItemsCompleted += (_, args) =>
        {
            Highlight(null);
            DragDropSupport.Complete(args.DropResult, DispatcherQueue);
        };
        Items.DragLeave += (_, args) =>
        {
            var local = args.GetPosition(Items);
            if (local.X < 0 || local.X >= Items.ActualWidth || local.Y < 0 || local.Y >= Items.ActualHeight)
                Highlight(null);
            if (highlightedPin is not { } tile) return;
            // Moving between the label and chevron must not flash the highlight.
            var point = args.GetPosition(tile);
            if (point.X < 0 || point.X >= tile.ActualWidth || point.Y < 0 || point.Y >= tile.ActualHeight)
                Highlight(null);
        };
        Items.DragEnter += Feedback;
        Items.DragOver += Feedback;
        void Feedback(object sender, DragEventArgs args)
        {
            var (row, container, y) = Target(args.GetPosition(Items));
            var local = DragDropSupport.Local(args.DataView);
            if (local?.Pin is { } id)
            {
                args.Handled = true;
                bool valid = row?.Location?.Folder is { } target && target.Id != id;
                ShowPosition(valid ? container : null, valid && Below(args, container!));
                args.AcceptedOperation = valid ? DataPackageOperation.Move : DataPackageOperation.None;
                if (valid) Caption(args, (Below(args, container!) ? "Place after " : "Place before ") + row!.Name);
                return;
            }
            if (local is { FoldersOnly: true } && container is not null &&
                InsertionEdge(container, y, out bool after))
            {
                args.Handled = true;
                args.AcceptedOperation = PinOperation(args, local);
                bool allowed = args.AcceptedOperation != DataPackageOperation.None;
                ShowPosition(allowed ? container : null, after);
                if (allowed) Caption(args, (after ? "Pin after " : "Pin before ") + row!.Name);
                return;
            }
            if (row is { Group: SidebarGroup.QuickAccess, Location: null })
            {
                args.Handled = true;
                var action = PinOperation(args, local);
                Highlight(action != DataPackageOperation.None ? container : null);
                args.AcceptedOperation = action;
                if (action != DataPackageOperation.None) Caption(args, "Pin to Quick access");
                return;
            }

            Highlight(null);
            DragDropSupport.Over(args, row?.Location?.Path);
        }

        void Apply(Action edit)
        {
            try { edit(); }
            catch (Exception ex) when (ImageErrors.IsRecoverable(ex))
            {
                StatusChanged?.Invoke("Could not update Quick access. " + ex.Message);
            }
        }

        Items.Drop += async (sender, args) =>
        {
            var (row, container, y) = Target(args.GetPosition(Items));
            Highlight(null);
            var local = DragDropSupport.Local(args.DataView);
            if (local is { FoldersOnly: true } && container is not null &&
                InsertionEdge(container, y, out bool insertAfter))
            {
                args.Handled = true;
                args.AcceptedOperation = PinOperation(args, local);
                if (args.AcceptedOperation == DataPackageOperation.None) return;
                var anchor = row!.Location!.Folder!.Id;
                local.Commit = () => Apply(() => pin(local.Paths, anchor, insertAfter));
                return;
            }
            if (local?.Pin is null && row is not { Group: SidebarGroup.QuickAccess, Location: null })
            {
                transferDrop(args, row?.Location?.Path);
                return;
            }
            args.Handled = true;
            args.AcceptedOperation = DataPackageOperation.None;
            if (local?.Pin is { } source)
            {
                if (row?.Location?.Folder is not { } target || target.Id == source) return;
                bool after = Below(args, container!);
                local.Commit = () => Apply(() => reorder(source, target.Id, after));
                args.AcceptedOperation = DataPackageOperation.Move;
                return;
            }

            var action = PinOperation(args, local);
            if (action == DataPackageOperation.None) return;
            if (local is not null)
            {
                local.Commit = () => Apply(() => pin(local.Paths, null, false));
                args.AcceptedOperation = action;
                return;
            }
            var deferral = args.GetDeferral();
            try
            {
                var paths = await FolderPathsAsync(args.DataView);
                if (paths.Length > 0 && DispatcherQueue.TryEnqueue(() => Apply(() => pin(paths, null, false))))
                    args.AcceptedOperation = action;
            }
            catch (Exception ex) when (ImageErrors.IsRecoverable(ex))
            {
                StatusChanged?.Invoke("Could not update Quick access. " + ex.Message);
            }
            finally { deferral.Complete(); }
        };
    }

    private async Task VerifyPinEdgesAsync(InterfaceDensity preset)
    {
        var pin = roots.First(row => row.Location?.Folder is not null);
        Items.ScrollIntoView(pin);
        await PerformanceBaseline.NextFrameAsync();
        UpdateLayout();
        if (Items.ContainerFromItem(pin) is not ListViewItem tile)
            throw new InvalidOperationException("Missing shortcut for the pin test.");
        var folder = new DragDropSupport.LocalDrag(["fixture"], true);
        var mixed = new DragDropSupport.LocalDrag(["folder", "file"], false);
        var start = tile.TransformToVisual(this).TransformPoint(default);
        var height = tile.ActualHeight;
        Windows.Foundation.Point PointAt(double y) => new(start.X + tile.ActualWidth / 2, start.Y + y);
        try
        {
            foreach (bool below in new[] { false, true })
            {
                var point = PointAt(below ? height - 2 : 2);
                if (!TryQuickTarget(folder, this, point, out var id, out bool after, out var hit) ||
                    id != pin.Location!.Folder!.Id || after != below || hit != tile ||
                    TryQuickTarget(mixed, this, point, out _, out _, out _))
                    throw new InvalidOperationException($"Wrong {preset} pin edge.");
                ShowPosition(hit, after);
                UpdateLayout();
                double line = PinMarker.TransformToVisual(this).TransformPoint(default).Y + PinMarker.ActualHeight / 2;
                if (PinMarker.Visibility != Visibility.Visible || PinMarker.IsHitTestVisible || PinMarker.ActualWidth < 24 ||
                    Math.Abs(line - start.Y - (below ? height : 0)) > 1 ||
                    tile.TransformToVisual(this).TransformPoint(default).Y != start.Y)
                    throw new InvalidOperationException($"Misplaced {preset} pin indicator at {line}, expected {start.Y + (below ? height : 0)}, width {PinMarker.ActualWidth}.");
            }
            var center = PointAt(height / 2);
            var destination = Target(TransformToVisual(Items).TransformPoint(center));
            if (TryQuickTarget(folder, this, center, out _, out _, out _) ||
                destination.Row?.Location?.Path != pin.Location!.Path || destination.Container != tile ||
                InsertionEdge(tile, destination.Y, out _))
                throw new InvalidOperationException("Row centers must remain transfer targets.");
        }
        finally { SetPinHint(false); }
        if (PinMarker.Visibility != Visibility.Collapsed)
            throw new InvalidOperationException("The insertion line survived cancellation.");
    }

    internal static async Task<string[]> FolderPathsAsync(DataPackageView view)
    {
        var items = await view.GetStorageItemsAsync();
        if (items.Any(item => !item.IsOfType(StorageItemTypes.Folder) || string.IsNullOrWhiteSpace(item.Path)))
            throw new ArgumentException("Select only filesystem folders to pin.");
        return items.Select(item => item.Path).ToArray();
    }

    private static DataPackageOperation PinOperation(DragEventArgs args, DragDropSupport.LocalDrag? local)
    {
        if (local is { FoldersOnly: false }) return DataPackageOperation.None;
        if (local is null && !args.DataView.Contains(StandardDataFormats.StorageItems)) return DataPackageOperation.None;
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

    // Drag events can be routed to the list itself. Resolve the displayed
    // row once and use that same row for pinning, feedback and transfers.
    private (Row? Row, ListViewItem? Container, double Y) Target(Windows.Foundation.Point point)
    {
        if (point.X < 0 || point.X >= Items.ActualWidth || point.Y < 0 || point.Y >= Items.ActualHeight ||
            Items.ItemsPanelRoot is not Panel panel) return default;
        foreach (var tile in panel.Children.OfType<ListViewItem>())
        {
            if (tile.Content is not Row row || tile.Visibility != Visibility.Visible) continue;
            var p = Items.TransformToVisual(tile).TransformPoint(point);
            if (p.X >= 0 && p.X < tile.ActualWidth && p.Y >= 0 && p.Y < tile.ActualHeight)
                return (row, tile, p.Y);
        }
        return default;
    }

    internal bool TryQuickTarget(DragDropSupport.LocalDrag drag, UIElement root, Windows.Foundation.Point point,
        out Guid? target, out bool after, out ListViewItem? hit)
    {
        hit = null;
        target = null;
        after = false;
        if (!IsLoaded) return false;
        var local = root.TransformToVisual(Items).TransformPoint(point);
        if (drag.FoldersOnly && OverPinSurface(local)) return true;
        var (row, tile, y) = Target(local);
        if (row?.Group != SidebarGroup.QuickAccess || tile is null) return false;
        hit = tile;
        target = row.Location?.Folder?.Id;
        if (drag.FoldersOnly) return row.Location is null || InsertionEdge(tile, y, out after);
        after = y >= tile.ActualHeight / 2;
        return drag.Pin.HasValue && target.HasValue && target != drag.Pin;
    }

    // Use identical boundaries for native DragOver/Drop and captured mouse
    // gestures. Only top-level shortcuts can anchor an insertion. Leave the
    // center (and the entire tree child) to the normal Shell transfer path.
    private static bool InsertionEdge(ListViewItem tile, double y, out bool after)
    {
        after = y >= tile.ActualHeight / 2;
        if (tile.Content is not Row { Depth: 0, Location.Folder: not null } row ||
            y < 0 || y >= tile.ActualHeight || (after && row.Expanded)) return false;
        double edge = Math.Min(7, tile.ActualHeight * 0.22);
        return y < edge || y >= tile.ActualHeight - edge;
    }

    internal void ShowPosition(ListViewItem? tile, bool after)
    {
        if (tile?.Content is not Row { Location.Folder: not null })
        {
            Highlight(tile);
            return;
        }
        if (highlightedPin is not null) Highlight(null);
        double seam = tile.TransformToVisual(Items).TransformPoint(default).Y + (after ? tile.ActualHeight : 0);
        PinOffset.Y = Math.Clamp(seam, 0, Items.ActualHeight) - PinMarker.Height / 2;
        PinMarker.Visibility = Visibility.Visible;
    }

    private void Highlight(ListViewItem? target)
    {
        PinMarker.Visibility = Visibility.Collapsed;
        if (target == highlightedPin) return;
        highlightedPin?.ClearValue(Control.BackgroundProperty);
        highlightedPin = target;
        if (target is not null && Application.Current.Resources["SectorAccentBrush"] is SolidColorBrush brush)
            target.Background = new SolidColorBrush(brush.Color) { Opacity = 0.32 };
    }
}
