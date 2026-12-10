using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using SectorSystem.Services;
using SectorSystem.Models;

namespace SectorSystem.Views;

public sealed class ShellIcon : UserControl
{
    private readonly Image image = new() { Stretch = Stretch.Uniform };
    private readonly FontIcon fallback = new() { Glyph = "\uE8B7", FontSize = 20 };
    private long request;
    private bool live;
    private XamlRoot? watchedRoot;
    private double scale;
    private static AppearanceSettings appearance = new();
    private static event Action? AppearanceChanged;
    public static void Configure(AppearanceSettings value)
    {
        if (appearance.BlueFolders == value.BlueFolders && appearance.PhotoThumbnails == value.PhotoThumbnails) return;
        appearance = value.Clone();
        PreviewService.Clear();
        AppearanceChanged?.Invoke();
    }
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
        Loaded += (_, _) =>
        {
            live=true; AppearanceChanged-=Refresh;AppearanceChanged+=Refresh;
            try { watchedRoot=XamlRoot;if(watchedRoot is not null){scale=watchedRoot.RasterizationScale;watchedRoot.Changed+=RootChanged;} }
            catch(Exception ex)when(ImageErrors.IsRecoverable(ex)){watchedRoot=null;}
            Refresh();
        };
        Unloaded += (_, _) =>
        {
            live=false;request++;AppearanceChanged-=Refresh;
            var previous=watchedRoot;watchedRoot=null;
            try {if(previous is not null)previous.Changed-=RootChanged;image.Source=null;}
            catch(Exception ex)when(ImageErrors.IsRecoverable(ex)) { }
        };
    }
    private void RootChanged(XamlRoot sender,XamlRootChangedEventArgs args)
    {
        if(!live)return;
        try {if(Math.Abs(sender.RasterizationScale-scale)>0.001){scale=sender.RasterizationScale;Refresh();}}
        catch(Exception ex)when(ImageErrors.IsRecoverable(ex)) { }
    }
    private static void Changed(DependencyObject sender, DependencyPropertyChangedEventArgs args) => ((ShellIcon)sender).Refresh();
    private async void Refresh()
    {
        if(!live)return;
        try
        {
        var version = ++request;
        image.Source = null; fallback.Glyph = FallbackGlyph; fallback.Visibility = Visibility.Visible;
        if (!live) return;
        fallback.FontSize = Math.Max(12, Math.Min(ActualWidth, ActualHeight) * 0.78);
        var pixels = Math.Clamp((int)Math.Ceiling(Math.Max(ActualWidth, ActualHeight) * (XamlRoot?.RasterizationScale ?? 1)), 32, 512);
        var source = !string.IsNullOrEmpty(CustomIcon) ? await PreviewService.GetAsync(CustomIcon, false, pixels) : null;
        if (version != request || !live) return;
        if (source is null && PreviewPhotos && appearance.PhotoThumbnails && !IsDirectory)
            source = await PreviewService.GetAsync(Path, true, pixels);
        if (version != request || !live) return;
        source ??= await ShellIconService.GetAsync(Path, IsDirectory, appearance.BlueFolders, pixels);
        if (version != request || !live) return;
        image.Source = source;
        fallback.Visibility = source is null ? Visibility.Visible : Visibility.Collapsed;
        }
        catch(Exception ex)when(ImageErrors.IsRecoverable(ex)) { }
    }
}
