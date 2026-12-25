using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using SectorSystem.Models;
using SectorSystem.Services;
using SectorSystem.ViewModels;
using SectorSystem.Views;
using Microsoft.UI.Xaml.Input;
using Windows.Foundation;

namespace SectorSystem;

public sealed partial class MainWindow
{
    private const double TabDragThreshold = 8;

    private void EnableTabReorder(TabViewItem item, TabTitleVisual header)
    {
        uint? pointerId = null;
        Point start = default;
        header.PointerPressed += (_, args) =>
        {
            var pointer = args.GetCurrentPoint(Tabs);
            if (pointerId.HasValue || !pointer.Properties.IsLeftButtonPressed ||
                !header.CapturePointer(args.Pointer)) return;
            pointerId = args.Pointer.PointerId;
            start = pointer.Position;
            Tabs.SelectedItem = item;
            item.Focus(FocusState.Pointer);
            args.Handled = true;
        };
        header.PointerMoved += (_, args) =>
        {
            if (pointerId == args.Pointer.PointerId)
                header.Opacity = Math.Abs(args.GetCurrentPoint(Tabs).Position.X - start.X) >= TabDragThreshold ? 0.65 : 1;
        };
        header.PointerReleased += (_, args) =>
        {
            if (pointerId != args.Pointer.PointerId) return;
            var end = args.GetCurrentPoint(Tabs).Position;
            pointerId = null;
            header.Opacity = 1;
            header.ReleasePointerCapture(args.Pointer);
            if (Math.Abs(end.X - start.X) >= TabDragThreshold)
                DropTabAt(item, end);
            args.Handled = true;
        };
        header.PointerCaptureLost += (_, _) =>
        {
            pointerId = null;
            header.Opacity = 1;
        };
    }

    private void DropTabAt(TabViewItem item, Point point)
    {
        int source = Tabs.TabItems.IndexOf(item);
        if (source < 0) return;
        for (int index = 0; index < Tabs.TabItems.Count; index++)
        {
            if (Tabs.TabItems[index] is not TabViewItem target || target.ActualWidth <= 0) continue;
            var bounds = target.TransformToVisual(Tabs)
                .TransformBounds(new Rect(0, 0, target.ActualWidth, target.ActualHeight));
            if (!bounds.Contains(point)) continue;
            if (index != source) MoveTab(item, index - source);
            return;
        }
    }

    private void SetTabActions(TabViewItem item, TabViewModel model)
    {
        var menu = new MenuFlyout();
        Add("New tab", AddTab);
        Add("Duplicate tab", async () =>
        {
            int index = Tabs.TabItems.IndexOf(item);
            if (index >= 0) await OpenTabAsync(model, index + 1);
        });
        Add("Rename tab", async () => await RenameTabAsync(item, model));
        var resetName = Add("Use folder name", () => model.CustomName = null);
        menu.Items.Add(new MenuFlyoutSeparator());
        var moveLeft = Add("Move tab left", () => MoveTab(item, -1));
        var moveRight = Add("Move tab right", () => MoveTab(item, 1));
        menu.Items.Add(new MenuFlyoutSeparator());
        Add("Close tab", () => CloseTab(item));
        var closeOthers = Add("Close other tabs", () => CloseNeighborTabs(item, rightOnly: false));
        var closeRight = Add("Close tabs to the right", () => CloseNeighborTabs(item, rightOnly: true));
        menu.Opening += (_, _) =>
        {
            int index = Tabs.TabItems.IndexOf(item);
            moveLeft.IsEnabled = index > 0;
            moveRight.IsEnabled = index >= 0 && index < Tabs.TabItems.Count - 1;
            closeOthers.IsEnabled = Tabs.TabItems.Count > 1;
            closeRight.IsEnabled = moveRight.IsEnabled;
            resetName.IsEnabled = model.CustomName is not null;
        };
        item.ContextFlyout = menu;
        if (item.Header is TabTitleVisual header) EnableTabReorder(item, header);

        MenuFlyoutItem Add(string text, Action action)
        {
            var command = new MenuFlyoutItem { Text = text };
            command.Click += (_, _) => action();
            menu.Items.Add(command);
            return command;
        }
    }

    private void MoveTab(TabViewItem item, int offset)
    {
        int index = Tabs.TabItems.IndexOf(item);
        int destination = index + offset;
        if (index < 0 || destination < 0 || destination >= Tabs.TabItems.Count || offset == 0) return;
        var selected = Tabs.SelectedItem;
        if (ReferenceEquals(item, selected))
        {
            // Keep the selected tab in the strip so its content and icon stay attached.
            int step = Math.Sign(offset);
            while (index != destination)
            {
                Relocate(index + step, index);
                index += step;
            }
        }
        else
        {
            Relocate(index, destination);
        }
        if (!ReferenceEquals(Tabs.SelectedItem, selected)) Tabs.SelectedItem = selected;

        void Relocate(int from, int to)
        {
            var tab = Tabs.TabItems[from];
            Tabs.TabItems.RemoveAt(from);
            Tabs.TabItems.Insert(to, tab);
            if (tab is TabViewItem { Header: TabTitleVisual title }) title.RefreshLocationIcon();
        }
    }

