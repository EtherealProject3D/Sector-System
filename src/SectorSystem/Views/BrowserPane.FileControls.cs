using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using SectorSystem.Models;
using SectorSystem.Services;
using Windows.ApplicationModel.DataTransfer;
using Windows.System;

namespace SectorSystem.Views;

public sealed partial class BrowserPane
{
    private List<string> breadcrumbPaths = [];
    private static string? cutFormat;
    private bool creatingOrTransferring;
    internal BatchRenameHistory RenameHistory { get; init; } = new();
    private HashSet<string>? refreshSelection;
    private ListViewBase ActiveList => ViewModel.IsSearchOpen ? SearchResultsView : ViewModel.IsThisPc ? DriveList : ViewModel.IsPhotoView ? IconGrid : ItemsList;
    private FileEntry[] Selection => ActiveList.SelectedItems.OfType<FileEntry>().ToArray();
    public event Action? SummaryChanged;
    internal event Action? SelectionSummaryChanged;
    public event Action<string>? OperationMessage;

    public string Summary
    {
        get
        {
            var selected = Selection;
            var status = ViewModel.IsSearchOpen ? ViewModel.SearchStatus : ViewModel.Message;
            if (ViewModel.IsBusy || selected.Length == 0) return status;
            double bytes = selected.Sum(item => (double)(item.Bytes ?? 0));
            string size = selected.Any(item => item.Bytes.HasValue) ? $"  ·  {FormatSelectionSize(bytes)}" : "";
            var total = ViewModel.IsSearchOpen || ViewModel.Filter.Active ? status : $"{ViewModel.Entries.Count} items";
            return $"{total}  ·  {selected.Length} selected{size}";
        }
    }

    private static string FormatSelectionSize(double bytes)
    {
        if (bytes >= 1L << 30) return $"{bytes / (1L << 30):N1} GB";
        if (bytes >= 1L << 20) return $"{bytes / (1L << 20):N1} MB";
        if (bytes >= 1024) return $"{bytes / 1024:N1} KB";
        return $"{bytes:N0} B";
    }

    internal bool CanChooseFolderView => !ViewModel.IsSearchOpen && ViewModel.IsFileSystem && ViewModel.Location.Length > 0;
    internal int? IconStep => CanChooseFolderView ? ViewMetrics.IconStep(ViewModel.View) : null;

    internal void ChooseView(ItemView view)
    {
        if (!CanChooseFolderView || ViewModel.View == view) return;
        ViewModel.View = view;
        rememberView?.Invoke(view);
    }

    internal void SetIconStep(int step)
    {
        if (IconStep.HasValue) ChooseView(ViewMetrics.IconViewAt(step));
    }

    private bool StepIcons(int direction)
    {
        if (IconStep is not int step || direction == 0) return false;
        SetIconStep(step + direction);
        return true;
    }

    private void IconGrid_Wheel(object sender, PointerRoutedEventArgs args)
    {
        if ((args.KeyModifiers & VirtualKeyModifiers.Control) == 0) return;
        var delta = args.GetCurrentPoint(IconGrid).Properties.MouseWheelDelta;
        if (StepIcons(Math.Sign(delta))) args.Handled = true;
    }

    private void InitializeFileControls()
    {
        DialogAccent.Apply(Address);
        IconGrid.AddHandler(UIElement.PointerWheelChangedEvent, new PointerEventHandler(IconGrid_Wheel), true);

        ViewModel.BeforeListingRefresh += () =>
        {
            refreshSelection = Selection.Select(item => item.FullPath).ToHashSet(StringComparer.Ordinal);
            // WinUI may retain selected objects when a filter reuses the same entries.
            // Clear the old indices before the reset, then restore only visible paths.
            if (refreshSelection.Count != 0) ActiveList.SelectedIndex = -1;
        };
        ViewModel.AfterListingRefresh += RestoreRefreshSelection;

        foreach (var button in new[] { ViewButton, DriveViewButton })
        {
            var views = new MenuFlyout();
            views.Opening += (_, _) => PopulateViewChoices(views.Items);
            button.Flyout = views;
        }
        var sorting = new MenuFlyout();
        sorting.Opening += (_, _) => PopulateSortChoices(sorting.Items);
        SortButton.Flyout = sorting;

        foreach (var list in new ListViewBase[] { DriveGrid, ClassicDriveList, IconGrid, ItemsList })
            list.SelectionChanged += (_, _) =>
            {
                if (updatingMarqueeSelection || list != ActiveList) return;
                // No clipboard, history, layout or filesystem queries on selection.
                UpdateSelectionCommands();
                if (options.ShowPreviewPane || options.ShowMetadataPane) UpdateInspector();
                SelectionSummaryChanged?.Invoke();
            };
        UpdateBreadcrumbs();
        UpdateFileControls();
    }

