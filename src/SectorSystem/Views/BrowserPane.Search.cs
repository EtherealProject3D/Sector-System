using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using SectorSystem.Models;
using Windows.System;

namespace SectorSystem.Views;

public sealed partial class BrowserPane
{
    internal event Func<FileEntry, Task>? OpenSearchResultLocation;
    private FileEntry? pendingSearchReveal;
    private ItemView searchView = ItemView.Details;
    private ListViewBase SearchResultsView => ViewMetrics.IsGrid(searchView) ? SearchResultGrid : SearchResultList;

    private void InitializeSearchViews()
    {
        var menu = new MenuFlyout();
        menu.Opening += (_, _) => PopulateSearchViewChoices(menu.Items);
        SearchViewButton.Flyout = menu;
    }

    private void PopulateSearchViewChoices(IList<MenuFlyoutItemBase> items)
    {
        items.Clear();
        AddLayoutChoices(items, searchView, ChooseSearchView);
    }

    private void ChooseSearchView(ItemView view)
    {
        if (searchView == view) return;
        var previousList = SearchResultsView;
        var selected = previousList.SelectedItem;
        searchView = view;
        var currentList = SearchResultsView;
        ApplySearchView();
        if (previousList != currentList)
        {
            previousList.SelectedItem = null;
            currentList.SelectedItem = selected;
        }
        if (selected is not null) currentList.ScrollIntoView(selected);
        UpdateSearchLocationButton();
    }

    private void ApplySearchView()
    {
        if (ViewMetrics.IsGrid(searchView))
            ApplyIconView(SearchResultGrid, searchView);
        else
        {
            var details = searchView == ItemView.Details;
            SearchResultList.ItemTemplate = details
                ? (DataTemplate)Resources["SearchDetailsRow"]
                : ContentRowTemplate(showLocation: true);
            SearchResultList.HeaderTemplate = details ? (DataTemplate)Resources["SearchDetailsHeader"] : null;
            SearchResultList.Header = details ? "Search result columns" : null;
            SearchResultList.ItemContainerStyle = details ? detailsRowStyle : contentRowStyle;
        }
        UpdateSearchViewVisibility();
    }

    private void UpdateSearchViewVisibility()
    {
        var visible = ViewModel.IsSearchOpen;
        var showGrid = ViewMetrics.IsGrid(searchView);
        SearchResultList.Visibility = visible && !showGrid ? Visibility.Visible : Visibility.Collapsed;
        SearchResultGrid.Visibility = visible && showGrid ? Visibility.Visible : Visibility.Collapsed;
    }

    internal void FocusSearch()
    {
        if (!ViewModel.CanSearch) return;
        ShowSearchEditor(true);
        SearchBox.Focus(FocusState.Programmatic);
        SearchBox.SelectAll();
    }

    private void ShowSearchEditor(bool visible)
    {
        SearchToolbar.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
        CommandToolbar.Visibility = visible ? Visibility.Collapsed : Visibility.Visible;
        UpdateSearchViewVisibility();
        if (!visible)
        {
            SearchBox.Text = "";
            SearchKind.SelectedIndex = 0;
            SearchExtension.Text = "";
            SearchSubfolders.IsChecked = true;
        }
    }

    private void SearchToggle_Click(object sender, RoutedEventArgs args) => FocusSearch();

    private async void StartSearch_Click(object sender, RoutedEventArgs args) =>
        await RunSearchAsync();

    private Task RunSearchAsync()
    {
        var kind = SearchKind.SelectedIndex switch
        {
            1 => SearchItemKind.Files,
            2 => SearchItemKind.Folders,
            _ => SearchItemKind.Any
        };
        return ViewModel.SearchAsync(SearchBox.Text,
            new FolderSearchOptions(kind, SearchExtension.Text, SearchSubfolders.IsChecked == true));
    }

    private async void ApplySearchFilters_Click(object sender, RoutedEventArgs args)
    {
        SearchFiltersFlyout.Hide();
        await RunSearchAsync();
    }

