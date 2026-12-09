using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using SectorSystem.Models;
using SectorSystem.Services;
using SectorSystem.ViewModels;

namespace SectorSystem;

public sealed partial class MainWindow
{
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
        if (index < 0 || destination < 0 || destination >= Tabs.TabItems.Count) return;
        var selected = Tabs.SelectedItem;
        Tabs.TabItems.RemoveAt(index);
        Tabs.TabItems.Insert(destination, item);
        Tabs.SelectedItem = selected;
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
            duplicate.Header is not TabTitleVisual { LocationIcon.Path: FileSystemBrowser.ThisPc } ||
            !Tabs.CanDragTabs || !Tabs.CanReorderTabs || !Tabs.AllowDropTabs)
            throw new InvalidOperationException("The duplicated tab did not preserve its independent pane state, title, and icon.");

        int index = Tabs.TabItems.IndexOf(duplicate);
        var content = duplicate.Content;
        MoveTab(duplicate, -1);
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
    }
}
