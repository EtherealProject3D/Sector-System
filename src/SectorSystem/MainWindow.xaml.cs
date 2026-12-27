using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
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
    private readonly SettingsService settingsService;
    private readonly KnownFolderService knownFolders = new();
    private readonly AppSettings settings;
    private readonly Dictionary<TabViewModel, (Grid Layout, BrowserPane Left, BrowserPane Right, Grid RightLayout, PaneDivider Divider)> paneViews = [];
    private readonly BatchRenameHistory batchRenameHistory = new();
    private readonly TransferHistory transferHistory = new();
    private bool dialogOpen;
    private SettingsWindow? settingsWindow;
    private AppearanceSettings? appearancePreview;
    private bool browserClosing;
    private readonly AssociationWatcher associations;
    private CancellationTokenSource? refreshingTypes;

    private async void RefreshAssociations()
    {
        if (browserClosing) return;
        refreshingTypes?.Cancel();
        using var pending = refreshingTypes = new CancellationTokenSource();
        try
        {
            ShellIcon.RefreshAssociations();
            await ShellIconPixels.RefreshTypesAsync(pending.Token);
            foreach (var pair in paneViews.Values)
            {
                pair.Left.RefreshTypeDescriptions();
                pair.Right.RefreshTypeDescriptions();
            }
            DiagnosticLog.Capture("associations-refreshed");
        }
        catch (Exception ex) when (ImageErrors.IsRecoverable(ex))
        {
            DiagnosticLog.Capture("association-refresh-interrupted", ex.GetType().Name);
        }
        finally { if (refreshingTypes == pending) refreshingTypes = null; }
    }

    private void ChangeThumbnails(bool enabled)
    {
        var next = settings.Appearance.Clone();
        next.PhotoThumbnails = enabled;
        try { settingsService.SaveAppearance(settings, next); }
        catch (Exception ex) when (ImageErrors.IsRecoverable(ex))
        {
            SetStatus("Could not save Show thumbnails. " + ex.Message);
            return;
        }
        settingsWindow?.SyncThumbnails(enabled);
        if (appearancePreview != null) appearancePreview.PhotoThumbnails = enabled;
        ShellIcon.Configure(appearancePreview ?? settings.Appearance);
        foreach (var tab in paneViews.Keys) tab.Left.PhotoThumbnails = tab.Right.PhotoThumbnails = enabled;
    }
    private ToggleButton DualPaneToggle => LeftSidebar.DualPaneToggle;

    private void Settings_Click(object sender, RoutedEventArgs e) => OpenSettings();

    private SettingsWindow OpenSettings(int category = 0, Guid? shortcut = null)
    {
        if (settingsWindow == null)
        {
            var window = new SettingsWindow(settings, CommitSettingsDraft, appearance =>
            {
                appearancePreview = appearance;
                ApplyAppearance();
            }, SaveSettingsPlacement, SetStatus, Close);
            settingsWindow = window;
            window.Closed += (_, _) =>
            {
                settingsWindow = null;
                appearancePreview = null;
                if (!browserClosing) ApplyAppearance();
            };
        }
        settingsWindow.ShowCategory(category, shortcut);
        return settingsWindow;
    }

    private void CommitSettingsDraft(SettingsDraft draft)
    {
        windowState.CaptureSafely();
        var previousFolders = settings.Folders;
        var previousView = settings.DefaultFolderView;
        var previousDensity = settings.Density;
        var previousVisibility = (settings.ShowHiddenItems, settings.ShowProtectedSystemItems);
        BrowserShortcuts.Validate(draft.Values.KeyboardShortcuts);
        var previousShortcuts = settings.KeyboardShortcuts;
        var previousCommands = settings.HiddenCommands;
        draft.Apply(settings, settingsService.Save);
        bool shortcutsChanged = !ReferenceEquals(previousShortcuts, settings.KeyboardShortcuts);
        if (shortcutsChanged) ApplyShortcuts();
        appearancePreview = null;
        ApplyAppearance();
        bool visibilityChanged = previousVisibility != (settings.ShowHiddenItems, settings.ShowProtectedSystemItems);
        if (!ReferenceEquals(previousFolders, settings.Folders) || visibilityChanged) RefreshSidebar();
        if (shortcutsChanged || previousDensity != settings.Density || !ReferenceEquals(previousCommands, settings.HiddenCommands))
            RefreshBrowserOptions();
        bool defaultViewChanged = previousView != settings.DefaultFolderView;
        if (defaultViewChanged || visibilityChanged)
        {
            foreach (var tab in paneViews.Keys)
            foreach (var pane in new[] { tab.Left, tab.Right })
            {
                pane.SetItemVisibility(settings.ShowHiddenItems, settings.ShowProtectedSystemItems);
                if (defaultViewChanged && !pane.IsThisPc && pane.Location.Length > 0)
                    pane.View = settings.ViewFor(pane.Location);
            }
        }
        SetStatus("Settings applied.");
    }

    private void SaveSettingsPlacement()
    {
        try { settingsService.Save(settings); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            if (!browserClosing) SetStatus("Settings placement could not be saved: " + ex.Message);
        }
    }

    public async Task<bool> VerifySettingsWindowAsync()
    {
        var id = settings.Folders.First().Id;
        var window = OpenSettings(2, id);
        try
        {
            await Task.Delay(120);
            if (window.Title != "Settings · Sector System" || !ReferenceEquals(window, OpenSettings(2, id)) || !window.VerifySidebar(id) ||
                !await window.VerifyFolderVisibilityAsync()) return false;
            window.ShowCategory(8);
            if (!window.VerifyAboutVersion()) return false;
            var draft = settings.Appearance.Clone();
            var originalAccent = ((SolidColorBrush)Application.Current.Resources["SectorAccentBrush"]).Color;
            draft.Accent = originalAccent == AppearanceSettingsPage.Parse("#337755") ? "#224477" : "#337755";
            var accessibility = new Windows.UI.ViewManagement.AccessibilitySettings();
            try
            {
                foreach (var theme in new[] { ThemeMode.Light, ThemeMode.Dark, ThemeMode.Light })
                {
                    draft.Theme = theme;
                    window.PreviewForVerification(draft);
                    Root.UpdateLayout();
                    bool dark = theme == ThemeMode.Dark;
                    bool contrast = accessibility.HighContrast;
                    if (!contrast && (Root.ActualTheme == ElementTheme.Dark) != dark) return false;
                    NativeMenuTheme.Apply(Root.ActualTheme == ElementTheme.Dark, contrast);
                    var expected = contrast ? NativeMenuTheme.Mode.Default :
                        dark ? NativeMenuTheme.Mode.ForceDark : NativeMenuTheme.Mode.ForceLight;
                    if (NativeMenuTheme.Applied is { } mode && mode != expected) return false;
                    // Exercise the fallback without changing the desktop's accessibility settings.
                    NativeMenuTheme.Apply(dark, highContrast: true);
                    if (NativeMenuTheme.Applied is not (null or NativeMenuTheme.Mode.Default)) return false;
                }
            }
            finally
            {
                draft.Theme = settings.Appearance.Theme;
                window.PreviewForVerification(draft);
                NativeMenuTheme.Apply(Root.ActualTheme == ElementTheme.Dark, accessibility.HighContrast);
            }
            if (((SolidColorBrush)Application.Current.Resources["SectorAccentBrush"]).Color != AppearanceSettingsPage.Parse(draft.Accent))
                return false;

            var browser = SelectedTab?.ActivePane;
            if (browser == null || !browser.CanRefresh) return false;
            var location = browser.Location;
            await browser.RefreshAsync();
            if (browser.Location != location) return false;

            window.CloseFromBrowser();
            return settingsWindow == null && WindowLayout.IsUsable(settings.SettingsWindowPlacement)
                && ((SolidColorBrush)Application.Current.Resources["SectorAccentBrush"]).Color == originalAccent;
        }
        finally { settingsWindow?.CloseFromBrowser(); }
    }


    private readonly DispatcherTimer statusTimer = new() { Interval = TimeSpan.FromSeconds(6) };

    private void SetStatus(string message)
    {
        Status.Text = message;
        statusTimer.Stop();
        statusTimer.Start();
    }

    private void ClipboardChanged(object? sender, object e)
    {
        Root.DispatcherQueue.TryEnqueue(() =>
        {
            if (SelectedTab is not {} tab || !paneViews.TryGetValue(tab, out var pair)) return;
            pair.Left.UpdatePasteCommand();
            pair.Right.UpdatePasteCommand();
        });
    }
    private readonly WindowStateService windowState;
    private bool closingSettingsSaved;
    private readonly Dictionary<PaneViewModel, SidebarPanel> rightSidebars = [];
    private SidebarLocation[] sidebarDrives = [];
    private long driveLabelRequest;
    private TabViewModel? SelectedTab => (Tabs.SelectedItem as TabViewItem)?.Tag as TabViewModel;

    public MainWindow() : this(null) { }

    internal BrowserPane? BenchmarkPane => SelectedTab is { } tab && tab.Left.CanRefresh && tab.Right.CanRefresh &&
        paneViews.TryGetValue(tab, out var panes) && (!tab.DualPane || panes.Right.HasBenchmarkItem) ? panes.Left : null;

    internal MainWindow(string? settingsPath, Action<string>? startupStage = null,
        StartupLocation? explorerStartup = null)
    {
        startupStage?.Invoke("WindowConstructor");
        settingsService = new(settingsPath);
        InitializeComponent();
        startupStage?.Invoke("WindowXaml");
        InitializeTitleBar();
        startupStage?.Invoke("TitleBar");
        statusTimer.Tick += (_, _) => { statusTimer.Stop(); Status.Text = ""; };
        Windows.ApplicationModel.DataTransfer.Clipboard.ContentChanged += ClipboardChanged;
        startupStage?.Invoke("ClipboardSubscription");
        Tabs.Loaded+=(_,_)=>{foreach(var presenter in Descendants(Tabs).OfType<ContentPresenter>().Where(p=>p.Name=="TabContentPresenter")){presenter.HorizontalContentAlignment=HorizontalAlignment.Stretch;presenter.VerticalContentAlignment=VerticalAlignment.Stretch;}};
        Root.KeyboardAcceleratorPlacementMode=KeyboardAcceleratorPlacementMode.Hidden;
        SystemBackdrop = new MicaBackdrop();
        Root.ActualThemeChanged += (_, _) => { UpdateNativeTheme(); if (settings is not null) ApplyThemeColors(); };
        UpdateNativeTheme();
        startupStage?.Invoke("NativeAppearance");
        settings = settingsService.Load();
        startupStage?.Invoke("SettingsLoaded");
        ApplyAppearance();
        Status.Text = settingsService.Warning ?? "Ready";
        try { AppWindow.SetIcon(System.IO.Path.Combine(AppContext.BaseDirectory, "Assets", "SectorSystem.ico")); }
        catch (Exception ex) when (ex is IOException or ArgumentException or System.Runtime.InteropServices.COMException)
        { Status.Text = "Application icon could not be loaded: " + ex.Message; }
        windowState = new(this, settings, SaveOnClose, message => Status.Text = message);
        startupStage?.Invoke("AppearanceAndPlacement");
        ApplyShortcuts();
        batchRenameHistory.Changed += () =>
        {
            foreach (var pair in paneViews.Values)
            {
                pair.Left.UpdateBatchRenameCommands();
                pair.Right.UpdateBatchRenameCommands();
            }
        };
        transferHistory.Changed += () =>
        {
            foreach (var pair in paneViews.Values)
            {
                pair.Left.UpdateTransferHistoryCommands();
                pair.Right.UpdateTransferHistoryCommands();
            }
        };
        associations = new(WinRT.Interop.WindowNative.GetWindowHandle(this), RefreshAssociations);
        Closed += (_, _) =>
        {
            browserClosing = true;
            associations.Dispose();
            refreshingTypes?.Cancel();
            ShellMenuWarmup.CancelPending();
            settingsWindow?.CloseFromBrowser();
            Windows.ApplicationModel.DataTransfer.Clipboard.ContentChanged -= ClipboardChanged;
            statusTimer.Stop();
            SaveOnClose();
            windowState.Dispose();
            LeftSidebar.Detach();
            foreach (var sidebar in rightSidebars.Values) sidebar.Detach();
            foreach (var model in paneViews.Keys) { UnwatchTab(model); model.Dispose(); }
            paneViews.Clear();
        };
        LeftSidebar.LabelModeChanged += () => BrandLabel.Visibility = LeftSidebar.ShowsLabels ? Visibility.Visible : Visibility.Collapsed;
        TrackFolderPresses();
        ConfigureSidebar(LeftSidebar, settings.LeftSidebar, BrowserWorkspace, LeftSidebarColumn);
        LeftSidebar.ShowWindowCommands(DualPane_Click, Settings_Click);
        LeftSidebar.GotFocus += (_, args) => ActivateLeftSidebar(args.OriginalSource);
        LeftSidebar.AddHandler(UIElement.PointerPressedEvent,
            new PointerEventHandler((_, args) =>
            {
                if (!BrowserPane.IsMiddlePress(LeftSidebar, args)) ActivateLeftSidebar(args.OriginalSource);
            }), true);
        // Building the first tab fills both sidebars before activation.
        startupStage?.Invoke("SidebarCommandsReady");
        _ = RefreshDriveLabelsAsync();
        OpenInitialTab(startupStage, explorerStartup);
    }
    private Task FocusActivePaneAddress()
    {
        if (SelectedTab is { } tab && paneViews.TryGetValue(tab, out var panes))
            (ReferenceEquals(tab.ActivePane, tab.Right) ? panes.Right : panes.Left).FocusAddress();
        return Task.CompletedTask;
    }

    public bool VerifyViewTemplates()
    {
        foreach (var pair in paneViews.Values) { pair.Left.VerifyTemplates(); pair.Right.VerifyTemplates(); }
        return true;
    }
    public bool VerifyNavigationSymbols()
    {
        var symbols=Descendants(Root).OfType<SymbolIcon>().Select(icon=>icon.Symbol).ToHashSet();
        return new[]{Symbol.Back,Symbol.Forward,Symbol.Up,Symbol.Refresh}.All(symbols.Contains);
    }
    internal async Task VerifyHiddenItemsAsync()
    {
        using var model = new PaneViewModel();
        var pane = new BrowserPane(model)
        {
            Width = 640, Height = 360, HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Top
        };
        Root.Children.Add(pane);
        try { await pane.VerifyHiddenItemAppearanceAsync(); }
        finally { Root.Children.Remove(pane); }
    }

    public async Task VerifySearchViewsAsync()
    {
        using var model = new PaneViewModel();
        var pane = new BrowserPane(model)
        {
            Width = 640,
            Height = 320,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Top
        };
        Root.Children.Add(pane);
        try
        {
            await model.NavigateAsync(AppContext.BaseDirectory);
            await pane.VerifySearchAsync(associations.Schedule);
        }
        finally { Root.Children.Remove(pane); }
    }

    internal async Task VerifyPass4InspectorAsync(string image)
    {
        var fixture = Directory.CreateTempSubdirectory("SectorInspector-");
        using var model = new PaneViewModel();
        var pane = new BrowserPane(model)
        {
            Width = 330, Height = 280, HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Top
        };
        Root.Children.Add(pane);
        try
        {
            var text = Path.Combine(fixture.FullName, "preview.txt");
            var photo = Path.Combine(fixture.FullName, Path.GetFileName(image));
            File.WriteAllText(text, "Sector text preview");
            File.Copy(image, photo);
            await model.NavigateAsync(fixture.FullName);
            await pane.VerifyInspectorAsync(text, photo);
        }
        finally
        {
            Root.Children.Remove(pane);
            fixture.Delete(recursive: true);
        }
    }

    public async Task<bool> VerifyUiPolishAsync()
    {
        var original=settings.Appearance.Accent;
        using var model=new PaneViewModel();
        var pane=new BrowserPane(model);
        var check=new CheckBox {Content="Accent fixture",IsChecked=true};
        var toggle=new Microsoft.UI.Xaml.Controls.Primitives.ToggleButton {Content="Accent fixture",IsChecked=true};
        var fixture=new Grid {Width=640,Height=240,HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Top};
        fixture.RowDefinitions.Add(new(){Height=GridLength.Auto});fixture.RowDefinitions.Add(new(){Height=new GridLength(1,GridUnitType.Star)});
        var controls=new StackPanel {Orientation=Orientation.Horizontal};controls.Children.Add(check);controls.Children.Add(toggle);
        fixture.Children.Add(controls);Grid.SetRow(pane,1);fixture.Children.Add(pane);
        Root.Children.Add(fixture);
        try
        {
            settings.Appearance.Accent = "#117788";
            ApplyThemeColors();
            var accent = AppearanceSettingsPage.Parse(settings.Appearance.Accent);
            var tab=SelectedTab!;var originalDual=tab.DualPane;
            try
            {
                for(var i=0;i<24;i++)
                {
                    DualPaneToggle.IsChecked=i%2==0;DualPane_Click(DualPaneToggle,new RoutedEventArgs());
                    await Task.Delay(60);Root.UpdateLayout();
                    var pair=paneViews[tab];
                    if(tab.DualPane&&(pair.Right.ActualWidth<=0||rightSidebars[tab.Right].ActualWidth<=0||Math.Abs(Tabs.ActualHeight-Root.RowDefinitions[0].ActualHeight)>2||rightSidebars[tab.Right].ActualHeight<Root.RowDefinitions[0].ActualHeight-100||Math.Abs(rightSidebars[tab.Right].ActualHeight-pair.Layout.ActualHeight)>2||!pair.Divider.VerifyResize()))throw new InvalidOperationException("Dual-pane sidebar must fill the window viewport; divider resize/snap must remain usable.");
                    if (i == 0)
                    {
                        await VerifyPaneChromeAsync(tab, accent);
                        await pair.Left.VerifyOtherPaneTransferAsync(pair.Right);
                    }
                    if (!tab.DualPane && (!ReferenceEquals(tab.ActivePane, tab.Left) ||
                        PaneAccent(pair.Left).Visibility != Visibility.Collapsed ||
                        PaneAccent(pair.Right).Visibility != Visibility.Collapsed))
                        throw new InvalidOperationException("Single-pane mode must restore left command ownership and hide the pane markers.");
                }
            }
            finally{DualPaneToggle.IsChecked=originalDual;DualPane_Click(DualPaneToggle,new RoutedEventArgs());}
            await model.NavigateAsync(AppContext.BaseDirectory);
            await pane.VerifyDensityAsync();
            model.View = ItemView.Details;
            await Task.Delay(100);
            fixture.UpdateLayout();
            await pane.VerifyDetailsLayoutAsync();
            await pane.VerifyItemAppearanceAsync();
            await pane.VerifyMarqueeAsync();
            if (!pane.VerifyFileControls()) throw new InvalidOperationException("File commands, breadcrumbs or selection status did not follow the pane.");
            await pane.VerifyCommandBarAsync();
            await pane.VerifyAddressBarAsync(accent);
            await pane.VerifyContextAndRefreshAsync();
            await model.NavigateAsync(FileSystemBrowser.ThisPc);
            if (!pane.VerifyFileControls()) throw new InvalidOperationException("This PC must offer View without filesystem actions.");
            await pane.VerifyDriveLayoutsAsync();
            bool HasAccent(DependencyObject root)=>Descendants(root).Any(node=>node is Border {Background:SolidColorBrush b}&&b.Color==accent || node is ContentPresenter {Background:SolidColorBrush background}&&background.Color==accent || node is Microsoft.UI.Xaml.Shapes.Shape {Fill:SolidColorBrush fill}&&fill.Color==accent);
            await VerifyDialogAccentAsync(accent);
            var checkboxAccent=HasAccent(check);var toggleAccent=HasAccent(toggle);
            await VerifySidebarLayoutAsync();
            var sidebars=rightSidebars.Count==paneViews.Count&&rightSidebars.All(pair=>ReferenceEquals(pair.Value.Locations.Tag,pair.Key)&&pair.Value.Locations.ItemsSource is not null&&Grid.GetColumn(pair.Value)==0);
            if(!checkboxAccent||!toggleAccent||!sidebars)throw new InvalidOperationException($"UI polish smoke: checkboxAccent={checkboxAccent}, toggleAccent={toggleAccent}, sidebars={sidebars}");
            return Root.KeyboardAcceleratorPlacementMode==KeyboardAcceleratorPlacementMode.Hidden;
        }
        finally{Root.Children.Remove(fixture);settings.Appearance.Accent=original;ApplyThemeColors();}
    }
    private async Task VerifySidebarLayoutAsync()
    {
        var folder = Directory.CreateTempSubdirectory("SectorSidebar-").FullName;
        var child = Path.Combine(folder, "Child");
        Directory.CreateDirectory(child);
        var fixture = new Grid { Width = 760, Height = 220 };
        var leftColumn = new ColumnDefinition();
        var rightColumn = new ColumnDefinition();
        fixture.ColumnDefinitions.Add(leftColumn);
        fixture.ColumnDefinitions.Add(rightColumn);
        var leftOptions = new SidebarLayout();
        var rightOptions = new SidebarLayout();
        var left = new SidebarPanel();
        var right = new SidebarPanel();
        Grid.SetColumn(right, 1);
        fixture.Children.Add(left);
        fixture.Children.Add(right);
        Root.Children.Add(fixture);
        try
        {
            left.Configure(leftOptions, fixture, leftColumn, false);
            right.Configure(rightOptions, fixture, rightColumn, true);
            left.ShowWindowCommands((_, _) => { }, (_, _) => { });
            left.ApplyDensity(InterfaceDensity.Standard);
            left.ResizeTo(SidebarLayout.MinimumWidth);
            right.ResizeTo(250);
            right.ToggleLabels();
            fixture.UpdateLayout();
            left.VerifyWindowCommandLayout(showsCommands: true);
            right.VerifyWindowCommandLayout(showsCommands: false);
            if (!left.ShowsLabels || right.ShowsLabels || leftColumn.Width.Value != SidebarLayout.MinimumWidth ||
                rightColumn.Width.Value != SidebarLayout.RailWidth)
                throw new InvalidOperationException("Sidebar resizes and icon rails must remain independent.");
            left.ToggleLabels();
            fixture.UpdateLayout();
            left.VerifyWindowCommandLayout(showsCommands: true);
            left.ToggleLabels();
            right.ToggleLabels();
            if (!right.ShowsLabels || rightColumn.Width.Value != 250)
                throw new InvalidOperationException("Expanding the icon rail must restore its saved width.");
            await right.VerifyTreeAndGroupsAsync(folder);
            await right.VerifyIconsAcrossGroupTogglesAsync(folder);
            await right.VerifyDensityAsync();
        }
        finally
        {
            left.Detach();
            right.Detach();
            Root.Children.Remove(fixture);
            Directory.Delete(child);
            Directory.Delete(folder);
        }
    }

    private static Border PaneAccent(BrowserPane pane) => (Border)pane.FindName("ActivePaneAccent");

    private async Task VerifyPaneChromeAsync(TabViewModel tab, Windows.UI.Color accent)
    {
        var pair = paneViews[tab];
        var leftPath = tab.Left.Location;
        var rightPath = tab.Right.Location;
        var leftWidth = pair.Layout.ColumnDefinitions[0].ActualWidth;
        try
        {
            await Task.WhenAll(tab.Left.NavigateAsync(AppContext.BaseDirectory), tab.Right.NavigateAsync(AppContext.BaseDirectory));
            await Task.Delay(80);
            VerifyToolbarAlignment();
            await tab.Right.NavigateAsync(FileSystemBrowser.ThisPc);
            await Task.Delay(80);
            VerifyToolbarAlignment();

            var leftAddressButton = (Button)pair.Left.FindName("EditAddressSpace");
            var rightLocations = rightSidebars[tab.Right].Locations;
            await FocusForCheckAsync(leftAddressButton, "left pane address button");
            VerifyIndicator(tab.Left, pair.Left, pair.Right, "Left");
            VerifyStatusViews(tab.Left);

            await FocusForCheckAsync(rightLocations, "right pane sidebar");
            VerifyIndicator(tab.Right, pair.Right, pair.Left, "Right");
            if (StatusDetailsButton.IsEnabled || StatusIconSize.IsEnabled)
                throw new InvalidOperationException("This PC should not offer folder view shortcuts.");

            await FocusActivePaneAddress();
            var rightEditor = (TextBox)pair.Right.FindName("Address");
            if (rightEditor.Visibility != Visibility.Visible || rightEditor.FocusState == FocusState.Unfocused ||
                ((TextBox)pair.Left.FindName("Address")).Visibility == Visibility.Visible)
                throw new InvalidOperationException("The address shortcut must edit the active pane only.");
            VerifyToolbarAlignment();

            pair.Divider.ResizeTo(10000);
            await Task.Delay(90);
            Root.UpdateLayout();
            VerifyToolbarAlignment();

            await FocusForCheckAsync(leftAddressButton, "left pane address button");
            VerifyIndicator(tab.Left, pair.Left, pair.Right, "Left");
            await FocusForCheckAsync(rightLocations, "right pane sidebar");
            VerifyIndicator(tab.Right, pair.Right, pair.Left, "Right");
        }
        finally
        {
            pair.Divider.ResizeTo(leftWidth);
            await Task.WhenAll(tab.Left.NavigateAsync(leftPath), tab.Right.NavigateAsync(rightPath));
        }

        // WinUI can move keyboard focus before it routes GotFocus to the pane.
        // Observe it at the root after the pane handlers, including when a ListView focuses a row.
        async Task FocusForCheckAsync(Control target, string name)
        {
            bool HasKeyboardFocus(object? source = null)
            {
                var focused = FocusManager.GetFocusedElement(target.XamlRoot) as UIElement;
                if (focused?.FocusState != FocusState.Keyboard ||
                    (source is not null && !ReferenceEquals(source, focused))) return false;
                for (DependencyObject? node = focused; node is not null; node = VisualTreeHelper.GetParent(node))
                    if (ReferenceEquals(node, target)) return true;
                return false;
            }

            if (HasKeyboardFocus()) return;
            var received = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            void OnFocus(object sender, RoutedEventArgs args)
            {
                if (HasKeyboardFocus(args.OriginalSource)) received.TrySetResult();
            }
            Root.GotFocus += OnFocus;
            try
            {
                if (!target.Focus(FocusState.Keyboard))
                    throw new InvalidOperationException($"Could not focus the {name}.");
                await received.Task.WaitAsync(TimeSpan.FromSeconds(3));
            }
            catch (TimeoutException ex)
            {
                throw new InvalidOperationException($"The {name} did not receive GotFocus.", ex);
            }
            finally { Root.GotFocus -= OnFocus; }

            if (!HasKeyboardFocus())
                throw new InvalidOperationException($"Keyboard focus moved outside the {name}.");
        }

        void VerifyToolbarAlignment()
        {
            Root.UpdateLayout();
            pair.Left.VerifyCommandStart();
            pair.Right.VerifyCommandStart();
            foreach (var name in new[] { "NavigationToolbar", "CommandToolbar" })
            {
                var left = (FrameworkElement)pair.Left.FindName(name);
                var right = (FrameworkElement)pair.Right.FindName(name);
                var leftY = left.TransformToVisual(Root).TransformPoint(new Windows.Foundation.Point()).Y;
                var rightY = right.TransformToVisual(Root).TransformPoint(new Windows.Foundation.Point()).Y;
                if (left.ActualHeight <= 0 || Math.Abs(left.ActualHeight - right.ActualHeight) > 1 || Math.Abs(leftY - rightY) > 1)
                    throw new InvalidOperationException($"Pane toolbar alignment for {name}: left y={leftY}, height={left.ActualHeight}; right y={rightY}, height={right.ActualHeight}.");
            }
        }

        void VerifyIndicator(PaneViewModel expected, BrowserPane active, BrowserPane inactive, string side)
        {
            var marker = PaneAccent(active);
            bool statusMatches = SelectionStatus.Text.StartsWith(side + "  ·", StringComparison.Ordinal);
            if (!ReferenceEquals(tab.ActivePane, expected) || marker.Visibility != Visibility.Visible ||
                marker.Background is not SolidColorBrush brush || brush.Color != accent ||
                PaneAccent(inactive).Visibility != Visibility.Collapsed ||
                !statusMatches)
                throw new InvalidOperationException(
                    $"The {side.ToLowerInvariant()} pane must own the accent and keyboard commands. " +
                    $"Expected pane active={ReferenceEquals(tab.ActivePane, expected)}, marker={marker.Visibility}, " +
                    $"inactive marker={PaneAccent(inactive).Visibility}, status matches={statusMatches}.");
        }
    }

    private async Task VerifyDialogAccentAsync(Windows.UI.Color accent)
    {
        var check = new CheckBox { Content = "Checked", IsChecked = true };
        var input = new TextBox { Text = "Selected text" };
        var content = new StackPanel();
        content.Children.Add(check);
        content.Children.Add(input);
        var dialog = new ContentDialog
        {
            XamlRoot = Root.XamlRoot, RequestedTheme = ElementTheme.Dark, Title = "Dialog verification",
            Content = content, PrimaryButtonText = "Create", CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Primary
        };
        DialogAccent.Apply(dialog);
        DialogAccent.Apply(input);
        string? failure = null;
        dialog.Opened += async (_, _) =>
        {
            try
            {
                await Task.Delay(120);
                var focused = input.Focus(FocusState.Keyboard);
                input.SelectAll();
                await Task.Delay(120);
                bool HasBrush(DependencyObject control) => Descendants(control).Any(node =>
                    node is Border { Background: SolidColorBrush background } && background.Color == accent ||
                    node is Border { BorderBrush: SolidColorBrush border } && border.Color == accent ||
                    node is ContentPresenter { Background: SolidColorBrush presenter } && presenter.Color == accent ||
                    node is Microsoft.UI.Xaml.Shapes.Shape { Fill: SolidColorBrush fill } && fill.Color == accent);
                var button = Descendants(dialog).OfType<Button>().FirstOrDefault(b => b.Name == "PrimaryButton");
                var box = HasBrush(check);
                var focus = HasBrush(input);
                var selection = input.SelectionHighlightColor is SolidColorBrush highlight && highlight.Color == accent;
                var primary = button != null && HasBrush(button);
                if (!box || !focus || !selection || !primary)
                    failure = $"Dialog accent check failed. Checkbox: {box}, focus brush: {focus}, focus requested: {focused}, state: {input.FocusState}, selection: {selection}, primary button: {primary}.";
            }
            catch (Exception ex) { failure = ex.ToString(); }
            finally { dialog.Hide(); }
        };
        await dialog.ShowAsync();
        if (failure != null) throw new InvalidOperationException(failure);
    }
    public bool VerifyDriveBars(out string heights)
    {
        var indicators=Descendants(Root).OfType<FrameworkElement>().Where(item=>item.Name=="DeterminateProgressBarIndicator").ToArray();
        heights=string.Join(",",indicators.Select(item=>item.ActualHeight));
        return indicators.Length>0&&indicators.All(item=>item.ActualHeight>=8);
    }
    private static IEnumerable<DependencyObject> Descendants(DependencyObject root)
    {
        for(var i=0;i<VisualTreeHelper.GetChildrenCount(root);i++){var child=VisualTreeHelper.GetChild(root,i);yield return child;foreach(var nested in Descendants(child))yield return nested;}
    }
    public async Task<bool> VerifyNavigationStressAsync()
    {
        var fixture = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "SectorSystem-UiStress-" + Guid.NewGuid().ToString("N"));
        var a = System.IO.Path.Combine(fixture, "a"); var b = System.IO.Path.Combine(fixture, "b");
        Directory.CreateDirectory(a); Directory.CreateDirectory(b);
        var pane = paneViews.Keys.First().Left;
        var oldView = pane.View; var oldLocation = pane.Location;
        try
        {
            var image = System.IO.Path.Combine(AppContext.BaseDirectory, "Assets", "SectorFolder.png");
            foreach(var directory in new[] {a,b}) for(var i=0;i<12;i++)
            {
                File.Copy(image,System.IO.Path.Combine(directory,$"image-{i}.png"));
                File.WriteAllText(System.IO.Path.Combine(directory,$"file-{i}.txt"),"owned navigation fixture");
            }
            for(var i=0;i<40;i++)
            {
                await pane.NavigateAsync(i%2==0 ? a : b);
                pane.View = i%3==0 ? ItemView.Details : ItemView.LargeIcons;
                await Task.Delay(30);
            }
            await Task.Delay(600);
            return pane.Entries.Count==24;
        }
        finally
        {
            pane.View=oldView;
            await pane.NavigateAsync(oldLocation.Length==0 ? FileSystemBrowser.ThisPc : oldLocation);
            // Do not delete a fixture while Windows decoders may still hold its files.
            // It contains only copies of the approved app asset and generated test text.
        }
    }
    private void ApplyShortcuts()
    {
        Root.KeyboardAccelerators.Clear();
        if (LeftSidebar.FindName("SettingsButton") is Button button)
            ToolTipService.SetToolTip(button, BrowserShortcuts.Caption(settings.KeyboardShortcuts, "Settings"));
        AddShortcut("Settings", () =>
        {
            if (settingsWindow is null) OpenSettings();
            else settingsWindow.Activate();
            return Task.CompletedTask;
        });
        AddShortcut("NewTab", () => { AddTab(); return Task.CompletedTask; });
        AddShortcut("NewFolder", () =>
        {
            if (SelectedTab is not {} tab) return Task.CompletedTask;
            var pair = paneViews[tab];
            return (ReferenceEquals(tab.ActivePane, tab.Right) ? pair.Right : pair.Left).NewFolderAsync();
        });
        AddShortcut("CloseTab", () => { if (Tabs.SelectedItem is TabViewItem tab) CloseTab(tab); return Task.CompletedTask; });
        AddShortcut("Back", () => SelectedTab?.ActivePane.BackAsync() ?? Task.CompletedTask);
        AddShortcut("Forward", () => SelectedTab?.ActivePane.ForwardAsync() ?? Task.CompletedTask);
        AddShortcut("Parent", () => SelectedTab?.ActivePane.UpAsync() ?? Task.CompletedTask);
        AddShortcut("Refresh", () =>
        {
            PreviewService.Clear();
            _ = RefreshDriveLabelsAsync();
            return SelectedTab?.ActivePane.RefreshAsync() ?? Task.CompletedTask;
        });
        AddShortcut("UndoTransfer", () => ReplayActiveTransferAsync(true));
        AddShortcut("RedoTransfer", () => ReplayActiveTransferAsync(false));
        AddShortcut("Address", FocusActivePaneAddress);
        AddShortcut("Search", () =>
        {
            if (SelectedTab is { } tab && paneViews.TryGetValue(tab, out var panes))
                (ReferenceEquals(tab.ActivePane, tab.Right) ? panes.Right : panes.Left).FocusSearch();
            return Task.CompletedTask;
        });
    }

    private Task ReplayActiveTransferAsync(bool undo)
    {
        if (SelectedTab is not { } tab || !paneViews.TryGetValue(tab, out var panes)) return Task.CompletedTask;
        return (ReferenceEquals(tab.ActivePane, tab.Right) ? panes.Right : panes.Left).ReplayTransferAsync(undo);
    }

    private void AddShortcut(string id, Func<Task> action)
    {
        if (BrowserShortcuts.Resolve(settings.KeyboardShortcuts, id) is not { } binding) return;
        var (key, modifiers) = binding;
        var shortcut = new KeyboardAccelerator { Key = key, Modifiers = modifiers };
        shortcut.Invoked += async (_, args) =>
        {
            if (dialogOpen) return;
            args.Handled = true;
            await action();
        };
        Root.KeyboardAccelerators.Add(shortcut);
    }
    private void UpdateNativeTheme()
    {
        var dark = Root.ActualTheme == ElementTheme.Dark ? 1 : 0;
        DwmSetWindowAttribute(WinRT.Interop.WindowNative.GetWindowHandle(this), 20, ref dark, sizeof(int));
    }
    [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(nint window, uint attribute, ref int value, int size);
    private void ApplyAppearance()
    {
        var appearance = appearancePreview ?? settings.Appearance;
        settingsWindow?.SetTheme(appearance.Theme);
        Root.RequestedTheme = appearance.Theme switch { ThemeMode.Light => ElementTheme.Light, ThemeMode.Dark => ElementTheme.Dark, _ => ElementTheme.Default };
        ApplyThemeColors();
        ShellIcon.Configure(appearance);
        foreach (var pair in paneViews.Values)
        {
            pair.Left.SetItemAppearance(appearance);
            pair.Right.SetItemAppearance(appearance);
        }
        foreach (var sidebar in rightSidebars.Values.Prepend(LeftSidebar))
            sidebar.SetRoundedSelection(appearance.RoundedSelection);
    }
    private void ApplyThemeColors()
    {
        var appearance = appearancePreview ?? settings.Appearance;
        var dark = Root.ActualTheme == ElementTheme.Dark;
        void Brush(string key, string color) => ((SolidColorBrush)Application.Current.Resources[key]).Color = AppearanceSettingsPage.Parse(color);
        Brush("SectorBackgroundBrush", appearance.Background == "" ? dark ? "#202020" : "#FAFAFA" : appearance.Background);
        Brush("SectorSidebarBrush", appearance.Sidebar == "" ? dark ? "#191919" : "#F0F0F0" : appearance.Sidebar);
        Brush("SectorBorderBrush", dark ? "#454545" : "#CCCCCC");
        Brush("SectorTextBrush", appearance.Text == "" ? dark ? "#F3F3F3" : "#202020" : appearance.Text);
        var accent = (SolidColorBrush)Application.Current.Resources["SectorAccentBrush"];
        accent.Color = appearance.Accent == "" ? new Windows.UI.ViewManagement.UISettings().GetColorValue(Windows.UI.ViewManagement.UIColorType.Accent) : AppearanceSettingsPage.Parse(appearance.Accent);
        var background = ((SolidColorBrush)Application.Current.Resources["SectorBackgroundBrush"]).Color;
        var text = ((SolidColorBrush)Application.Current.Resources["SectorTextBrush"]).Color;
        var color = accent.Color;
        static uint Rgb(Windows.UI.Color value) => ((uint)value.R << 16) | ((uint)value.G << 8) | value.B;
        static Windows.UI.Color FromRgb(uint rgb) => Windows.UI.Color.FromArgb(255, (byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);
        static byte Muted(byte foreground, byte below) => (byte)Math.Round(foreground * 0.55 + below * 0.45);
        void SetColor(string key, Windows.UI.Color value) => ((SolidColorBrush)Application.Current.Resources[key]).Color = value;
        var focus = ColorContrast.Ensure(Rgb(color), Rgb(background), 3);
        var faded = Windows.UI.Color.FromArgb(255, Muted(text.R, background.R), Muted(text.G, background.G), Muted(text.B, background.B));
        SetColor("SectorOnAccentBrush", FromRgb(ColorContrast.ReadableOn(Rgb(color))));
        SetColor("SectorFocusBrush", FromRgb(focus));
        SetColor("SectorFocusOuterBrush", FromRgb(ColorContrast.ReadableOn(focus)));
        SetColor("SectorDisabledBrush", FromRgb(ColorContrast.Ensure(Rgb(faded), Rgb(background), 3)));
        SetColor("SectorSelectionBrush", Windows.UI.Color.FromArgb(52, color.R, color.G, color.B));
        SetColor("SectorSelectionHoverBrush", Windows.UI.Color.FromArgb(80, color.R, color.G, color.B));
        byte stripe = ColorContrast.ReadableOn(Rgb(background)) == 0xffffff ? (byte)255 : (byte)0;
        SetColor("SectorAlternateRowBrush", Windows.UI.Color.FromArgb(15, stripe, stripe, stripe));
        UpdateTitleBarColors(background);
    }
    private async Task RefreshDriveLabelsAsync()
    {
        long request = ++driveLabelRequest;
        try
        {
            var drives = await FileSystemBrowser.ReadAsync(FileSystemBrowser.ThisPc, CancellationToken.None);
            if (browserClosing || request != driveLabelRequest) return;
            sidebarDrives = drives.Select(drive => new SidebarLocation(
                drive.Name,
                drive.FullPath, SidebarGroup.Drives)).ToArray();
            RefreshSidebar();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            if (!browserClosing && request == driveLabelRequest) SetStatus("Could not list drives: " + ex.Message);
        }
    }

    private void RefreshSidebar()
    {
        var locations = new List<SidebarLocation> { new(FileSystemBrowser.ThisPc, FileSystemBrowser.ThisPc, SidebarGroup.Browse, CanExpand: false) };
        foreach (var folder in settings.Folders.Where(folder => folder.Visible))
        {
            string path;
            try { path = knownFolders.Resolve(folder); }
            catch (Exception ex) when (ex is IOException or ArgumentException or UnauthorizedAccessException or System.Runtime.InteropServices.COMException)
            { path = ""; }
            locations.Add(new(folder.Name, path, SidebarGroup.QuickAccess, folder, CanExpand: path.Length > 0));
        }
        var rows = locations.Concat(sidebarDrives).ToArray();
        foreach (var sidebar in rightSidebars.Values.Prepend(LeftSidebar))
            sidebar.SetLocations(rows, settings.ShowHiddenItems, settings.ShowProtectedSystemItems);
        SyncSidebar();
    }

    private void SyncSidebar()
    {
        LeftSidebar.Select(SelectedTab?.Left.Location);
        foreach (var pair in rightSidebars) pair.Value.Select(pair.Key.Location);
    }

    private void ConfigureSidebar(SidebarPanel sidebar, SidebarLayout layout, FrameworkElement host,
        ColumnDefinition column, PaneViewModel? pane = null)
    {
        var list = sidebar.Locations;
        list.Tag = pane;
        list.ItemClick += Sidebar_Click;
        list.AddHandler(UIElement.PointerPressedEvent, new PointerEventHandler(Sidebar_PointerPressed), true);
        list.ContextRequested += Sidebar_ContextRequested;
        sidebar.EnablePinning(TryQuickDrop, PlaceFolders, ReorderPin, Sidebar_Drop);
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(list, pane is null ? "Left sidebar" : "Right sidebar");
        sidebar.Configure(layout, host, column, pane is not null);
        sidebar.SetRoundedSelection((appearancePreview ?? settings.Appearance).RoundedSelection);
        sidebar.PreferencesChanged += () =>
        {
            if (pane is not null)
                foreach (var other in rightSidebars.Values)
                    if (!ReferenceEquals(sidebar, other)) other.ApplyLayout();
            Save();
        };
        sidebar.StatusChanged += SetStatus;
        sidebar.ApplyDensity(settings.Density);
    }
    private void PaneLocationChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(PaneViewModel.Location)) SyncSidebar();
        if (e.PropertyName is not (nameof(PaneViewModel.Location) or nameof(PaneViewModel.CanRefresh) or nameof(PaneViewModel.IsSearchOpen))) return;

        foreach (var (tab, panes) in paneViews)
        {
            if (ReferenceEquals(sender, tab.Left)) panes.Right.UpdateOtherPaneCommands();
            if (ReferenceEquals(sender, tab.Right)) panes.Left.UpdateOtherPaneCommands();
        }
    }
    private void ActivateLeftSidebar(object source)
    {
        if (!LeftSidebar.IsWindowCommand(source) && SelectedTab is { } tab) tab.Activate(tab.Left);
    }

    private void TabStateChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (sender is not TabViewModel tab ||
            e.PropertyName is not (nameof(TabViewModel.ActivePane) or nameof(TabViewModel.DualPane))) return;

        UpdatePaneIndicators(tab);
        if (!ReferenceEquals(tab, SelectedTab)) return;
        SyncSidebar();
        UpdateSelectionStatus();
    }

    private void UpdatePaneIndicators(TabViewModel tab)
    {
        if (!paneViews.TryGetValue(tab, out var panes)) return;
        if (tab.DualPane && panes.RightLayout.Children.Count == 0)
        {
            panes.RightLayout.Children.Add(rightSidebars[tab.Right]);
            panes.RightLayout.Children.Add(panes.Right);
        }
        panes.Left.SetActivePane(tab.DualPane && ReferenceEquals(tab.ActivePane, tab.Left));
        panes.Right.SetActivePane(tab.DualPane && ReferenceEquals(tab.ActivePane, tab.Right));
        panes.Left.SetOtherPaneVisible(tab.DualPane);
        panes.Right.SetOtherPaneVisible(tab.DualPane);
    }
    private void UnwatchTab(TabViewModel model)
    {
        model.Left.PropertyChanged -= PaneLocationChanged; model.Right.PropertyChanged -= PaneLocationChanged;
        model.PropertyChanged -= TabStateChanged;
    }
    private async void OpenInitialTab(Action<string>? startupStage, StartupLocation? explorerStartup)
    {
        await OpenTabAsync(startupStage: startupStage, explorerStartup: explorerStartup);
    }

    private async void AddTab() => await OpenTabAsync();

    private async Task<TabViewItem> OpenTabAsync(TabViewModel? source = null, int? insertAt = null,
        string? backgroundFolder = null, Action<string>? startupStage = null, string? revealPath = null,
        StartupLocation? explorerStartup = null, bool openOnRight = false)
    {
        var model = new TabViewModel
        {
            DualPane = source?.DualPane ?? settings.DualPane,
            CustomName = backgroundFolder is null ? source?.CustomName : null
        };
        model.Left.PhotoThumbnails = model.Right.PhotoThumbnails = (appearancePreview ?? settings.Appearance).PhotoThumbnails;
        model.Left.View = model.Right.View = settings.DefaultFolderView;
        model.Left.FolderView = model.Right.FolderView = settings.ViewFor;
        model.Left.SavedFilter = model.Right.SavedFilter = settings.FilterFor;
        model.Left.SetItemVisibility(settings.ShowHiddenItems, settings.ShowProtectedSystemItems);
        model.Right.SetItemVisibility(settings.ShowHiddenItems, settings.ShowProtectedSystemItems);
        if (openOnRight || (backgroundFolder is null && source is not null && ReferenceEquals(source.ActivePane, source.Right)))
            model.Activate(model.Right);

        var item = new TabViewItem { Tag = model };
        model.Left.PropertyChanged += PaneLocationChanged;
        model.Right.PropertyChanged += PaneLocationChanged;
        model.PropertyChanged += TabStateChanged;
        SetTabHeader(item, model);
        SetTabActions(item, model);
        startupStage?.Invoke("BeforeBuildPanes");
        item.Content = MakePanes(model, startupStage);
        startupStage?.Invoke("AfterBuildPanes");
        Tabs.TabItems.Insert(insertAt ?? Tabs.TabItems.Count, item);
        if (backgroundFolder is null) Tabs.SelectedItem = item;

        var startup = StartupPolicy.Resolve(settings);
        if (backgroundFolder is not null)
        {
            var target = openOnRight ? model.Right : model.Left;
            var companion = openOnRight ? model.Left : model.Right;
            var original = openOnRight ? source?.Left : source?.Right;
            await Task.WhenAll(target.NavigateAsync(backgroundFolder), OpenPaneAsync(companion, original));
            if (!paneViews.TryGetValue(model, out var views)) return item;
            if (target.Location.Length == 0)
            {
                var error = target.Message;
                CloseTab(item);
                SetStatus(error);
            }
            else if (revealPath is not null)
            {
                (openOnRight ? views.Right : views.Left).RevealSearchEntry(revealPath);
            }
            return item;
        }

        if (source is null && explorerStartup is null && startup.Warning is not null) Status.Text = startup.Warning;
        var leftStartup = explorerStartup is null ? OpenPaneAsync(model.Left, source?.Left)
            : OpenExplorerStartupAsync(explorerStartup);
        await Task.WhenAll(leftStartup, OpenPaneAsync(model.Right, source?.Right));
        startupStage?.Invoke("StartupNavigationComplete");
        return item;

        async Task OpenExplorerStartupAsync(StartupLocation location)
        {
            var warning = await StartupPolicy.OpenAsync(model.Left, location, () => paneViews.ContainsKey(model));
            if (warning is not null && paneViews.ContainsKey(model)) SetStatus(warning);
        }

        async Task OpenPaneAsync(PaneViewModel pane, PaneViewModel? original)
        {
            var path = original is { Location.Length: > 0 } ? original.Location : startup.Location;
            var view = original?.View;
            await OpenStartupAsync(model, pane, path);
            if (view.HasValue && paneViews.ContainsKey(model) && pane.Location == path)
            {
                pane.View = view.Value;
                if (original is not null) pane.SetFilter(original.Filter);
            }
        }
    }
    private async Task OpenStartupAsync(TabViewModel tab, PaneViewModel pane, string location)
    {
        var warning = await StartupPolicy.OpenAsync(pane, new(location), () => paneViews.ContainsKey(tab));
        if (warning is not null && paneViews.ContainsKey(tab)) Status.Text = warning;
    }
    private Grid MakePanes(TabViewModel model, Action<string>? startupStage)
    {
        var grid = new Grid { Background = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["SectorBackgroundBrush"],HorizontalAlignment=HorizontalAlignment.Stretch,VerticalAlignment=VerticalAlignment.Stretch };
        grid.ColumnDefinitions.Add(new() { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new() { Width = model.DualPane ? new GridLength(1, GridUnitType.Star) : new GridLength(0) });
        grid.ColumnDefinitions.Add(new() { Width = new GridLength(0) });
        var divider=new PaneDivider(grid, () => LeftSidebarColumn.ActualWidth);Grid.SetColumn(divider,1);
        void RememberView(PaneViewModel pane,ItemView view)
        {
            if(pane.IsThisPc||pane.Location.Length==0)return;
            try{settingsService.SaveFolderView(settings,pane.Location,view);foreach(var other in paneViews.Keys.SelectMany(tab=>new[]{tab.Left,tab.Right}).Where(other=>string.Equals(other.Location,pane.Location,StringComparison.OrdinalIgnoreCase)))other.View=view;SetStatus("Folder view saved.");}
            catch(Exception ex)when(ex is IOException or UnauthorizedAccessException or ArgumentException){pane.View=settings.ViewFor(pane.Location);Status.Text="Folder view could not be saved: "+ex.Message;}
        }
        var owner = WinRT.Interop.WindowNative.GetWindowHandle(this);
        var left = new BrowserPane(model.Left, owner, view=>RememberView(model.Left,view), active => dialogOpen = active)
        {
            RenameHistory = batchRenameHistory,
            Transfers = transferHistory
        };
        startupStage?.Invoke("LeftPaneXaml");
        var right = new BrowserPane(model.Right, owner, view=>RememberView(model.Right,view), active => dialogOpen = active)
        {
            RenameHistory = batchRenameHistory,
            Transfers = transferHistory
        };
        startupStage?.Invoke("RightPaneXaml");
        foreach (var browser in new[] {left, right})
        {
            browser.ConfigureOptions(settings);
            browser.SetItemAppearance(appearancePreview ?? settings.Appearance);
            browser.OptionsChanged += ApplyBrowserOptions;
            browser.ThumbnailsChanged += ChangeThumbnails;
            browser.SaveViewFilter += (path, filter) =>
            {
                try { settingsService.SaveFilter(settings, path, filter); }
                catch (Exception ex) when (ImageErrors.IsRecoverable(ex)) { SetStatus("Could not save view filters. " + ex.Message); }
            };
            browser.PinFolders += PinFolders;
            browser.TryQuickDrop = drag =>
            {
                StopWatchingFolder();
                return TryQuickDrop(drag);
            };
            browser.FolderDragHint += show =>
            {
                LeftSidebar.SetPinHint(show);
                rightSidebars.GetValueOrDefault(model.Right)?.SetPinHint(show);
            };
            browser.SummaryChanged += UpdateSelectionStatus;
            browser.SelectionSummaryChanged += UpdateSelectionText;
            browser.OperationMessage += SetStatus;
            browser.OpenFolderInBackground += OpenBackgroundFolder;
            browser.OpenSearchResultLocation += entry => OpenSearchResultLocationAsync(model, browser.ViewModel, entry);
        }
        left.PairWith(right);
        right.PairWith(left);
        left.FilesTransferred += RefreshOpenPanes; right.FilesTransferred += RefreshOpenPanes;
        void TrackPaneInteraction(UIElement element, PaneViewModel pane)
        {
            element.GotFocus += (_, _) => model.Activate(pane);
            element.AddHandler(UIElement.PointerPressedEvent, new PointerEventHandler((_, args) =>
            {
                if (!BrowserPane.IsMiddlePress(element, args)) model.Activate(pane);
            }), true);
        }
        TrackPaneInteraction(left, model.Left);
        TrackPaneInteraction(right, model.Right);
        var rightLayout=new Grid {Visibility=model.DualPane?Visibility.Visible:Visibility.Collapsed,MinWidth=0};
        var sidebarColumn = new ColumnDefinition { Width = new GridLength(SidebarLayout.DefaultWidth) };
        rightLayout.ColumnDefinitions.Add(sidebarColumn);
        rightLayout.ColumnDefinitions.Add(new() { Width = new GridLength(1, GridUnitType.Star) });
        var sidebar = new SidebarPanel();
        ConfigureSidebar(sidebar, settings.RightSidebar, rightLayout, sidebarColumn, model.Right);
        TrackPaneInteraction(sidebar, model.Right);
        rightSidebars.Add(model.Right, sidebar);
        // Keep the hidden pane off the initial visual tree until it is first shown.
        Grid.SetColumn(right, 1);
        Grid.SetColumn(rightLayout, 2);
        grid.Children.Add(left);grid.Children.Add(divider); grid.Children.Add(rightLayout);
        divider.SetDual(model.DualPane);
        paneViews.Add(model, (grid, left, right, rightLayout, divider));
        UpdatePaneIndicators(model);
        RefreshSidebar();
        return grid;
    }
    private void NewTab_Click(object sender, RoutedEventArgs e) => AddTab();
    private void Tabs_AddTabButtonClick(TabView sender, object args) => AddTab();
    private void Tabs_Close(TabView sender, TabViewTabCloseRequestedEventArgs args) => CloseTab(args.Tab);
    private void CloseTab(TabViewItem item)
    {
        var index = Tabs.TabItems.IndexOf(item);
        if (index < 0) return;
        var selected = ReferenceEquals(item, Tabs.SelectedItem);
        if (item.Tag is TabViewModel model)
        {
            UnwatchTab(model);
            if (rightSidebars.Remove(model.Right, out var sidebar)) sidebar.Detach();
            paneViews.Remove(model);
            model.Dispose();
        }
        Tabs.TabItems.Remove(item);
        if (Tabs.TabItems.Count == 0) AddTab();
        else if (selected) Tabs.SelectedIndex = Math.Min(index, Tabs.TabItems.Count - 1);
    }
    private void Tabs_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        UpdateTabHeaders();
        if (SelectedTab is { } model) DualPaneToggle.IsChecked = model.DualPane;
        ClipboardChanged(null, EventArgs.Empty);
        UpdateSelectionStatus();
        SyncSidebar();
    }
    private void DualPane_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedTab is not { } model || !paneViews.TryGetValue(model, out var views)) return;
        var hadRightFocus = ReferenceEquals(model.ActivePane, model.Right);
        model.DualPane = DualPaneToggle.IsChecked == true;
        settings.DualPane = model.DualPane;
        views.Divider.SetDual(model.DualPane);
        views.RightLayout.Visibility=model.DualPane?Visibility.Visible:Visibility.Collapsed;
        if (!model.DualPane && hadRightFocus) views.Left.FocusContents();
        Save();
    }
    private async void OpenBackgroundFolder(string path) => await OpenTabAsync(backgroundFolder: path);

    private async Task OpenSearchResultLocationAsync(TabViewModel source, PaneViewModel pane, FileEntry entry)
    {
        if (Path.GetDirectoryName(entry.FullPath) is { Length: > 0 } folder)
            await OpenTabAsync(source, backgroundFolder: folder, revealPath: entry.FullPath,
                openOnRight: source.DualPane && ReferenceEquals(pane, source.Right));
    }

    private void Sidebar_PointerPressed(object sender, PointerRoutedEventArgs args)
    {
        if (!BrowserPane.IsMiddlePress((UIElement)sender, args) ||
            SidebarLocation(args.OriginalSource) is not { } location || location.Path == FileSystemBrowser.ThisPc)
            return;
        args.Handled = true;
        try
        {
            OpenBackgroundFolder(location.Folder is null ? location.Path : knownFolders.Resolve(location.Folder));
        }
        catch (Exception ex) when (ex is IOException or ArgumentException or UnauthorizedAccessException or System.Runtime.InteropServices.COMException)
        {
            SetStatus($"Cannot open '{location.Name}': {ex.Message}");
        }
    }

    private async void Sidebar_Click(object sender, ItemClickEventArgs e)
    {
        if (SidebarPanel.GetLocation(e.ClickedItem) is not { } location || SelectedTab is not { } model)
        {
            SyncSidebar();
            return;
        }
        var pane=(sender as FrameworkElement)?.Tag as PaneViewModel ?? model.Left;
        model.Activate(pane);
        try { await pane.NavigateAsync(location.Folder is null ? location.Path : knownFolders.Resolve(location.Folder)); }
        catch (Exception ex) when (ex is IOException or ArgumentException or UnauthorizedAccessException or System.Runtime.InteropServices.COMException)
        { Status.Text = $"Cannot open '{location.Name}': {ex.Message} Edit its location in Sidebar folders."; }
        finally { SyncSidebar(); }
    }
    private void ApplyBrowserOptions()
    {
        RefreshBrowserOptions();
        Save();
    }

    private void RefreshBrowserOptions()
    {
        foreach (var pair in paneViews.Values)
        {
            pair.Left.RefreshOptions();
            pair.Right.RefreshOptions();
        }
        LeftSidebar.ApplyDensity(settings.Density);
        foreach (var sidebar in rightSidebars.Values) sidebar.ApplyDensity(settings.Density);
    }

    private void Save()
    {
        try { windowState.CaptureSafely(); settingsService.Save(settings); SetStatus("Settings saved."); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Status.Text = "Settings could not be saved: " + ex.Message; }
    }
    private void SaveOnClose()
    {
        if (closingSettingsSaved) return;
        try { settingsService.Save(settings); closingSettingsSaved = true; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Status.Text = "Settings could not be saved: " + ex.Message; }
    }
    private static SidebarLocation? SidebarLocation(object? source)
    {
        for (var node = source as DependencyObject; node is not null; node = VisualTreeHelper.GetParent(node))
            if (node is FrameworkElement element && SidebarPanel.GetLocation(element.DataContext) is { } item)
                return item;
        return null;
    }
    private void Sidebar_ContextRequested(UIElement sender, ContextRequestedEventArgs args)
    {
        var item=SidebarLocation(args.OriginalSource);
        if(item is null&&!args.TryGetPosition(sender,out _))item=SidebarPanel.GetLocation((sender as ListView)?.SelectedItem);
        if(item is null)return;
        args.Handled=true;var menu=new MenuFlyout();
        void Command(string text,Action action){var button=new MenuFlyoutItem {Text=text};button.Click+=(_,_)=>{try{action();}catch(Exception ex)when(ImageErrors.IsRecoverable(ex)){Status.Text=ex.Message;}};menu.Items.Add(button);}
        Command("Open",()=>{if(SelectedTab is {} tab){var pane=(sender as FrameworkElement)?.Tag as PaneViewModel ?? tab.Left;tab.Activate(pane);_=pane.NavigateAsync(item.Path);}});
        if(item.Folder is {} folder)
        {
            void Edit(Action<SidebarEditor,KnownFolder> edit)
            {
                void EditSelected(SidebarEditor editor)
                {
                    var selected = editor.Items.FirstOrDefault(f => f.Id == folder.Id);
                    if (selected == null) throw new ArgumentException("This shortcut is not in the current Settings draft.");
                    edit(editor, selected);
                }
                if (settingsWindow is {} window) { window.EditShortcut(EditSelected, folder.Id); return; }
                var editor = new SidebarEditor(settings.Folders);
                EditSelected(editor);
                windowState.CaptureSafely();
                editor.Commit(settings, settingsService.Save);
                RefreshSidebar();
                SetStatus("Sidebar options saved.");
            }
            Command("Folder options...",()=>OpenSettings(2,folder.Id));
            menu.Items.Add(new MenuFlyoutSeparator());
            Command("Change Windows icon...",()=>{var icon=WindowsIconPicker.Choose(WinRT.Interop.WindowNative.GetWindowHandle(this),folder.IconPath);if(icon is not null)Edit((_,selected)=>selected.IconPath=icon);});
            Command("Reset icon",()=>Edit((_,selected)=>selected.IconPath=""));
            Command("Move up",()=>Edit((draft,selected)=>draft.Move(selected,-1)));
            Command("Move down",()=>Edit((draft,selected)=>draft.Move(selected,1)));
            Command("Hide from sidebar",()=>Edit((_,selected)=>selected.Visible=false));
            if (folder.IsCustomShortcut)
                Command("Unpin from Quick access", () => Edit((draft, selected) => draft.RemoveCustom(selected)));
            else
                Command("Follow Windows location",()=>Edit((draft,selected)=>draft.FollowWindows(selected)));
        }
        else
        {
            if (item.Path != FileSystemBrowser.ThisPc) Command("Pin to Quick access", () => PinFolders([item.Path]));
            Command("Sidebar folders...",()=>OpenSettings(2));
        }
        BrowserPane.ShowContextMenu(menu,(FrameworkElement)sender,args);
    }
    private void PinFolders(string[] paths) => PlaceFolders(paths, null, false);

    private void PlaceFolders(string[] paths, Guid? anchor, bool after) =>
        UpdatePins(editor => editor.PinFolders(paths, anchor, after) > 0, "Pinned to Quick access.", "Already in Quick access.");

    private void ReorderPin(Guid source, Guid target, bool after) =>
        UpdatePins(editor => editor.MovePin(source, target, after), "Quick access order saved.", "Order unchanged.");

    private void UpdatePins(Func<SidebarEditor, bool> edit, string success, string unchanged)
    {
        if (settingsWindow is { } window)
        {
            window.EditShortcut(editor => edit(editor));
            SetStatus("Apply Quick access changes in Settings.");
            return;
        }
        var draft = new SidebarEditor(settings.Folders);
        if (!edit(draft)) { SetStatus(unchanged); return; }
        windowState.CaptureSafely();
        draft.Commit(settings, settingsService.Save);
        RefreshSidebar();
        SetStatus(success);
    }

    private async void Sidebar_Drop(DragEventArgs args, string? destination)
    {
        args.Handled=true;var deferral=args.GetDeferral();
        try{if(string.IsNullOrEmpty(destination)||destination==FileSystemBrowser.ThisPc)return;if(await DragDropSupport.Drop(args, destination, WinRT.Interop.WindowNative.GetWindowHandle(this),
            active => dialogOpen = active, (outcome, move, expected) =>
                SetStatus(BrowserPane.TransferStatus(outcome, move ? "Move" : "Copy",
                    transferHistory.Record(destination, outcome, expected)))))RefreshOpenPanes();}
        catch(Exception ex)when(ImageErrors.IsRecoverable(ex)){Status.Text="Transfer could not finish: "+ex.Message;}
        finally{deferral.Complete();}
    }
    private async void RefreshOpenPanes()
    {
        PreviewService.Clear();
        var panes=paneViews.Keys.SelectMany(tab=>new[]{tab.Left,tab.Right}).Where(pane=>pane.CanRefresh).ToArray();
        await Task.WhenAll(panes.Select(pane=>pane.RefreshAsync()));
    }
}
