using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using SectorSystem.Models;
using SectorSystem.Services;
using Windows.Foundation;
using Windows.System;

namespace SectorSystem.Views;

public sealed partial class BrowserPane
{
    private sealed class MarqueeDrag(ListViewBase list, ScrollViewer scroll, ScrollContentPresenter viewport,
        Pointer pointer, Point start, VirtualKeyModifiers modifiers)
    {
        public ListViewBase List { get; } = list;
        public ScrollViewer Scroll { get; } = scroll;
        public ScrollContentPresenter Viewport { get; } = viewport;
        public Pointer Pointer { get; } = pointer;
        public Point PressedAt { get; } = start;
        public Point Anchor { get; } = new(start.X + scroll.HorizontalOffset, start.Y + scroll.VerticalOffset);
        public Point Current { get; set; } = start;
        public VirtualKeyModifiers Modifiers { get; set; } = modifiers;
        public HashSet<int> InitialSelection { get; } = ReadSelectedIndices(list);
        public Dictionary<int, Rect> ItemBounds { get; } = [];
        public bool Selecting { get; set; }
        public bool BoundsDirty { get; set; } = true;
    }

    private readonly DispatcherTimer marqueeScrollTimer = new() { Interval = TimeSpan.FromMilliseconds(32) };
    private MarqueeDrag? marquee;
    private bool marqueeFrameQueued;
    private bool updatingMarqueeSelection;

    private void InitializeMarquee()
    {
        foreach (var list in new ListViewBase[] { IconGrid, ItemsList, SearchResultGrid, SearchResultList })
        {
            list.AddHandler(PointerPressedEvent, new PointerEventHandler(MarqueePressed), true);
            list.AddHandler(PointerMovedEvent, new PointerEventHandler(MarqueeMoved), true);
            list.AddHandler(PointerReleasedEvent, new PointerEventHandler(MarqueeReleased), true);
            list.PointerCaptureLost += MarqueeCaptureLost;
            list.PointerCanceled += MarqueeCaptureLost;
            list.ContainerContentChanging += MarqueeContainersChanged;
        }
        AddHandler(KeyDownEvent, new KeyEventHandler(MarqueeKeyDown), true);
        marqueeScrollTimer.Tick += ScrollMarquee;
        Unloaded += (_, _) => FinishMarquee();
        ViewModel.Entries.CollectionChanged += (_, _) => FinishMarquee();
    }

    private void MarqueePressed(object sender, PointerRoutedEventArgs args)
    {
        if (marquee is not null || sender is not ListViewBase list ||
            !ReferenceEquals(ActiveList, list) || !ViewModel.CanRefresh ||
            args.Pointer.PointerDeviceType != PointerDeviceType.Mouse ||
            args.GetCurrentPoint(list).Properties.PointerUpdateKind != PointerUpdateKind.LeftButtonPressed)
            return;

        if (!IsMarqueeBackground(list, args.OriginalSource as DependencyObject)) return;
        var scroll = Find<ScrollViewer>(list).FirstOrDefault();
        var viewport = scroll is null ? null : Find<ScrollContentPresenter>(scroll).FirstOrDefault();
        if (scroll is null || viewport is null) return;

        var position = args.GetCurrentPoint(viewport).Position;
        if (position.X < 0 || position.Y < 0 || position.X >= viewport.ActualWidth || position.Y >= viewport.ActualHeight)
            return;

        if (!list.CapturePointer(args.Pointer)) return;
        marquee = new(list, scroll, viewport, args.Pointer, position, args.KeyModifiers);
        scroll.ViewChanged += MarqueeViewChanged;
        viewport.SizeChanged += MarqueeViewportResized;
        list.Focus(FocusState.Pointer);
        args.Handled = true;
    }

    private static bool IsMarqueeBackground(ListViewBase list, DependencyObject? source)
    {
        for (var item = source; item is not null; item = VisualTreeHelper.GetParent(item))
        {
            if (ReferenceEquals(item, list)) return true;
            if (item is SelectorItem or ScrollBar || ReferenceEquals(item, list.Header)) return false;
        }
        return false;
    }

