using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using SectorSystem.Models;
using SectorSystem.Services;
using SectorSystem.ViewModels;
using SectorSystem.Views;
namespace SectorSystem;
public sealed partial class MainWindow : Window
{
    private readonly SettingsService settingsService = new();
    private readonly KnownFolderService knownFolders = new();
    private readonly AppSettings settings;
    private PaneViewModel? activePane;
    private sealed record LocationItem(string Name, string? Path = null, KnownFolder? Folder = null);
    public MainWindow()
    {
        InitializeComponent();
        SystemBackdrop = new MicaBackdrop();
        settings = settingsService.Load();
        Status.Text = settingsService.Warning ?? "Sector System 0.1.0 — development foundation";
        RefreshSidebar();
        AddTab();
    }
    private void RefreshSidebar()
    {
        var locations = settings.Folders.Where(f => f.Visible).Select(f => new LocationItem(f.Name, Folder: f)).ToList();
        locations.AddRange(DriveInfo.GetDrives().Select(d => new LocationItem(d.Name, d.Name)));
        Sidebar.ItemsSource = locations;
    }
    private async void AddTab()
    {
        var model = new TabViewModel { Title = $"Files {Tabs.TabItems.Count + 1}", DualPane = settings.DualPane };
        var item = new TabViewItem { Header = model.Title, Tag = model };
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
        left.GotFocus += (_, _) => activePane = model.Left;
        right.GotFocus += (_, _) => activePane = model.Right;
        Grid.SetColumn(right, 1);
        grid.Children.Add(left); grid.Children.Add(right);
        activePane = model.Left;
        return grid;
    }
    private void NewTab_Click(object sender, RoutedEventArgs e) => AddTab();
    private void Tabs_Close(TabView sender, TabViewTabCloseRequestedEventArgs args)
    {
        Tabs.TabItems.Remove(args.Tab);
        if (Tabs.TabItems.Count == 0) AddTab();
    }
    private void Tabs_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (Tabs.SelectedItem is TabViewItem { Tag: TabViewModel model })
        { activePane = model.Left; DualPaneToggle.IsChecked = model.DualPane; }
    }
    private void DualPane_Click(object sender, RoutedEventArgs e)
    {
        if (Tabs.SelectedItem is not TabViewItem { Tag: TabViewModel model } item) return;
        model.DualPane = DualPaneToggle.IsChecked == true;
        settings.DualPane = model.DualPane;
        item.Content = MakePanes(model);
        Save();
    }
    private async void Sidebar_Click(object sender, ItemClickEventArgs e)
    {
        if (e.ClickedItem is not LocationItem location || activePane is null) return;
        try { await activePane.NavigateAsync(location.Folder is null ? location.Path! : knownFolders.Resolve(location.Folder)); }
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
        var mode = new ComboBox { Header = "Location mode", ItemsSource = Enum.GetValues<FolderLocationMode>() };
        var path = new TextBox { Header = "Custom absolute folder path" };
        var order = new NumberBox { Header = "Sidebar position", Minimum = 1, Maximum = settings.Folders.Count, SmallChange = 1 };
        void Load()
        {
            if (picker.SelectedItem is not KnownFolder f) return;
            name.Text = f.Name; visible.IsChecked = f.Visible; mode.SelectedItem = f.Mode; path.Text = f.CustomPath; order.Value = settings.Folders.IndexOf(f) + 1;
        }
        picker.SelectionChanged += (_, _) => Load();
        foreach (var control in new UIElement[] { picker, name, visible, mode, path, order }) panel.Children.Add(control);
        Load();
        var dialog = new ContentDialog { Title = "Known folders", Content = panel, PrimaryButtonText = "Save", CloseButtonText = "Cancel", XamlRoot = Root.XamlRoot };
        dialog.PrimaryButtonClick += (_, args) =>
        {
            if (picker.SelectedItem is not KnownFolder f || string.IsNullOrWhiteSpace(name.Text)) { args.Cancel = true; return; }
            if (mode.SelectedItem is FolderLocationMode.Custom && (!Path.IsPathFullyQualified(path.Text) || !Directory.Exists(path.Text)))
            { args.Cancel = true; path.Header = "Enter an existing absolute folder path"; return; }
            f.Name = name.Text.Trim(); f.Visible = visible.IsChecked == true; f.Mode = (FolderLocationMode)mode.SelectedItem; f.CustomPath = path.Text;
            settings.Folders.Remove(f);
            settings.Folders.Insert(Math.Clamp(double.IsNaN(order.Value) ? 0 : (int)order.Value - 1, 0, settings.Folders.Count), f);
            Save(); RefreshSidebar();
        };
        await dialog.ShowAsync();
    }
}
