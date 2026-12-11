using SectorSystem.Models;
using SectorSystem.Services;

namespace SectorSystem.ViewModels;

public sealed partial class PaneViewModel
{
    private readonly FolderSearchIndex searchIndex = new();
    private CancellationTokenSource? pendingSearch;
    private bool isSearchOpen;
    private bool isSearchRunning;
    private string searchStatus = "";
    private FolderSearchOptions activeSearchOptions = new();
    private IReadOnlyList<FileEntry> searchResults = [];

    public bool CanSearch => !disposed && !IsBusy && IsFileSystem && Location.Length > 0;
    public string SearchQuery { get; private set; } = "";
    public bool IsSearchOpen
    {
        get => isSearchOpen;
        private set
        {
            if (!Set(ref isSearchOpen, value)) return;
            Notify(nameof(IsPhotoView));
            Notify(nameof(IsDetailsView));
            NotifyNavigation();
        }
    }
    public bool IsSearchRunning
    {
        get => isSearchRunning;
        private set { if (Set(ref isSearchRunning, value)) Notify(nameof(CanRefresh)); }
    }
    public string SearchStatus { get => searchStatus; private set => Set(ref searchStatus, value); }
    public IReadOnlyList<FileEntry> SearchResults { get => searchResults; private set => Set(ref searchResults, value); }

    public Task SearchAsync(string query, FolderSearchOptions? options = null) =>
        SearchAsync(query, options, refresh: false);

    private async Task SearchAsync(string query, FolderSearchOptions? options, bool refresh)
    {
        query = query.Trim();
        options ??= new();
        if (!CanSearch || (query.Length == 0 && !options.HasItemFilter)) return;

        pendingSearch?.Cancel();
        using var cancellation = new CancellationTokenSource();
        pendingSearch = cancellation;
        var folder = Location;
        SearchQuery = query;
        activeSearchOptions = options;
        SearchResults = [];
        SearchStatus = options.IncludeSubfolders ? "Searching folder and subfolders…" : "Searching this folder…";
        IsSearchOpen = true;
        IsSearchRunning = true;
        try
        {
            var scope = new SearchScope(folder, showHiddenItems, showProtectedSystemItems, options.IncludeSubfolders);
            var found = await searchIndex.SearchAsync(scope, query, options, refresh, cancellation.Token);
            cancellation.Token.ThrowIfCancellationRequested();
            if (!ReferenceEquals(pendingSearch, cancellation)) return;
            SearchResults = found.Entries;
            var total = SearchResults.Count;
            SearchStatus = total == 0 ? "No matches." : $"{total:N0} {(total == 1 ? "match" : "matches")}.";
            if (found.SkippedFolders > 0)
                SearchStatus += $" Skipped {found.SkippedFolders:N0} linked, offline, or inaccessible {(found.SkippedFolders == 1 ? "folder" : "folders")}.";
        }
        catch (OperationCanceledException)
        {
            if (ReferenceEquals(pendingSearch, cancellation)) SearchStatus = "Search canceled.";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException
            or System.Runtime.InteropServices.COMException)
        {
            if (ReferenceEquals(pendingSearch, cancellation)) SearchStatus = NavigationErrors.Describe(folder, ex);
        }
        finally
        {
            if (ReferenceEquals(pendingSearch, cancellation))
            {
                pendingSearch = null;
                IsSearchRunning = false;
            }
        }
    }

    public void CancelSearch()
    {
        if (pendingSearch is not { } cancellation) return;
        pendingSearch = null;
        cancellation.Cancel();
        IsSearchRunning = false;
        SearchStatus = "Search canceled.";
    }

    public void ExitSearch()
    {
        if (!IsSearchOpen) return;
        CancelSearch();
        searchIndex.Clear();
        SearchQuery = "";
        activeSearchOptions = new();
        SearchResults = [];
        SearchStatus = "";
        IsSearchOpen = false;
    }
}
