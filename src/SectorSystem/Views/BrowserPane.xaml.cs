using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using SectorSystem.Models;
using SectorSystem.Services;
using SectorSystem.ViewModels;
using Windows.System;
namespace SectorSystem.Views;
public sealed partial class BrowserPane : UserControl
{
    public PaneViewModel ViewModel { get; }
    internal bool HasBenchmarkItem => ViewModel.Entries.Count > 0 && ActiveList.Visibility == Visibility.Visible &&
        ActiveList.ContainerFromIndex(0) is SelectorItem { ActualWidth: > 0, ActualHeight: > 0 } tile &&
        ReferenceEquals(tile.Content, ViewModel.Entries[0]);
    private readonly nint owner;
    private readonly Action<ItemView>? rememberView;
    private readonly Action<bool>? modal;
    private bool descending;
    private string sort="Name";
    private ItemView? appliedView;
    public BrowserPane(PaneViewModel model,nint owner=0,Action<ItemView>? rememberView=null,Action<bool>? modal=null)
    {
        InitializeComponent(); ViewModel=model;DataContext=model;this.owner=owner;this.rememberView=rememberView;this.modal=modal;
        InitializeFileControls();
        InitializeSearchViews();
        InitializeViewFilters();
        InitializeMarquee();
        DialogAccent.Apply(SearchBox);
        foreach (var list in new ListViewBase[] { ItemsList, IconGrid, DriveGrid, ClassicDriveList, SearchResultList, SearchResultGrid })
            list.AddHandler(UIElement.PointerPressedEvent, new PointerEventHandler(Items_PointerPressed), true);
        InitializeItemAppearance();
        PaneLayout.SizeChanged += (_, _) => SizeInspector();
        RefreshOptions();
        IconGrid.LayoutUpdated += (_, _) =>
        {
            if (IconGrid.Visibility == Visibility.Visible) SizeIconPanel();
        };
        SearchResultGrid.LayoutUpdated += (_, _) =>
        {
            if (SearchResultGrid.Visibility == Visibility.Visible) SizeIconPanel(SearchResultGrid, searchView);
        };
        IconGrid.Loaded += (_, _) => TryRevealSearchEntry();
        ItemsList.Loaded += (_, _) => TryRevealSearchEntry();
        model.PropertyChanged+=ModelChanged;
        Unloaded+=(_,_)=>model.PropertyChanged-=ModelChanged;
        Loaded+=(_,_)=>{model.PropertyChanged-=ModelChanged;model.PropertyChanged+=ModelChanged;UpdateFilterIndicator();ApplyView();UpdateDriveLayout();UpdateBreadcrumbs();UpdateFileControls();};
    }
    internal void SetActivePane(bool active)
    {
        var visibility = active ? Visibility.Visible : Visibility.Collapsed;
        if (ActivePaneAccent.Visibility == visibility) return;
        ActivePaneAccent.Visibility = visibility;
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetItemStatus(this, active ? "Active pane" : "");
    }

    public void VerifyTemplates()
    {
        var previous = ViewModel.View;
        try
        {
            foreach (var mode in Enum.GetValues<ItemView>())
            {
                ViewModel.View = mode;
                ApplyView(checkTemplate: true);
            }
        }
        finally
        {
            ViewModel.View = previous;
            ApplyView(checkTemplate: true);
        }
    }
    internal async Task VerifyDensityAsync()
    {
        var originalDensity = options.Density;
        var originalView = ViewModel.View;
        var originalWidth = MaxWidth;
        try
        {
            MaxWidth = 400;
            foreach (var preset in Enum.GetValues<InterfaceDensity>())
            {
                options.Density = preset;
                RefreshOptions();
                var spacing = Spacing;
                foreach (var view in new[] { ItemView.SmallIcons, ItemView.List, ItemView.Details })
                {
                    ViewModel.View = view;
                    var list = ActiveList;
                    list.ScrollIntoView(ViewModel.Entries[0]);
                    await Task.Delay(90);
                    list.UpdateLayout();
                    var row = list.ContainerFromIndex(0) as FrameworkElement;
                    var presenter = row is null ? null : Find<ContentPresenter>(row).FirstOrDefault();
                    // A GridView item is inset by its native container margin inside the tile.
                    var applied = view == ItemView.Details ? row?.MinHeight :
                        (IconGrid.ItemsPanelRoot as ItemsWrapGrid)?.ItemHeight;
                    var expected = view == ItemView.Details ? spacing.RowHeight : spacing.ListTileHeight;
                    if (row is null || applied != expected || presenter is null ||
                        presenter.DesiredSize.Height > row.ActualHeight + 0.5)
                        throw new InvalidOperationException($"Row layout for {preset} {view}: height={row?.ActualHeight}, spacing={applied}, expected={expected}, content={presenter?.DesiredSize.Height}.");
                }

                UpdateLayout();
                if (NavigationToolbar.ActualHeight + 0.5 < spacing.NavigationHeight ||
                    CommandToolbar.ActualHeight + 0.5 < spacing.CommandHeight ||
                    NavigationButtons.Children.OfType<Button>().Any(button => button.ActualHeight + 0.5 < spacing.NavigationButtonSize))
                    throw new InvalidOperationException($"Toolbar layout did not apply {preset} spacing.");
            }
        }
        finally
        {
            MaxWidth = originalWidth;
            options.Density = originalDensity;
            ViewModel.View = originalView;
            RefreshOptions();
        }
    }

