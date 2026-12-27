using System.Globalization;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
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
        AddThumbnailChoice(items);
    }

    private void ChooseSearchView(ItemView view)
    {
        if (searchView == view) return;
        FinishMarquee();
        var previousList = SearchResultsView;
        var indices = ReadSelectedIndices(previousList);
        var selected = previousList.SelectedItem;
        searchView = view;
        var currentList = SearchResultsView;
        ApplySearchView();
        if (previousList != currentList)
        {
            previousList.SelectedItems.Clear();
            SetMarqueeSelection(currentList, indices);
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
        UpdateInspector();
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
            SearchModifiedFrom.Date = SearchModifiedThrough.Date = null;
            SearchMinimumSize.Text = SearchMaximumSize.Text = "";
            SearchSizeUnit.SelectedIndex = 1;
            SearchFilterError.Visibility = Visibility.Collapsed;
        }
    }

    private void SearchToggle_Click(object sender, RoutedEventArgs args) => FocusSearch();

    private async void StartSearch_Click(object sender, RoutedEventArgs args) =>
        await RunSearchAsync();

    private Task RunSearchAsync(bool fromFilters = false)
    {
        var kind = SearchKind.SelectedIndex switch
        {
            1 => SearchItemKind.Files,
            2 => SearchItemKind.Folders,
            _ => SearchItemKind.Any
        };
        var from = SearchModifiedFrom.Date is { } start ? DateOnly.FromDateTime(start.Date) : (DateOnly?)null;
        var through = SearchModifiedThrough.Date is { } end ? DateOnly.FromDateTime(end.Date) : (DateOnly?)null;
        if (from > through)
            return ShowSearchFilterError("The From date must be on or before the Through date.", fromFilters);

        long? minimum = null;
        long? maximum = null;
        if (kind != SearchItemKind.Folders)
        {
            long unit = SearchSizeUnit.SelectedIndex switch
            {
                0 => 1,
                2 => 1L << 20,
                3 => 1L << 30,
                _ => 1L << 10
            };
            if (!TryReadSize(SearchMinimumSize.Text, unit, minimum: true, out minimum) ||
                !TryReadSize(SearchMaximumSize.Text, unit, minimum: false, out maximum))
                return ShowSearchFilterError("Enter a file size from zero to the supported maximum, or leave it blank.", fromFilters);
            if (minimum > maximum)
                return ShowSearchFilterError("The minimum size must be at or below the maximum size.", fromFilters);
        }

        SearchFilterError.Visibility = Visibility.Collapsed;
        if (fromFilters) SearchFiltersFlyout.Hide();
        var options = new FolderSearchOptions(kind, SearchExtension.Text, SearchSubfolders.IsChecked == true,
            from, through, minimum, maximum);
        if (!options.HasItemFilter && string.IsNullOrWhiteSpace(SearchBox.Text) && ViewModel.IsSearchOpen)
        {
            ViewModel.ExitSearch();
            FocusSearch();
            return Task.CompletedTask;
        }
        return ViewModel.SearchAsync(SearchBox.Text, options);
    }

    private Task ShowSearchFilterError(string message, bool fromFilters)
    {
        SearchFilterError.Text = message;
        SearchFilterError.Visibility = Visibility.Visible;
        if (!fromFilters) SearchFiltersFlyout.ShowAt(SearchFiltersButton);
        return Task.CompletedTask;
    }

    private static bool TryReadSize(string text, long unit, bool minimum, out long? size)
    {
        size = null;
        if (string.IsNullOrWhiteSpace(text)) return true;
        if (!decimal.TryParse(text, NumberStyles.Number, CultureInfo.CurrentCulture, out var amount) ||
            amount < 0 || amount > long.MaxValue) return false;

        decimal bytes = amount * unit;
        if (bytes > long.MaxValue) return false;
        size = (long)(minimum ? decimal.Ceiling(bytes) : decimal.Floor(bytes));
        return true;
    }

    private async void ApplySearchFilters_Click(object sender, RoutedEventArgs args) =>
        await RunSearchAsync(fromFilters: true);

    private void ClearSearchDates_Click(object sender, RoutedEventArgs args) =>
        SearchModifiedFrom.Date = SearchModifiedThrough.Date = null;

    private void SearchKind_SelectionChanged(object sender, SelectionChangedEventArgs args)
    {
        if (SearchSizeFields is null || sender is not ComboBox kind) return;
        bool filesAllowed = kind.SelectedIndex != 2;
        SearchExtension.IsEnabled = filesAllowed;
        SearchMinimumSize.IsEnabled = SearchMaximumSize.IsEnabled = SearchSizeUnit.IsEnabled = filesAllowed;
        if (filesAllowed) return;
        SearchExtension.Text = "";
        SearchMinimumSize.Text = SearchMaximumSize.Text = "";
    }

    private void SearchResults_SelectionChanged(object sender, SelectionChangedEventArgs args)
    {
        if (updatingMarqueeSelection || !ReferenceEquals(sender, SearchResultsView)) return;
        SelectionSummaryChanged?.Invoke();
        UpdateSearchLocationButton();
        if (options.ShowPreviewPane || options.ShowMetadataPane) UpdateInspector();
    }

    private void UpdateSearchLocationButton() =>
        SearchLocationButton.IsEnabled = SearchResultsView.SelectedItems.Count == 1;

    private async void OpenSearchLocation_Click(object sender, RoutedEventArgs args) =>
        await OpenSelectedSearchLocationAsync();

    private Task OpenSelectedSearchLocationAsync() =>
        SearchResultsView.SelectedItems.Count == 1 && SearchResultsView.SelectedItem is FileEntry entry
            ? OpenSearchResultLocation?.Invoke(entry) ?? Task.CompletedTask
            : Task.CompletedTask;

    internal void RevealSearchEntry(string path)
    {
        // An explicitly requested hit should be visible in its new tab, even
        // when that folder has a saved filter. Leave the saved preference intact.
        if (ViewModel.Filter.Active && !ViewModel.Entries.Any(entry =>
                string.Equals(entry.FullPath, path, StringComparison.OrdinalIgnoreCase)))
            ViewModel.SetFilter(ViewFilter.All);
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
        if (marquee is not null) return;
        bool control = (Microsoft.UI.Input.InputKeyboardSource.GetKeyStateForCurrentThread(VirtualKey.Control) &
            Windows.UI.Core.CoreVirtualKeyStates.Down) != 0;
        if (args.Key == VirtualKey.Escape)
        {
            args.Handled = true;
            CloseSearchEditor();
        }
        else if (args.Key == VirtualKey.A && control)
        {
            args.Handled = true;
            SearchResultsView.SelectAll();
        }
        else if (args.Key == VirtualKey.Enter && control)
        {
            args.Handled = true;
            await OpenSelectedSearchLocationAsync();
        }
    }

    internal async Task VerifySearchAsync(Action scheduleRefresh)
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
                menu.Items.OfType<RadioMenuFlyoutItem>().Count() != Enum.GetValues<ItemView>().Length ||
                menu.Items.OfType<ToggleMenuFlyoutItem>().Single(i => i.Text == "Show thumbnails").IsChecked != ViewModel.PhotoThumbnails ||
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
                if (!AutomationProperties.GetFullDescription(row).Contains(nested.FullName, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException($"Search {view} omitted the accessible result location.");
                if (view == ItemView.Details)
                {
                    string type = selectedResult.Kind;
                    selectedResult.TypeLabel.Text = "Stale search association";
                    await Task.Delay(50);
                    if (!Find<TextBlock>(row).Any(text => text.Text == selectedResult.Kind))
                        throw new InvalidOperationException("Search Type did not observe the association.");
                    scheduleRefresh();
                    var deadline = DateTime.UtcNow.AddSeconds(5);
                    while (selectedResult.Kind != type && DateTime.UtcNow < deadline) await Task.Delay(50);
                    if (!Find<TextBlock>(row).Any(text => text.Text == type) ||
                        !ReferenceEquals(list.SelectedItem, selectedResult) || !ReferenceEquals(list.ContainerFromIndex(0), row))
                        throw new InvalidOperationException("Refreshing Type replaced the selected search result or left stale text.");
                }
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

            SearchResultsView.SelectAll();
            foreach (var layout in new[] { ItemView.List, ItemView.Details, ItemView.Content })
            {
                ChooseSearchView(layout);
                if (ContextItems(SearchResultsView, ViewModel.SearchResults[1]).Length != 2 ||
                    !SearchResultsView.CanDragItems || SearchLocationButton.IsEnabled ||
                    !Selection.Select(item => item.FullPath).ToHashSet().SetEquals([expected, added]))
                    throw new InvalidOperationException($"Search lost the multi-selection or drag support in {layout}.");
            }
            ViewModel.SetFilter(new(FileGroup.Documents));
            if (Selection.Length != 2 || !Summary.StartsWith("2 of 2 matches", StringComparison.Ordinal))
                throw new InvalidOperationException("View filtering did not preserve the selected search hits.");
            ViewModel.SetFilter(ViewFilter.All);
            var package = new Windows.ApplicationModel.DataTransfer.DataPackage();
            DragDropSupport.Configure(package, Selection.Select(entry => entry.FullPath).ToArray());
            var dragged = await package.GetView().GetStorageItemsAsync();
            if (!dragged.Select(item => item.Path).ToHashSet().SetEquals([expected, added]))
                throw new InvalidOperationException("Search drag data did not include both selected files.");

            var day = new DateTime(2024, 6, 3, 12, 0, 0, DateTimeKind.Local);
            File.WriteAllBytes(expected, new byte[2048]);
            File.SetLastWriteTime(expected, day);
            File.SetLastWriteTime(added, day.AddDays(-1));
            SearchFiltersFlyout.ShowAt(SearchFiltersButton);
            await Task.Delay(100);
            SearchModifiedFrom.Date = day;
            SearchModifiedThrough.Date = day;
            SearchMinimumSize.Text = "2";
            SearchMaximumSize.Text = "2";
            await RunSearchAsync(fromFilters: true);
            if (SearchFilterError.Visibility == Visibility.Visible || ViewModel.SearchResults.Single().FullPath != expected)
                throw new InvalidOperationException("Search did not apply the modified date and file size from the filter menu.");

            var applied = ViewModel.SearchResults;
            SearchMinimumSize.Text = "3";
            await RunSearchAsync(fromFilters: true);
            if (SearchFilterError.Visibility != Visibility.Visible || !ReferenceEquals(ViewModel.SearchResults, applied))
                throw new InvalidOperationException("Invalid size bounds changed the applied search.");
            SearchMinimumSize.Text = "2";
            SearchModifiedFrom.Date = day.AddDays(1);
            await RunSearchAsync(fromFilters: true);
            if (SearchFilterError.Visibility != Visibility.Visible || !ReferenceEquals(ViewModel.SearchResults, applied))
                throw new InvalidOperationException("Invalid date bounds changed the applied search.");

            var secondMatch = Path.Combine(nested.FullName, "nested-same-day.txt");
            File.WriteAllBytes(secondMatch, new byte[2048]);
            File.SetLastWriteTime(secondMatch, day.Date.AddHours(23));
            await ViewModel.RefreshAsync();
            if (!ViewModel.SearchResults.Select(item => item.FullPath).ToHashSet().SetEquals([expected, secondMatch]))
                throw new InvalidOperationException("Refresh used draft filters instead of the applied date and size bounds.");

            SearchKind.SelectedIndex = 2;
            if (SearchMinimumSize.IsEnabled || SearchMaximumSize.IsEnabled || SearchSizeUnit.IsEnabled ||
                SearchMinimumSize.Text.Length != 0 || SearchMaximumSize.Text.Length != 0)
                throw new InvalidOperationException("The Folders filter must disable and clear the file-size inputs.");
            ClearSearchDates_Click(this, new RoutedEventArgs());
            if (SearchModifiedFrom.Date.HasValue || SearchModifiedThrough.Date.HasValue)
                throw new InvalidOperationException("Clear dates did not clear both calendar bounds.");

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
