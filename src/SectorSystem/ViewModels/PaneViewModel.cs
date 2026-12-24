using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using SectorSystem.Models;
using SectorSystem.Services;
namespace SectorSystem.ViewModels;

public sealed partial class PaneViewModel : ObservableObject, IDisposable
{
    private readonly Func<string, CancellationToken, Task<IReadOnlyList<FileEntry>>> read;
    private readonly List<string> history = [];
    private int historyIndex = -1;
    private string location = "";
    private string message = "";
    private bool isBusy;
    private bool disposed;
    private long request;
    private CancellationTokenSource? pending;
    public Func<string,ItemView>? FolderView { get; set; }

    public PaneViewModel(Func<string, CancellationToken, Task<IReadOnlyList<FileEntry>>>? read = null)
        => this.read = read ?? ((path, token) => FileSystemBrowser.ReadAsync(path, token));

    public string Location
    {
        get => location;
        private set { if (Set(ref location, value)) { Notify(nameof(IsThisPc)); Notify(nameof(IsFileSystem)); Notify(nameof(CanSearch)); Notify(nameof(IsPhotoView)); Notify(nameof(IsDetailsView)); } }
    }
    public bool IsThisPc => Location == FileSystemBrowser.ThisPc;
    public bool IsFileSystem => !IsThisPc;
    private ItemView view = ItemView.LargeIcons;
    public ItemView View
    {
        get => view;
        set { if (!Enum.IsDefined(value)) throw new ArgumentException("Unsupported view."); if (Set(ref view, value)) { Notify(nameof(IsPhotoView)); Notify(nameof(IsDetailsView)); } }
    }
    private bool photoThumbnails = true;
    public bool PhotoThumbnails
    {
        get => photoThumbnails;
        set { if (Set(ref photoThumbnails, value)) { Notify(nameof(IsPhotoView)); Notify(nameof(IsDetailsView)); } }
    }
    public bool IsPhotoView => !IsSearchOpen && Location.Length > 0 && IsFileSystem && ViewMetrics.IsGrid(View);
    public bool IsDetailsView => !IsSearchOpen && Location.Length > 0 && IsFileSystem && !ViewMetrics.IsGrid(View);
    private readonly ListingCollection entries = new();
    private IReadOnlyList<FileEntry> listedEntries = [];
    public Func<string, ViewFilter>? SavedFilter { get; set; }
    public ViewFilter Filter { get; private set; } = ViewFilter.All;
    private int unfilteredCount;

    public void SetFilter(ViewFilter value)
    {
        if (disposed || IsThisPc || Location.Length == 0) return;
        value = value.Normalize();
        if (Filter == value) return;
        BeforeListingRefresh?.Invoke();
        Filter = value;
        RebuildVisibleEntries(false);
        if (IsSearchOpen && !IsSearchRunning && rawSearchResults.Count > 0) ApplyResultFilter();
        if (!IsBusy) Message = ListingMessage();
        AfterListingRefresh?.Invoke();
        Notify(nameof(Filter));
    }

    private bool showHiddenItems;
    private bool showProtectedSystemItems;
    private string sortKey = "Name";
    private bool sortDescending;

    public void SortEntries(string key, bool descending)
    {
        sortKey = key;
        sortDescending = descending;
        entries.ReplaceWith(OrderEntries(Entries));
    }

    public void SetItemVisibility(bool showHidden, bool showProtected)
    {
        if (showHiddenItems == showHidden && showProtectedSystemItems == showProtected) return;
        showHiddenItems = showHidden;
        showProtectedSystemItems = showProtected;
        if (Location.Length == 0 || IsThisPc) return;

        // Refilter the current folder without interrupting navigation in progress.
        RebuildVisibleEntries(false);
        if (!IsBusy) Message = ListingMessage();
        if (IsSearchOpen) _ = SearchAsync(SearchQuery, activeSearchOptions);
    }

    private bool IsVisible(FileEntry entry) =>
        FileSystemBrowser.IsVisible(entry.Attributes, showHiddenItems, showProtectedSystemItems);

    private void RebuildVisibleEntries(bool drives)
    {
        IEnumerable<FileEntry> visible = drives ? listedEntries : listedEntries.Where(IsVisible);
        if (!drives && Filter.Active)
        {
            var allowed = visible.ToArray();
            unfilteredCount = allowed.Length;
            visible = Filter.Apply(allowed);
        }
        var ordered = drives || (sortKey == "Name" && !sortDescending) ? visible : OrderEntries(visible);
        entries.ReplaceWith(ordered);
    }

