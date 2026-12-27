using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using SectorSystem.Models;
using SectorSystem.Services;
using Windows.ApplicationModel.DataTransfer;
using Windows.System;
using FolderAction = SectorSystem.Services.ExplorerFolderIntegration.FolderAction;

namespace SectorSystem.Views;

internal sealed class SettingsWindow : Window
{
    private const string HiddenItemsLabel = "Show hidden items";
    private const string ProtectedItemsLabel = "Show protected system items";
    private static readonly string[] Categories =
    [
        "General", "Appearance", "Sidebar folders", "Folder views", "Pane layouts",
        "File operations", "Keyboard shortcuts", "Privacy", "About Sector", "Command bar"
    ];

    private readonly AppSettings settings;
    private readonly Action<SettingsDraft> commit;
    private readonly Action<AppearanceSettings> preview;
    private readonly Action restartForUpdate;
    private readonly CancellationTokenSource updaterLifetime = new();
    private readonly WindowStateService windowState;
    private readonly Grid root = new() { Padding = new Thickness(16), ColumnSpacing = 16, RowSpacing = 12 };
    private readonly ListView navigation = new() { ItemsSource = Categories };
    private readonly ContentControl page = new()
    {
        HorizontalContentAlignment = HorizontalAlignment.Stretch,
        VerticalContentAlignment = VerticalAlignment.Stretch
    };
    private readonly Border header = new();
    private readonly TextBlock message = new() { TextWrapping = TextWrapping.Wrap, FontSize = 12 };
    private readonly nint handle;
    private SidebarSettingsPage? sidebarPage;
    private ScrollViewer? aboutView;
    private SettingsDraft draft;
    private Guid? selectedShortcut;

    public SettingsWindow(AppSettings settings, Action<SettingsDraft> commit, Action<AppearanceSettings> preview,
        Action savePlacement, Action<string> warn, Action restartForUpdate)
    {
        this.settings = settings;
        this.commit = commit;
        this.preview = preview;
        this.restartForUpdate = restartForUpdate;
        Closed += (_, _) => updaterLifetime.Cancel();
        draft = new SettingsDraft(settings);
        Title = "Settings \u00b7 Sector System";
        handle = WinRT.Interop.WindowNative.GetWindowHandle(this);
        Content = root;
        root.Background = (Brush)Application.Current.Resources["SectorBackgroundBrush"];
        DialogAccent.Apply(root);
        root.ActualThemeChanged += (_, _) => ApplyCaptionTheme();
        SetTheme(settings.Appearance.Theme);
        ApplyCaptionTheme();
        try { AppWindow.SetIcon(Path.Combine(AppContext.BaseDirectory, "Assets", "SectorSystem.ico")); }
        catch (Exception ex) when (ImageErrors.IsRecoverable(ex)) { warn("Settings icon could not be loaded: " + ex.Message); }

        var categoryWidth = new ColumnDefinition { Width = new GridLength(172) };
        root.ColumnDefinitions.Add(categoryWidth);
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.SizeChanged += (_, args) => categoryWidth.Width = new GridLength(args.NewSize.Width < 740 ? 134 : 172);
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(navigation, "Settings categories");
        navigation.Background = (Brush)Application.Current.Resources["SectorSidebarBrush"];
        Grid.SetRowSpan(navigation, 2);
        root.Children.Add(navigation);
        Grid.SetColumn(header, 1);
        root.Children.Add(header);
        Grid.SetColumn(page, 1);
        Grid.SetRow(page, 1);
        root.Children.Add(page);

        var footer = new Grid { ColumnSpacing = 10 };
        footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        footer.Children.Add(message);
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetLiveSetting(message, Microsoft.UI.Xaml.Automation.Peers.AutomationLiveSetting.Polite);
        var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        foreach (var (label, action) in new (string, Action)[]
            { ("Apply", () => Save(false)), ("OK", () => Save(true)), ("Cancel", Close) })
        {
            var button = new Button { Content = label, MinWidth = 64 };
            button.Click += (_, _) => action();
            actions.Children.Add(button);
        }
        Grid.SetColumn(actions, 1);
        footer.Children.Add(actions);
        Grid.SetRow(footer, 2);
        Grid.SetColumnSpan(footer, 2);
        root.Children.Add(footer);

        navigation.SelectionChanged += (_, _) => RenderPage();
        navigation.SelectedIndex = 0;
        windowState = new WindowStateService(this, () => settings.SettingsWindowPlacement,
            placement => settings.SettingsWindowPlacement = placement, () => true, () => { }, warn);
        Closed += (_, _) =>
        {
            windowState.Dispose();
            savePlacement();
        };
    }

