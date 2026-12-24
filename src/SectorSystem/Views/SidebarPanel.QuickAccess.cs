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

    internal void SetPinHint(bool show)
    {
        // A fixed-height label changes in place. Only the actual target gets a tint.
        headings.Single(row => row.Group == SidebarGroup.QuickAccess).SetPinHint(show);
        if (!show) Highlight(null);
    }

    internal void EnablePinning(Func<DragDropSupport.LocalDrag, bool> quickDrop, Action<string[]> pin, Action<Guid, Guid, bool> reorder,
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
            var (row, container) = Target(args);
            var local = DragDropSupport.Local(args.DataView);
            if (local?.Pin is { } id)
            {
                args.Handled = true;
                bool valid = row?.Location?.Folder is { } target && target.Id != id;
                Highlight(valid ? container : null);
                args.AcceptedOperation = valid ? DataPackageOperation.Move : DataPackageOperation.None;
                if (valid) Caption(args, (Below(args, container!) ? "Place after " : "Place before ") + row!.Name);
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
            transferOver(sender, args);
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
            var (row, container) = Target(args);
            Highlight(null);
            var local = DragDropSupport.Local(args.DataView);
            if (local?.Pin is null && row is not { Group: SidebarGroup.QuickAccess, Location: null })
            {
                transferDrop(sender, args);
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
                local.Commit = () => Apply(() => pin(local.Paths));
                args.AcceptedOperation = action;
                return;
            }
            var deferral = args.GetDeferral();
            try
            {
                var paths = await FolderPathsAsync(args.DataView);
                if (paths.Length > 0 && DispatcherQueue.TryEnqueue(() => Apply(() => pin(paths))))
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

    private static DataPackageOperation PinOperation(DragEventArgs args, DragDropSupport.LocalDrag? local)
    {
        if (local is { FoldersOnly: false }) return DataPackageOperation.None;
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

    internal bool TryQuickTarget(DragDropSupport.LocalDrag drag, UIElement root, Windows.Foundation.Point point,
        out Guid? target, out bool after, out ListViewItem? hit)
    {
        hit = null;
        target = null;
        after = false;
        if (!IsLoaded || Items.ItemsPanelRoot is not Panel panel) return false;
        var local = root.TransformToVisual(Items).TransformPoint(point);
        if (local.X < 0 || local.X >= Items.ActualWidth || local.Y < 0 || local.Y >= Items.ActualHeight) return false;
        foreach (var tile in panel.Children.OfType<ListViewItem>())
        {
            if (tile.Content is not Row { Group: SidebarGroup.QuickAccess } row) continue;
            var p = root.TransformToVisual(tile).TransformPoint(point);
            if (p.X < 0 || p.X >= tile.ActualWidth || p.Y < 0 || p.Y >= tile.ActualHeight) continue;
            hit = tile;
            target = row.Location?.Folder?.Id;
            after = p.Y >= tile.ActualHeight / 2;
            return drag.FoldersOnly ? row.Location is null : target.HasValue && target != drag.Pin;
        }
        return false;
    }

    internal void Highlight(ListViewItem? target)
    {
        if (target == highlightedPin) return;
        highlightedPin?.ClearValue(Control.BackgroundProperty);
        highlightedPin = target;
        if (target is not null && Application.Current.Resources["SectorAccentBrush"] is SolidColorBrush brush)
            target.Background = new SolidColorBrush(brush.Color) { Opacity = 0.32 };
    }
}