    private void MarqueeMoved(object sender, PointerRoutedEventArgs args)
    {
        if (marquee is not { } drag || args.Pointer.PointerId != drag.Pointer.PointerId) return;
        drag.Current = args.GetCurrentPoint(drag.Viewport).Position;
        drag.Modifiers = args.KeyModifiers;
        if (!drag.Selecting && (Math.Abs(drag.Current.X - drag.PressedAt.X) >= 4 ||
                                Math.Abs(drag.Current.Y - drag.PressedAt.Y) >= 4))
        {
            drag.Selecting = true;
            DiagnosticLog.Capture("marquee-start", $"view={ViewModel.View}; items={ViewModel.Entries.Count}");
        }
        if (drag.Selecting) QueueMarqueeFrame();
        args.Handled = true;
    }

    private void MarqueeReleased(object sender, PointerRoutedEventArgs args)
    {
        if (marquee is not { } drag || args.Pointer.PointerId != drag.Pointer.PointerId ||
            args.GetCurrentPoint(drag.List).Properties.IsLeftButtonPressed)
            return;

        if (drag.Selecting)
        {
            drag.Current = args.GetCurrentPoint(drag.Viewport).Position;
            drag.Modifiers = args.KeyModifiers;
            UpdateMarquee(drag);
        }
        else if ((drag.Modifiers & (VirtualKeyModifiers.Control | VirtualKeyModifiers.Shift)) == 0)
        {
            SetMarqueeSelection(drag.List, []);
        }
        FinishMarquee();
        args.Handled = true;
    }

    private void MarqueeCaptureLost(object sender, PointerRoutedEventArgs args)
    {
        if (marquee is { } drag && args.Pointer.PointerId == drag.Pointer.PointerId)
            FinishMarquee();
    }

    private void MarqueeKeyDown(object sender, KeyRoutedEventArgs args)
    {
        if (args.Key != VirtualKey.Escape || marquee is not { } drag) return;
        SetMarqueeSelection(drag.List, drag.InitialSelection);
        FinishMarquee();
        args.Handled = true;
    }

    private void FinishMarquee()
    {
        if (marquee is not { } drag) return;
        marquee = null;
        marqueeScrollTimer.Stop();
        CancelMarqueeFrame();
        drag.Scroll.ViewChanged -= MarqueeViewChanged;
        drag.Viewport.SizeChanged -= MarqueeViewportResized;
        MarqueeOutline.Visibility = Visibility.Collapsed;
        drag.List.ReleasePointerCapture(drag.Pointer);
        if (drag.Selecting)
            DiagnosticLog.Capture("marquee-end", $"view={ViewModel.View}; selected={drag.List.SelectedItems.Count}");
    }

    private void MarqueeViewChanged(object? sender, ScrollViewerViewChangedEventArgs args)
    {
        if (marquee is { } drag) InvalidateMarqueeBounds(drag);
    }

    private void MarqueeContainersChanged(ListViewBase list, ContainerContentChangingEventArgs args)
    {
        if (marquee is { } drag && ReferenceEquals(list, drag.List)) InvalidateMarqueeBounds(drag);
    }

    private void MarqueeViewportResized(object sender, SizeChangedEventArgs args)
    {
        if (marquee is not { } drag) return;
        // A new viewport size can reflow items, including ones seen earlier in the drag.
        drag.ItemBounds.Clear();
        InvalidateMarqueeBounds(drag);
    }

    private void InvalidateMarqueeBounds(MarqueeDrag drag)
    {
        drag.BoundsDirty = true;
        if (drag.Selecting) QueueMarqueeFrame();
    }

    private void QueueMarqueeFrame()
    {
        if (marqueeFrameQueued) return;
        marqueeFrameQueued = true;
        CompositionTarget.Rendering += RenderMarqueeFrame;
    }