    private void SearchKind_SelectionChanged(object sender, SelectionChangedEventArgs args)
    {
        if (SearchExtension is null || sender is not ComboBox kind) return;
        SearchExtension.IsEnabled = kind.SelectedIndex != 2;
        if (!SearchExtension.IsEnabled) SearchExtension.Text = "";
    }

    private void SearchResults_SelectionChanged(object sender, SelectionChangedEventArgs args)
    {
        if (ReferenceEquals(sender, SearchResultsView)) UpdateSearchLocationButton();
    }

    private void UpdateSearchLocationButton() =>
        SearchLocationButton.IsEnabled = SearchResultsView.SelectedItem is FileEntry;

    private async void OpenSearchLocation_Click(object sender, RoutedEventArgs args) =>
        await OpenSelectedSearchLocationAsync();

    private Task OpenSelectedSearchLocationAsync() =>
        SearchResultsView.SelectedItem is FileEntry entry
            ? OpenSearchResultLocation?.Invoke(entry) ?? Task.CompletedTask
            : Task.CompletedTask;

    internal void RevealSearchEntry(string path)
    {
        pendingSearchReveal = ViewModel.Entries.FirstOrDefault(entry =>
            string.Equals(entry.FullPath, path, StringComparison.OrdinalIgnoreCase));
        if (pendingSearchReveal is null)
        {
            OperationMessage?.Invoke("The item is no longer visible in its folder.");
            return;
        }
        TryRevealSearchEntry();
    }

    private void TryRevealSearchEntry()
    {
        if (pendingSearchReveal is not { } entry) return;
        var list = ActiveList;
        if (!list.IsLoaded || !list.Items.Contains(entry)) return;
        pendingSearchReveal = null;
        list.SelectedItem = entry;
        list.ScrollIntoView(entry);
    }

    private void StopSearch_Click(object sender, RoutedEventArgs args)
    {
        ViewModel.CancelSearch();
        SearchBox.Focus(FocusState.Programmatic);
    }

    private void CloseSearch_Click(object sender, RoutedEventArgs args) => CloseSearchEditor();

    private void CloseSearchEditor()
    {
        ViewModel.ExitSearch();
        ShowSearchEditor(false);
        SearchToggle.Focus(FocusState.Programmatic);
    }

    private async void SearchResults_KeyDown(object sender, KeyRoutedEventArgs args)
    {
        if (args.Key == VirtualKey.Escape)
        {
            args.Handled = true;
            CloseSearchEditor();
        }
        else if (args.Key == VirtualKey.Enter &&
            (Microsoft.UI.Input.InputKeyboardSource.GetKeyStateForCurrentThread(VirtualKey.Control) &
                Windows.UI.Core.CoreVirtualKeyStates.Down) != 0)
        {
            args.Handled = true;
            await OpenSelectedSearchLocationAsync();
        }
    }

