using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using SectorSystem.Models;
namespace SectorSystem.Views;

public sealed class AppearanceDialog : ContentDialog
{
    public AppearanceDialog(AppearanceSettings current, Action<AppearanceSettings> commit)
    {
        Title = "Appearance"; PrimaryButtonText = "Save"; CloseButtonText = "Cancel";
        var theme = new ComboBox { Header = "Theme", ItemsSource = new[] { "Follow Windows", "Light", "Dark" }, SelectedIndex = (int)current.Theme };
        var colors = new[] { current.Accent, current.Background, current.Sidebar, current.Text };
        var labels = new[] { "Accent", "Window background", "Sidebar background", "Text" };
        var fields = labels.Select((label, i) => new TextBox { Header = label, Text = colors[i], PlaceholderText = "#RRGGBB - blank follows theme" }).ToArray();
        var blue = new CheckBox { Content = "Use Sector blue for ordinary folder icons", IsChecked = current.BlueFolders };
        var photos = new CheckBox { Content = "Show photo thumbnails in an icon grid", IsChecked = current.PhotoThumbnails };
        var error = new TextBlock { TextWrapping = TextWrapping.Wrap, MaxWidth = 440 };
        var roles = new ComboBox { Header = "Color to edit", ItemsSource = labels, SelectedIndex = 0 };
        var picker = new ColorPicker { IsAlphaEnabled = false, MaxWidth = 400 };
        var selecting = false;
        void LoadColor()
        {
            selecting = true;
            try { var value = AppearanceSettings.Color(fields[roles.SelectedIndex].Text); picker.Color = Parse(value == "" ? "#4488DD" : value); }
            catch (ArgumentException) { }
            finally { selecting = false; }
        }
        roles.SelectionChanged += (_, _) => LoadColor();
        picker.ColorChanged += (_, args) =>
        { if (!selecting && roles.SelectedIndex >= 0) fields[roles.SelectedIndex].Text = $"#{args.NewColor.R:X2}{args.NewColor.G:X2}{args.NewColor.B:X2}"; };
        var pickerPanel = new StackPanel { Spacing = 8 }; pickerPanel.Children.Add(roles); pickerPanel.Children.Add(picker);
        var reset = new Button { Content = "Reset colors to theme defaults" };
        reset.Click += (_, _) => { foreach (var field in fields) field.Text = ""; LoadColor(); };
        var panel = new StackPanel { Spacing = 12 };
        panel.Children.Add(theme);
        foreach (var field in fields) panel.Children.Add(field);
        panel.Children.Add(new Expander { Header = "Choose colors visually", Content = pickerPanel });
        panel.Children.Add(reset); panel.Children.Add(blue); panel.Children.Add(photos);
        panel.Children.Add(new TextBlock { Text = "Colors and icons affect only Sector. Photo previews use locally available files; unavailable photos keep their file icon.", TextWrapping = TextWrapping.Wrap, MaxWidth = 440 });
        panel.Children.Add(error);
        Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        LoadColor();
        PrimaryButtonClick += (_, args) =>
        {
            try
            {
                commit(new AppearanceSettings { Theme = (ThemeMode)theme.SelectedIndex, Accent = fields[0].Text,
                    Background = fields[1].Text, Sidebar = fields[2].Text, Text = fields[3].Text,
                    BlueFolders = blue.IsChecked == true, PhotoThumbnails = photos.IsChecked == true }.Normalize());
            }
            catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException)
            { args.Cancel = true; error.Text = ex.Message; }
        };
    }
    internal static Windows.UI.Color Parse(string color) => Windows.UI.Color.FromArgb(255,
        Convert.ToByte(color.Substring(1, 2), 16), Convert.ToByte(color.Substring(3, 2), 16), Convert.ToByte(color.Substring(5, 2), 16));
}
