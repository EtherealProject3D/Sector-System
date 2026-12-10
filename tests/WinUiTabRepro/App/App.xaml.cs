using System.Text.Json;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using Windows.Graphics;

namespace WinUiTabRepro;

public partial class App : Application
{
    private enum Mode { Stock, Wrap, LayoutChange, Records, SectorTile, Focus, TitleBar }
    private Window? window;

    public App() => InitializeComponent();

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        var mode = Enum.TryParse(Environment.GetEnvironmentVariable("WINUI_TAB_REPRO_MODE"), out Mode selected)
            ? selected : Mode.Stock;
        string? directory = Environment.GetEnvironmentVariable("WINUI_TAB_REPRO_DIR");
        var iconCount = int.TryParse(Environment.GetEnvironmentVariable("WINUI_TAB_REPRO_ICON_COUNT"), out int count)
            ? count : 20000;
        bool singleGrid = Environment.GetEnvironmentVariable("WINUI_TAB_REPRO_SINGLE_GRID") == "1";
        var left = mode == Mode.Stock ? (ListViewBase)new ListView() : new GridView();
        var right = new GridView();
        ConfigureList(left, 5000, "ListRows", mode);
        ConfigureList(right, iconCount, "IconRows", mode);
        if (mode >= Mode.Wrap)
        {
            var initial = mode >= Mode.LayoutChange ? "Horizontal" : "Vertical";
            left.ItemsPanel = (ItemsPanelTemplate)XamlReader.Load(
                $"<ItemsPanelTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>" +
                $"<ItemsWrapGrid Orientation='{initial}' ItemWidth='240' ItemHeight='26'/></ItemsPanelTemplate>");
            ScrollViewer.SetHorizontalScrollMode(left, ScrollMode.Auto);
            ScrollViewer.SetHorizontalScrollBarVisibility(left, ScrollBarVisibility.Auto);
            ScrollViewer.SetVerticalScrollMode(left, ScrollMode.Disabled);
            ScrollViewer.SetVerticalScrollBarVisibility(left, ScrollBarVisibility.Disabled);
            if (mode >= Mode.LayoutChange)
            {
                left.LayoutUpdated += (_, _) =>
                {
                    if (left.ItemsPanelRoot is ItemsWrapGrid { Orientation: not Orientation.Vertical } panel)
                        panel.Orientation = Orientation.Vertical;
                };
            }
        }

        var listTab = new TabViewItem { Header = "List 5000", Content = left };
        var iconTab = new TabViewItem { Header = $"Icons {iconCount}", Content = singleGrid ? null : right };
        var tabs = new TabView { IsAddTabButtonVisible = false };
        tabs.TabItems.Add(listTab);
        tabs.TabItems.Add(iconTab);
        tabs.SelectedItem = iconTab;
        var appWindow = new Window { Title = $"WinUI tab repro - {mode}", Content = singleGrid ? right : tabs };
        window = appWindow;
        appWindow.AppWindow.Resize(new SizeInt32(1338, 1226));
        if (!singleGrid && mode >= Mode.TitleBar && Microsoft.UI.Windowing.AppWindowTitleBar.IsCustomizationSupported())
        {
            var dragRegion = new Grid { Height = 44, MinWidth = 160, Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Transparent) };
            tabs.TabStripFooter = dragRegion;
            appWindow.ExtendsContentIntoTitleBar = true;
            appWindow.SetTitleBar(dragRegion);
        }
        appWindow.Activate();

        if (directory is not null && Directory.Exists(directory))
            RunProtocol(directory, mode, appWindow, tabs, listTab, iconTab, left, right);
    }

    private static void ConfigureList(ListViewBase list, int count, string id, Mode mode)
    {
        list.SelectionMode = ListViewSelectionMode.Extended;
        AutomationProperties.SetName(list, id == "ListRows" ? "List folder entries" : "Icon folder entries");
        AutomationProperties.SetAutomationId(list, id);
        if (mode >= Mode.Records)
        {
            list.ItemsSource = Enumerable.Range(0, count)
                .Select(index => new ReproItem($"Item-{index:D5}.txt", $"{id}/Item-{index:D5}.txt")).ToArray();
            string body = mode >= Mode.SectorTile
                ? "<StackPanel Orientation='Horizontal' Width='220' Spacing='8'><FontIcon Glyph='&#xE8A5;' Width='20'/>" +
                  "<TextBlock Text='{Binding Name}' Width='188' TextTrimming='CharacterEllipsis' ToolTipService.ToolTip='{Binding Name}'/></StackPanel>"
                : "<TextBlock Text='{Binding Name}'/>";
            list.ItemTemplate = (DataTemplate)XamlReader.Load(
                "<DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>" + body + "</DataTemplate>");
        }
        else
        {
            list.ItemsSource = Enumerable.Range(0, count).Select(index => $"{id}-{index:D5}.txt").ToArray();
        }
    }

    private static void RunProtocol(string directory, Mode mode, Window window, TabView tabs,
        TabViewItem listTab, TabViewItem iconTab, ListViewBase left, ListViewBase right)
    {
        var timer = window.DispatcherQueue.CreateTimer();
        timer.Interval = TimeSpan.FromMilliseconds(200);
        int tick = 0;
        timer.Tick += (_, _) =>
        {
            string command = Path.Combine(directory, "switch");
            if (File.Exists(command))
            {
                string target = File.ReadAllText(command).Trim();
                File.Delete(command);
                var tab = target == "List" ? listTab : iconTab;
                tabs.SelectedItem = tab;
                if (mode >= Mode.Focus) tab.Focus(FocusState.Pointer);
            }
            var listActive = ReferenceEquals(tabs.SelectedItem, listTab);
            var active = listActive ? left : right;
            var layout = active.ItemsPanelRoot;
            var status = JsonSerializer.Serialize(new
            {
                Tick = ++tick,
                Active = listActive ? "List" : "Icons",
                Ready = active.ContainerFromIndex(0) is FrameworkElement { ActualWidth: > 0, ActualHeight: > 0 },
                Realized = layout?.Children.Count ?? 0,
                WindowWidth = window.AppWindow.Size.Width,
                WindowHeight = window.AppWindow.Size.Height,
                Scale = active.XamlRoot?.RasterizationScale,
                Mode = mode.ToString()
            });
            string temp = Path.Combine(directory, "heartbeat.tmp");
            File.WriteAllText(temp, status);
            try
            {
                File.Move(temp, Path.Combine(directory, "heartbeat.json"), overwrite: true);
            }
            catch (IOException)
            {
                // A transient reader lock should not stop the UI timer.
            }
            if (File.Exists(Path.Combine(directory, "finish"))) window.Close();
        };
        window.Closed += (_, _) => timer.Stop();
        timer.Start();
    }
}

public sealed record ReproItem(string Name, string Path);