    public void ShowCategory(int index, Guid? shortcut = null)
    {
        selectedShortcut = shortcut ?? selectedShortcut;
        if (navigation.SelectedIndex != index) navigation.SelectedIndex = index;
        else if (shortcut is Guid id) sidebarPage?.SelectShortcut(id);
        if (AppWindow.Presenter is OverlappedPresenter { State: OverlappedPresenterState.Minimized } presenter)
            presenter.Restore();
        Activate();
    }

    public void EditShortcut(Action<SidebarEditor> edit, Guid? id = null)
    {
        edit(draft.Sidebar);
        if (id is not null) selectedShortcut = id;
        if (navigation.SelectedIndex == 2) RenderPage();
        ShowCategory(2, selectedShortcut);
        message.Text = "Shortcut changes are ready to apply.";
    }

    public void SetTheme(ThemeMode theme) => root.RequestedTheme = theme switch
    {
        ThemeMode.Dark => ElementTheme.Dark,
        ThemeMode.Light => ElementTheme.Light,
        _ => ElementTheme.Default
    };

    private void ApplyCaptionTheme()
    {
        int dark = root.ActualTheme == ElementTheme.Dark ? 1 : 0;
        DwmSetWindowAttribute(handle, 20, ref dark, sizeof(int));
    }

    [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(nint window, uint attribute, ref int value, int size);

    internal void CloseFromBrowser()
    {
        windowState.CaptureSafely();
        Close();
    }

    private void Save(bool close)
    {
        selectedShortcut = sidebarPage?.SelectedShortcutId ?? selectedShortcut;
        try { commit(draft); }
        catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException)
        {
            message.Text = ex.Message;
            return;
        }

        if (close) { CloseFromBrowser(); return; }
        draft = new SettingsDraft(settings);
        RenderPage(false);
        message.Text = "Settings applied.";
    }

    internal void SyncThumbnails(bool enabled)
    {
        draft.Values.Appearance.PhotoThumbnails = enabled;
        if (page.Content is ScrollViewer { Content: AppearanceSettingsPage appearance })
            appearance.Thumbnails.IsChecked = enabled;
    }