    private void CloseNeighborTabs(TabViewItem keep, bool rightOnly)
    {
        int index = Tabs.TabItems.IndexOf(keep);
        if (index < 0) return;
        var items = Tabs.TabItems.Skip(rightOnly ? index + 1 : 0).OfType<TabViewItem>()
            .Where(item => !ReferenceEquals(item, keep)).ToArray();
        if (!rightOnly) Tabs.SelectedItem = keep;
        foreach (var item in items.Reverse()) CloseTab(item);
    }

    private async Task RenameTabAsync(TabViewItem item, TabViewModel model)
    {
        var name = new TextBox { Header = "Tab name", PlaceholderText = model.Title, Text = model.CustomName ?? "" };
        var dialog = new ContentDialog
        {
            XamlRoot = Root.XamlRoot, Title = "Rename tab", Content = name,
            PrimaryButtonText = "Save", CloseButtonText = "Cancel", DefaultButton = ContentDialogButton.Primary
        };
        dialog.Opened += (_, _) => { name.Focus(FocusState.Programmatic); name.SelectAll(); };
        dialogOpen = true;
        try
        {
            if (await dialog.ShowAsync() == ContentDialogResult.Primary && Tabs.TabItems.Contains(item))
                model.CustomName = name.Text;
        }
        finally { dialogOpen = false; }
    }

    private async Task VerifyTabActionsAsync(TabViewItem initial, List<TabViewItem> created)
    {
        var sourceItem = created[0];
        var source = (TabViewModel)sourceItem.Tag;
        await Task.WhenAll(source.Left.NavigateAsync(AppContext.BaseDirectory), source.Right.NavigateAsync(FileSystemBrowser.ThisPc));
        source.DualPane = true;
        source.Activate(source.Right);
        source.Left.View = ItemView.Details;
        source.CustomName = "  Tab fixture  ";

        var duplicate = await OpenTabAsync(source, Tabs.TabItems.IndexOf(sourceItem) + 1);
        created.Add(duplicate);
        var copy = (TabViewModel)duplicate.Tag;
        Root.UpdateLayout();
        if (copy.Id == source.Id || ReferenceEquals(copy.Left, source.Left) || ReferenceEquals(copy.Right, source.Right) ||
            copy.Title != "Tab fixture" || !copy.DualPane || !ReferenceEquals(copy.ActivePane, copy.Right) ||
            copy.Left.Location != source.Left.Location || copy.Right.Location != source.Right.Location ||
            copy.Left.View != source.Left.View || copy.Left.CanGoBack ||
            duplicate.Header is not TabTitleVisual { LocationIcon.Path: FileSystemBrowser.ThisPc })
            throw new InvalidOperationException(
                $"Duplicate tab mismatch. Dual={copy.DualPane}, right active={ReferenceEquals(copy.ActivePane, copy.Right)}, " +
                $"title matches={copy.Title == source.Title}, left matches={copy.Left.Location == source.Left.Location}, " +
                $"right matches={copy.Right.Location == source.Right.Location}, view matches={copy.Left.View == source.Left.View}, " +
                $"history={copy.Left.CanGoBack}, expected icon={duplicate.Header is TabTitleVisual { LocationIcon.Path: FileSystemBrowser.ThisPc }}.");

        int index = Tabs.TabItems.IndexOf(duplicate);
        var content = duplicate.Content;
        var target = sourceItem.TransformToVisual(Tabs).TransformPoint(new Point(12, sourceItem.ActualHeight / 2));
        DropTabAt(duplicate, target);
        if (Tabs.TabItems.IndexOf(duplicate) != index - 1 || !ReferenceEquals(Tabs.SelectedItem, duplicate) ||
            !ReferenceEquals(duplicate.Content, content))
            throw new InvalidOperationException("Moving a tab must preserve its selection and pane controls.");

        copy.CustomName = null;
        if (copy.Title == source.Title || source.Title != "Tab fixture")
            throw new InvalidOperationException("Resetting a duplicate's name must leave its source unchanged.");

        CloseNeighborTabs(duplicate, rightOnly: true);
        if (!ReferenceEquals(Tabs.TabItems.Last(), duplicate) || !Tabs.TabItems.Contains(initial))
            throw new InvalidOperationException("Close tabs to the right removed the wrong tabs.");
        CloseNeighborTabs(initial, rightOnly: false);
        if (Tabs.TabItems.Count != 1 || !ReferenceEquals(Tabs.SelectedItem, initial))
            throw new InvalidOperationException("Close other tabs must keep its target selected.");

        var original = (TabViewModel)initial.Tag;
        var originalLocation = original.ActivePane.Location;
        var background = await OpenTabAsync(backgroundFolder: AppContext.BaseDirectory);
        created.Add(background);
        var backgroundModel = (TabViewModel)background.Tag;
        if (!ReferenceEquals(Tabs.SelectedItem, initial) || original.ActivePane.Location != originalLocation ||
            !Tabs.TabItems.Contains(background) || backgroundModel.Left.Location != Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory))
            throw new InvalidOperationException("Opening a folder in a background tab must preserve the selected tab and its location.");