    private void CancelMarqueeFrame()
    {
        if (!marqueeFrameQueued) return;
        marqueeFrameQueued = false;
        CompositionTarget.Rendering -= RenderMarqueeFrame;
    }

    private void RenderMarqueeFrame(object? sender, object args)
    {
        CancelMarqueeFrame();
        if (marquee is not { Selecting: true } drag) return;
        UpdateMarquee(drag);
        if (!ReferenceEquals(marquee, drag)) return;
        if (MarqueeScrollTarget(drag) == new Point(drag.Scroll.HorizontalOffset, drag.Scroll.VerticalOffset))
            marqueeScrollTimer.Stop();
        else if (!marqueeScrollTimer.IsEnabled)
            marqueeScrollTimer.Start();
    }

    private static Point MarqueeScrollTarget(MarqueeDrag drag)
    {
        var scroll = drag.Scroll;
        return new Point(
            Math.Clamp(scroll.HorizontalOffset + ScrollDelta(drag.Current.X, drag.Viewport.ActualWidth), 0, scroll.ScrollableWidth),
            Math.Clamp(scroll.VerticalOffset + ScrollDelta(drag.Current.Y, drag.Viewport.ActualHeight), 0, scroll.ScrollableHeight));
    }

    private void ScrollMarquee(object? sender, object args)
    {
        if (marquee is not { Selecting: true } drag) return;
        var target = MarqueeScrollTarget(drag);
        if (target == new Point(drag.Scroll.HorizontalOffset, drag.Scroll.VerticalOffset))
        {
            marqueeScrollTimer.Stop();
            return;
        }

        // ViewChanged and container realization schedule a single update after the viewport moves.
        drag.Scroll.ChangeView(target.X, target.Y, null, disableAnimation: true);
    }

    internal async Task VerifyLargeListingAsync()
    {
        var list = ActiveList;
        var entries = ViewModel.Entries;
        if (entries.Count == 0) throw new InvalidOperationException("The benchmark listing was empty.");
        int farIndex = (int)(entries.Count * 0.8);
        var first = entries[0];
        var far = entries[farIndex];
        try
        {
            await RealizeAsync(first);
            var scroll = Find<ScrollViewer>(list).First();
            double initialOffset = ViewModel.View == ItemView.List ? scroll.HorizontalOffset : scroll.VerticalOffset;
            SetMarqueeSelection(list, [0]);
            await RealizeAsync(far);
            double newOffset = ViewModel.View == ItemView.List ? scroll.HorizontalOffset : scroll.VerticalOffset;
            if (farIndex > 100 && newOffset <= initialOffset)
                throw new InvalidOperationException($"The large {ViewModel.View} listing did not scroll to the expected item.");

            SetMarqueeSelection(list, [0, farIndex]);
            await ViewModel.RefreshAsync();
            if (!Selection.Select(entry => entry.FullPath).ToHashSet(StringComparer.Ordinal)
                .SetEquals(new[] { first.FullPath, far.FullPath }))
                throw new InvalidOperationException($"Refreshing the large {ViewModel.View} listing changed the selection.");

            var last = entries[^1];
            ViewModel.SortEntries("Name", descending: true);
            await RealizeAsync(last);
            if (entries[0].FullPath != last.FullPath)
                throw new InvalidOperationException($"The large {ViewModel.View} listing did not update after sorting.");
        }
        finally
        {
            SetMarqueeSelection(list, []);
            ViewModel.SortEntries("Name", descending: false);
        }

        async Task RealizeAsync(FileEntry entry)
        {
            list.ScrollIntoView(entry);
            var deadline = DateTime.UtcNow.AddSeconds(3);
            do
            {
                await Task.Delay(30);
                list.UpdateLayout();
                if (list.ContainerFromItem(entry) is SelectorItem { ActualWidth: > 0, ActualHeight: > 0 } tile &&
                    Equals(tile.Content, entry))
                    return;
            }
            while (DateTime.UtcNow < deadline);

            throw new InvalidOperationException($"The large {ViewModel.View} listing did not realize the scrolled item.");
        }
    }