    private void RenderPage(bool keepSelection = true)
    {
        int index = navigation.SelectedIndex;
        if (index < 0) return;
        if (keepSelection) selectedShortcut = sidebarPage?.SelectedShortcutId ?? selectedShortcut;
        sidebarPage = null;
        var title = new TextBlock { Text = Categories[index], FontSize = 24, VerticalAlignment = VerticalAlignment.Center };
        var titleRow = new Grid { ColumnSpacing = 8 };
        titleRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        titleRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        titleRow.Children.Add(title);
        if (index <= 4 || index is 6 or 9)
        {
            var reset = new Button { Content = "Restore defaults" };
            reset.Click += (_, _) => ResetCategory(index);
            Grid.SetColumn(reset, 1);
            titleRow.Children.Add(reset);
        }
        header.Child = titleRow;

        if (index == 2)
        {
            sidebarPage = new SidebarSettingsPage(draft.Sidebar, handle, selectedShortcut);
            page.Content = sidebarPage;
            return;
        }

        if (index == 8)
        {
            page.Content = aboutView ??= new ScrollViewer { Content = AboutPage(), VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            return;
        }

        UIElement body = index switch
        {
            0 => GeneralPage(),
            1 => new AppearanceSettingsPage(draft.Values.Appearance, preview),
            3 => FolderViewsPage(),
            4 => PaneLayoutsPage(),
            5 => FileOperationsPage(),
            6 => KeyboardShortcutsPage(),
            9 => CommandBarPage(),
            _ => Info("Sector stores your preferences and folder views locally. It does not collect telemetry or save browsing history.")
        };
        page.Content = new ScrollViewer { Content = body, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    }

    private UIElement CommandBarPage()
    {
        var panel = new StackPanel { Spacing = 8 };
        foreach (var label in new[] { "New folder", "Cut", "Copy", "Paste", "Rename", "Delete", "Sort", "View", "Filter", "Other pane" })
        {
            panel.Children.Add(Check(label, !draft.Values.HiddenCommands.Contains(label), visible =>
                draft.Values.HiddenCommands = visible
                    ? draft.Values.HiddenCommands.Where(item => item != label).ToArray()
                    : [.. draft.Values.HiddenCommands, label]));
        }
        return panel;
    }

    private UIElement KeyboardShortcutsPage()
    {
        var panel = new StackPanel { Spacing = 8 };
        panel.Children.Add(new TextBlock
        {
            Text = "Enter a shortcut such as Ctrl+Shift+R or F6. Clear the box to disable it.",
            TextWrapping = TextWrapping.Wrap
        });
        foreach (var (id, label, defaultBinding) in BrowserShortcuts.Commands)
        {
            var input = new TextBox
            {
                Header = label, Text = draft.Values.KeyboardShortcuts.GetValueOrDefault(id) ?? defaultBinding
            };
            input.TextChanged += (_, _) => draft.Values.KeyboardShortcuts[id] = input.Text.Trim();
            panel.Children.Add(input);
        }
        return panel;
    }

    private UIElement AboutPage()
    {
        var build = BuildInformation.Current;
        var logo = new Image
        {
            Source = new Microsoft.UI.Xaml.Media.Imaging.BitmapImage(new Uri("ms-appx:///Assets/SectorLogo.png")),
            Width = 48,
            Height = 48
        };
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetAccessibilityView(logo,
            Microsoft.UI.Xaml.Automation.Peers.AccessibilityView.Raw);
        var brand = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12 };
        brand.Children.Add(logo);
        brand.Children.Add(new TextBlock
        {
            Text = build.Product,
            FontSize = 22,
            VerticalAlignment = VerticalAlignment.Center
        });

        var body = Info([build.Tagline, .. build.Details]);
        body.Children.Insert(0, brand);
        var copy = new Button { Content = "Copy build information" };
        copy.Click += (_, _) =>
        {
            try
            {
                var data = new DataPackage();
                data.SetText(build.ClipboardText);
                Clipboard.SetContent(data);
                Clipboard.Flush();
                message.Text = "Build information copied.";
            }
            catch (System.Runtime.InteropServices.COMException)
            {
                message.Text = "Could not copy build information. Try again.";
            }
        };
        body.Children.Add(copy);
        body.Children.Add(UpdateManagerPanel());
        return body;
    }

    private StackPanel UpdateManagerPanel()
    {
        var manager = new SectorUpdateManager();
        var panel = new StackPanel { Spacing = 8, Margin = new Thickness(0, 12, 0, 0) };
        panel.Children.Add(new TextBlock
        {
            Text = "Update Manager", FontSize = 20
        });
        var status = new TextBlock
        {
            Text = manager.Result ?? $"{manager.Mode} · Stable releases from GitHub",
            TextWrapping = TextWrapping.Wrap
        };
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetLiveSetting(status,
            Microsoft.UI.Xaml.Automation.Peers.AutomationLiveSetting.Polite);
        panel.Children.Add(status);
        var progressBar = new ProgressBar
        {
            Maximum = 100,
            Visibility = Visibility.Collapsed,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(progressBar, "Update download progress");
        var downloadSize = new TextBlock { Visibility = Visibility.Collapsed };
        panel.Children.Add(progressBar);
        panel.Children.Add(downloadSize);
        var actions = new StackPanel { Spacing = 8 };
        var check = new Button { Content = "Check for updates" };
        var install = new Button
        {
            Content = manager.Mode == "Portable ZIP" ? "Open updated copy" : "Install update and restart",
            IsEnabled = false
        };
        var rollback = new Button { Content = "Roll back and restart", IsEnabled = manager.CanApply && manager.History is not null };
        var testBuilds = new CheckBox { Content = "Include test prereleases" };
        actions.Children.Add(testBuilds);
        actions.Children.Add(check);
        actions.Children.Add(install);
        actions.Children.Add(rollback);
        panel.Children.Add(actions);

        ReleaseAsset? candidate = null;
        var token = updaterLifetime.Token;
        bool handedOff = false;
        void ResetUpdateSelection()
        {
            candidate = null;
            install.IsEnabled = false;
            status.Text = testBuilds.IsChecked == true
                ? $"{manager.Mode} · Stable and test releases from GitHub"
                : $"{manager.Mode} · Stable releases from GitHub";
        }
        testBuilds.Checked += (_, _) => ResetUpdateSelection();
        testBuilds.Unchecked += (_, _) => ResetUpdateSelection();
        async Task RunUpdateActionAsync(string pending, Func<Task> action)
        {
            testBuilds.IsEnabled = check.IsEnabled = install.IsEnabled = rollback.IsEnabled = false;
            status.Text = pending;
            try { await action(); }
            catch (OperationCanceledException) when (token.IsCancellationRequested) { }
            catch (OperationCanceledException)
            {
                status.Text = "Update Manager: GitHub did not respond in time. Try again.";
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or HttpRequestException or
                 System.Text.Json.JsonException or InvalidOperationException or
                 System.ComponentModel.Win32Exception or ArgumentException)
            {
                if (!token.IsCancellationRequested) status.Text = "Update Manager: " + error.Message;
            }
            finally
            {
                if (!token.IsCancellationRequested && !handedOff)
                {
                    progressBar.Visibility = downloadSize.Visibility = Visibility.Collapsed;
                    testBuilds.IsEnabled = check.IsEnabled = true;
                    install.IsEnabled = manager.CanApply && candidate is not null;
                    rollback.IsEnabled = manager.CanApply && manager.History is not null;
                }
            }
        }

        check.Click += async (_, _) => await RunUpdateActionAsync("Checking GitHub for updates…", async () =>
        {
            candidate = null;
            var result = await manager.CheckAsync(token, testBuilds.IsChecked == true);
            candidate = result.Asset;
            if (!token.IsCancellationRequested)
                status.Text = candidate is not null && !manager.CanApply
                    ? result.Message + " Open a clean packaged copy to install it."
                    : result.Message;
        });
        void Restart(UpdatePlan plan)
        {
            token.ThrowIfCancellationRequested();
            manager.Start(plan);
            handedOff = true;
            restartForUpdate();
        }
        install.Click += async (_, _) => await RunUpdateActionAsync("Preparing the update…", async () =>
        {
            if (candidate is not { } asset) return;
            progressBar.IsIndeterminate = true;
            progressBar.Visibility = Visibility.Visible;
            Restart(await manager.PrepareAsync(asset, token, progress =>
            {
                if (token.IsCancellationRequested) return;
                RenderUpdateDownloadProgress(asset.Version, progress, status, progressBar, downloadSize);
            }));
        });
        rollback.Click += async (_, _) => await RunUpdateActionAsync("Verifying the previous build…", async () =>
        {
            Restart(await Task.Run(manager.PrepareRollback, token));
        });
        return panel;
    }

    private static void RenderUpdateDownloadProgress(string targetVersion, UpdateDownloadProgress progress,
        TextBlock status, ProgressBar bar, TextBlock size)
    {
        string package = progress.Version == targetVersion
            ? $"update {progress.Version}"
            : $"recovery installer {progress.Version}";
        string phase = progress.Verifying ? $"Verifying {package}…" : $"Downloading {package}…";
        if (status.Text != phase) status.Text = phase;
        bar.Value = 100d * progress.Received / progress.Total;
        bar.IsIndeterminate = progress.Verifying;
        size.Visibility = progress.Verifying ? Visibility.Collapsed : Visibility.Visible;
        const double bytesPerMiB = 1024 * 1024;
        size.Text = $"{progress.Received / bytesPerMiB:N1} of {progress.Total / bytesPerMiB:N1} MiB ({bar.Value:F0}%)";
    }

    internal bool VerifyAboutVersion()
    {
        var build = BuildInformation.Current;
        return page.Content is ScrollViewer { Content: StackPanel body } &&
            body.Children.OfType<TextBlock>().Select(text => text.Text).SequenceEqual([build.Tagline, .. build.Details]) &&
            body.Children.OfType<Button>().Any(button => Equals(button.Content, "Copy build information")) &&
            body.Children.OfType<StackPanel>().Any(VerifyUpdateProgress) &&
            body.Children.OfType<StackPanel>().SelectMany(panel => panel.Children.OfType<StackPanel>())
                .SelectMany(actions => actions.Children.OfType<Button>())
                .Any(button => Equals(button.Content, "Check for updates")) &&
            build.Architecture.Equals(System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture.ToString(),
                StringComparison.OrdinalIgnoreCase);
    }

    private static bool VerifyUpdateProgress(StackPanel panel)
    {
        if (panel.Children is not [TextBlock, TextBlock status, ProgressBar bar, TextBlock size, StackPanel] ||
            bar.Visibility != Visibility.Collapsed || bar.Maximum != 100 ||
            Microsoft.UI.Xaml.Automation.AutomationProperties.GetName(bar) != "Update download progress")
            return false;

        string previousStatus = status.Text;
        string previousSize = size.Text;
        const long mebibyte = 1024 * 1024;
        try
        {
            bar.Visibility = Visibility.Visible;
            RenderUpdateDownloadProgress("target", new("previous", 42 * mebibyte, 100 * mebibyte), status, bar, size);
            if (bar.IsIndeterminate || bar.Value != 42 || size.Visibility != Visibility.Visible ||
                !size.Text.EndsWith("(42%)", StringComparison.Ordinal) || !status.Text.StartsWith("Downloading recovery installer", StringComparison.Ordinal))
                throw new InvalidOperationException("The Update Manager did not show determinate recovery download progress.");

            RenderUpdateDownloadProgress("target", new("target", 0, 100 * mebibyte), status, bar, size);
            if (bar.IsIndeterminate || bar.Value != 0 || size.Visibility != Visibility.Visible ||
                !status.Text.StartsWith("Downloading update", StringComparison.Ordinal))
                throw new InvalidOperationException("The Update Manager did not reset progress for the update package.");

            RenderUpdateDownloadProgress("target", new("target", 100 * mebibyte, 100 * mebibyte, Verifying: true), status, bar, size);
            if (!bar.IsIndeterminate || size.Visibility != Visibility.Collapsed ||
                !status.Text.StartsWith("Verifying update", StringComparison.Ordinal))
                throw new InvalidOperationException("The Update Manager did not show the verification state.");
            return true;
        }
        finally
        {
            bar.Visibility = size.Visibility = Visibility.Collapsed;
            bar.IsIndeterminate = false;
            bar.Value = 0;
            status.Text = previousStatus;
            size.Text = previousSize;
        }
    }

    private UIElement FileOperationsPage()
    {
        var panel = Info("File actions apply to the current pane. Sector keeps both items on a name collision. Windows shows delete or recycle prompts.",
            "Undo and redo for copies, moves, and recycled items are in the folder command bar overflow. History is kept for the current window session.");
        panel.Children.Add(new TextBlock { Text = "File Explorer integration", FontSize = 20, Margin = new Thickness(0, 12, 0, 0) });
        panel.Children.Add(new TextBlock
        {
            Text = "Add Open in Sector to a folder’s context menu. In File Explorer, use Show more options to find it.",
            TextWrapping = TextWrapping.Wrap
        });
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap };
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetLiveSetting(status,
            Microsoft.UI.Xaml.Automation.Peers.AutomationLiveSetting.Polite);
        panel.Children.Add(status);
        var enable = new Button { Content = "Add Explorer command" };
        var disable = new Button { Content = "Remove Explorer command" };
        panel.Children.Add(enable);
        panel.Children.Add(disable);

        var executable = Environment.ProcessPath;
        void RefreshRegistration()
        {
            try
            {
                var registered = ExplorerFolderIntegration.RegisteredExecutable();
                bool isCurrent = !string.IsNullOrEmpty(registered) && executable is not null &&
                    string.Equals(executable, registered, StringComparison.OrdinalIgnoreCase);
                enable.Content = registered is null ? "Add Explorer command" : "Use this copy of Sector";
                enable.IsEnabled = executable is not null && !isCurrent;
                disable.IsEnabled = registered is not null;
                status.Text = isCurrent ? "This copy is registered." : registered is null ? "Explorer command is off." :
                    File.Exists(registered) ? "Another copy of Sector is registered." : "The registered copy is unavailable.";
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or System.Security.SecurityException)
            {
                enable.IsEnabled = disable.IsEnabled = false;
                status.Text = error.Message;
            }
        }
        void ApplyRegistration(string? target)
        {
            try { ExplorerFolderIntegration.SetEnabled(target); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or System.Security.SecurityException)
            {
                RefreshRegistration();
                status.Text = error.Message;
                return;
            }
            RefreshRegistration();
        }

        enable.Click += (_, _) => { if (executable is not null) ApplyRegistration(executable); };
        disable.Click += (_, _) => ApplyRegistration(null);
        RefreshRegistration();
        AddFolderAction(panel, executable);
        return panel;
    }

    private static void AddFolderAction(StackPanel panel, string? executable)
    {
        panel.Children.Add(new TextBlock
        {
            Text = "Folder double-click", FontSize = 20, Margin = new Thickness(0, 12, 0, 0)
        });
        panel.Children.Add(new TextBlock
        {
            Text = "Open regular folders from the desktop and File Explorer in a new Sector window. " +
                "This experimental setting takes effect immediately for your Windows account. " +
                "Open and Save As dialogs stay the same.",
            TextWrapping = TextWrapping.Wrap
        });
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap };
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetLiveSetting(status,
            Microsoft.UI.Xaml.Automation.Peers.AutomationLiveSetting.Polite);
        var enable = new Button { Content = "Use Sector to open folders" };
        var restore = new Button { Content = "Restore File Explorer" };

        void Refresh()
        {
            try
            {
                var state = ExplorerFolderIntegration.GetFolderAction(executable);
                enable.IsEnabled = state == FolderAction.Available && executable is not null;
                restore.IsEnabled = state is FolderAction.CurrentCopy or FolderAction.OtherCopy or FolderAction.Superseded;
                status.Text = state switch
                {
                    FolderAction.Available => "Off. File Explorer opens folders.",
                    FolderAction.CurrentCopy => "On. This copy of Sector opens folders. Restore File Explorer before moving or removing this copy.",
                    FolderAction.OtherCopy => "Another copy of Sector is registered. Restore File Explorer first to switch copies.",
                    FolderAction.Superseded => "The folder default has changed. Restore removes only Sector’s old registration.",
                    _ => "The standard File Explorer action is unavailable. Your current folder settings are unchanged."
                };
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or System.Security.SecurityException)
            {
                enable.IsEnabled = restore.IsEnabled = false;
                status.Text = error.Message;
            }
        }

        void Change(string? target)
        {
            try { ExplorerFolderIntegration.SetFolderDefault(target); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or System.Security.SecurityException)
            {
                Refresh();
                status.Text = error.Message;
                return;
            }
            Refresh();
        }

        enable.Click += (_, _) => { if (executable is not null) Change(executable); };
        restore.Click += (_, _) => Change(null);
        panel.Children.Add(status);
        panel.Children.Add(enable);
        panel.Children.Add(restore);
        Refresh();
    }

