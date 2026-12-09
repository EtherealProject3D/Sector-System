using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace SectorSystem.Views;

public sealed partial class BrowserPane
{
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
        if (!visible) SearchBox.Text = "";
    }

    private void SearchToggle_Click(object sender, RoutedEventArgs args) => FocusSearch();

    private async void StartSearch_Click(object sender, RoutedEventArgs args) =>
        await ViewModel.SearchAsync(SearchBox.Text);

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

    private void SearchResults_KeyDown(object sender, KeyRoutedEventArgs args)
    {
        if (args.Key != VirtualKey.Escape) return;
        args.Handled = true;
        CloseSearchEditor();
    }

    internal async Task VerifySearchAsync()
    {
        var original = ViewModel.Location;
        var fixture = Directory.CreateTempSubdirectory("Sector-Search-");
        var nested = fixture.CreateSubdirectory("Subfolder");
        var expected = Path.Combine(nested.FullName, "nested.txt");
        File.WriteAllText(expected, "");
        try
        {
            await ViewModel.NavigateAsync(fixture.FullName);
            FocusSearch();
            SearchBox.Text = "NeStEd";
            await ViewModel.SearchAsync(SearchBox.Text);
            UpdateLayout();

            if (SearchToolbar.Visibility != Visibility.Visible || CommandToolbar.Visibility != Visibility.Collapsed ||
                SearchResultList.Visibility != Visibility.Visible || SearchResultList.Items.Count != 1 ||
                SearchResultList.Items[0] is not SectorSystem.Models.FileEntry result || result.FullPath != expected ||
                ViewModel.Location != fixture.FullName || !ViewModel.CanGoBack)
                throw new InvalidOperationException("Search did not show the nested match in the current pane.");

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
            if (SearchResultList.Visibility != Visibility.Collapsed || CommandToolbar.Visibility != Visibility.Visible ||
                ViewModel.Location != fixture.FullName || ViewModel.Entries.Count != 1)
                throw new InvalidOperationException("Back did not restore the folder after search.");
        }
        finally
        {
            await ViewModel.NavigateAsync(original);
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
            await ViewModel.SearchAsync(SearchBox.Text);
        }
    }
}
