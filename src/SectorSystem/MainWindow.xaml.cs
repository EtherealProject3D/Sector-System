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
    private readonly Dictionary<TabViewModel, (Grid Layout, BrowserPane Left, BrowserPane Right, Grid RightLayout, PaneDivider Divider)> paneViews = [];
    private bool dialogOpen;
    private readonly DispatcherTimer statusTimer = new() { Interval = TimeSpan.FromSeconds(6) };

    private void SetStatus(string message)
    {
        Status.Text = message;
        statusTimer.Stop();
        statusTimer.Start();
    }

    private void UpdateSelectionStatus()
    {
        var tab = SelectedTab;
        if (tab == null || !paneViews.TryGetValue(tab, out var pair))
        {
            SelectionStatus.Text = "";
            return;
        }
        bool right = ReferenceEquals(tab.ActivePane, tab.Right);
        SelectionStatus.Text = (tab.DualPane ? (right ? "Right  ·  " : "Left  ·  ") : "") + (right ? pair.Right : pair.Left).Summary;
    }

    private void ClipboardChanged(object? sender, object e)
    {
        Root.DispatcherQueue.TryEnqueue(() =>
        {
            if (SelectedTab is not {} tab || !paneViews.TryGetValue(tab, out var pair)) return;
            pair.Left.UpdateFileControls();
            pair.Right.UpdateFileControls();
        });
    }
    private readonly WindowStateService windowState;
    private bool closingSettingsSaved;
    private List<LocationItem> sidebarLocations = [];
    private readonly Dictionary<PaneViewModel,ListView> rightSidebars = [];
    private sealed record LocationGroup(string Name, List<LocationItem> Items);
    private TabViewModel? SelectedTab => (Tabs.SelectedItem as TabViewItem)?.Tag as TabViewModel;
    private sealed record LocationItem(string Name, string? Path = null, KnownFolder? Folder = null)
    {
        public string CustomIcon => Folder?.IconPath ?? "";
        public string IconPath
        {
            get
            {
                try { return Folder is null ? Path ?? "" : new KnownFolderService().Resolve(Folder); }
                catch (Exception ex) when (ex is IOException or ArgumentException or UnauthorizedAccessException or System.Runtime.InteropServices.COMException)
                { return ""; }
            }
        }
        public string Glyph => Folder is null ? Path == FileSystemBrowser.ThisPc ? "\uE7F4" : "\uEDA2" :
            Folder.IsCustomShortcut ? "\uE8B7" : Folder.LocalRelativePath.ToLowerInvariant() switch
            {
                "desktop" => "\uE7F4", "documents" => "\uE8A5", "downloads" => "\uE896",
                "pictures" => "\uEB9F", "music" => "\uE8D6", "videos" => "\uE714", _ => "\uE8B7"
            };
    }
    public MainWindow()
    {
        InitializeComponent();
        statusTimer.Tick += (_, _) => { statusTimer.Stop(); Status.Text = ""; };
        Windows.ApplicationModel.DataTransfer.Clipboard.ContentChanged += ClipboardChanged;
        Tabs.Loaded+=(_,_)=>{foreach(var presenter in Descendants(Tabs).OfType<ContentPresenter>().Where(p=>p.Name=="TabContentPresenter")){presenter.HorizontalContentAlignment=HorizontalAlignment.Stretch;presenter.VerticalContentAlignment=VerticalAlignment.Stretch;}};
        Root.KeyboardAcceleratorPlacementMode=KeyboardAcceleratorPlacementMode.Hidden;
        SystemBackdrop = new MicaBackdrop();
        Root.ActualThemeChanged += (_, _) => { UpdateNativeTheme(); if (settings is not null) ApplyThemeColors(); };
        UpdateNativeTheme();
        settings = settingsService.Load();
        ApplyAppearance();
        Status.Text = settingsService.Warning ?? "Ready";
        try { AppWindow.SetIcon(System.IO.Path.Combine(AppContext.BaseDirectory, "Assets", "SectorSystem.ico")); }
        catch (Exception ex) when (ex is IOException or ArgumentException or System.Runtime.InteropServices.COMException)
        { Status.Text = "Application icon could not be loaded: " + ex.Message; }
        windowState = new(this, settings, SaveOnClose, message => Status.Text = message);
        AddShortcut(VirtualKey.T, VirtualKeyModifiers.Control, () => { AddTab(); return Task.CompletedTask; });
        AddShortcut(VirtualKey.N, VirtualKeyModifiers.Control | VirtualKeyModifiers.Shift, () =>
        {
            if (SelectedTab is not {} tab) return Task.CompletedTask;
            var pair = paneViews[tab];
            return (ReferenceEquals(tab.ActivePane, tab.Right) ? pair.Right : pair.Left).NewFolderAsync();
        });
        AddShortcut(VirtualKey.W, VirtualKeyModifiers.Control, () => { if (Tabs.SelectedItem is TabViewItem tab) CloseTab(tab); return Task.CompletedTask; });
        AddShortcut(VirtualKey.Left, VirtualKeyModifiers.Menu, () => SelectedTab?.ActivePane.BackAsync() ?? Task.CompletedTask);
        AddShortcut(VirtualKey.Right, VirtualKeyModifiers.Menu, () => SelectedTab?.ActivePane.ForwardAsync() ?? Task.CompletedTask);
        AddShortcut(VirtualKey.Up, VirtualKeyModifiers.Menu, () => SelectedTab?.ActivePane.UpAsync() ?? Task.CompletedTask);
        AddShortcut(VirtualKey.F5, VirtualKeyModifiers.None, () => { PreviewService.Clear(); return SelectedTab?.ActivePane.RefreshAsync() ?? Task.CompletedTask; });
        AddShortcut(VirtualKey.L, VirtualKeyModifiers.Control, () =>
        {
            if (SelectedTab is { } model && paneViews.TryGetValue(model, out var views))
                (ReferenceEquals(model.ActivePane, model.Right) ? views.Right : views.Left).FocusAddress();
            return Task.CompletedTask;
        });
        Closed += (_, _) => { Windows.ApplicationModel.DataTransfer.Clipboard.ContentChanged -= ClipboardChanged; statusTimer.Stop(); SaveOnClose(); windowState.Dispose(); foreach (var model in paneViews.Keys) { UnwatchTab(model); model.Dispose(); } paneViews.Clear(); };
        RefreshSidebar();
        AddTab();
    }
    public bool VerifyViewTemplates() { foreach(var pair in paneViews.Values) { pair.Left.VerifyTemplates(); pair.Right.VerifyTemplates(); } _ = new AppearanceDialog(settings.Appearance, _ => { }); var id=settings.Folders.Last().Id; var sidebar=new SidebarFoldersDialog(settings.Folders,_=>{},WinRT.Interop.WindowNative.GetWindowHandle(this),id);return sidebar.SelectedShortcutId==id; }
    public bool VerifyNavigationSymbols()
    {
        var symbols=Descendants(Root).OfType<SymbolIcon>().Select(icon=>icon.Symbol).ToHashSet();
        return new[]{Symbol.Back,Symbol.Forward,Symbol.Up,Symbol.Refresh}.All(symbols.Contains);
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
            var tab=SelectedTab!;var originalDual=tab.DualPane;
            try
            {
                for(var i=0;i<24;i++)
                {
                    DualPaneToggle.IsChecked=i%2==0;DualPane_Click(DualPaneToggle,new RoutedEventArgs());
                    await Task.Delay(60);Root.UpdateLayout();
                    var pair=paneViews[tab];
                    if(tab.DualPane&&(pair.Right.ActualWidth<=0||rightSidebars[tab.Right].ActualWidth<=0||Math.Abs(Tabs.ActualHeight+4-Root.RowDefinitions[0].ActualHeight)>2||rightSidebars[tab.Right].ActualHeight<Root.RowDefinitions[0].ActualHeight-100||Math.Abs(rightSidebars[tab.Right].ActualHeight-pair.Layout.ActualHeight)>2||!pair.Divider.VerifyResize()))throw new InvalidOperationException("Dual-pane sidebar must fill the window viewport; divider resize/snap must remain usable.");
                }
            }
            finally{DualPaneToggle.IsChecked=originalDual;DualPane_Click(DualPaneToggle,new RoutedEventArgs());}
            settings.Appearance.Accent="#117788";ApplyThemeColors();
            await model.NavigateAsync(AppContext.BaseDirectory);
            bool compact=true;
            foreach(var view in new[]{ItemView.SmallIcons,ItemView.List}){model.View=view;await Task.Delay(100);fixture.UpdateLayout();compact &= pane.VerifyCompactRows();}
            model.View = ItemView.Details;
            await Task.Delay(100);
            fixture.UpdateLayout();
            await pane.VerifyDetailsLayoutAsync();
            if (!pane.VerifyFileControls()) throw new InvalidOperationException("File commands, breadcrumbs or selection status did not follow the pane.");
            var accent=AppearanceDialog.Parse("#117788");
            bool HasAccent(DependencyObject root)=>Descendants(root).Any(node=>node is Border {Background:SolidColorBrush b}&&b.Color==accent || node is ContentPresenter {Background:SolidColorBrush background}&&background.Color==accent || node is Microsoft.UI.Xaml.Shapes.Shape {Fill:SolidColorBrush fill}&&fill.Color==accent);
            await VerifyDialogAccentAsync(accent);
            var checkboxAccent=HasAccent(check);var toggleAccent=HasAccent(toggle);
            var sidebars=rightSidebars.Count==paneViews.Count&&rightSidebars.All(pair=>ReferenceEquals(pair.Value.Tag,pair.Key)&&pair.Value.ItemsSource is not null&&Grid.GetColumn(pair.Value)==0);
            if(!compact||!checkboxAccent||!toggleAccent||!sidebars)throw new InvalidOperationException($"UI polish smoke: compact={compact}, checkboxAccent={checkboxAccent}, toggleAccent={toggleAccent}, sidebars={sidebars}");
            return Root.KeyboardAcceleratorPlacementMode==KeyboardAcceleratorPlacementMode.Hidden;
        }
        finally{Root.Children.Remove(fixture);settings.Appearance.Accent=original;ApplyThemeColors();}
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
    private void AddShortcut(VirtualKey key, VirtualKeyModifiers modifiers, Func<Task> action)
    {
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
        Root.RequestedTheme = settings.Appearance.Theme switch { ThemeMode.Light => ElementTheme.Light, ThemeMode.Dark => ElementTheme.Dark, _ => ElementTheme.Default };
        ApplyThemeColors();
        ShellIcon.Configure(settings.Appearance);
        foreach (var tab in paneViews.Keys) tab.Left.PhotoThumbnails = tab.Right.PhotoThumbnails = settings.Appearance.PhotoThumbnails;
    }
    private void ApplyThemeColors()
    {
        var appearance = settings.Appearance;
        var dark = Root.ActualTheme == ElementTheme.Dark;
        void Brush(string key, string color) => ((SolidColorBrush)Application.Current.Resources[key]).Color = AppearanceDialog.Parse(color);
        Brush("SectorBackgroundBrush", appearance.Background == "" ? dark ? "#202020" : "#FAFAFA" : appearance.Background);
        Brush("SectorSidebarBrush", appearance.Sidebar == "" ? dark ? "#191919" : "#F0F0F0" : appearance.Sidebar);
        Brush("SectorBorderBrush", dark ? "#454545" : "#CCCCCC");
        Brush("SectorTextBrush", appearance.Text == "" ? dark ? "#F3F3F3" : "#202020" : appearance.Text);
        var accent = (SolidColorBrush)Application.Current.Resources["SectorAccentBrush"];
        accent.Color = appearance.Accent == "" ? new Windows.UI.ViewManagement.UISettings().GetColorValue(Windows.UI.ViewManagement.UIColorType.Accent) : AppearanceDialog.Parse(appearance.Accent);
        var onAccent=(SolidColorBrush)Application.Current.Resources["SectorOnAccentBrush"];
        var color=accent.Color;
        onAccent.Color=(color.R*299+color.G*587+color.B*114)>150000?Microsoft.UI.Colors.Black:Microsoft.UI.Colors.White;
    }
    private async void Appearance_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new AppearanceDialog(settings.Appearance, appearance =>
        {
            windowState.CaptureSafely();
            settingsService.SaveAppearance(settings, appearance);
            ApplyAppearance();
        }) { XamlRoot = Root.XamlRoot };
        dialogOpen = true;
        try { await dialog.ShowAsync(); }
        finally { dialogOpen = false; }
    }
    private async void FolderViews_Click(object sender,RoutedEventArgs e)
    {
        var choice=new ComboBox {Header="Default view for folders without a saved preference",ItemsSource=new[]{"Extra large icons","Large icons","Medium icons","Small icons","List","Details","Tiles","Content"},SelectedIndex=(int)settings.DefaultFolderView};
        var error=new TextBlock {TextWrapping=TextWrapping.Wrap};
        var content=new StackPanel {Spacing=12};content.Children.Add(choice);content.Children.Add(new TextBlock {Text="Choose a view inside a folder to remember it for that folder. Existing folder preferences take priority over this default.",TextWrapping=TextWrapping.Wrap,MaxWidth=420});content.Children.Add(error);
        var dialog=new ContentDialog {Title="Folder views",Content=content,PrimaryButtonText="Save",CloseButtonText="Cancel",XamlRoot=Root.XamlRoot};
        DialogAccent.Apply(dialog);
        dialog.PrimaryButtonClick+=(_,args)=>{try{settingsService.SaveDefaultFolderView(settings,(ItemView)choice.SelectedIndex);foreach(var pane in paneViews.Keys.SelectMany(tab=>new[]{tab.Left,tab.Right}).Where(pane=>!pane.IsThisPc&&pane.Location.Length>0))pane.View=settings.ViewFor(pane.Location);SetStatus("Default folder view saved.");}catch(Exception ex)when(ex is IOException or UnauthorizedAccessException or ArgumentException){args.Cancel=true;error.Text=ex.Message;}};
        dialogOpen=true;try{await dialog.ShowAsync();}finally{dialogOpen=false;}
    }
    private void RefreshSidebar()
    {
        var locations = new List<LocationItem> { new(FileSystemBrowser.ThisPc, FileSystemBrowser.ThisPc) };
        locations.AddRange(settings.Folders.Where(f => f.Visible).Select(f => new LocationItem(f.Name, Folder: f)));
        locations.AddRange(DriveInfo.GetDrives().Select(d => new LocationItem(d.Name, d.Name)));
        sidebarLocations = locations;
        var groups = new[] { new LocationGroup("Browse", locations.Take(1).ToList()),
            new LocationGroup("Quick access", locations.Where(item => item.Folder is not null).ToList()),
            new LocationGroup("Drives", locations.Where(item => item.Folder is null && item.Path != FileSystemBrowser.ThisPc).ToList()) };
        foreach(var sidebar in rightSidebars.Values.Prepend(Sidebar))
            sidebar.ItemsSource = new CollectionViewSource { Source = groups, IsSourceGrouped = true, ItemsPath = new PropertyPath("Items") }.View;
        SyncSidebar();
    }
    private void SyncSidebar()
    {
        void Select(ListView sidebar,string? path) => sidebar.SelectedItem = sidebarLocations.FirstOrDefault(item =>
        {
            try
            {
                var target = item.Folder is null ? item.Path : knownFolders.Resolve(item.Folder);
                return path is not null && target is not null && string.Equals(
                    System.IO.Path.TrimEndingDirectorySeparator(path), System.IO.Path.TrimEndingDirectorySeparator(target),
                    StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception ex) when (ex is IOException or ArgumentException or UnauthorizedAccessException or System.Runtime.InteropServices.COMException)
            { return false; }
        });
        Select(Sidebar,SelectedTab?.Left.Location);
        foreach(var pair in rightSidebars)Select(pair.Value,pair.Key.Location);
    }
    private void PaneLocationChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    { if (e.PropertyName == nameof(PaneViewModel.Location)) SyncSidebar(); }
    private void TabStateChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    { if (e.PropertyName is nameof(TabViewModel.ActivePane) or nameof(TabViewModel.DualPane) && ReferenceEquals(sender, SelectedTab)) { SyncSidebar(); UpdateSelectionStatus(); } }
    private void UnwatchTab(TabViewModel model)
    {
        model.Left.PropertyChanged -= PaneLocationChanged; model.Right.PropertyChanged -= PaneLocationChanged;
        model.PropertyChanged -= TabStateChanged;
    }
    private async void AddTab()
    {
        var model = new TabViewModel()
            { DualPane = settings.DualPane };
        model.Left.PhotoThumbnails = model.Right.PhotoThumbnails = settings.Appearance.PhotoThumbnails;
        model.Left.View = model.Right.View = settings.DefaultFolderView;
        model.Left.FolderView=model.Right.FolderView=settings.ViewFor;
        var item = new TabViewItem { Tag = model };
        model.Left.PropertyChanged += PaneLocationChanged; model.Right.PropertyChanged += PaneLocationChanged;
        model.PropertyChanged += TabStateChanged;
        item.SetBinding(TabViewItem.HeaderProperty, new Binding { Source = model, Path = new PropertyPath(nameof(TabViewModel.Title)), Mode = BindingMode.OneWay });
        item.Content = MakePanes(model);
        Tabs.TabItems.Add(item);
        Tabs.SelectedItem = item;
        var startup = StartupPolicy.Resolve(settings);
        if (startup.Warning is not null) Status.Text = startup.Warning;
        await Task.WhenAll(OpenStartupAsync(model, model.Left, startup.Location), OpenStartupAsync(model, model.Right, startup.Location));
    }
    private async Task OpenStartupAsync(TabViewModel tab, PaneViewModel pane, string location)
    {
        var warning = await StartupPolicy.OpenAsync(pane, new(location), () => paneViews.ContainsKey(tab));
        if (warning is not null && paneViews.ContainsKey(tab)) Status.Text = warning;
    }
    private Grid MakePanes(TabViewModel model)
    {
        var grid = new Grid { Background = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["SectorBackgroundBrush"],HorizontalAlignment=HorizontalAlignment.Stretch,VerticalAlignment=VerticalAlignment.Stretch };
        grid.ColumnDefinitions.Add(new() { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new() { Width = model.DualPane ? new GridLength(1, GridUnitType.Star) : new GridLength(0) });
        grid.ColumnDefinitions.Add(new() { Width = new GridLength(0) });
        var divider=new PaneDivider(grid);Grid.SetColumn(divider,1);
        void RememberView(PaneViewModel pane,ItemView view)
        {
            if(pane.IsThisPc||pane.Location.Length==0)return;
            try{settingsService.SaveFolderView(settings,pane.Location,view);foreach(var other in paneViews.Keys.SelectMany(tab=>new[]{tab.Left,tab.Right}).Where(other=>string.Equals(other.Location,pane.Location,StringComparison.OrdinalIgnoreCase)))other.View=view;SetStatus("Folder view saved.");}
            catch(Exception ex)when(ex is IOException or UnauthorizedAccessException or ArgumentException){pane.View=settings.ViewFor(pane.Location);Status.Text="Folder view could not be saved: "+ex.Message;}
        }
        var owner = WinRT.Interop.WindowNative.GetWindowHandle(this);
        var left = new BrowserPane(model.Left, owner, view=>RememberView(model.Left,view), active => dialogOpen = active);
        var right = new BrowserPane(model.Right, owner, view=>RememberView(model.Right,view), active => dialogOpen = active);
        foreach (var browser in new[] {left, right})
        {
            browser.ConfigureOptions(settings);
            browser.OptionsChanged += ApplyBrowserOptions;
            browser.SummaryChanged += UpdateSelectionStatus;
            browser.OperationMessage += SetStatus;
        }
        left.FilesTransferred += RefreshOpenPanes; right.FilesTransferred += RefreshOpenPanes;
        left.GotFocus += (_, _) => model.Activate(model.Left);
        right.GotFocus += (_, _) => model.Activate(model.Right);
        var rightLayout=new Grid {Visibility=model.DualPane?Visibility.Visible:Visibility.Collapsed,MinWidth=0};
        var sidebarColumn = new ColumnDefinition { Width = new GridLength(196) };
        rightLayout.ColumnDefinitions.Add(sidebarColumn);
        rightLayout.SizeChanged += (_, args) =>
        {
            double width = args.NewSize.Width < 410 ? 56 : 196;
            if (sidebarColumn.Width.Value != width) sidebarColumn.Width = new GridLength(width);
        };
        rightLayout.ColumnDefinitions.Add(new(){Width=new GridLength(1,GridUnitType.Star)});
        var sidebar=new ListView {Tag=model.Right,IsItemClickEnabled=true,HorizontalContentAlignment=HorizontalAlignment.Stretch,ItemTemplate=Sidebar.ItemTemplate,AllowDrop=true,Background=(Brush)Application.Current.Resources["SectorSidebarBrush"]};
        sidebar.GroupStyle.Add(new GroupStyle {HidesIfEmpty=true,HeaderTemplate=Sidebar.GroupStyle[0].HeaderTemplate});
        sidebar.ItemClick+=Sidebar_Click;sidebar.ContextRequested+=Sidebar_ContextRequested;sidebar.DragOver+=Sidebar_DragOver;sidebar.Drop+=Sidebar_Drop;
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(sidebar,"Right pane Quick access");
        ApplySidebarSpacing(Sidebar);
        ApplySidebarSpacing(sidebar);
        rightSidebars.Add(model.Right,sidebar);
        Grid.SetColumn(right,1);rightLayout.Children.Add(sidebar);rightLayout.Children.Add(right);
        Grid.SetColumn(rightLayout, 2);
        grid.Children.Add(left);grid.Children.Add(divider); grid.Children.Add(rightLayout);
        divider.SetDual(model.DualPane);
        paneViews.Add(model, (grid, left, right, rightLayout, divider));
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
        if (item.Tag is TabViewModel model) { UnwatchTab(model); rightSidebars.Remove(model.Right); paneViews.Remove(model); model.Dispose(); }
        Tabs.TabItems.Remove(item);
        if (Tabs.TabItems.Count == 0) AddTab();
        else if (selected) Tabs.SelectedIndex = Math.Min(index, Tabs.TabItems.Count - 1);
    }
    private void Tabs_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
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
        if (!model.DualPane && hadRightFocus) views.Left.FocusAddress();
        Save();
    }
    private async void Sidebar_Click(object sender, ItemClickEventArgs e)
    {
        if (e.ClickedItem is not LocationItem location || SelectedTab is not { } model) return;
        var pane=(sender as FrameworkElement)?.Tag as PaneViewModel ?? model.Left;
        model.Activate(pane);
        try { await pane.NavigateAsync(location.Folder is null ? location.Path! : knownFolders.Resolve(location.Folder)); }
        catch (Exception ex) when (ex is IOException or ArgumentException or UnauthorizedAccessException or System.Runtime.InteropServices.COMException)
        { Status.Text = $"Cannot open '{location.Name}': {ex.Message} Edit its location in Sidebar folders."; }
        finally { SyncSidebar(); }
    }
    private void ApplyBrowserOptions()
    {
        foreach (var pair in paneViews.Values)
        {
            pair.Left.RefreshOptions();
            pair.Right.RefreshOptions();
        }
        ApplySidebarSpacing(Sidebar);
        foreach (var sidebar in rightSidebars.Values) ApplySidebarSpacing(sidebar);
        Save();
    }

    private void ApplySidebarSpacing(ListView sidebar)
    {
        sidebar.ItemContainerStyle = new Style(typeof(ListViewItem)) { Setters =
        {
            new Setter(FrameworkElement.MinHeightProperty, settings.CompactSpacing ? 28d : 40d),
            new Setter(Control.PaddingProperty, new Thickness(4,0,4,0)),
            new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch)
        }};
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
    private async void Preferences_Click(object sender, RoutedEventArgs e)
    {
        var mode = new ComboBox
        {
            Header = "Open new tabs and start Sector at",
            ItemsSource = new[] { "This PC", "Custom folder" }, SelectedIndex = (int)settings.Startup
        };
        var path = new TextBox { Header = "Custom startup folder", Text = settings.StartupFolder,
            IsEnabled = settings.Startup == StartupMode.CustomFolder, PlaceholderText = @"C:\Projects" };
        var remember = new CheckBox { Content = "Remember window size, position and maximized state", IsChecked = settings.RememberWindow };
        var explanation = new TextBlock { Text = "Changes apply to new tabs and the next launch. If a custom folder is unavailable, This PC opens instead.",
            TextWrapping = TextWrapping.Wrap, MaxWidth = 440 };
        var error = new TextBlock { TextWrapping = TextWrapping.Wrap, MaxWidth = 440 };
        mode.SelectionChanged += (_, _) => path.IsEnabled = mode.SelectedIndex == (int)StartupMode.CustomFolder;
        var panel = new StackPanel { Spacing = 12 };
        foreach (var control in new UIElement[] { mode, path, explanation, remember, error }) panel.Children.Add(control);
        var dialog = new ContentDialog { Title = "Startup and window",
            Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto },
            PrimaryButtonText = "Save", CloseButtonText = "Cancel", XamlRoot = Root.XamlRoot };
        DialogAccent.Apply(dialog);
        dialog.PrimaryButtonClick += (_, args) =>
        {
            var normalized = settings.StartupFolder;
            if (mode.SelectedIndex < 0 || (mode.SelectedIndex == (int)StartupMode.CustomFolder
                && !StartupPolicy.TryNormalizeFolder(path.Text, out normalized)))
            { error.Text = "Enter a full folder path, such as C:\\Projects."; args.Cancel = true; return; }
            settings.Startup = (StartupMode)mode.SelectedIndex;
            settings.StartupFolder = mode.SelectedIndex == (int)StartupMode.CustomFolder ? normalized : path.Text;
            settings.RememberWindow = remember.IsChecked == true;
            Save();
        };
        dialogOpen = true;
        try { await dialog.ShowAsync(); }
        finally { dialogOpen = false; }
    }
    private LocationItem? SidebarLocation(object? source)
    {
        for(var node=source as DependencyObject;node is not null;node=VisualTreeHelper.GetParent(node))
            if(node is FrameworkElement {DataContext:LocationItem item})return item;
        return null;
    }
    private void Sidebar_ContextRequested(UIElement sender, ContextRequestedEventArgs args)
    {
        var item=SidebarLocation(args.OriginalSource);
        if(item is null&&!args.TryGetPosition(sender,out _))item=(sender as ListView)?.SelectedItem as LocationItem;
        if(item is null)return;
        args.Handled=true;var menu=new MenuFlyout();
        void Command(string text,Action action){var button=new MenuFlyoutItem {Text=text};button.Click+=(_,_)=>{try{action();}catch(Exception ex)when(ImageErrors.IsRecoverable(ex)){Status.Text=ex.Message;}};menu.Items.Add(button);}
        Command("Open",()=>{if(SelectedTab is {} tab){var pane=(sender as FrameworkElement)?.Tag as PaneViewModel ?? tab.Left;tab.Activate(pane);_=pane.NavigateAsync(item.IconPath);}});
        if(item.Folder is {} folder)
        {
            void Edit(Action<SidebarEditor,KnownFolder> edit){var draft=new SidebarEditor(settings.Folders);var selected=draft.Items.First(f=>f.Id==folder.Id);edit(draft,selected);windowState.CaptureSafely();draft.Commit(settings,settingsService.Save);RefreshSidebar();SetStatus("Sidebar options saved.");}
            Command("Folder options...",()=>_=EditSidebarFolder(folder.Id));
            menu.Items.Add(new MenuFlyoutSeparator());
            Command("Change Windows icon...",()=>{var icon=WindowsIconPicker.Choose(WinRT.Interop.WindowNative.GetWindowHandle(this),folder.IconPath);if(icon is not null)Edit((_,selected)=>selected.IconPath=icon);});
            Command("Reset icon",()=>Edit((_,selected)=>selected.IconPath=""));
            Command("Move up",()=>Edit((draft,selected)=>draft.Move(selected,-1)));
            Command("Move down",()=>Edit((draft,selected)=>draft.Move(selected,1)));
            Command("Hide from sidebar",()=>Edit((_,selected)=>selected.Visible=false));
            if(folder.IsCustomShortcut)Command("Remove shortcut",()=>Edit((draft,selected)=>draft.RemoveCustom(selected)));
            else Command("Follow Windows location",()=>Edit((draft,selected)=>draft.FollowWindows(selected)));
        }
        else
        {
            if(item.Path!=FileSystemBrowser.ThisPc)Command("Add to Quick access",()=>{var editor=new SidebarEditor(settings.Folders);editor.AddCustom(item.Name,item.Path!);editor.Commit(settings,settingsService.Save);RefreshSidebar();});
            Command("Sidebar folders...",()=>_=EditSidebarFolder(null));
        }
        BrowserPane.ShowContextMenu(menu,(FrameworkElement)sender,args);
    }
    private void Sidebar_DragOver(object sender, DragEventArgs args)=>DragDropSupport.Over(args,SidebarLocation(args.OriginalSource)?.IconPath);
    private async void Sidebar_Drop(object sender, DragEventArgs args)
    {
        args.Handled=true;var deferral=args.GetDeferral();
        try{var destination=SidebarLocation(args.OriginalSource)?.IconPath;if(string.IsNullOrEmpty(destination)||destination==FileSystemBrowser.ThisPc)return;if(await DragDropSupport.Drop(args,destination,WinRT.Interop.WindowNative.GetWindowHandle(this),active=>dialogOpen=active))RefreshOpenPanes();}
        catch(Exception ex)when(ImageErrors.IsRecoverable(ex)){Status.Text="Transfer could not finish: "+ex.Message;}
        finally{deferral.Complete();}
    }
    private async void RefreshOpenPanes()
    {
        PreviewService.Clear();
        var panes=paneViews.Keys.SelectMany(tab=>new[]{tab.Left,tab.Right}).Where(pane=>pane.CanRefresh).ToArray();
        await Task.WhenAll(panes.Select(pane=>pane.RefreshAsync()));
    }
    private async void Folders_Click(object sender, RoutedEventArgs e) => await EditSidebarFolder(null);
    private async Task EditSidebarFolder(Guid? selected)
    {
        var dialog = new SidebarFoldersDialog(settings.Folders, editor =>
        {
            windowState.CaptureSafely();
            editor.Commit(settings, settingsService.Save);
        }, WinRT.Interop.WindowNative.GetWindowHandle(this), selected) { XamlRoot = Root.XamlRoot };
        ContentDialogResult result;
        dialogOpen = true;
        try { result = await dialog.ShowAsync(); }
        finally { dialogOpen = false; }
        if (result != ContentDialogResult.Primary) return;
        RefreshSidebar();
        SetStatus("Sidebar folders saved.");
    }
}
