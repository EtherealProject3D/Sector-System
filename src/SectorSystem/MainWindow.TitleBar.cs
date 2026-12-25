using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;
using SectorSystem.Services;
using SectorSystem.Views;
using SectorSystem.ViewModels;
using Windows.Foundation;
using Windows.Graphics;

namespace SectorSystem;

public sealed partial class MainWindow
{
    private const double MinimumTitleStripHeight = 44;
    private AppWindowTitleBar? integratedTitleBar;
    private XamlRoot? titleBarRoot;

    private void InitializeTitleBar()
    {
        if (!AppWindowTitleBar.IsCustomizationSupported()) return;

        ExtendsContentIntoTitleBar = true;
        var appWindow = AppWindow;
        integratedTitleBar = appWindow.TitleBar;
        integratedTitleBar.PreferredHeightOption = TitleBarHeightOption.Tall;
        SetTitleBar(TitleDragRegion);
        appWindow.Changed += TitleBarWindowChanged;
        Root.Loaded += TitleBarLoaded;
        Closed += (_, _) =>
        {
            appWindow.Changed -= TitleBarWindowChanged;
            if (titleBarRoot != null) titleBarRoot.Changed -= TitleBarRootChanged;
        };
    }

    private void TitleBarLoaded(object sender, RoutedEventArgs args)
    {
        var current = Root.XamlRoot;
        if (titleBarRoot != current)
        {
            if (titleBarRoot != null) titleBarRoot.Changed -= TitleBarRootChanged;
            titleBarRoot = current;
            if (titleBarRoot != null) titleBarRoot.Changed += TitleBarRootChanged;
        }
        UpdateTitleBarMetrics();
    }

    private void TitleBarWindowChanged(AppWindow sender, AppWindowChangedEventArgs args)
    {
        if (args.DidSizeChange || args.DidPositionChange || args.DidPresenterChange)
            UpdateTitleBarMetrics();
    }

    private void TitleBarRootChanged(XamlRoot sender, XamlRootChangedEventArgs args) => UpdateTitleBarMetrics();

    private void UpdateTitleBarMetrics()
    {
        if (integratedTitleBar == null || Root.XamlRoot is not { } root) return;

        var scale = root.RasterizationScale;
        // Caption insets are physical pixels. The XAML strip and brand use effective pixels.
        double right = Math.Ceiling(integratedTitleBar.RightInset / scale) + 6;
        double left = Math.Ceiling(integratedTitleBar.LeftInset / scale) + 8;
        double height = Math.Max(MinimumTitleStripHeight, Math.Ceiling(integratedTitleBar.Height / scale));

        if (CaptionInset.Width.Value != right) CaptionInset.Width = new GridLength(right);
        if (WindowBrand.Margin.Left != left) WindowBrand.Margin = new Thickness(left, 0, 8, 0);
        if (TitleBarFooter.Height != height) TitleBarFooter.Height = height;
        if (BrandRow.Height.Value != height) BrandRow.Height = new GridLength(height);
    }

    private void UpdateTitleBarColors(Windows.UI.Color background)
    {
        if (integratedTitleBar == null || new Windows.UI.ViewManagement.AccessibilitySettings().HighContrast) return;

        var foreground = background.R * 299 + background.G * 587 + background.B * 114 >= 150000
            ? Microsoft.UI.Colors.Black : Microsoft.UI.Colors.White;
        integratedTitleBar.ButtonBackgroundColor = Microsoft.UI.Colors.Transparent;
        integratedTitleBar.ButtonInactiveBackgroundColor = Microsoft.UI.Colors.Transparent;
        integratedTitleBar.ButtonForegroundColor = foreground;
        integratedTitleBar.ButtonInactiveForegroundColor = foreground;
    }

    private static void SetTabHeader(TabViewItem item, TabViewModel model)
    {
        Binding TitleBinding() => new()
        {
            Source = model, Path = new PropertyPath(nameof(TabViewModel.Title)), Mode = BindingMode.OneWay
        };
        item.Header = new TabTitleVisual(TitleBinding(), model);
        item.SetBinding(AutomationProperties.NameProperty, TitleBinding());
        var tooltip = new TextBlock();
        tooltip.SetBinding(TextBlock.TextProperty, TitleBinding());
        ToolTipService.SetToolTip(item, tooltip);
    }

    private void UpdateTabHeaders()
    {
        foreach (var item in Tabs.TabItems.OfType<TabViewItem>())
            if (item.Header is TabTitleVisual title) title.Selected = ReferenceEquals(item, Tabs.SelectedItem);
    }

