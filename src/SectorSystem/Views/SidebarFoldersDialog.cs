using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using SectorSystem.Models;
using SectorSystem.Services;
namespace SectorSystem.Views;

public sealed class SidebarFoldersDialog : ContentDialog
{
    public Guid? SelectedShortcutId { get; private set; }
    public SidebarFoldersDialog(IEnumerable<KnownFolder> current, Action<SidebarEditor> commit, nint windowHandle, Guid? selectedId = null)
    {
        DialogAccent.Apply(this);
        Title = "Sidebar folders"; PrimaryButtonText = "Save"; CloseButtonText = "Cancel";
        var editor = new SidebarEditor(current);
        var resolver = new KnownFolderService();
        var picker = new ComboBox { Header = "Folder shortcuts", ItemsSource = editor.Items, DisplayMemberPath = nameof(KnownFolder.Name) };
        var name = new TextBox { Header = "Sidebar name" };
        var visible = new CheckBox { Content = "Show in sidebar" };
        var icon = new TextBox { Header = "Custom icon (optional)", PlaceholderText = @"C:\Icons\Documents.png" };
        var browseIcon = new Button { Content = "Custom image..." };
        var windowsIcons = new Button { Content = "Windows icons..." };
        var resetIcon = new Button { Content = "Use default icon" };
        var mode = new ComboBox { Header = "Folder location", ItemsSource = new[] { "Follow Windows", "Original local folder", "Custom folder" } };
        var path = new TextBox { Header = "Custom folder path", PlaceholderText = @"C:\Projects or \\server\share" };
        var preview = new TextBlock { TextWrapping = TextWrapping.Wrap, MaxWidth = 440 };
        var error = new TextBlock { TextWrapping = TextWrapping.Wrap, MaxWidth = 440 };
        var add = new Button { Content = "Add custom folder" };
        var remove = new Button { Content = "Remove shortcut" };
        var up = new Button { Content = "Move up" };
        var down = new Button { Content = "Move down" };
        var reset = new Button { Content = "Follow Windows location" };
        var type = new TextBlock();
        var loading = false;
        KnownFolder? Selected() => picker.SelectedItem as KnownFolder;
        void Preview()
        {
            if (Selected() is not { } item) { preview.Text = ""; return; }
            try { preview.Text = "Folder path: " + resolver.Resolve(item); }
            catch (Exception ex) when (ex is IOException or ArgumentException or UnauthorizedAccessException or System.Runtime.InteropServices.COMException)
            { preview.Text = ex.Message; }
        }
        void Load()
        {
            loading = true;
            var item = Selected();
            SelectedShortcutId = item?.Id;
            name.IsEnabled = visible.IsEnabled = item is not null;
            icon.IsEnabled = browseIcon.IsEnabled = windowsIcons.IsEnabled = resetIcon.IsEnabled = item is not null;
            icon.Text = item?.IconPath ?? "";
            mode.IsEnabled = reset.IsEnabled = item is { IsCustomShortcut: false };
            remove.IsEnabled = item?.IsCustomShortcut == true;
            path.IsEnabled = item is not null && (item.IsCustomShortcut || item.Mode == FolderLocationMode.Custom);
            up.IsEnabled = item is not null && editor.Items.IndexOf(item) > 0;
            down.IsEnabled = item is not null && editor.Items.IndexOf(item) < editor.Items.Count - 1;
            name.Text = item?.Name ?? ""; visible.IsChecked = item?.Visible ?? false;
            mode.SelectedIndex = item is null ? -1 : (int)item.Mode;
            path.Text = item?.CustomPath ?? "";
            type.Text = item is null ? "Add a folder shortcut to begin." : item.IsCustomShortcut ? "Custom folder shortcut" : "Windows Known Folder";
            loading = false;
            Preview();
        }
        void Edit()
        {
            if (loading || Selected() is not { } item) return;
            item.Name = name.Text;
            item.Visible = visible.IsChecked == true;
            if (mode.SelectedIndex >= 0) item.Mode = item.IsCustomShortcut ? FolderLocationMode.Custom : (FolderLocationMode)mode.SelectedIndex;
            item.CustomPath = path.Text;
            item.IconPath = icon.Text;
            path.IsEnabled = item.IsCustomShortcut || item.Mode == FolderLocationMode.Custom;
            error.Text = "";
            Preview();
        }
        picker.SelectionChanged += (_, _) => Load();
        name.TextChanged += (_, _) => Edit();
        visible.Checked += (_, _) => Edit(); visible.Unchecked += (_, _) => Edit();
        mode.SelectionChanged += (_, _) => Edit(); path.TextChanged += (_, _) => Edit();
        icon.TextChanged += (_, _) => Edit();
        resetIcon.Click += (_, _) => icon.Text = "";
        windowsIcons.Click += (_, _) =>
        {
            try { var choice = WindowsIconPicker.Choose(windowHandle, icon.Text); if (choice is not null) icon.Text = choice; }
            catch (Exception ex) when (ex is IOException or ArgumentException or System.Runtime.InteropServices.COMException)
            { error.Text = "Windows icons could not be opened. " + ex.Message; }
        };
        browseIcon.Click += async (_, _) =>
        {
            var selected = Selected();
            if (selected is null) return;
            browseIcon.IsEnabled = false;
            try
            {
                var filePicker = new Windows.Storage.Pickers.FileOpenPicker();
                WinRT.Interop.InitializeWithWindow.Initialize(filePicker, windowHandle);
                foreach (var extension in new[] { ".png", ".jpg", ".jpeg", ".bmp", ".ico" }) filePicker.FileTypeFilter.Add(extension);
                var file = await filePicker.PickSingleFileAsync();
                if (file is not null && ReferenceEquals(selected, Selected())) icon.Text = file.Path;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or System.Runtime.InteropServices.COMException)
            { error.Text = "The icon picker could not open. Enter the full image path instead. " + ex.Message; }
            finally { browseIcon.IsEnabled = Selected() is not null; }
        };
        add.Click += (_, _) =>
        {
            picker.SelectedItem = editor.AddCustom();
            Load(); name.Focus(FocusState.Programmatic); name.SelectAll();
        };
        remove.Click += (_, _) =>
        {
            if (Selected() is not { } item) return;
            var index = editor.Items.IndexOf(item);
            if (editor.RemoveCustom(item)) picker.SelectedIndex = Math.Min(index, editor.Items.Count - 1);
            Load();
        };
        up.Click += (_, _) => { if (Selected() is { } item) { editor.Move(item, -1); picker.SelectedItem = item; Load(); } };
        down.Click += (_, _) => { if (Selected() is { } item) { editor.Move(item, 1); picker.SelectedItem = item; Load(); } };
        reset.Click += (_, _) => { if (Selected() is { } item) { editor.FollowWindows(item); Load(); } };
        var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        actions.Children.Add(add); actions.Children.Add(remove);
        var ordering = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        ordering.Children.Add(up); ordering.Children.Add(down);
        var note = new TextBlock { Text = "Removing a custom shortcut keeps its files. Hide Windows Known Folders with the visibility option. Missing or disconnected locations may stay saved.",
            TextWrapping = TextWrapping.Wrap, MaxWidth = 440 };
        var panel = new StackPanel { Spacing = 10 };
        var iconActions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        iconActions.Children.Add(windowsIcons); iconActions.Children.Add(browseIcon); iconActions.Children.Add(resetIcon);
        foreach (var control in new UIElement[] { picker, actions, type, name, visible, ordering, icon, iconActions, mode, path, preview, reset, note, error })
            panel.Children.Add(control);
        Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        picker.SelectedItem = editor.Items.FirstOrDefault(item => item.Id == selectedId) ?? editor.Items.FirstOrDefault();
        Load();
        PrimaryButtonClick += (_, args) =>
        {
            try { commit(editor); }
            catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException)
            { args.Cancel = true; error.Text = ex.Message; }
        };
    }
}