    private string ListingMessage() => Filter.Active ? $"{Entries.Count:N0} of {unfilteredCount:N0} items" :
        Entries.Count > 0 ? $"{Entries.Count} items" :
        listedEntries.Count == 0 ? "This folder is empty." : "No visible items.";

    private IEnumerable<FileEntry> OrderEntries(IEnumerable<FileEntry> entries)
    {
        var groups = entries.OrderByDescending(entry => entry.IsDirectory);
        return sortKey switch
        {
            "Modified" => sortDescending ? groups.ThenByDescending(e => e.Modified) : groups.ThenBy(e => e.Modified),
            "Kind" => sortDescending ? groups.ThenByDescending(e => e.Kind, StringComparer.CurrentCultureIgnoreCase) : groups.ThenBy(e => e.Kind, StringComparer.CurrentCultureIgnoreCase),
            "Bytes" => sortDescending ? groups.ThenByDescending(e => e.Bytes) : groups.ThenBy(e => e.Bytes),
            _ => sortDescending ? groups.ThenByDescending(e => e.Name, StringComparer.CurrentCultureIgnoreCase) : groups.ThenBy(e => e.Name, StringComparer.CurrentCultureIgnoreCase)
        };
    }
    public string Message { get => message; private set => Set(ref message, value); }
    public bool IsBusy
    {
        get => isBusy;
        private set { if (Set(ref isBusy, value)) NotifyNavigation(); }
    }
    public bool CanGoBack => !IsBusy && !disposed && (IsSearchOpen || historyIndex > 0);
    public bool CanGoForward => !IsSearchOpen && !IsBusy && !disposed && historyIndex >= 0 && historyIndex < history.Count - 1;
    public bool CanGoUp => !IsBusy && !disposed && Location.Length > 0 && Location != FileSystemBrowser.ThisPc
        && Directory.GetParent(Location) is not null;
    public bool CanRefresh => !IsSearchRunning && !IsBusy && !disposed && Location.Length > 0;
    public string DisplayName => Location == FileSystemBrowser.ThisPc ? FileSystemBrowser.ThisPc :
        Location.Length == 0 ? "Files" :
        Path.GetFileName(Path.TrimEndingDirectorySeparator(Location)) is { Length: > 0 } name ? name : Location;
    public ObservableCollection<FileEntry> Entries => entries;
    internal event Action? BeforeListingRefresh;
    internal event Action? AfterListingRefresh;

    public Task NavigateAsync(string path) => NavigateCoreAsync(path, null, false);
    public Task BackAsync()
    {
        if (IsSearchOpen)
        {
            ExitSearch();
            return Task.CompletedTask;
        }
        return CanGoBack ? NavigateCoreAsync(history[historyIndex - 1], historyIndex - 1, false) : Task.CompletedTask;
    }
    public Task ForwardAsync() => CanGoForward ? NavigateCoreAsync(history[historyIndex + 1], historyIndex + 1, false) : Task.CompletedTask;
    public Task RefreshAsync() => !CanRefresh ? Task.CompletedTask :
        IsSearchOpen ? SearchAsync(SearchQuery, activeSearchOptions, refresh: true) : NavigateCoreAsync(Location, null, true);
    public Task UpAsync() => CanGoUp ? NavigateAsync(Directory.GetParent(Location)!.FullName) : Task.CompletedTask;