    private sealed class TabTitleVisual : Grid
    {
        private readonly TextBlock label = new() { TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
        private readonly Border indicator = new()
        {
            Height = 2, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, -3),
            Background = (Brush)Application.Current.Resources["SectorAccentBrush"],
            Visibility = Visibility.Collapsed, IsHitTestVisible = false
        };

        private readonly TabViewModel model;

        public TabTitleVisual(Binding title, TabViewModel model)
        {
            MaxWidth = 220;
            Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
            ColumnSpacing = 6;
            ColumnDefinitions.Add(new() { Width = GridLength.Auto });
            ColumnDefinitions.Add(new() { Width = new GridLength(1, GridUnitType.Star) });
            this.model = model;
            label.SetBinding(TextBlock.TextProperty, title);
            SetColumn(label, 1);
            SetColumnSpan(indicator, 2);
            Children.Add(label);
            Children.Add(indicator);
            RefreshLocationIcon();
        }

        public ShellIcon? LocationIcon { get; private set; }

        public void RefreshLocationIcon()
        {
            if (LocationIcon is not null) Children.Remove(LocationIcon);
            var icon = new ShellIcon
            {
                Width = 16, Height = 16, VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false
            };
            icon.SetBinding(ShellIcon.PathProperty, new Binding
            {
                Source = model, Path = new PropertyPath(nameof(TabViewModel.IconLocation)), Mode = BindingMode.OneWay
            });
            AutomationProperties.SetAccessibilityView(icon, Microsoft.UI.Xaml.Automation.Peers.AccessibilityView.Raw);
            LocationIcon = icon;
            Children.Insert(0, icon);
        }

        public bool Selected
        {
            get => indicator.Visibility == Visibility.Visible;
            set
            {
                indicator.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
                label.FontWeight = value ? Microsoft.UI.Text.FontWeights.SemiBold : Microsoft.UI.Text.FontWeights.Normal;
            }
        }
    }

    public async Task<bool> VerifyTitleBarAsync()
    {
        if (integratedTitleBar == null || !ExtendsContentIntoTitleBar) return false;
        var initial = (TabViewItem)Tabs.SelectedItem;
        var initialModel = SelectedTab;
        var initialSize = AppWindow.Size;
        var restored = AppWindow.Presenter is OverlappedPresenter { State: OverlappedPresenterState.Restored };
        var created = new List<TabViewItem>();

        bool CheckGeometry()
        {
            Root.UpdateLayout();
            if (Root.XamlRoot is not { } root) return false;
            var footer = TitleBarFooter.TransformToVisual(Root)
                .TransformBounds(new Rect(0, 0, TitleBarFooter.ActualWidth, TitleBarFooter.ActualHeight));
            var drag = TitleDragRegion.TransformToVisual(Root)
                .TransformBounds(new Rect(0, 0, TitleDragRegion.ActualWidth, TitleDragRegion.ActualHeight));
            double captionStart = (AppWindow.ClientSize.Width - integratedTitleBar.RightInset) / root.RasterizationScale;
            return integratedTitleBar.RightInset > 0 && footer.Y <= 2 && footer.Height >= MinimumTitleStripHeight
                && drag.Width >= 27 && drag.Height >= MinimumTitleStripHeight
                && drag.X >= footer.X - 1 && drag.Right <= captionStart + 1
                && initial.Header is TabTitleVisual && Tabs.SelectedItem is TabViewItem { Header: TabTitleVisual { Selected: true } };
        }

        try
        {
            if (!CheckGeometry()) throw new InvalidOperationException("Title strip, drag space or caption reservation is invalid.");
            if (restored)
            {
                var scale = Root.XamlRoot.RasterizationScale;
                AppWindow.Resize(new SizeInt32(Math.Min(initialSize.Width, (int)Math.Ceiling(660 * scale)), initialSize.Height));
            }
            // Keep concurrent opens, but don't duplicate a tab while its startup
            // navigation can still replace the test folder and view.
            var opening = new List<Task<TabViewItem>>();
            for (int i = 0; i < 5; i++)
            {
                opening.Add(OpenTabAsync());
                created.Add((TabViewItem)Tabs.SelectedItem);
            }
            await Task.WhenAll(opening);
            if (!CheckGeometry()) throw new InvalidOperationException("Tabs or controls overlap native captions at the narrow width.");
            await VerifyTabActionsAsync(initial, created);
            Tabs.SelectedItem = initial;
            return ReferenceEquals(SelectedTab, initialModel)
                && initial.Header is TabTitleVisual { Selected: true }
                && created.All(tab => tab.Header is TabTitleVisual { Selected: false });
        }
        finally
        {
            foreach (var item in created) CloseTab(item);
            if (restored) AppWindow.Resize(initialSize);
        }
    }
}
