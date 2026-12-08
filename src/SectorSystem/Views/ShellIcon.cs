using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using SectorSystem.Services;

namespace SectorSystem.Views;

public sealed class ShellIcon : UserControl
{
    private readonly Image image = new();
    private readonly FontIcon fallback = new() { Glyph = "\uE8B7", FontSize = 20 };
    private long request;
    public static readonly DependencyProperty PathProperty = DependencyProperty.Register(nameof(Path), typeof(string),
        typeof(ShellIcon), new PropertyMetadata("", Changed));
    public static readonly DependencyProperty IsDirectoryProperty = DependencyProperty.Register(nameof(IsDirectory), typeof(bool),
        typeof(ShellIcon), new PropertyMetadata(true, Changed));
    public static readonly DependencyProperty FallbackGlyphProperty = DependencyProperty.Register(nameof(FallbackGlyph), typeof(string),
        typeof(ShellIcon), new PropertyMetadata("\uE8B7", Changed));
    public string Path { get => (string)GetValue(PathProperty); set => SetValue(PathProperty, value); }
    public bool IsDirectory { get => (bool)GetValue(IsDirectoryProperty); set => SetValue(IsDirectoryProperty, value); }
    public string FallbackGlyph { get => (string)GetValue(FallbackGlyphProperty); set => SetValue(FallbackGlyphProperty, value); }
    public ShellIcon()
    {
        var grid = new Grid(); grid.Children.Add(fallback); grid.Children.Add(image); Content = grid;
        Loaded += (_, _) => Refresh();
        Unloaded += (_, _) => { request++; image.Source = null; };
    }
    private static void Changed(DependencyObject sender, DependencyPropertyChangedEventArgs args) => ((ShellIcon)sender).Refresh();
    private async void Refresh()
    {
        var version = ++request;
        image.Source = null; fallback.Glyph = FallbackGlyph; fallback.Visibility = Visibility.Visible;
        if (!IsLoaded) return;
        var source = await ShellIconService.GetAsync(Path, IsDirectory);
        if (version != request || !IsLoaded) return;
        image.Source = source;
        fallback.Visibility = source is null ? Visibility.Visible : Visibility.Collapsed;
    }
}