    private UIElement GeneralPage()
    {
        var values = draft.Values;
        var mode = new ComboBox
        {
            Header = "Open new tabs and start Sector at",
            ItemsSource = new[] { "This PC", "Custom folder" }, SelectedIndex = (int)values.Startup
        };
        var path = new TextBox
        {
            Header = "Custom startup folder", Text = values.StartupFolder,
            IsEnabled = values.Startup == StartupMode.CustomFolder, PlaceholderText = @"C:\Projects"
        };
        DialogAccent.Apply(path);
        mode.SelectionChanged += (_, _) =>
        {
            values.Startup = (StartupMode)mode.SelectedIndex;
            path.IsEnabled = values.Startup == StartupMode.CustomFolder;
        };
        path.TextChanged += (_, _) => values.StartupFolder = path.Text;
        var panel = new StackPanel { Spacing = 12 };
        panel.Children.Add(mode);
        panel.Children.Add(path);
        panel.Children.Add(Check("Remember browser window placement", values.RememberWindow, value => values.RememberWindow = value));
        return panel;
    }

    private UIElement FolderViewsPage()
    {
        var values = draft.Values;
        var choice = new ComboBox
        {
            Header = "Default folder view",
            ItemsSource = new[] { "Extra large icons", "Large icons", "Medium icons", "Small icons", "List", "Details", "Tiles", "Content" },
            SelectedIndex = (int)values.DefaultFolderView
        };
        choice.SelectionChanged += (_, _) => values.DefaultFolderView = (ItemView)choice.SelectedIndex;
        var panel = new StackPanel { Spacing = 12 };
        panel.Children.Add(choice);
        var spacing = new ComboBox
        {
            Header = "Spacing", ItemsSource = Enum.GetNames<InterfaceDensity>(), SelectedIndex = (int)values.Density
        };
        spacing.SelectionChanged += (_, _) =>
        {
            if (spacing.SelectedIndex >= 0) values.Density = (InterfaceDensity)spacing.SelectedIndex;
        };
        panel.Children.Add(spacing);
        panel.Children.Add(Check(HiddenItemsLabel, values.ShowHiddenItems, value => values.ShowHiddenItems = value));

        var warning = new InfoBar
        {
            IsOpen = values.ShowProtectedSystemItems, IsClosable = false, Severity = InfoBarSeverity.Warning,
            Message = "Changing items marked System can affect Windows. This option also shows hidden system items."
        };
        panel.Children.Add(Check(ProtectedItemsLabel, values.ShowProtectedSystemItems, value =>
        {
            values.ShowProtectedSystemItems = value;
            warning.IsOpen = value;
        }));
        panel.Children.Add(warning);
        return panel;
    }

