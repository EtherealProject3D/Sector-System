using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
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
    private CancellationTokenSource? previewRequest;
    private bool live;
    private XamlRoot? watchedRoot;
    private double scale;
    private static AppearanceSettings appearance = new();
    [Flags]
    private enum Changes { Folders = 1, Thumbnails = 2, Associations = 4 }
    private static event Action<Changes>? AppearanceChanged;
    internal ImageSource? CurrentImage => image.Source;

    internal static void RefreshAssociations()
    {
        ShellIconService.Clear();
        PreviewService.Clear();
        AppearanceChanged?.Invoke(Changes.Associations);
    }

    private void OnAppearanceChanged(Changes changes)
    {
        if (changes.HasFlag(Changes.Associations) || (changes.HasFlag(Changes.Folders) && IsDirectory) ||
            (changes.HasFlag(Changes.Thumbnails) && PreviewPhotos && !IsDirectory && ViewFilter.SupportsThumbnail(Path)))
            Refresh();
    }

    public static void Configure(AppearanceSettings value)
    {
        bool folders = appearance.BlueFolders != value.BlueFolders;
        bool thumbnails = appearance.PhotoThumbnails != value.PhotoThumbnails;
        if (!folders && !thumbnails) return;
        appearance = value.Clone();
        if (thumbnails) PreviewService.Clear();
        AppearanceChanged?.Invoke((folders ? Changes.Folders : 0) | (thumbnails ? Changes.Thumbnails : 0));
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
        AutomationProperties.SetAccessibilityView(image, AccessibilityView.Raw);
        AutomationProperties.SetAccessibilityView(fallback, AccessibilityView.Raw);
        var grid = new Grid(); grid.Children.Add(fallback); grid.Children.Add(image); Content = grid;
        SizeChanged += (_, _) => Refresh();
        Loaded += (_, _) =>
        {
            live=true; AppearanceChanged-=OnAppearanceChanged;AppearanceChanged+=OnAppearanceChanged;
            try { watchedRoot=XamlRoot;if(watchedRoot is not null){scale=watchedRoot.RasterizationScale;watchedRoot.Changed+=RootChanged;} }
            catch(Exception ex)when(ImageErrors.IsRecoverable(ex)){watchedRoot=null;}
            Refresh();
        };
        Unloaded += (_, _) =>
        {
            live=false;request++;AppearanceChanged-=OnAppearanceChanged;
            previewRequest?.Cancel();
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
    private bool queued;

    private void Refresh()
    {
        if (!live) return;
        request++;
        previewRequest?.Cancel();
        if (queued) return;
        // Several bindings and the final size arrive together when a row is
        // realized or recycled. Only look up the last visible combination.
        try
        {
            image.Source = null;
            fallback.Visibility = Visibility.Visible;
            queued = DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, LoadVisible);
        }
        catch (Exception ex) when (ImageErrors.IsRecoverable(ex)) { }
    }

    private async void LoadVisible()
    {
        queued = false;
        if (!live) return;
        var version = request;
        CancellationTokenSource? pendingPreview = null;
        try
        {
            fallback.Glyph = FallbackGlyph;
            fallback.FontSize = Math.Max(12, Math.Min(ActualWidth, ActualHeight) * 0.78);
            var pixels = Math.Clamp((int)Math.Ceiling(Math.Max(ActualWidth, ActualHeight) *
                (XamlRoot?.RasterizationScale ?? 1)), 32, 512);

            bool showThumbnail = PreviewPhotos && appearance.PhotoThumbnails && !IsDirectory && ViewFilter.SupportsThumbnail(Path);
            ImageSource? source = null;
            if (!string.IsNullOrEmpty(CustomIcon) || showThumbnail)
            {
                previewRequest = pendingPreview = new();
                var token = pendingPreview.Token;
                if (!string.IsNullOrEmpty(CustomIcon))
                    source = await PreviewService.GetAsync(CustomIcon, false, pixels, token);
                if (version != request || !live) return;
                if (source is null && showThumbnail)
                    source = await PreviewService.GetAsync(Path, true, pixels, token);
                if (version != request || !live) return;
            }

            source ??= await ShellIconService.GetAsync(Path, IsDirectory, appearance.BlueFolders, pixels);
            if (version != request || !live) return;
            image.Source = source;
            fallback.Visibility = source is null ? Visibility.Visible : Visibility.Collapsed;
        }
        catch (OperationCanceledException) when (pendingPreview?.IsCancellationRequested == true) { }
        catch (Exception ex) when (ImageErrors.IsRecoverable(ex)) { }
        finally
        {
            if (ReferenceEquals(previewRequest, pendingPreview)) previewRequest = null;
            pendingPreview?.Dispose();
        }
    }
}