    private static IEnumerable<T> Find<T>(DependencyObject root) where T:DependencyObject
    {
        for(var i=0;i<VisualTreeHelper.GetChildrenCount(root);i++){var child=VisualTreeHelper.GetChild(root,i);if(child is T value)yield return value;foreach(var nested in Find<T>(child))yield return nested;}
    }
    private void ModelChanged(object? sender,System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(PaneViewModel.IsSearchOpen) or nameof(PaneViewModel.SearchResults) or nameof(PaneViewModel.View) or nameof(PaneViewModel.Location))
            FinishMarquee();

        if (e.PropertyName == nameof(PaneViewModel.IsSearchOpen))
        {
            ShowSearchEditor(ViewModel.IsSearchOpen);
            UpdateFileControls();
        }
        if (e.PropertyName == nameof(PaneViewModel.Filter))
        {
            UpdateFilterIndicator();
            UpdateSearchLocationButton();
            UpdateFileControls();
        }
        if (e.PropertyName == nameof(PaneViewModel.SearchStatus)) SummaryChanged?.Invoke();
        if (e.PropertyName == nameof(PaneViewModel.View))
        {
            DiagnosticLog.Capture("view-change", $"view={ViewModel.View}; items={ViewModel.Entries.Count}");
            ApplyView();
        }
        if (e.PropertyName == nameof(PaneViewModel.Location))
        {
            pendingSearchReveal = null;
            ApplyView();
            ShowSearchEditor(false);
            UpdateDriveLayout();
            UpdateBreadcrumbs();
        }
        if (e.PropertyName is nameof(PaneViewModel.View) or nameof(PaneViewModel.Location) or nameof(PaneViewModel.Message) or nameof(PaneViewModel.CanRefresh))
            UpdateFileControls();
    }
    private void SizeIconPanel() => SizeIconPanel(IconGrid, ViewModel.View);

    private void SizeIconPanel(GridView grid, ItemView mode)
    {
        if(grid.ItemsPanelRoot is not ItemsWrapGrid panel)return;
        var size=ViewMetrics.IconSize(mode);var compact=mode is ItemView.SmallIcons or ItemView.List;
        var orientation=mode==ItemView.List?Orientation.Vertical:Orientation.Horizontal;
        double width=compact?240:mode==ItemView.Tiles?288:size+40;
        double height=compact?Spacing.ListTileHeight:mode==ItemView.Tiles?88:size+64;
        // Bound List realization to the viewport. Restore the native buffer when the shared panel changes views.
        if (mode == ItemView.List)
        {
            if (panel.CacheLength != 0) panel.CacheLength = 0;
        }
        else if (panel.ReadLocalValue(ItemsWrapGrid.CacheLengthProperty) != DependencyProperty.UnsetValue)
        {
            panel.ClearValue(ItemsWrapGrid.CacheLengthProperty);
        }
        if(panel.Orientation!=orientation)panel.Orientation=orientation;
        if(panel.ItemWidth!=width)panel.ItemWidth=width;
        if(panel.ItemHeight!=height)panel.ItemHeight=height;
    }
    private void ApplyView(bool checkTemplate = false)
    {
        if (!checkTemplate && (!IsLoaded || ViewModel.Location.Length == 0 || ViewModel.IsThisPc)) return;
        if(appliedView==ViewModel.View){SizeIconPanel();return;}
        appliedView=ViewModel.View;
        var mode = ViewModel.View;
        if (ViewMetrics.IsGrid(mode)) ApplyIconView(IconGrid, mode);
        ItemsList.ItemTemplate = mode == ItemView.Content ? ContentRowTemplate() : (DataTemplate)Resources["DetailsRowTemplate"];
        ApplyRowStyle();
        ItemsList.Header = null;
        if (mode == ItemView.Details) BuildDetailsHeader();
    }

    private void ApplyIconView(GridView grid, ItemView mode)
    {
        var size=ViewMetrics.IconSize(mode);var compact=mode is ItemView.SmallIcons or ItemView.List;var tiles=mode==ItemView.Tiles;
        string name="<TextBlock AutomationProperties.AccessibilityView='Raw' Foreground='{ThemeResource SectorTextBrush}' Text='{Binding Name}' TextTrimming='CharacterEllipsis' ToolTipService.ToolTip='{Binding Name}'";
        string icon=$"<local:ShellIcon Path='{{Binding FullPath}}' IsDirectory='{{Binding IsDirectory}}' Opacity='{{Binding IconOpacity, FallbackValue=1}}' PreviewPhotos='True' FallbackGlyph='{{Binding IconGlyph}}' Width='{size}' Height='{size}' VerticalAlignment='Center'/>";
        const string twoLines = " TextWrapping='WrapWholeWords' MaxLines='2' LineHeight='18' LineStackingStrategy='BlockLineHeight' VerticalAlignment='Top'";
        const string trim = " TextTrimming='CharacterEllipsis'";
        string body;
        if (compact)
        {
            body = $"<StackPanel Orientation='Horizontal' Spacing='8' Width='220'>{icon}{name} Width='188' VerticalAlignment='Center'/></StackPanel>";
        }
        else if (tiles)
        {
            body = $"<Grid Width='260' ColumnSpacing='10'><Grid.ColumnDefinitions><ColumnDefinition Width='{size}'/><ColumnDefinition Width='*'/></Grid.ColumnDefinitions>" +
                   $"{icon}<Grid Grid.Column='1' VerticalAlignment='Center'><Grid.RowDefinitions><RowDefinition Height='36'/><RowDefinition Height='18'/><RowDefinition Height='18'/></Grid.RowDefinitions>" +
                   $"{name}{twoLines}/><TextBlock AutomationProperties.AccessibilityView='Raw' Grid.Row='1' Text='{{Binding TypeLabel.Text}}' Opacity='0.7'{trim}/>" +
                   $"<TextBlock AutomationProperties.AccessibilityView='Raw' Grid.Row='2' Text='{{Binding SizeText}}' Opacity='0.7'{trim}/></Grid></Grid>";
        }
        else
        {
            body = $"<Grid Width='{size+24}' Padding='6' RowSpacing='6'><Grid.RowDefinitions><RowDefinition Height='{size}'/><RowDefinition Height='36'/></Grid.RowDefinitions>" +
                   $"{icon}{name}{twoLines} Grid.Row='1' TextAlignment='Center'/></Grid>";
        }
        grid.ItemTemplate=LoadItemTemplate(body);
        grid.ItemContainerStyle=new Style(typeof(GridViewItem)) { Setters={new Setter(FrameworkElement.MinHeightProperty,0d),new Setter(Control.PaddingProperty,new Thickness(4)),new Setter(Control.HorizontalContentAlignmentProperty,HorizontalAlignment.Stretch),new Setter(Control.VerticalContentAlignmentProperty,VerticalAlignment.Center)} };
        SizeIconPanel(grid, mode);
        ScrollViewer.SetHorizontalScrollMode(grid,mode==ItemView.List?ScrollMode.Auto:ScrollMode.Disabled);
        ScrollViewer.SetHorizontalScrollBarVisibility(grid,mode==ItemView.List?ScrollBarVisibility.Auto:ScrollBarVisibility.Disabled);
        ScrollViewer.SetVerticalScrollMode(grid,mode==ItemView.List?ScrollMode.Disabled:ScrollMode.Auto);
        ScrollViewer.SetVerticalScrollBarVisibility(grid,mode==ItemView.List?ScrollBarVisibility.Disabled:ScrollBarVisibility.Auto);
    }
    private DataTemplate ContentRowTemplate(bool showLocation = false) => LoadItemTemplate(
        "<Grid ColumnSpacing='16' Padding='8," + Spacing.ContentVerticalPadding +
        "'><Grid.ColumnDefinitions><ColumnDefinition Width='48'/><ColumnDefinition Width='*'/></Grid.ColumnDefinitions>" +
        "<local:ShellIcon Path='{Binding FullPath}' IsDirectory='{Binding IsDirectory}' Opacity='{Binding IconOpacity, FallbackValue=1}' PreviewPhotos='True' Width='48' Height='48' VerticalAlignment='Center'/>" +
        "<StackPanel Grid.Column='1'><TextBlock AutomationProperties.AccessibilityView='Raw' Text='{Binding Name}' Foreground='{ThemeResource SectorTextBrush}' TextTrimming='CharacterEllipsis' ToolTipService.ToolTip='{Binding Name}'/>" +
        "<TextBlock AutomationProperties.AccessibilityView='Raw' Text='{Binding TypeLabel.Text}' Opacity='0.7'/>" +
        (showLocation
            ? "<TextBlock AutomationProperties.AccessibilityView='Raw' Text='{Binding FolderLocation}' ToolTipService.ToolTip='{Binding FolderLocation}' TextTrimming='CharacterEllipsis' Opacity='0.7'/>"
            : "<TextBlock AutomationProperties.AccessibilityView='Raw' Text='{Binding ModifiedText}' Opacity='0.7'/>") + "</StackPanel></Grid>");
    private static DataTemplate LoadItemTemplate(string body)=>(DataTemplate)XamlReader.Load("<DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:local='using:SectorSystem.Views'>"+body+"</DataTemplate>");
    private void IconGrid_Loaded(object sender,RoutedEventArgs e)=>ApplyView();
    public event Action? FilesTransferred;
    private void Items_DragCompleted(object sender, DragItemsCompletedEventArgs args)
    {
        FolderDragHint?.Invoke(false);
        if (DragDropSupport.Complete(args.DropResult, DispatcherQueue)) return;
        if (args.DropResult is Windows.ApplicationModel.DataTransfer.DataPackageOperation.Move or Windows.ApplicationModel.DataTransfer.DataPackageOperation.Copy)
        {
            if (FilesTransferred is not null) FilesTransferred.Invoke();
            else _ = ViewModel.RefreshAsync();
        }
    }
    internal Func<DragDropSupport.LocalDrag, bool>? TryQuickDrop { get; set; }
    internal event Action<bool>? FolderDragHint;
    private void Items_DragStarting(object sender, DragItemsStartingEventArgs args)
    {
        if (marquee is not null) { args.Cancel = true; return; }
        DragDropSupport.Starting(args, TryQuickDrop);
        if (!args.Cancel && args.Items.All(item => item is FileEntry { IsDirectory: true, IsDrive: false }))
            FolderDragHint?.Invoke(true);
    }
    private void Items_DragOver(object sender,DragEventArgs args)=>DragDropSupport.Over(args,DragDropSupport.Folder(args.OriginalSource)??(ViewModel.IsThisPc?null:ViewModel.Location));
    private async void Items_Drop(object sender,DragEventArgs args)
    {
        args.Handled=true;var deferral=args.GetDeferral();
        try{var destination=DragDropSupport.Folder(args.OriginalSource)??ViewModel.Location;if(destination==FileSystemBrowser.ThisPc)return;await DragDropSupport.Drop(args, destination, owner, modal, (outcome, move, expected) =>
            FileCommandStatus(TransferStatus(outcome, move ? "Move" : "Copy", Transfers.Record(destination, outcome, expected))));if(FilesTransferred is not null)FilesTransferred.Invoke();else await ViewModel.RefreshAsync();}
        catch(Exception ex)when(ex is IOException or UnauthorizedAccessException or ArgumentException or System.Runtime.InteropServices.COMException or InvalidOperationException){await Error(ex.Message);}
        finally{deferral.Complete();}
    }
    private void DriveGrid_SizeChanged(object sender,SizeChangedEventArgs e)=>SizeDriveCards();
    private void DriveGrid_Loaded(object sender,RoutedEventArgs e)=>SizeDriveCards();
    private void SizeDriveCards(){if(DriveGrid.ActualWidth>32&&DriveGrid.ItemsPanelRoot is ItemsWrapGrid panel){var width=DriveGrid.ActualWidth-16;var target=Math.Floor(width/Math.Max(1,(int)(width/300)));if(panel.ItemWidth!=target)panel.ItemWidth=target;}}
    private async void Back_Click(object sender,RoutedEventArgs e)=>await ViewModel.BackAsync();
    private async void Forward_Click(object sender,RoutedEventArgs e)=>await ViewModel.ForwardAsync();
    private async void Up_Click(object sender,RoutedEventArgs e)=>await ViewModel.UpAsync();
    private async void Refresh_Click(object sender, RoutedEventArgs e) => await RefreshPaneAsync();
    private Task RefreshPaneAsync() { PreviewService.Clear(); return ViewModel.RefreshAsync(); }
    private async void Entry_Click(object sender,ItemClickEventArgs e){if(e.ClickedItem is FileEntry entry)await Open(entry);}
    private async Task Open(FileEntry entry){try{if(entry.IsDirectory)await ViewModel.NavigateAsync(entry.FullPath);else System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(entry.FullPath){UseShellExecute=true});}catch(Exception ex)when(ex is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception){await Error(ex.Message);}}
    private static FileEntry? Entry(object? source){for(var item=source as DependencyObject;item is not null;item=VisualTreeHelper.GetParent(item))if(item is FrameworkElement {DataContext:FileEntry entry})return entry;return null;}
    internal static Func<DragDropSupport.LocalDrag?>? PressedFolder(object source)
    {
        if (Entry(source) is not { IsDirectory: true, IsDrive: false } folder) return null;
        for (var node = source as DependencyObject; node is not null; node = VisualTreeHelper.GetParent(node))
        {
            if (node is not ListViewBase list) continue;
            return () =>
            {
                if (!list.IsLoaded || list.ContainerFromItem(folder) is null) return null;
                FileEntry[] entries = list.SelectedItems.Contains(folder)
                    ? list.SelectedItems.OfType<FileEntry>().ToArray() : [folder];
                if (entries.Length == 0 || entries.Any(item => !item.IsDirectory || item.IsDrive ||
                    System.IO.Path.GetDirectoryName(System.IO.Path.TrimEndingDirectorySeparator(item.FullPath)) is null))
                    return null;
                return new(entries.Select(item => item.FullPath).ToArray(), true);
            };
        }
        return null;
    }

    internal event Action<string>? OpenFolderInBackground;
    private void Items_PointerPressed(object sender, PointerRoutedEventArgs args)
    {
        if (!IsMiddlePress((UIElement)sender, args) || Entry(args.OriginalSource) is not { IsDirectory: true } folder)
            return;
        args.Handled = true;
        OpenFolderInBackground?.Invoke(folder.FullPath);
    }

    internal static bool IsMiddlePress(UIElement target, PointerRoutedEventArgs args) =>
        args.GetCurrentPoint(target).Properties.PointerUpdateKind == Microsoft.UI.Input.PointerUpdateKind.MiddleButtonPressed;

    private async void Items_DoubleTapped(object sender,DoubleTappedRoutedEventArgs e){if(Entry(e.OriginalSource) is {} entry){e.Handled=true;await Open(entry);}}
    private async void Items_KeyDown(object sender, KeyRoutedEventArgs args)
    {
        if (sender is not ListViewBase list) return;
        if (args.Key is VirtualKey.Z or VirtualKey.Y &&
            (Microsoft.UI.Input.InputKeyboardSource.GetKeyStateForCurrentThread(VirtualKey.Control) &
                Windows.UI.Core.CoreVirtualKeyStates.Down) != 0 &&
            CanReplayBatchRename(undo: args.Key == VirtualKey.Z))
        {
            args.Handled = true;
            await ReplayBatchRenameAsync(undo: args.Key == VirtualKey.Z);
            return;
        }

        if (list.SelectedItem is not FileEntry entry) return;
        if (args.Key == VirtualKey.F2 && CanChooseFolderView)
        {
            args.Handled = true;
            await RenameSelectionAsync(list.SelectedItems.OfType<FileEntry>().ToArray());
        }
        else if (args.Key == VirtualKey.Enter)
        {
            args.Handled = true;
            await Open(entry);
        }
    }
    private async void Items_ContextRequested(UIElement sender,ContextRequestedEventArgs e)
    {
        if (sender is not ListViewBase list) return;
        e.Handled = true;
        ShellMenuWarmup.CancelPending();
        var pointerRequest = e.TryGetPosition(list, out var position);
        var entry = pointerRequest ? Entry(e.OriginalSource)
            : Entry(FocusManager.GetFocusedElement(list.XamlRoot)) ?? Entry(e.OriginalSource) ?? list.SelectedItem as FileEntry;
        if (entry is not null && !IsContextTarget(list, entry)) entry = null;
        bool search = ViewModel.IsSearchOpen;
        if (entry is null && !CanChooseFolderView)
        {
            // Neither This PC nor a set of search matches is a writable folder.
            var menu = new MenuFlyout();
            var changeView = new MenuFlyoutSubItem { Text = "View" };
            if (search) PopulateSearchViewChoices(changeView.Items);
            else PopulateViewChoices(changeView.Items);
            menu.Items.Add(changeView);
            var refresh = new MenuFlyoutItem { Text = "Refresh", IsEnabled = ViewModel.CanRefresh };
            refresh.Click += Refresh_Click;
            menu.Items.Add(refresh);
            ShowContextMenu(menu, list, e);
            return;
        }

        await ShowShellMenuAsync(list, entry, pointerRequest ? position : null, search);
    }

    private bool IsContextTarget(ListViewBase list, FileEntry entry)
    {
        if (list != ActiveList) return false;
        if (ReferenceEquals(list.SelectedItem, entry)) return true;
        // Consult the managed listing instead of walking a projected XAML collection.
        return ViewModel.IsSearchOpen ? ViewModel.SearchResults.Contains(entry) : ViewModel.Entries.Contains(entry);
    }

    internal async Task<(double Ms, int Commands)> MeasureItemMenuAsync()
    {
        var entry = ViewModel.Entries.Single();
        int commands = 0;
        var timer = System.Diagnostics.Stopwatch.StartNew();
        ShellMenuWarmup.CancelPending();
        await ShowShellMenuAsync(ActiveList, entry, new Windows.Foundation.Point(10, 10), false,
            count => { timer.Stop(); commands = count; });
        if (commands <= 0 || !ActiveList.SelectedItems.Contains(entry))
            throw new InvalidOperationException("The selected item did not produce a native menu.");
        return (timer.Elapsed.TotalMilliseconds, commands);
    }

    private async Task ShowShellMenuAsync(ListViewBase list, FileEntry? entry, Windows.Foundation.Point? position,
        bool search, Action<int>? measureReady = null, Action<long, long>? measureShell = null)
    {
        var location = ViewModel.Location;
        var timing = DiagnosticLog.Capturing ? System.Diagnostics.Stopwatch.StartNew() : null;
        var selection = entry is null ? [] : ContextItems(list, entry);
        var paths = entry is null ? [location] : selection.Select(item => item.FullPath).ToArray();
        var anchor = ContextMenuPoint(list, entry, position);

        long selectionMs = timing?.ElapsedMilliseconds ?? 0;
        // Let WinUI finish dispatching ContextRequested before the native nested message loop.
        await Task.Yield();
        if (!list.IsLoaded || list.Visibility != Visibility.Visible || ViewModel.Location != location ||
            list != ActiveList || (entry is not null && !list.SelectedItems.Contains(entry))) return;

        modal?.Invoke(true);
        try
        {
            PaneMenuItem[] extra = entry is null ? FolderMenuItems() :
                search && selection.Length == 1 ? [new("Open file location", () => _ = OpenSelectedSearchLocationAsync())] : [];
            if (PinFolders is not null && selection.Length > 0 && selection.All(item => item.IsDirectory && !item.IsDrive))
                extra = [.. extra, new("Pin to Quick access in Sector", () => PinFolders?.Invoke(paths))];
            NativeMenuTheme.Apply(ActualTheme == ElementTheme.Dark, new Windows.UI.ViewManagement.AccessibilitySettings().HighContrast);
            bool rename = entry is not null && (CanChooseFolderView || (search && selection.Length == 1));
            if (timing is not null)
                DiagnosticLog.Capture("menu-request", $"selectionMs={selectionMs}; dispatchMs={timing.ElapsedMilliseconds - selectionMs}");
            var result = ShellContextMenu.Show(owner, paths, anchor.X, anchor.Y, rename, entry is null, extra, measureReady,
                timing is null ? measureShell : (binding, query) => DiagnosticLog.Capture("menu-ready",
                    $"items={paths.Length}; bindMs={binding}; queryMs={query}"));
            if (result == ShellMenuResult.Rename)
            {
                if (search) await RenameEntryAsync(selection[0]);
                else await RenameSelectionAsync(selection);
            }
            if (result == ShellMenuResult.Invoked)
            {
                PreviewService.Clear();
                await ViewModel.RefreshAsync();
                if (search && ViewModel.IsSearchOpen && ViewModel.Location == location && list == ActiveList)
                {
                    var retained = paths.ToHashSet(StringComparer.Ordinal);
                    foreach (var match in ViewModel.SearchResults.Where(match => retained.Contains(match.FullPath)))
                        if (!list.SelectedItems.Contains(match)) list.SelectedItems.Add(match);
                }
            }
        }
        catch (Exception ex) when (measureReady is null && (ex is IOException or UnauthorizedAccessException or ArgumentException or
            System.Runtime.InteropServices.COMException or InvalidOperationException)) { await Error(ex.Message); }
        finally { modal?.Invoke(false); }
    }

    private PaneMenuItem[] FolderMenuItems()
    {
        bool ready = ViewModel.CanRefresh && !creatingOrTransferring;
        var layouts = Enum.GetValues<ItemView>().Select(view =>
            new PaneMenuItem(LayoutNames[(int)view], () => ChooseView(view), ViewModel.View == view));
        var densities = Enum.GetValues<InterfaceDensity>().Select(density =>
            new PaneMenuItem(density.ToString(), () => ChangeDensity(density), options.Density == density));
        var columns = SortColumns.Select(column =>
            new PaneMenuItem(column.Label, () => ApplySort(column.Key, descending), sort == column.Key));
        return [
            new("View", Children: [
                .. layouts, new(""),
                new("Show thumbnails", () => ThumbnailsChanged?.Invoke(!ViewModel.PhotoThumbnails), ViewModel.PhotoThumbnails),
                new("Spacing", Children: densities.ToArray()),
                new("Preview pane", () => { options.ShowPreviewPane = !options.ShowPreviewPane; OptionsChanged?.Invoke(); }, options.ShowPreviewPane),
                new("Details pane", () => { options.ShowMetadataPane = !options.ShowMetadataPane; OptionsChanged?.Invoke(); }, options.ShowMetadataPane)
            ]),
            new("Sort by", Children: [
                .. columns, new(""),
                new("Ascending", () => ApplySort(sort, false), !descending),
                new("Descending", () => ApplySort(sort, true), descending)
            ]),
            new("Refresh", () => _ = RefreshPaneAsync(), Enabled: ready),
            new(""),
            new("Paste", () => _ = PasteAsync(), Enabled: ready && CanPasteItems()),
            new("New folder", () => _ = NewFolderAsync(), Enabled: ready)
        ];
    }

    private static FileEntry[] ContextItems(ListViewBase list, FileEntry entry)
    {
        if (list.SelectedItems.Contains(entry)) return list.SelectedItems.OfType<FileEntry>().ToArray();
        // Replace the selection directly, without a transient empty selection.
        list.SelectedItem = entry;
        return [entry];
    }

    private static (int X, int Y) ContextMenuPoint(ListViewBase list, FileEntry? entry, Windows.Foundation.Point? position)
    {
        FrameworkElement origin = list;
        if (position is null && entry is not null && list.ContainerFromItem(entry) is FrameworkElement row)
        {
            origin = row;
            position = new Windows.Foundation.Point(8, row.ActualHeight / 2);
        }

        var rootPoint = origin.TransformToVisual(list.XamlRoot.Content as UIElement)
            .TransformPoint(position ?? new Windows.Foundation.Point(8, 8));
        double scale = list.XamlRoot.RasterizationScale;
        return ((int)Math.Round(rootPoint.X * scale), (int)Math.Round(rootPoint.Y * scale));
    }
    internal static void ShowContextMenu(MenuFlyout menu,FrameworkElement target,ContextRequestedEventArgs args)
    {
        if(args.TryGetPosition(target,out var position))menu.ShowAt(target,new Microsoft.UI.Xaml.Controls.Primitives.FlyoutShowOptions {Position=position});
        else menu.ShowAt(target);
    }
    private async Task Error(string message) {modal?.Invoke(true);try {await new ContentDialog {Title="Sector System",Content=message,CloseButtonText="Close",XamlRoot=XamlRoot}.ShowAsync();}finally {modal?.Invoke(false);} }
}