        var unavailable = await OpenTabAsync(backgroundFolder: Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")));
        if (!ReferenceEquals(Tabs.SelectedItem, initial) || Tabs.TabItems.Contains(unavailable))
            throw new InvalidOperationException("An unavailable background folder must leave the selected tab and remove its failed tab.");

        var originalLeftPath = original.Left.Location;
        var originalRightPath = original.Right.Location;
        var originalRightView = original.Right.View;
        var originalDualPane = original.DualPane;
        var fixture = Directory.CreateTempSubdirectory("Sector-SearchLocation-");
        var nested = fixture.CreateSubdirectory("child");
        var path = Path.Combine(nested.FullName, "reveal.txt");
        File.WriteAllText(path, "");
        TabViewItem? revealed = null;
        try
        {
            original.DualPane = true;
            await original.Right.NavigateAsync(AppContext.BaseDirectory);
            original.Right.View = ItemView.Content;
            await original.Left.NavigateAsync(fixture.FullName);
            await original.Left.SearchAsync("reveal");
            var result = original.Left.SearchResults.Single();
            await OpenSearchResultLocationAsync(original, original.Left, result);
            revealed = (TabViewItem)Tabs.TabItems[^1];
            if (ReferenceEquals(revealed, initial))
            {
                revealed = null;
                throw new InvalidOperationException("Open file location did not create a background tab.");
            }
            if (!ReferenceEquals(Tabs.SelectedItem, initial) ||
                original.Left.SearchResults.Single() != result || !original.Left.IsSearchOpen)
                throw new InvalidOperationException("Opening a result location must retain the original search and active tab.");
            var destination = (TabViewModel)revealed.Tag;
            if (!destination.DualPane || destination.Left.Location != nested.FullName ||
                destination.Right.Location != original.Right.Location || destination.Right.View != ItemView.Content)
                throw new InvalidOperationException("Opening a left search result lost the other pane's folder or view.");
            Tabs.SelectedItem = revealed;
            await VerifyRevealAsync(paneViews[destination].Left);
            Tabs.SelectedItem = initial;
            CloseTab(revealed);
            revealed = null;

            await original.Right.NavigateAsync(fixture.FullName);
            await original.Right.SearchAsync("reveal");
            await OpenSearchResultLocationAsync(original, original.Right, original.Right.SearchResults.Single());
            revealed = (TabViewItem)Tabs.TabItems[^1];
            var rightResult = (TabViewModel)revealed.Tag;
            if (!rightResult.DualPane || rightResult.Right.Location != nested.FullName ||
                rightResult.Left.Location != original.Left.Location || rightResult.Left.View != original.Left.View ||
                rightResult.ActivePane != rightResult.Right || !original.Left.IsSearchOpen || !original.Right.IsSearchOpen)
                throw new InvalidOperationException("Opening a right search result lost pane state or the original searches.");
            Tabs.SelectedItem = revealed;
            await VerifyRevealAsync(paneViews[rightResult].Right);

            async Task VerifyRevealAsync(BrowserPane pane)
            {
                var listing = (ListViewBase)pane.FindName(pane.ViewModel.IsPhotoView ? "IconGrid" : "ItemsList");
                for (int attempt = 0; attempt < 40; attempt++)
                {
                    await Task.Delay(50);
                    if (listing.IsLoaded && listing.SelectedItem is FileEntry selected && selected.FullPath == path) return;
                }
                throw new InvalidOperationException("Selecting the background tab did not highlight the search result.");
            }
        }
        finally
        {
            Tabs.SelectedItem = initial;
            if (revealed is not null) CloseTab(revealed);
            original.DualPane = originalDualPane;
            await Task.WhenAll(original.Left.NavigateAsync(originalLeftPath), original.Right.NavigateAsync(originalRightPath));
            original.Right.View = originalRightView;
            File.Delete(path);
            nested.Delete();
            fixture.Delete();
        }
    }
}