    internal async Task VerifySearchAsync()
    {
        var original = ViewModel.Location;
        var originalView = searchView;
        var fixture = Directory.CreateTempSubdirectory("Sector-Search-");
        var nested = fixture.CreateSubdirectory("Subfolder");
        var expected = Path.Combine(nested.FullName, "nested.txt");
        File.WriteAllText(expected, "");
        try
        {
            await ViewModel.NavigateAsync(fixture.FullName);
            var folderView = ViewModel.View;
            FocusSearch();
            SearchBox.Text = "NeStEd";
            await RunSearchAsync();
            UpdateLayout();

            ChooseSearchView(ItemView.Details);
            if (SearchToolbar.Visibility != Visibility.Visible || CommandToolbar.Visibility != Visibility.Collapsed ||
                SearchResultList.Visibility != Visibility.Visible || SearchResultList.Items.Count != 1 ||
                SearchResultList.Items[0] is not SectorSystem.Models.FileEntry result || result.FullPath != expected ||
                ViewModel.Location != fixture.FullName || !ViewModel.CanGoBack)
                throw new InvalidOperationException("Search did not show the nested match in the current pane.");

            SearchKind.SelectedIndex = 1;
            SearchExtension.Text = ".txt";
            SearchSubfolders.IsChecked = false;
            await RunSearchAsync();
            if (ViewModel.SearchResults.Count != 0)
                throw new InvalidOperationException("The folder-only scope should skip nested matches.");
            SearchSubfolders.IsChecked = true;
            await RunSearchAsync();
            UpdateLayout();
            var results = ViewModel.SearchResults;
            var selectedResult = results.Single();
            SearchResultList.SelectedItem = selectedResult;
            if (!SearchLocationButton.IsEnabled || ViewModel.SearchResults[0].FullPath != expected)
                throw new InvalidOperationException("The filtered result should offer its file-location action.");

            var menu = new MenuFlyout();
            PopulateSearchViewChoices(menu.Items);
            if (SearchViewButton.Flyout is not MenuFlyout ||
                menu.Items.Count != Enum.GetValues<ItemView>().Length ||
                menu.Items.OfType<RadioMenuFlyoutItem>().Single(item => item.IsChecked).Text != "Details")
                throw new InvalidOperationException("Search does not offer all folder layouts from its own View menu.");

            foreach (var view in Enum.GetValues<ItemView>())
            {
                ChooseSearchView(view);
                var list = SearchResultsView;
                list.ScrollIntoView(ViewModel.SearchResults[0]);
                await Task.Delay(80);
                UpdateLayout();
                if (list.Visibility != Visibility.Visible || list.ContainerFromIndex(0) is not FrameworkElement row ||
                    !SearchLocationButton.IsEnabled || !ReferenceEquals(list.SelectedItem, selectedResult) ||
                    !ReferenceEquals(ViewModel.SearchResults, results) || ViewModel.SearchQuery != "NeStEd" || ViewModel.View != folderView)
                    throw new InvalidOperationException($"Search view {view} did not render and preserve the result and folder view.");
                if (view == ItemView.List &&
                    (SearchResultGrid.ItemsPanelRoot is not ItemsWrapGrid { Orientation: Orientation.Vertical, CacheLength: 0 } ||
                     ScrollViewer.GetHorizontalScrollMode(SearchResultGrid) != ScrollMode.Auto))
                    throw new InvalidOperationException("Search List did not use the horizontal, viewport-only layout.");
                if (view == ItemView.Details &&
                    (!Find<TextBlock>(list).Any(text => text.Text == "Location") ||
                     !Find<TextBlock>(row).Any(text => text.Text == nested.FullName)))
                    throw new InvalidOperationException("Search Details did not display the Location column and the containing folder.");
            }

            var added = Path.Combine(nested.FullName, "nested-added.txt");
            File.WriteAllText(added, "");
            await ViewModel.RefreshAsync();
            if (searchView != ItemView.Content || ViewModel.SearchQuery != "NeStEd" ||
                !ViewModel.SearchResults.Select(item => item.FullPath).ToHashSet().SetEquals([expected, added]))
                throw new InvalidOperationException("Refresh did not rescan the folder using the current search and layout.");

            var pending = ViewModel.SearchAsync("nested");
            if (ViewModel.IsSearchRunning)
            {
                ViewModel.CancelSearch();
                if (ViewModel.IsSearchRunning || ViewModel.SearchStatus != "Search canceled.")
                    throw new InvalidOperationException("Stop did not clear the running search immediately.");
                await pending;
                if (ViewModel.SearchResults.Count != 0)
                    throw new InvalidOperationException("A canceled search still published results.");
            }

            await ViewModel.BackAsync();
            if (SearchResultsView.Visibility != Visibility.Collapsed || CommandToolbar.Visibility != Visibility.Visible ||
                ViewModel.Location != fixture.FullName || ViewModel.Entries.Count != 1)
                throw new InvalidOperationException("Back did not restore the folder after search.");
        }
        finally
        {
            await ViewModel.NavigateAsync(original);
            ChooseSearchView(originalView);
            fixture.Delete(recursive: true);
        }
    }

    private async void SearchBox_KeyDown(object sender, KeyRoutedEventArgs args)
    {
        if (args.Key == VirtualKey.Escape)
        {
            args.Handled = true;
            CloseSearchEditor();
        }
        else if (args.Key == VirtualKey.Enter)
        {
            args.Handled = true;
            await RunSearchAsync();
        }
    }
}