    private async Task NavigateCoreAsync(string path, int? targetIndex, bool refresh)
    {
        if (disposed) return;
        ExitSearch();
        var current = ++request;
        pending?.Cancel();
        var cancellation = new CancellationTokenSource();
        pending = cancellation;
        IsBusy = true;
        Message = "Loading...";
        try
        {
            if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("Enter a folder address.");
            var fullPath = path.Equals(FileSystemBrowser.ThisPc, StringComparison.OrdinalIgnoreCase)
                ? FileSystemBrowser.ThisPc : Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
            var entries = await read(fullPath, cancellation.Token);
            if (disposed || current != request) return;
            // Only successful, current navigation may alter history or the displayed listing.
            if (targetIndex is int index) historyIndex = index;
            else if (!refresh && !fullPath.Equals(Location, StringComparison.OrdinalIgnoreCase))
            {
                if (historyIndex + 1 < history.Count) history.RemoveRange(historyIndex + 1, history.Count - historyIndex - 1);
                history.Add(fullPath);
                historyIndex = history.Count - 1;
            }
            if (!fullPath.Equals(Location, StringComparison.OrdinalIgnoreCase))
            {
                Filter = fullPath == FileSystemBrowser.ThisPc ? ViewFilter.All : SavedFilter?.Invoke(fullPath) ?? ViewFilter.All;
                Notify(nameof(Filter));
            }
            listedEntries = entries;
            if (refresh) BeforeListingRefresh?.Invoke();
            RebuildVisibleEntries(fullPath == FileSystemBrowser.ThisPc);
            if (refresh) AfterListingRefresh?.Invoke();
            if(!refresh&&!fullPath.Equals(Location,StringComparison.OrdinalIgnoreCase)&&fullPath!=FileSystemBrowser.ThisPc&&FolderView is not null)View=FolderView(fullPath);
            Location = fullPath;
            Notify(nameof(DisplayName));
            Message = ListingMessage();
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException
            or System.Runtime.InteropServices.COMException)
        {
            if (!disposed && current == request) Message = NavigationErrors.Describe(path, ex);
        }
        finally
        {
            if (!disposed && current == request) { pending = null; IsBusy = false; NotifyNavigation(); }
            cancellation.Dispose();
        }
    }
    private void NotifyNavigation()
    {
        Notify(nameof(CanGoBack)); Notify(nameof(CanGoForward)); Notify(nameof(CanGoUp)); Notify(nameof(CanRefresh)); Notify(nameof(CanSearch));
    }
    private sealed class ListingCollection : ObservableCollection<FileEntry>
    {
        public void ReplaceWith(IEnumerable<FileEntry> source)
        {
            // Finish filtering and sorting before resetting the bound collection.
            var replacement = source.ToArray();
            CheckReentrancy();
            Items.Clear();
            foreach (var entry in replacement) Items.Add(entry);
            OnPropertyChanged(new PropertyChangedEventArgs(nameof(Count)));
            OnPropertyChanged(new PropertyChangedEventArgs("Item[]"));
            OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
        }
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true; request++;
        pending?.Cancel(); pending = null;
        ExitSearch();
        IsBusy = false; NotifyNavigation();
    }
}

public sealed class TabViewModel : ObservableObject, IDisposable
{
    private bool dualPane;
    private PaneViewModel activePane;
    private string? customName;
    public Guid Id { get; } = Guid.NewGuid();
    public PaneViewModel Left { get; }
    public PaneViewModel Right { get; }
    public TabViewModel(Func<string, CancellationToken, Task<IReadOnlyList<FileEntry>>>? read = null)
    {
        Left = new(read); Right = new(read); activePane = Left;
        Left.PropertyChanged += PaneChanged; Right.PropertyChanged += PaneChanged;
    }
    public string? CustomName
    {
        get => customName;
        set
        {
            if (Set(ref customName, string.IsNullOrWhiteSpace(value) ? null : value.Trim()))
                Notify(nameof(Title));
        }
    }

    public string Title => CustomName ?? (DualPane ? $"{Left.DisplayName} | {Right.DisplayName}" : Left.DisplayName);
    public string IconLocation => ActivePane.Location;
    public bool DualPane
    {
        get => dualPane;
        set
        {
            if (!Set(ref dualPane, value)) return;
            if (!value) Activate(Left);
            Notify(nameof(Title));
        }
    }
    public PaneViewModel ActivePane => activePane;
    public void Activate(PaneViewModel pane)
    {
        if (ReferenceEquals(pane, activePane)) return;
        if (!ReferenceEquals(pane, Left) && (!DualPane || !ReferenceEquals(pane, Right))) return;
        activePane = pane;
        Notify(nameof(ActivePane));
        Notify(nameof(IconLocation));
    }
    private void PaneChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(PaneViewModel.DisplayName)) Notify(nameof(Title));
        if (e.PropertyName == nameof(PaneViewModel.Location) && ReferenceEquals(sender, ActivePane))
            Notify(nameof(IconLocation));
    }
    public void Dispose()
    {
        Left.PropertyChanged -= PaneChanged; Right.PropertyChanged -= PaneChanged;
        Left.Dispose(); Right.Dispose();
    }
}