    private void RestoreRefreshSelection()
    {
        var saved = refreshSelection;
        refreshSelection = null;
        if (saved is not { Count: > 0 }) return;

        var list = ActiveList;
        IEnumerable<FileEntry> visible = ViewModel.IsSearchOpen ? ViewModel.SearchResults : ViewModel.Entries;
        if (list.SelectionMode == ListViewSelectionMode.Single)
        {
            list.SelectedItem = visible.FirstOrDefault(item => saved.Contains(item.FullPath));
            return;
        }
        var desired = new HashSet<int>();
        int index = 0;
        foreach (var entry in visible)
        {
            if (saved.Contains(entry.FullPath)) desired.Add(index);
            index++;
        }
        SetMarqueeSelection(list, desired);
    }

    internal void UpdateFileControls()
    {
        UpdateSelectionCommands();
        UpdateBatchRenameCommands();
        UpdateTransferHistoryCommands();
        UpdatePasteCommand();
        UpdateInspector();
        SummaryChanged?.Invoke();
    }

    internal void UpdatePasteCommand() =>
        PasteButton.IsEnabled = CanChooseFolderView && ViewModel.CanRefresh && !creatingOrTransferring && CanPasteItems();

    private void UpdateSelectionCommands()
    {
        bool ready = CanChooseFolderView && ViewModel.CanRefresh && !creatingOrTransferring;
        bool enabled = ready && ActiveList.SelectedIndex >= 0;
        if (CutButton.IsEnabled != enabled) CutButton.IsEnabled = enabled;
        if (CopyButton.IsEnabled != enabled) CopyButton.IsEnabled = enabled;
        if (DeleteButton.IsEnabled != enabled) DeleteButton.IsEnabled = enabled;
        if (RenameButton.IsEnabled != enabled) RenameButton.IsEnabled = enabled;
        if (PropertiesButton.IsEnabled != enabled) PropertiesButton.IsEnabled = enabled;
        UpdateOtherPaneCommands();
    }

    internal void UpdateBatchRenameCommands()
    {
        UndoBatchRenameButton.IsEnabled = CanReplayBatchRename(undo: true);
        RedoBatchRenameButton.IsEnabled = CanReplayBatchRename(undo: false);
    }

    private bool CanReplayBatchRename(bool undo) => CanChooseFolderView && ViewModel.CanRefresh &&
        !creatingOrTransferring && RenameHistory.CanReplay(ViewModel.Location, undo);

    internal async Task VerifyCommandBarAsync()
    {
        UpdateLayout();
        var start = CreateFolderButton.TransformToVisual(this).TransformPoint(new Windows.Foundation.Point(0, 0));
        if (start.X > 24 || CreateFolderButton.IsInOverflow ||
            ViewButton.Flyout is not MenuFlyout || SortButton.Flyout is not MenuFlyout ||
            FileCommands.PrimaryCommands.OfType<AppBarSeparator>().Count() != 3)
            throw new InvalidOperationException($"Command bar layout: x={start.X}, width={FileCommands.ActualWidth}, new overflow={CreateFolderButton.IsInOverflow}, view overflow={ViewButton.IsInOverflow}, separators={FileCommands.PrimaryCommands.OfType<AppBarSeparator>().Count()}.");

        const double narrowCommandWidth = 220;
        var originalWidth = MaxWidth;
        var panePadding = ((Grid)Content).Padding;
        try
        {
            MaxWidth = narrowCommandWidth + panePadding.Left + panePadding.Right;
            await Task.Delay(100);
            UpdateLayout();
            if (Math.Abs(CommandToolbar.ActualWidth - narrowCommandWidth) > 1 ||
                !SortButton.IsInOverflow || !ViewButton.IsInOverflow || !FilterButton.IsInOverflow || CreateFolderButton.IsInOverflow ||
                !FileCommands.HasVisibleOverflow)
                throw new InvalidOperationException($"Narrow command bar: width={FileCommands.ActualWidth}, new overflow={CreateFolderButton.IsInOverflow}, sort overflow={SortButton.IsInOverflow}, view overflow={ViewButton.IsInOverflow}, More visible={FileCommands.HasVisibleOverflow}.");

            await ViewModel.NavigateAsync(FileSystemBrowser.ThisPc);
            await Task.Delay(80);
            UpdateLayout();
            VerifyCommandStart();

            await ViewModel.BackAsync();
            await Task.Delay(80);
            UpdateLayout();
            if (!SortButton.IsInOverflow || !ViewButton.IsInOverflow || !FileCommands.HasVisibleOverflow)
                throw new InvalidOperationException("Returning from This PC must restore folder-command overflow.");
        }
        finally { MaxWidth = originalWidth; }
    }