    internal async Task VerifyMarqueeAsync()
    {
        var originalView = ViewModel.View;
        try
        {
            foreach (var view in Enum.GetValues<ItemView>())
            {
                ViewModel.View = view;
                var list = ActiveList;
                list.ScrollIntoView(ViewModel.Entries[0]);
                await Task.Delay(70);
                list.UpdateLayout();
                var viewport = Find<ScrollContentPresenter>(list).FirstOrDefault()
                    ?? throw new InvalidOperationException($"No marquee viewport for {view}.");
                var items = new Dictionary<int, Rect>();
                RememberRealizedBounds(list, viewport, new Point(0, 0), items);
                if (!items.TryGetValue(0, out var first) || list.ContainerFromIndex(0) is not DependencyObject row ||
                    !IsMarqueeBackground(list, viewport) || IsMarqueeBackground(list, row))
                    throw new InvalidOperationException($"Could not distinguish the item from blank space in {view}.");

                var hit = new Rect(first.X + 1, first.Y + 1, 2, 2);
                var hits = MarqueeHits(items, hit, [0, 1], VirtualKeyModifiers.None);
                SetMarqueeSelection(list, hits);
                if (!ReadSelectedIndices(list).SetEquals([0]) || !Summary.Contains("1 selected", StringComparison.Ordinal))
                    throw new InvalidOperationException($"Marquee did not select the first {view} item or update its summary.");

                SetMarqueeSelection(list, MarqueeHits(items, hit, [0, 1], VirtualKeyModifiers.Control));
                if (!ReadSelectedIndices(list).SetEquals([1]))
                    throw new InvalidOperationException($"Ctrl marquee did not toggle the intersected {view} item.");

                SetMarqueeSelection(list, MarqueeHits(items, hit, [1], VirtualKeyModifiers.Shift));
                if (!ReadSelectedIndices(list).SetEquals([0, 1]))
                    throw new InvalidOperationException($"Shift marquee did not extend selection in {view}.");

                SetMarqueeSelection(list, []);
            }
        }
        finally
        {
            SetMarqueeSelection(ActiveList, []);
            ViewModel.View = originalView;
        }

        if (ScrollDelta(3, 200) >= 0 || ScrollDelta(197, 200) <= 0 || ScrollDelta(100, 200) != 0)
            throw new InvalidOperationException("Marquee edge scrolling did not follow the pointer direction.");
    }

    private static double ScrollDelta(double pointer, double extent)
    {
        double edge = Math.Min(32, extent / 3);
        if (edge <= 0) return 0;
        if (pointer < edge) return -24 * Math.Clamp((edge - pointer) / edge, 0, 1);
        if (pointer > extent - edge) return 24 * Math.Clamp((pointer - extent + edge) / edge, 0, 1);
        return 0;
    }

    private void UpdateMarquee(MarqueeDrag drag)
    {
        var viewport = drag.Viewport;
        double width = viewport.ActualWidth, height = viewport.ActualHeight;
        var offset = new Point(drag.Scroll.HorizontalOffset, drag.Scroll.VerticalOffset);
        var end = new Point(Math.Clamp(drag.Current.X, 0, width) + offset.X, Math.Clamp(drag.Current.Y, 0, height) + offset.Y);
        // Give a horizontal or vertical drag a one-DIP hit area.
        var bounds = new Rect(Math.Min(drag.Anchor.X, end.X), Math.Min(drag.Anchor.Y, end.Y),
            Math.Max(1, Math.Abs(drag.Anchor.X - end.X)), Math.Max(1, Math.Abs(drag.Anchor.Y - end.Y)));
        var origin = viewport.TransformToVisual(MarqueeLayer).TransformPoint(new Point(0, 0));
        double left = Math.Clamp(bounds.Left - offset.X, 0, width);
        double top = Math.Clamp(bounds.Top - offset.Y, 0, height);
        Canvas.SetLeft(MarqueeOutline, origin.X + left);
        Canvas.SetTop(MarqueeOutline, origin.Y + top);
        MarqueeOutline.Width = Math.Max(0, Math.Clamp(bounds.Right - offset.X, 0, width) - left);
        MarqueeOutline.Height = Math.Max(0, Math.Clamp(bounds.Bottom - offset.Y, 0, height) - top);
        MarqueeOutline.Visibility = Visibility.Visible;

        if (drag.BoundsDirty)
        {
            drag.BoundsDirty = false;
            RememberRealizedBounds(drag.List, viewport, offset, drag.ItemBounds);
        }
        SetMarqueeSelection(drag.List, MarqueeHits(drag.ItemBounds, bounds, drag.InitialSelection, drag.Modifiers));
    }

