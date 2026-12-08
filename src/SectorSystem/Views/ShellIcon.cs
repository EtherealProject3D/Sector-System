using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using SectorSystem.Services;
using SectorSystem.Models;

namespace SectorSystem.Views;

public sealed class ShellIcon : UserControl
{
    private readonly Image image = new();
    private readonly FontIcon fallback = new() { Glyph = "\uE8B7", FontSize = 20 };
    private long request;
    private XamlRoot? watchedRoot;
    private double scale;
    private static AppearanceSettings appearance = new();
    private static event Action? AppearanceChanged;
    public static void Configure(AppearanceSettings value)
    { appearance = value.Clone(); PreviewService.Clear(); AppearanceChanged?.Invoke(); }
    public static readonly DependencyProperty CustomIconProperty = DependencyProperty.Register(nameof(CustomIcon), typeof(string),
        typeof(ShellIcon), new PropertyMetadata("", Changed));
    public static readonly DependencyProperty PreviewPhotosProperty = DependencyProperty.Register(nameof(PreviewPhotos), typeof(bool),
        typeof(ShellIcon), new PropertyMetadata(false, Changed));
    public string CustomIcon { get => (string)GetValue(CustomIconProperty); set => SetValue(CustomIconProperty, value); }
    public bool PreviewPhotos { get => (bool)GetValue(PreviewPhotosProperty); set => SetValue(PreviewPhotosProperty, value); }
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
        SizeChanged += (_, _) => Refresh();
        Loaded += (_, _) => { AppearanceChanged -= Refresh; AppearanceChanged += Refresh; watchedRoot = XamlRoot; if(watchedRoot is not null) { scale = watchedRoot.RasterizationScale; watchedRoot.Changed += RootChanged; } Refresh(); };
        Unloaded += (_, _) => { AppearanceChanged -= Refresh; if(watchedRoot is not null)watchedRoot.Changed -= RootChanged; watchedRoot = null; request++; image.Source = null; };
    }
    private void RootChanged(XamlRoot sender, XamlRootChangedEventArgs args)
    { if(Math.Abs(sender.RasterizationScale-scale)>0.001) { scale=sender.RasterizationScale;Refresh(); } }
    private static void Changed(DependencyObject sender, DependencyPropertyChangedEventArgs args) => ((ShellIcon)sender).Refresh();
    private async void Refresh()
    {
        var version = ++request;
        image.Source = null; fallback.Glyph = FallbackGlyph; fallback.Visibility = Visibility.Visible;
        if (!IsLoaded) return;
        var pixels = Math.Clamp((int)Math.Ceiling(Math.Max(ActualWidth, ActualHeight) * (XamlRoot?.RasterizationScale ?? 1)), 32, 512);
        var source = !string.IsNullOrEmpty(CustomIcon) ? await PreviewService.GetAsync(CustomIcon, false, pixels) : null;
        if (version != request || !IsLoaded) return;
        if (source is null && PreviewPhotos && appearance.PhotoThumbnails && !IsDirectory)
            source = await PreviewService.GetAsync(Path, true, pixels);
        if (version != request || !IsLoaded) return;
        source ??= await ShellIconService.GetAsync(Path, IsDirectory, appearance.BlueFolders, pixels);
        if (version != request || !IsLoaded) return;
        image.Source = source;
        fallback.Visibility = source is null ? Visibility.Visible : Visibility.Collapsed;
    }
}
