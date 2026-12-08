using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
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
    private ListViewBase ActiveList => ViewModel.IsThisPc ? DriveGrid : ViewModel.IsPhotoView ? IconGrid : ItemsList;
    private FileEntry[] Selection => ActiveList.SelectedItems.OfType<FileEntry>().ToArray();
    public event Action? SummaryChanged;
    public event Action<string>? OperationMessage;

    public string Summary
    {
        get
        {
            var selected = Selection;
            if (ViewModel.IsBusy || selected.Length == 0) return ViewModel.Message;
            double bytes = selected.Sum(item => (double)(item.Bytes ?? 0));
            string size = bytes == 0 ? "" : $"  ·  {Math.Ceiling(bytes / 1024d):N0} KB";
            return $"{ViewModel.Entries.Count} items  ·  {selected.Length} selected{size}";
        }
    }

    private void InitializeFileControls()
    {
        foreach (var list in new ListViewBase[] { DriveGrid, IconGrid, ItemsList })
            list.SelectionChanged += (_, _) => UpdateFileControls();
        UpdateBreadcrumbs();
        UpdateFileControls();
    }

    internal void UpdateFileControls()
    {
        bool ready = !ViewModel.IsThisPc && ViewModel.CanRefresh && !creatingOrTransferring;
        int count = Selection.Length;
        CutButton.IsEnabled = CopyButton.IsEnabled = DeleteButton.IsEnabled = ready && count > 0;
        RenameButton.IsEnabled = ready && count == 1;
        PasteButton.IsEnabled = false;
        if (ready)
        {
            try { PasteButton.IsEnabled = Clipboard.GetContent().Contains(StandardDataFormats.StorageItems); }
            catch (Exception ex) when (ImageErrors.IsRecoverable(ex)) { }
        }
        SummaryChanged?.Invoke();
    }

    internal bool VerifyFileControls()
    {
        UpdateFileControls();
        if (ViewModel.IsThisPc) return FileCommands.Visibility == Visibility.Collapsed;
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
    {
        if (args.Index >= 0 && args.Index < breadcrumbPaths.Count && args.Index != breadcrumbPaths.Count - 1)
            await ViewModel.NavigateAsync(breadcrumbPaths[args.Index]);
        else FocusAddress();
    }

    private void Address_LostFocus(object sender, RoutedEventArgs e) => EndAddressEdit();

    private void EndAddressEdit()
    {
        Address.Visibility = Visibility.Collapsed;
        Breadcrumbs.Visibility = Visibility.Visible;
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

    private async void Paste_Click(object sender, RoutedEventArgs e)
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
            bool completed = TransferService.Execute(plan, owner);
            if (completed && move && cutFormat is { } format && data.Contains(format))
            {
                if (Clipboard.GetContent().Contains(format)) Clipboard.Clear();
                cutFormat = null;
            }
            return completed ? (move ? "Move complete" : "Copy complete") : "Paste stopped";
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
            await RunFileCommand(() => Task.FromResult(TransferService.Delete(paths, owner) ? "Delete complete" : "Delete stopped"));
    }

    private async void Rename_Click(object sender, RoutedEventArgs e)
    {
        if (Selection is [var entry] && !ViewModel.IsThisPc && ViewModel.CanRefresh)
            await RenameEntryAsync(entry);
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
        if (creatingOrTransferring || !ViewModel.CanRefresh || ViewModel.IsThisPc) return;
        creatingOrTransferring = true;
        UpdateFileControls();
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
        }
    }

    private void Sort_Click(object sender, RoutedEventArgs e)
    {
        var menu = new MenuFlyout();
        foreach (var (label, key) in new[] { ("Name", "Name"), ("Date modified", "Modified"), ("Type", "Kind"), ("Size", "Bytes") })
        {
            var item = new RadioMenuFlyoutItem { Text = label, IsChecked = sort == key, GroupName = "SortColumn" };
            item.Click += (_, _) => ApplySort(key, descending);
            menu.Items.Add(item);
        }
        menu.Items.Add(new MenuFlyoutSeparator());
        foreach (bool reverse in new[] { false, true })
        {
            var item = new RadioMenuFlyoutItem { Text = reverse ? "Descending" : "Ascending", IsChecked = reverse == descending, GroupName = "SortDirection" };
            item.Click += (_, _) => ApplySort(sort, reverse);
            menu.Items.Add(item);
        }
        menu.ShowAt((FrameworkElement)sender);
    }

    private void ApplySort(string key, bool reverse)
    {
        sort = key;
        descending = reverse;
        ViewModel.SortEntries(key, reverse);
        if (ViewModel.View == ItemView.Details) BuildDetailsHeader();
    }
}