    private UIElement PaneLayoutsPage() =>
        Check("Open new tabs with two panes", draft.Values.DualPane, value => draft.Values.DualPane = value);

    private static CheckBox Check(string label, bool value, Action<bool> changed)
    {
        var check = new CheckBox { Content = label, IsChecked = value };
        check.Checked += (_, _) => changed(true);
        check.Unchecked += (_, _) => changed(false);
        return check;
    }

    private static StackPanel Info(params string[] paragraphs)
    {
        var panel = new StackPanel { Spacing = 10 };
        foreach (var paragraph in paragraphs)
            panel.Children.Add(new TextBlock { Text = paragraph, TextWrapping = TextWrapping.Wrap });
        return panel;
    }

    private void ResetCategory(int index)
    {
        var values = draft.Values;
        var defaults = new AppSettings();
        switch (index)
        {
            case 0:
                values.Startup = defaults.Startup;
                values.StartupFolder = defaults.StartupFolder;
                values.RememberWindow = defaults.RememberWindow;
                break;
            case 1:
                values.Appearance = defaults.Appearance;
                preview(values.Appearance);
                break;
            case 2:
                draft.ResetSidebar();
                break;
            case 3:
                values.DefaultFolderView = defaults.DefaultFolderView;
                values.Density = defaults.Density;
                values.ShowHiddenItems = defaults.ShowHiddenItems;
                values.ShowProtectedSystemItems = defaults.ShowProtectedSystemItems;
                break;
            case 4:
                values.DualPane = defaults.DualPane;
                break;
            case 6:
                values.KeyboardShortcuts.Clear();
                break;
            case 9:
                values.HiddenCommands = [];
                break;
        }
        RenderPage();
        message.Text = "Defaults are ready to apply.";
    }

