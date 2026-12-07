using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using SectorSystem.Models;
using SectorSystem.Services;
using SectorSystem.ViewModels;
using SectorSystem.Views;
using Windows.System;
namespace SectorSystem;
public sealed partial class MainWindow : Window
{
    private readonly SettingsService settingsService = new();
    private readonly KnownFolderService knownFolders = new();
    private readonly AppSettings settings;
    private readonly Dictionary<TabViewModel, (Grid Layout, BrowserPane Left, BrowserPane Right)> paneViews = [];
    private bool folderDialogOpen;
    private TabViewModel? SelectedTab => (Tabs.SelectedItem as TabViewItem)?.Tag as TabViewModel;
    private sealed record LocationItem(string Name, string? Path = null, KnownFolder? Folder = null);
    private sealed record FolderModeChoice(FolderLocationMode Value, string Label);
    public MainWindow()
    {
        InitializeComponent();
        SystemBackdrop = new MicaBackdrop();
        settings = settingsService.Load();
        Status.Text = settingsService.Warning ?? "Sector System 0.1.0 - development foundation";
        AddShortcut(VirtualKey.T, VirtualKeyModifiers.Control, () => { AddTab(); return Task.CompletedTask; });
        AddShortcut(VirtualKey.W, VirtualKeyModifiers.Control, () => { if (Tabs.SelectedItem is TabViewItem tab) CloseTab(tab); return Task.CompletedTask; });
        AddShortcut(VirtualKey.Left, VirtualKeyModifiers.Menu, () => SelectedTab?.ActivePane.BackAsync() ?? Task.CompletedTask);
        AddShortcut(VirtualKey.Right, VirtualKeyModifiers.Menu, () => SelectedTab?.ActivePane.ForwardAsync() ?? Task.CompletedTask);
        AddShortcut(VirtualKey.Up, VirtualKeyModifiers.Menu, () => SelectedTab?.ActivePane.UpAsync() ?? Task.CompletedTask);
        AddShortcut(VirtualKey.F5, VirtualKeyModifiers.None, () => SelectedTab?.ActivePane.RefreshAsync() ?? Task.CompletedTask);
        AddShortcut(VirtualKey.L, VirtualKeyModifiers.Control, () =>
        {
            if (SelectedTab is { } model && paneViews.TryGetValue(model, out var views))
                (ReferenceEquals(model.ActivePane, model.Right) ? views.Right : views.Left).FocusAddress();
            return Task.CompletedTask;
        });
        Closed += (_, _) => { foreach (var model in paneViews.Keys) model.Dispose(); paneViews.Clear(); };
        RefreshSidebar();
        AddTab();
    }
    private void AddShortcut(VirtualKey key, VirtualKeyModifiers modifiers, Func<Task> action)
    {
        var shortcut = new KeyboardAccelerator { Key = key, Modifiers = modifiers };
        shortcut.Invoked += async (_, args) =>
        {
            if (folderDialogOpen) return;
            args.Handled = true;
            await action();
        };
        Root.KeyboardAccelerators.Add(shortcut);
    }
    private void RefreshSidebar()
    {
        var locations = new List<LocationItem> { new(FileSystemBrowser.ThisPc, FileSystemBrowser.ThisPc) };
        locations.AddRange(settings.Folders.Where(f => f.Visible).Select(f => new LocationItem(f.Name, Folder: f)));
        locations.AddRange(DriveInfo.GetDrives().Select(d => new LocationItem(d.Name, d.Name)));
        Sidebar.ItemsSource = locations;
    }
    private async void AddTab()
    {
        var model = new TabViewModel((path, token) => FileSystemBrowser.ReadAsync(path, token, settings.Folders.ToArray()))
            { DualPane = settings.DualPane };
        var item = new TabViewItem { Tag = model };
        item.SetBinding(TabViewItem.HeaderProperty, new Binding { Source = model, Path = new PropertyPath(nameof(TabViewModel.Title)), Mode = BindingMode.OneWay });
        item.Content = MakePanes(model);
        Tabs.TabItems.Add(item);
        Tabs.SelectedItem = item;
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        await Task.WhenAll(model.Left.NavigateAsync(home), model.Right.NavigateAsync(home));
    }
    private Grid MakePanes(TabViewModel model)
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new() { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new() { Width = model.DualPane ? new GridLength(1, GridUnitType.Star) : new GridLength(0) });
        var left = new BrowserPane(model.Left);
        var right = new BrowserPane(model.Right) { Visibility = model.DualPane ? Visibility.Visible : Visibility.Collapsed };
        left.GotFocus += (_, _) => model.Activate(model.Left);
        right.GotFocus += (_, _) => model.Activate(model.Right);
        Grid.SetColumn(right, 1);
        grid.Children.Add(left); grid.Children.Add(right);
        paneViews.Add(model, (grid, left, right));
        return grid;
    }
    private void NewTab_Click(object sender, RoutedEventArgs e) => AddTab();
    private void Tabs_Close(TabView sender, TabViewTabCloseRequestedEventArgs args) => CloseTab(args.Tab);
    private void CloseTab(TabViewItem item)
    {
        var index = Tabs.TabItems.IndexOf(item);
        if (index < 0) return;
        var selected = ReferenceEquals(item, Tabs.SelectedItem);
        if (item.Tag is TabViewModel model) { paneViews.Remove(model); model.Dispose(); }
        Tabs.TabItems.Remove(item);
        if (Tabs.TabItems.Count == 0) AddTab();
        else if (selected) Tabs.SelectedIndex = Math.Min(index, Tabs.TabItems.Count - 1);
    }
    private void Tabs_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (SelectedTab is { } model) DualPaneToggle.IsChecked = model.DualPane;
    }
    private void DualPane_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedTab is not { } model || !paneViews.TryGetValue(model, out var views)) return;
        var hadRightFocus = ReferenceEquals(model.ActivePane, model.Right);
        model.DualPane = DualPaneToggle.IsChecked == true;
        settings.DualPane = model.DualPane;
        views.Layout.ColumnDefinitions[1].Width = model.DualPane ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
        views.Right.Visibility = model.DualPane ? Visibility.Visible : Visibility.Collapsed;
        if (!model.DualPane && hadRightFocus) views.Left.FocusAddress();
        Save();
    }
    private async void Sidebar_Click(object sender, ItemClickEventArgs e)
    {
        if (e.ClickedItem is not LocationItem location || SelectedTab is not { } model) return;
        try { await model.ActivePane.NavigateAsync(location.Folder is null ? location.Path! : knownFolders.Resolve(location.Folder)); }
        catch (Exception ex) when (ex is IOException or ArgumentException or System.Runtime.InteropServices.COMException)
        { Status.Text = ex.Message; }
    }
    private void Save()
    {
        try { settingsService.Save(settings); Status.Text = "Settings saved."; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Status.Text = "Settings could not be saved: " + ex.Message; }
    }
    private async void Folders_Click(object sender, RoutedEventArgs e)
    {
        var panel = new StackPanel { Spacing = 8 };
        var picker = new ComboBox { Header = "Known folder", ItemsSource = settings.Folders, DisplayMemberPath = "Name", SelectedIndex = 0 };
        var name = new TextBox { Header = "Sidebar name" };
        var visible = new CheckBox { Content = "Show in sidebar" };
        var mode = new ComboBox
        {
            Header = "Location mode",
            ItemsSource = new[]
            {
                new FolderModeChoice(FolderLocationMode.FollowWindows, "Follow Windows"),
                new FolderModeChoice(FolderLocationMode.OriginalLocal, "Original local folder"),
                new FolderModeChoice(FolderLocationMode.Custom, "Custom folder")
            },
            DisplayMemberPath = nameof(FolderModeChoice.Label), SelectedValuePath = nameof(FolderModeChoice.Value)
        };
        var path = new TextBox { Header = "Custom absolute folder path" };
        var preview = new TextBlock { TextWrapping = TextWrapping.Wrap, MaxWidth = 420 };
        void UpdatePreview()
        {
            path.IsEnabled = mode.SelectedValue is FolderLocationMode.Custom;
            if (picker.SelectedItem is not KnownFolder selected || mode.SelectedValue is not FolderLocationMode selectedMode) return;
            try
            {
                preview.Text = "Resolved path: " + knownFolders.Resolve(new KnownFolder
                {
                    Id = selected.Id, LocalRelativePath = selected.LocalRelativePath,
                    Mode = selectedMode, CustomPath = path.Text
                });
            }
            catch (Exception ex) when (ex is IOException or ArgumentException or UnauthorizedAccessException or System.Runtime.InteropServices.COMException)
            { preview.Text = "Path unavailable: " + ex.Message; }
        }
        mode.SelectionChanged += (_, _) => UpdatePreview();
        path.TextChanged += (_, _) => UpdatePreview();
        var order = new NumberBox { Header = "Sidebar position", Minimum = 1, Maximum = settings.Folders.Count, SmallChange = 1 };
        void Load()
        {
            if (picker.SelectedItem is not KnownFolder f) return;
            name.Text = f.Name; visible.IsChecked = f.Visible; mode.SelectedValue = f.Mode; path.Text = f.CustomPath; order.Value = settings.Folders.IndexOf(f) + 1;
        }
        picker.SelectionChanged += (_, _) => Load();
        foreach (var control in new UIElement[] { picker, name, visible, mode, path, preview, order }) panel.Children.Add(control);
        Load();
        var dialog = new ContentDialog { Title = "Known folders", Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto }, PrimaryButtonText = "Save", CloseButtonText = "Cancel", XamlRoot = Root.XamlRoot };
        dialog.PrimaryButtonClick += (_, args) =>
        {
            if (picker.SelectedItem is not KnownFolder f || string.IsNullOrWhiteSpace(name.Text)) { args.Cancel = true; return; }
            if (mode.SelectedValue is FolderLocationMode.Custom && (!Path.IsPathFullyQualified(path.Text) || !Directory.Exists(path.Text)))
            { args.Cancel = true; path.Header = "Enter an existing absolute folder path"; return; }
            f.Name = name.Text.Trim(); f.Visible = visible.IsChecked == true; f.Mode = (FolderLocationMode)mode.SelectedValue; f.CustomPath = path.Text;
            settings.Folders.Remove(f);
            settings.Folders.Insert(Math.Clamp(double.IsNaN(order.Value) ? 0 : (int)order.Value - 1, 0, settings.Folders.Count), f);
            Save(); RefreshSidebar();
        };
        folderDialogOpen = true;
        try { await dialog.ShowAsync(); }
        finally { folderDialogOpen = false; }
    }
}