    private static void RememberRealizedBounds(ListViewBase list, ScrollContentPresenter viewport,
        Point offset, Dictionary<int, Rect> itemBounds)
    {
        if (list.ItemsPanelRoot is not Panel panel) return;
        // Keep bounds seen while scrolling. Recycled containers can leave the viewport while still selected.
        foreach (var item in panel.Children.OfType<SelectorItem>())
        {
            int index = list.IndexFromContainer(item);
            if (index < 0 || item.ActualWidth <= 0 || item.ActualHeight <= 0) continue;
            var rect = item.TransformToVisual(viewport).TransformBounds(new Rect(0, 0, item.ActualWidth, item.ActualHeight));
            itemBounds[index] = new Rect(rect.X + offset.X, rect.Y + offset.Y, rect.Width, rect.Height);
        }
    }

    private static HashSet<int> MarqueeHits(Dictionary<int, Rect> itemBounds, Rect bounds,
        HashSet<int> initial, VirtualKeyModifiers modifiers)
    {
        var hits = itemBounds.Where(item => item.Value.Left < bounds.Right && item.Value.Right > bounds.Left &&
            item.Value.Top < bounds.Bottom && item.Value.Bottom > bounds.Top).Select(item => item.Key).ToHashSet();
        if ((modifiers & VirtualKeyModifiers.Control) != 0)
            hits.SymmetricExceptWith(initial);
        else if ((modifiers & VirtualKeyModifiers.Shift) != 0)
            hits.UnionWith(initial);
        return hits;
    }

    private static HashSet<int> ReadSelectedIndices(ListViewBase list)
    {
        var indices = new HashSet<int>();
        foreach (var range in list.SelectedRanges)
            for (int index = range.FirstIndex; index <= range.LastIndex; index++)
                indices.Add(index);
        return indices;
    }

    private void SetMarqueeSelection(ListViewBase list, HashSet<int> desired)
    {
        var selected = ReadSelectedIndices(list);
        if (selected.SetEquals(desired)) return;

        updatingMarqueeSelection = true;
        try
        {
            foreach (var range in ContiguousRanges(selected.Except(desired))) list.DeselectRange(range);
            foreach (var range in ContiguousRanges(desired.Except(selected))) list.SelectRange(range);
        }
        finally
        {
            updatingMarqueeSelection = false;
        }
        if (ReferenceEquals(list, ItemsList)) UpdateDetailsSelectionShading();
        if (ViewModel.IsSearchOpen) UpdateSearchLocationButton();
        if (options.ShowPreviewPane || options.ShowMetadataPane) UpdateInspector();
        UpdateSelectionCommands();
        SelectionSummaryChanged?.Invoke();
    }

    private static IEnumerable<ItemIndexRange> ContiguousRanges(IEnumerable<int> indices)
    {
        int first = -1, last = -1;
        foreach (int index in indices.Order())
        {
            if (first >= 0 && index != last + 1)
            {
                yield return new ItemIndexRange(first, (uint)(last - first + 1));
                first = -1;
            }
            if (first < 0) first = index;
            last = index;
        }
        if (first >= 0) yield return new ItemIndexRange(first, (uint)(last - first + 1));
    }
}