    internal async Task<bool> VerifyFolderVisibilityAsync()
    {
        int category = navigation.SelectedIndex;
        var values = draft.Values;
        bool originalHidden = values.ShowHiddenItems;
        bool originalProtected = values.ShowProtectedSystemItems;
        try
        {
            navigation.SelectedIndex = 3;
            await Task.Delay(80);
            if (page.Content is not ScrollViewer { Content: StackPanel panel }) return false;
            var hidden = panel.Children.OfType<CheckBox>().Single(check => Equals(check.Content, HiddenItemsLabel));
            var system = panel.Children.OfType<CheckBox>().Single(check => Equals(check.Content, ProtectedItemsLabel));
            var warning = panel.Children.OfType<InfoBar>().Single();
            var spacing = panel.Children.OfType<ComboBox>().Single(choice => Equals(choice.Header, "Spacing"));
            var originalDensity = values.Density;
            spacing.SelectedIndex = (int)(originalDensity == InterfaceDensity.Comfortable
                ? InterfaceDensity.Compact : InterfaceDensity.Comfortable);
            if (spacing.Items.Count != 3 || values.Density == originalDensity || settings.Density != originalDensity)
                return false;
            spacing.SelectedIndex = (int)originalDensity;

            hidden.IsChecked = !originalHidden;
            if (values.ShowHiddenItems == originalHidden || system.IsChecked != originalProtected ||
                warning.IsOpen != originalProtected) return false;
            system.IsChecked = true;
            if (!warning.IsOpen || !values.ShowProtectedSystemItems || values.ShowHiddenItems == originalHidden) return false;
            system.IsChecked = false;
            return !warning.IsOpen && !values.ShowProtectedSystemItems &&
                settings.ShowHiddenItems == originalHidden && settings.ShowProtectedSystemItems == originalProtected;
        }
        finally
        {
            values.ShowHiddenItems = originalHidden;
            values.ShowProtectedSystemItems = originalProtected;
            navigation.SelectedIndex = category;
        }
    }

    internal bool VerifySidebar(Guid id) => sidebarPage?.SelectedShortcutId == id;

    internal void PreviewForVerification(AppearanceSettings appearance)
    {
        draft.Values.Appearance = appearance;
        preview(appearance);
    }
}