    internal void VerifyCommandStart()
    {
        var first = ViewModel.IsThisPc ? DriveViewButton : CreateFolderButton;
        if (ViewModel.IsFileSystem)
        {
            if (!FileCommands.PrimaryItemsAreAligned)
                throw new InvalidOperationException("The pane command template did not align its primary items.");
            if (first.IsInOverflow && FileCommands.HasVisibleOverflow) return;
        }
        var start = first.TransformToVisual(this).TransformPoint(new Windows.Foundation.Point());
        if (first.ActualWidth <= 0 || first.IsInOverflow || start.X < 0 || start.X > 24)
            throw new InvalidOperationException($"Pane command '{first.Label}' must start at the left inset or have a visible overflow button: x={start.X}, bar width={CommandToolbar.ActualWidth}, command width={first.ActualWidth}, overflow={first.IsInOverflow}.");
    }

    internal async Task VerifyContextAndRefreshAsync()
    {
        var location = ViewModel.Location;
        var folder = Directory.CreateTempSubdirectory("Sector-Selection-").FullName;
        var firstPath = Path.Combine(folder, "alpha.txt");
        var secondPath = Path.Combine(folder, "beta.txt");
        var thirdPath = Path.Combine(folder, "gamma.txt");
        try
        {
            File.WriteAllText(firstPath, "one");
            File.WriteAllText(secondPath, "two");
            File.WriteAllText(thirdPath, "three");
            await ViewModel.NavigateAsync(folder);
            ViewModel.View = ItemView.Details;
            var first = ViewModel.Entries.Single(item => item.FullPath == firstPath);
            var second = ViewModel.Entries.Single(item => item.FullPath == secondPath);
            var third = ViewModel.Entries.Single(item => item.FullPath == thirdPath);
            ItemsList.ScrollIntoView(first);
            await Task.Delay(125);
            UpdateLayout();
            if (ItemsList.ContainerFromItem(second) is not FrameworkElement row || row.ActualHeight <= 0 ||
                ContextMenuPoint(ItemsList, first, null).Y >= ContextMenuPoint(ItemsList, second, null).Y)
                throw new InvalidOperationException("Keyboard menu placement must follow the target row.");

            var background = FolderMenuItems();
            var view = background.Single(item => item.Label == "View").Children!;
            var ordering = background.Single(item => item.Label == "Sort by").Children!;
            if (!view.Single(item => item.Label == "Details").Checked ||
                !background.Any(item => item.Label == "New folder" && item.Enabled) ||
                !background.Any(item => item.Label == "Paste") ||
                !background.Any(item => item.Label == "Refresh" && item.Enabled))
                throw new InvalidOperationException("The background menu lost pane commands or the current layout.");
            ordering.Single(item => item.Label == "Descending").Run!();
            if (ViewModel.Entries[0].FullPath != thirdPath)
                throw new InvalidOperationException("The background Sort by command did not update its pane.");
            ordering.Single(item => item.Label == "Ascending").Run!();

            ItemsList.SelectedItems.Add(first);
            ItemsList.SelectedItems.Add(second);
            ViewModel.SetFilter(new(FileGroup.Documents));
            if (Selection.Length != 2 || !Summary.StartsWith("3 of 3 items", StringComparison.Ordinal))
                throw new InvalidOperationException("Filtering duplicated or lost the selected Details rows.");
            ViewModel.SetFilter(ViewFilter.All);
            if (!ContextItems(ItemsList, second).Select(item => item.FullPath).ToHashSet().SetEquals([firstPath, secondPath]) ||
                Selection.Length != 2)
                throw new InvalidOperationException("Opening the context menu on a selected row must keep the whole selection.");
            if (!ContextItems(ItemsList, third).SequenceEqual([third]) || !Selection.SequenceEqual([third]))
                throw new InvalidOperationException("Opening the context menu on an unselected row must target that row.");

            ItemsList.SelectedItems.Clear();
            ItemsList.SelectedItems.Add(first);
            ItemsList.SelectedItems.Add(second);
            File.AppendAllText(firstPath, " refreshed");
            File.Delete(secondPath);
            await ViewModel.RefreshAsync();
            if (Selection is not [var current] || current.FullPath != firstPath ||
                current.Bytes != new FileInfo(firstPath).Length)
                throw new InvalidOperationException("Refresh must preserve surviving selections with current metadata.");

            ViewModel.View = ItemView.MediumIcons;
            IconGrid.SelectedItem = current;
            ViewModel.SetFilter(new(FileGroup.Documents));
            if (Selection.Length != 1 || Selection[0].FullPath != firstPath)
                throw new InvalidOperationException("A filtered icon must remain selected exactly once.");
            ViewModel.SetFilter(new(FileGroup.Images));
            if (Selection.Length != 0 || !Summary.StartsWith("0 of 2 items", StringComparison.Ordinal))
                throw new InvalidOperationException("An excluded icon remained selected.");
            ViewModel.SetFilter(ViewFilter.All);
            ViewModel.View = ItemView.Details;
            ItemsList.SelectAll();
            ViewModel.SetFilter(new(Exclude: FileGroup.Custom, Extensions: ".TXT"));
            if (Selection.Length != 0 || ItemsList.Items.Count != 0 ||
                AutomationProperties.GetItemStatus(FilterButton) != "Exclude .txt" ||
                AutomationProperties.GetItemStatus(SearchTypeButton) != "Exclude .txt")
                throw new InvalidOperationException("Custom exclusion left stale items, selection or filter indicators.");
            await ViewModel.RefreshAsync();
            if (ItemsList.Items.Count != 0 || !ViewModel.Filter.Active)
                throw new InvalidOperationException("Refresh dropped an active exclusion.");
            ViewModel.SetFilter(ViewFilter.All);
            if (ItemsList.Items.Count != 2 || Selection.Length != 0 ||
                AutomationProperties.GetItemStatus(FilterButton).Length != 0 ||
                AutomationProperties.GetItemStatus(SearchTypeButton).Length != 0)
                throw new InvalidOperationException("Clearing the filter must restore rows without stale selection or status.");
        }
        finally
        {
            await ViewModel.NavigateAsync(location);
            File.Delete(firstPath);
            File.Delete(secondPath);
            File.Delete(thirdPath);
            Directory.Delete(folder);
        }
    }

    internal bool VerifyFileControls()
    {
        UpdateFileControls();
        if (ViewModel.IsThisPc)
        {
            var views = new MenuFlyout();
            PopulateViewChoices(views.Items);
            return FileCommands.Visibility == Visibility.Collapsed &&
                DriveCommands.Visibility == Visibility.Visible &&
                DriveViewButton.Flyout is MenuFlyout &&
                views.Items.OfType<MenuFlyoutSubItem>().SingleOrDefault(item => item.Text == "Drive layout")?.Items.Count == 2 &&
                views.Items.OfType<MenuFlyoutSubItem>().SingleOrDefault(item => item.Text == "Spacing") is { } spacing &&
                spacing.Items.OfType<RadioMenuFlyoutItem>().Count() == Enum.GetValues<InterfaceDensity>().Length;
        }
        if (breadcrumbPaths.LastOrDefault() != ViewModel.Location || ViewModel.Entries.Count == 0) return false;
        ActiveList.SelectedItem = ViewModel.Entries[0];
        bool ready = CreateFolderButton.IsEnabled && RenameButton.IsEnabled && CopyButton.IsEnabled
            && DeleteButton.IsEnabled && Summary.Contains("1 selected", StringComparison.Ordinal);
        ActiveList.SelectedItem = null;
        return ready && !RenameButton.IsEnabled && !CopyButton.IsEnabled && !DeleteButton.IsEnabled;
    }

    private void UpdateBreadcrumbs()
    {
        var path = ViewModel.Location;
        var paths = new Stack<string>();
        for (string? current = path; !string.IsNullOrEmpty(current) && current != FileSystemBrowser.ThisPc;
             current = Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(current)))
            paths.Push(current);
        breadcrumbPaths = [FileSystemBrowser.ThisPc, .. paths];
        Breadcrumbs.ItemsSource = breadcrumbPaths.Select(item =>
        {
            var name = Path.GetFileName(Path.TrimEndingDirectorySeparator(item));
            return string.IsNullOrEmpty(name) ? item : name;
        }).ToArray();
    }

    private async void Breadcrumb_Click(BreadcrumbBar sender, BreadcrumbBarItemClickedEventArgs args)
        => await OpenBreadcrumbAsync(args.Index);

    private Task OpenBreadcrumbAsync(int index)
    {
        if (index < 0 || index >= breadcrumbPaths.Count) return Task.CompletedTask;
        if (index < breadcrumbPaths.Count - 1) return ViewModel.NavigateAsync(breadcrumbPaths[index]);

        FocusAddress();
        return Task.CompletedTask;
    }

    private void EditAddress_Click(object sender, RoutedEventArgs e) => FocusAddress();

    public void FocusAddress()
    {
        if (Address.Visibility != Visibility.Visible)
        {
            Address.Text = ViewModel.Location;
            Address.Visibility = Visibility.Visible;
        }

        if (!Address.Focus(FocusState.Programmatic))
        {
            EndAddressEdit();
            return;
        }

        Breadcrumbs.Visibility = Visibility.Collapsed;
        EditAddressSpace.Visibility = Visibility.Collapsed;
        Address.SelectAll();
    }

    private async void Address_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key is not (VirtualKey.Enter or VirtualKey.Escape)) return;
        e.Handled = true;
        await FinishAddressEditAsync(e.Key == VirtualKey.Enter);
    }

    internal void FocusContents() => ActiveList.Focus(FocusState.Programmatic);

    private Task FinishAddressEditAsync(bool navigate)
    {
        var path = Address.Text;
        EndAddressEdit();
        FocusContents();
        return navigate ? ViewModel.NavigateAsync(path) : Task.CompletedTask;
    }

    private void Address_LostFocus(object sender, RoutedEventArgs e) => EndAddressEdit();

    private void EndAddressEdit()
    {
        Address.Visibility = Visibility.Collapsed;
        Breadcrumbs.Visibility = Visibility.Visible;
        EditAddressSpace.Visibility = Visibility.Visible;
    }

    internal async Task VerifyAddressBarAsync(Windows.UI.Color accent)
    {
        var initialPath = ViewModel.Location;
        var originalWidth = AddressField.MaxWidth;
        var fixture = Directory.CreateTempSubdirectory("SectorAddress-").FullName;
        var parent = Path.Combine(fixture, "An ancestor with a long folder name");
        var leafName = "A long folder name that needs to be shortened";
        var leaf = Path.Combine(parent, leafName);
        try
        {
            Directory.CreateDirectory(leaf);
            AddressField.MaxWidth = 260;
            await ViewModel.NavigateAsync(leaf);
            UpdateLayout();

            var visibleLeaf = Find<TextBlock>(Breadcrumbs).FirstOrDefault(text => text.Text == leafName);
            if (visibleLeaf is null || visibleLeaf.ActualWidth > 157 ||
                Breadcrumbs.ActualWidth > AddressField.ActualWidth - 29 ||
                !breadcrumbPaths.TakeLast(2).SequenceEqual(new[] { parent, leaf }))
                throw new InvalidOperationException("The narrow address field must fit the current breadcrumb and retain the ancestor paths.");

            // The reserved trailing area must hit the address button even when crumbs overflow.
            var target = EditAddressSpace.TransformToVisual(null).TransformPoint(
                new Windows.Foundation.Point(EditAddressSpace.ActualWidth - 10, EditAddressSpace.ActualHeight / 2));
            if (!VisualTreeHelper.FindElementsInHostCoordinates(target, AddressField).Contains(EditAddressSpace))
                throw new InvalidOperationException("Blank address space is outside the edit button hit target.");

            EditAddress_Click(EditAddressSpace, new RoutedEventArgs());
            if (Address.Visibility != Visibility.Visible || Address.Text != leaf || Address.SelectedText != leaf ||
                Breadcrumbs.Visibility != Visibility.Collapsed || EditAddressSpace.Visibility != Visibility.Collapsed)
                throw new InvalidOperationException("Blank address space must open and select the full path.");

            await Task.Delay(120);
            var focusedBorder = Find<Border>(Address).FirstOrDefault(border => border.Name == "BorderElement");
            if (Address.FocusState == FocusState.Unfocused ||
                focusedBorder?.BorderBrush is not SolidColorBrush focusBrush || focusBrush.Color != accent ||
                Address.SelectionHighlightColor.Color != accent)
                throw new InvalidOperationException($"Address editor accent did not apply to both focus and selection (focus state: {Address.FocusState}).");

            Address.Text = parent;
            FocusAddress();
            if (Address.SelectedText != parent)
                throw new InvalidOperationException("Ctrl+L must select the current edit without discarding it.");
            await FinishAddressEditAsync(false);
            if (ViewModel.Location != leaf || Address.Visibility != Visibility.Collapsed || Breadcrumbs.Visibility != Visibility.Visible)
                throw new InvalidOperationException("Cancel must restore the breadcrumbs without navigating.");

            FocusAddress();
            Address.Text = parent;
            await FinishAddressEditAsync(true);
            if (ViewModel.Location != parent || breadcrumbPaths.LastOrDefault() != parent)
                throw new InvalidOperationException("Submitting an address must navigate and update the breadcrumbs.");
            await ViewModel.BackAsync();
            await OpenBreadcrumbAsync(breadcrumbPaths.Count - 2);
            if (ViewModel.Location != parent || !ViewModel.CanGoBack)
                throw new InvalidOperationException("Selecting an ancestor must navigate through the pane's history.");
        }
        finally
        {
            AddressField.MaxWidth = originalWidth;
            EndAddressEdit();
            await ViewModel.NavigateAsync(initialPath);
            foreach (var directory in new[] { leaf, parent, fixture })
                if (Directory.Exists(directory)) Directory.Delete(directory);
        }
    }

    private void FileCommandStatus(string message) => OperationMessage?.Invoke(message);

    private void Cut_Click(object sender, RoutedEventArgs e) => CopySelection(true);
    private void Copy_Click(object sender, RoutedEventArgs e) => CopySelection(false);

    private void CopySelection(bool move)
    {
        if (ViewModel.IsThisPc || !ViewModel.CanRefresh || creatingOrTransferring) return;
        var selection = Selection;
        if (selection.Length == 0) return;
        try
        {
            var package = new DataPackage();
            DragDropSupport.Configure(package, selection.Select(item => item.FullPath).ToArray(),
                move ? DataPackageOperation.Move : DataPackageOperation.Copy);
            var format = move ? "SectorSystem.Cut." + Guid.NewGuid().ToString("N") : null;
            if (format != null) package.SetData(format, "cut");
            Clipboard.SetContent(package);
            cutFormat = format;
            FileCommandStatus(move ? "Cut to clipboard" : "Copied to clipboard");
            UpdateFileControls();
        }
        catch (Exception ex) when (ImageErrors.IsRecoverable(ex)) { FileCommandStatus(ex.Message); }
    }

    private static bool CanPasteItems()
    {
        try { return Clipboard.GetContent().Contains(StandardDataFormats.StorageItems); }
        catch (Exception ex) when (ImageErrors.IsRecoverable(ex)) { return false; }
    }

    private async void Paste_Click(object sender, RoutedEventArgs e) => await PasteAsync();

    private async Task PasteAsync()
    {
        var destination = ViewModel.Location;
        await RunFileCommand(async () =>
        {
            var data = Clipboard.GetContent();
            var items = await data.GetStorageItemsAsync();
            var paths = items.Select(item => item.Path).ToArray();
            if (paths.Any(string.IsNullOrEmpty)) throw new ArgumentException("Choose filesystem items to paste.");
            bool move = data.RequestedOperation == DataPackageOperation.Move;
            var plan = await Task.Run(() => TransferService.Prepare(paths, destination, move));
            var outcome = TransferService.ExecuteTracked(plan, owner);
            bool tracked = Transfers.Record(destination, outcome, plan.Sources.Length);
            bool completed = outcome.Completed;
            if (completed && move && cutFormat is { } format && data.Contains(format))
            {
                if (Clipboard.GetContent().Contains(format)) Clipboard.Clear();
                cutFormat = null;
            }
            return TransferStatus(outcome, move ? "Move" : "Copy", tracked);
        });
    }

    private async void Delete_Click(object sender, RoutedEventArgs e)
    {
        var paths = Selection.Select(item => item.FullPath).ToArray();
        if (paths.Length == 0 || ViewModel.IsThisPc || !ViewModel.CanRefresh) return;
        var dialog = new ContentDialog
        {
            XamlRoot = XamlRoot, Title = paths.Length == 1 ? "Delete selected item?" : $"Delete {paths.Length} items?",
            PrimaryButtonText = "Delete", CloseButtonText = "Cancel", DefaultButton = ContentDialogButton.Close,
            Content = "Windows uses the Recycle Bin where available and asks before permanent deletion."
        };
        DialogAccent.Apply(dialog);
        ContentDialogResult answer;
        modal?.Invoke(true);
        try { answer = await dialog.ShowAsync(); }
        finally { modal?.Invoke(false); }
        if (answer == ContentDialogResult.Primary)
        {
            var folder = ViewModel.Location;
            await RunFileCommand(() =>
            {
                var outcome = TransferService.DeleteTracked(paths, owner);
                return Task.FromResult(TransferStatus(outcome, "Delete", Transfers.Record(folder, outcome, paths.Length)));
            });
        }
    }

    private async void Rename_Click(object sender, RoutedEventArgs e) => await RenameSelectionAsync(Selection);

    private async void Properties_Click(object sender, RoutedEventArgs e) => await ShowPropertiesAsync(Selection);

    private void OpenInExplorer_Click(object sender, RoutedEventArgs e)
    {
        try { ExplorerFolderIntegration.OpenInExplorer(ViewModel.Location); }
        catch (Exception ex) when (ImageErrors.IsRecoverable(ex)) { FileCommandStatus(ex.Message); }
    }

    private Task RenameSelectionAsync(IReadOnlyList<FileEntry> selection)
    {
        if (!CanChooseFolderView || !ViewModel.CanRefresh || creatingOrTransferring || selection.Count == 0)
            return Task.CompletedTask;
        if (selection.Count == 1) return RenameEntryAsync(selection[0]);

        var selectedPaths = selection.Select(entry => entry.FullPath).ToHashSet(StringComparer.Ordinal);
        var ordered = ActiveList.Items.OfType<FileEntry>().Where(entry => selectedPaths.Contains(entry.FullPath)).ToArray();
        return ShowBatchRenameAsync(ordered);
    }

    private async Task ShowBatchRenameAsync(FileEntry[] ordered)
    {
        if (!RenameHistory.TryBeginBatch()) return;
        string folder = ViewModel.Location;
        creatingOrTransferring = true;
        UpdateFileControls();
        otherPane?.UpdateOtherPaneCommands();
        modal?.Invoke(true);
        try
        {
            var names = await Task.Run(() => BatchRename.ReadNames(folder));
            var dialog = new BatchRenameDialog(folder, ordered, names, (DataTemplate)Resources["BatchRenameRowTemplate"],
                XamlRoot.Size.Width)
            {
                XamlRoot = XamlRoot
            };
            await dialog.ShowAsync();
            if (dialog.Outcome is { Completed: > 0 } outcome)
            {
                bool canUndo = RenameHistory.Record(folder, outcome);
                if (FilesTransferred is not null) FilesTransferred.Invoke();
                else await ViewModel.RefreshAsync();
                var message = $"Renamed {outcome.Completed} {(outcome.Completed == 1 ? "item" : "items")}";
                if (outcome.Error is not null) message += $" before stopping. {outcome.Error}";
                if (!canUndo) message += " Undo is unavailable because Windows could not verify every renamed item.";
                FileCommandStatus(message);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException)
        {
            FileCommandStatus(ex.Message);
        }
        finally
        {
            modal?.Invoke(false);
            creatingOrTransferring = false;
            RenameHistory.EndBatch();
            UpdateFileControls();
            otherPane?.UpdateOtherPaneCommands();
        }
    }

    private async void UndoBatchRename_Click(object sender, RoutedEventArgs e) => await ReplayBatchRenameAsync(undo: true);

    private async void RedoBatchRename_Click(object sender, RoutedEventArgs e) => await ReplayBatchRenameAsync(undo: false);

    private Task ReplayBatchRenameAsync(bool undo)
    {
        if (!CanReplayBatchRename(undo)) return Task.CompletedTask;
        string folder = ViewModel.Location;
        return RunFileCommand(async () =>
        {
            var result = await RenameHistory.ReplayAsync(folder, undo);
            string action = undo ? "Undo" : "Redo";
            if (result is null) return $"{action} is unavailable in this folder.";
            if (result.Error is not null)
            {
                string partial = result.Completed == 0 ? "" : $" after {result.Completed} {(result.Completed == 1 ? "item" : "items")}";
                return $"{action} stopped{partial}. {result.Error}";
            }
            return $"{(undo ? "Undid" : "Redid")} batch rename for {result.Completed} {(result.Completed == 1 ? "item" : "items")}.";
        });
    }

    private async Task ShowPropertiesAsync(IReadOnlyList<FileEntry> selection)
    {
        if (selection.Count == 0 || selection.Any(item => item.IsDrive) || creatingOrTransferring) return;
        try { ShellContextMenu.ShowProperties(owner, selection.Select(item => item.FullPath).ToArray()); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or
            System.Runtime.InteropServices.COMException or InvalidOperationException)
        {
            await Error(ex.Message);
        }
    }

    private async Task RenameEntryAsync(FileEntry entry)
    {
        var name = new TextBox { Text = entry.Name, Header = "Name" };
        var error = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var panel = new StackPanel { Spacing = 8 };
        panel.Children.Add(name);
        panel.Children.Add(error);
        var dialog = new ContentDialog
        {
            Title = "Rename", XamlRoot = XamlRoot, Content = panel,
            PrimaryButtonText = "Rename", CloseButtonText = "Cancel", DefaultButton = ContentDialogButton.Primary
        };
        DialogAccent.Apply(dialog);
        DialogAccent.Apply(name);
        dialog.Opened += (_, _) => { name.Focus(FocusState.Programmatic); name.SelectAll(); };
        dialog.PrimaryButtonClick += (_, args) =>
        {
            try { ItemOperations.Rename(entry.FullPath, name.Text); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
            { error.Text = ex.Message; args.Cancel = true; }
        };
        modal?.Invoke(true);
        ContentDialogResult result;
        try { result = await dialog.ShowAsync(); }
        finally { modal?.Invoke(false); }
        if (result == ContentDialogResult.Primary)
        {
            await ViewModel.RefreshAsync();
            FileCommandStatus("Renamed");
            FilesTransferred?.Invoke();
        }
    }

    private async Task RunFileCommand(Func<Task<string>> action)
    {
        if (creatingOrTransferring || !ViewModel.CanRefresh || !CanChooseFolderView) return;
        creatingOrTransferring = true;
        UpdateFileControls();
        otherPane?.UpdateOtherPaneCommands();
        modal?.Invoke(true);
        try { FileCommandStatus(await action()); }
        catch (Exception ex) when (ImageErrors.IsRecoverable(ex)) { FileCommandStatus(ex.Message); }
        finally
        {
            modal?.Invoke(false);
            creatingOrTransferring = false;
            if (FilesTransferred is not null) FilesTransferred.Invoke();
            else await ViewModel.RefreshAsync();
            UpdateFileControls();
            otherPane?.UpdateOtherPaneCommands();
        }
    }


    private static readonly string[] LayoutNames = ["Extra large icons", "Large icons", "Medium icons", "Small icons", "List", "Details", "Tiles", "Content"];
    private static readonly (string Label, string Key)[] SortColumns =
        [("Name", "Name"), ("Date modified", "Modified"), ("Type", "Kind"), ("Size", "Bytes")];

    private static void AddLayoutChoices(IList<MenuFlyoutItemBase> items, ItemView current, Action<ItemView> choose)
    {
        foreach (var view in Enum.GetValues<ItemView>())
        {
            var item = new RadioMenuFlyoutItem
            {
                Text = LayoutNames[(int)view], GroupName = "SectorView", IsChecked = view == current
            };
            item.Click += (_, _) => choose(view);
            items.Add(item);
        }
    }

    internal event Action<bool>? ThumbnailsChanged;

    private void AddThumbnailChoice(IList<MenuFlyoutItemBase> items)
    {
        items.Add(new MenuFlyoutSeparator());
        var toggle = new ToggleMenuFlyoutItem { Text = "Show thumbnails", IsChecked = ViewModel.PhotoThumbnails };
        toggle.Click += (_, _) => ThumbnailsChanged?.Invoke(toggle.IsChecked);
        items.Add(toggle);
    }

    private void PopulateViewChoices(IList<MenuFlyoutItemBase> items)
    {
        items.Clear();
        if (!ViewModel.IsThisPc)
        {
            AddLayoutChoices(items, ViewModel.View, ChooseView);
            AddThumbnailChoice(items);
            items.Add(new MenuFlyoutSeparator());
        }
        else
        {
            var layout = new MenuFlyoutSubItem { Text = "Drive layout" };
            foreach (var classic in new[] { false, true })
            {
                var item = new RadioMenuFlyoutItem
                {
                    Text = classic ? "Classic list" : "Cards",
                    GroupName = "SectorDriveLayout",
                    IsChecked = options.ClassicDriveLayout == classic
                };
                item.Click += (_, _) =>
                {
                    if (options.ClassicDriveLayout == classic) return;
                    options.ClassicDriveLayout = classic;
                    OptionsChanged?.Invoke();
                };
                layout.Items.Add(item);
            }
            items.Add(layout);
        }
        var spacing = new MenuFlyoutSubItem { Text = "Spacing" };
        foreach (var density in Enum.GetValues<InterfaceDensity>())
        {
            var item = new RadioMenuFlyoutItem
            {
                Text = density.ToString(), GroupName = "SectorSpacing", IsChecked = options.Density == density
            };
            item.Click += (_, _) => ChangeDensity(density);
            spacing.Items.Add(item);
        }
        items.Add(spacing);
        var preview = new ToggleMenuFlyoutItem { Text = "Preview pane", IsChecked = options.ShowPreviewPane };
        preview.Click += (_, _) => { options.ShowPreviewPane = preview.IsChecked; OptionsChanged?.Invoke(); };
        var details = new ToggleMenuFlyoutItem { Text = "Details pane", IsChecked = options.ShowMetadataPane };
        details.Click += (_, _) => { options.ShowMetadataPane = details.IsChecked; OptionsChanged?.Invoke(); };
        items.Add(preview);
        items.Add(details);
    }

    private void ChangeDensity(InterfaceDensity density)
    {
        if (options.Density == density) return;
        options.Density = density;
        OptionsChanged?.Invoke();
    }

    private void PopulateSortChoices(IList<MenuFlyoutItemBase> items)
    {
        items.Clear();
        foreach (var (label, key) in SortColumns)
        {
            var item = new RadioMenuFlyoutItem { Text = label, IsChecked = sort == key, GroupName = "SortColumn" };
            item.Click += (_, _) => ApplySort(key, descending);
            items.Add(item);
        }
        items.Add(new MenuFlyoutSeparator());
        foreach (bool reverse in new[] { false, true })
        {
            var item = new RadioMenuFlyoutItem { Text = reverse ? "Descending" : "Ascending", IsChecked = reverse == descending, GroupName = "SortDirection" };
            item.Click += (_, _) => ApplySort(sort, reverse);
            items.Add(item);
        }
    }

    private void ApplySort(string key, bool reverse)
    {
        sort = key;
        descending = reverse;
        ViewModel.SortEntries(key, reverse);
        if (ViewModel.View == ItemView.Details) UpdateDetailsSortIndicators();
    }
}
