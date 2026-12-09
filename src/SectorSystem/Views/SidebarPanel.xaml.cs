using System.Collections.ObjectModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using SectorSystem.Models;
using SectorSystem.Services;
using SectorSystem.ViewModels;
using Windows.System;

namespace SectorSystem.Views;

internal sealed record SidebarLocation(string Name, string Path, SidebarGroup Group, KnownFolder? Folder = null,
    bool CanExpand = true)
{
    public string CustomIcon => Folder?.IconPath ?? "";
    public string Glyph => Group switch
    {
        SidebarGroup.Browse => "\uE7F4",
        SidebarGroup.Drives => "\uEDA2",
        _ => Folder is { IsCustomShortcut: false } ? Folder.LocalRelativePath.ToLowerInvariant() switch
        {
            "desktop" => "\uE7F4", "documents" => "\uE8A5", "downloads" => "\uE896",
            "pictures" => "\uEB9F", "music" => "\uE8D6", "videos" => "\uE714", _ => "\uE8B7"
        } : "\uE8B7"
    };
}

public sealed partial class SidebarPanel : UserControl
{
    private readonly ObservableCollection<Row> visibleRows = [];
    private readonly Row[] headings =
    [
        new("Browse", SidebarGroup.Browse),
        new("Quick access", SidebarGroup.QuickAccess),
        new("Drives", SidebarGroup.Drives)
    ];
    private SidebarLayout settings = new();
    private SidebarLocation[] locations = [];
    private Row[] roots = [];
    private CancellationTokenSource? treeReads;
    private ColumnDefinition? column;
    private FrameworkElement? host;
    private bool right;
    private bool labels = true;
    private bool showHidden, showProtected;
    private double dragWidth;
    private readonly Microsoft.UI.Input.InputSystemCursor resizeCursor =
        Microsoft.UI.Input.InputSystemCursor.Create(Microsoft.UI.Input.InputSystemCursorShape.SizeWestEast);
    private string? selection;

    internal ListView Locations => Items;
    internal bool ShowsLabels => labels;
    internal event Action? PreferencesChanged;
    internal event Action<string>? StatusChanged;
    internal event Action? LabelModeChanged;

    public SidebarPanel()
    {
        InitializeComponent();
        Items.ItemsSource = visibleRows;
        Items.ItemTemplateSelector = new RowTemplateSelector(
            (DataTemplate)Resources["SidebarHeadingTemplate"], (DataTemplate)Resources["SidebarLocationTemplate"]);
        Grip.PointerEntered += (_, _) => ProtectedCursor = resizeCursor;
        Grip.PointerExited += (_, _) => ProtectedCursor = null;
        Grip.DragStarted += (_, _) => dragWidth = column?.ActualWidth ?? settings.Width;
        Grip.DragDelta += (_, args) =>
        {
            dragWidth += args.HorizontalChange;
            ResizeTo(dragWidth);
        };
        Grip.DragCompleted += (_, _) => PreferencesChanged?.Invoke();
        Grip.KeyDown += (_, args) =>
        {
            if (args.Key is not (VirtualKey.Left or VirtualKey.Right or VirtualKey.Home)) return;
            ResizeTo(args.Key == VirtualKey.Home ? SidebarLayout.DefaultWidth :
                settings.Width + (args.Key == VirtualKey.Left ? -16 : 16));
            PreferencesChanged?.Invoke();
            args.Handled = true;
        };
    }

    internal void Configure(SidebarLayout options, FrameworkElement sizeHost, ColumnDefinition widthColumn, bool isRight)
    {
        settings = options;
        host = sizeHost;
        column = widthColumn;
        right = isRight;
        sizeHost.SizeChanged += HostSizeChanged;
        ApplyLayout();
    }

    private void HostSizeChanged(object sender, SizeChangedEventArgs args) => ApplyWidth();

    internal void Detach()
    {
        if (host is not null) host.SizeChanged -= HostSizeChanged;
        host = null;
        ResetTreeReads();
    }

    internal void ApplyLayout()
    {
        ApplyWidth();
        UpdateRows();
    }

    private void ApplyWidth()
    {
        if (host is null || column is null) return;
        var limit = host.ActualWidth <= 0 ? SidebarLayout.MaximumWidth : right
            ? host.ActualWidth - 240 : host.ActualWidth * 0.36;
        var width = settings.WidthFor(limit);
        if (Math.Abs(column.Width.Value - width) > 0.1) column.Width = new GridLength(width);

        var newLabels = width > SidebarLayout.RailWidth;
        var action = settings.IconsOnly ? "Show sidebar labels" :
            newLabels ? "Collapse sidebar to icons" : "Keep sidebar in icon mode";
        ToolTipService.SetToolTip(CollapseButton, action);
        AutomationProperties.SetName(CollapseButton, action);
        TreeButton.IsChecked = settings.ShowFolderTree;
        TreeButton.Visibility = newLabels ? Visibility.Visible : Visibility.Collapsed;
        Grip.Visibility = TreeButton.Visibility;
        if (labels == newLabels) return;
        labels = newLabels;
        UpdateRows();
        LabelModeChanged?.Invoke();
    }

    internal void ResizeTo(double width)
    {
        settings.Width = Math.Clamp(width, SidebarLayout.MinimumWidth, SidebarLayout.MaximumWidth);
        ApplyWidth();
    }

    private void Collapse_Click(object sender, RoutedEventArgs args) => ToggleLabels();

    internal void ToggleLabels()
    {
        settings.IconsOnly = !settings.IconsOnly;
        ApplyLayout();
        PreferencesChanged?.Invoke();
    }

    private void TreeMode_Click(object sender, RoutedEventArgs args)
    {
        settings.ShowFolderTree = TreeButton.IsChecked == true;
        UpdateRows();
        PreferencesChanged?.Invoke();
    }

    internal void SetLocations(SidebarLocation[] entries, bool hidden, bool system)
    {
        if (showHidden == hidden && showProtected == system && locations.SequenceEqual(entries)) return;
        showHidden = hidden;
        showProtected = system;
        locations = entries;
        ResetTreeReads();
        roots = entries.Select(location => new Row(location.Name, location.Group, location)).ToArray();
        UpdateRows();
    }

    private void ResetTreeReads()
    {
        treeReads?.Cancel();
        treeReads?.Dispose();
        treeReads = null;
    }

    internal void Select(string? path)
    {
        selection = path;
        Items.SelectedItem = visibleRows.FirstOrDefault(row =>
            row.Location is { } item && MatchesPath(item.Path, selection));
    }

    private static bool MatchesPath(string left, string? right) => right is not null &&
        string.Equals(Path.TrimEndingDirectorySeparator(left), Path.TrimEndingDirectorySeparator(right),
            StringComparison.OrdinalIgnoreCase);

    private void UpdateRows()
    {
        var rows = new List<Row>();
        bool showTree = labels && settings.ShowFolderTree;
        foreach (var heading in headings)
        {
            var entries = roots.Where(row => row.Group == heading.Group).ToArray();
            if (entries.Length == 0) continue;
            heading.SetPresentation(labels, false, !settings.CollapsedGroups.Contains(heading.Group));
            rows.Add(heading);
            if (heading.Expanded)
                foreach (var entry in entries) Append(entry);
        }

        // Expansion inserts or removes rows without changing the relative order of existing rows.
        var retained = rows.ToHashSet();
        for (int i = visibleRows.Count - 1; i >= 0; i--)
            if (!retained.Contains(visibleRows[i])) visibleRows.RemoveAt(i);
        for (int i = 0; i < rows.Count; i++)
            if (i >= visibleRows.Count || !ReferenceEquals(visibleRows[i], rows[i]))
                visibleRows.Insert(i, rows[i]);
        Select(selection);

        void Append(Row row)
        {
            row.SetPresentation(labels, showTree, row.Expanded);
            rows.Add(row);
            if (showTree && row.Expanded)
                foreach (var child in row.Children ?? []) Append(child);
        }
    }

    private void Group_Click(object sender, RoutedEventArgs args)
    {
        if (sender is not FrameworkElement { DataContext: Row row }) return;
        settings.ToggleGroup(row.Group);
        UpdateRows();
        PreferencesChanged?.Invoke();
    }

    private async void Tree_Click(object sender, RoutedEventArgs args)
    {
        if (sender is FrameworkElement { DataContext: Row row }) await ToggleTreeAsync(row);
    }

    private async Task ToggleTreeAsync(Row row)
    {
        if (row.Location is not { CanExpand: true } location) return;
        row.SetPresentation(labels, settings.ShowFolderTree && labels, !row.Expanded);
        UpdateRows();
        if (!row.Expanded || row.Loading) return;

        treeReads ??= new CancellationTokenSource();
        var token = treeReads.Token;
        row.Loading = true;
        try
        {
            var children = await FileSystemBrowser.ReadTreeFoldersAsync(location.Path, showHidden, showProtected, token);
            if (token.IsCancellationRequested) return;
            var previous = (row.Children ?? []).ToDictionary(child => child.Location!);
            row.Children = children.Select(child =>
            {
                var entry = new SidebarLocation(child.Name, child.Path, SidebarGroup.QuickAccess, CanExpand: child.CanExpand);
                return previous.TryGetValue(entry, out var existing) ? existing : new Row(child.Name, row.Group, entry, row.Depth + 1);
            }).ToArray();
            UpdateRows();
            if (row.Expanded && children.Length == 0)
                StatusChanged?.Invoke("No visible subfolders in " + location.Name + ".");
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            if (token.IsCancellationRequested) return;
            row.SetPresentation(labels, settings.ShowFolderTree && labels, false);
            StatusChanged?.Invoke("Could not expand " + location.Name + ": " + ex.Message);
        }
        finally { row.Loading = false; }
    }

    internal async Task VerifyTreeAndGroupsAsync(string folder)
    {
        var entry = new SidebarLocation("Tree root", folder, SidebarGroup.QuickAccess);
        SetLocations([entry], false, false);
        var root = roots.Single();
        if (!visibleRows.Contains(root) || root.Children is not null)
            throw new InvalidOperationException("Sidebar tree should start unloaded.");
        settings.ShowFolderTree = true;
        await ToggleTreeAsync(root);
        var child = root.Children?.SingleOrDefault();
        if (child?.Location is null || !visibleRows.Contains(child))
            throw new InvalidOperationException("The sidebar tree must load its visible child folders.");
        Select(child.Location.Path);
        if (!ReferenceEquals(Items.SelectedItem, child))
            throw new InvalidOperationException("The sidebar must select a matching expanded folder.");
        settings.ToggleGroup(SidebarGroup.QuickAccess);
        UpdateRows();
        if (visibleRows.Count != 1 || Items.SelectedItem is not null)
            throw new InvalidOperationException("A collapsed group must keep its header and hide its rows.");
        settings.ToggleGroup(SidebarGroup.QuickAccess);
        UpdateRows();
        if (!ReferenceEquals(Items.SelectedItem, child))
            throw new InvalidOperationException("Reopening a group must restore its selected child.");
    }

    internal static SidebarLocation? GetLocation(object? value) => (value as Row)?.Location;

    private sealed class RowTemplateSelector(DataTemplate heading, DataTemplate location) : DataTemplateSelector
    {
        protected override DataTemplate SelectTemplateCore(object item) => Pick(item);
        protected override DataTemplate SelectTemplateCore(object item, DependencyObject container) => Pick(item);
        private DataTemplate Pick(object item) => item is Row { Location: null } ? heading : location;
    }

    private sealed class Row(string name, SidebarGroup group, SidebarLocation? location = null, int depth = 0)
        : ObservableObject
    {
        private bool expanded;
        private Visibility labelVisibility, treeVisibility;
        public string Name { get; } = name;
        public SidebarGroup Group { get; } = group;
        public SidebarLocation? Location { get; } = location;
        public int Depth { get; } = depth;
        public Thickness Indent => new(Math.Min(Depth, 4) * 10, 0, 0, 0);
        public bool Expanded => expanded;
        public bool Loading { get; set; }
        public Row[]? Children { get; set; }
        public Visibility LabelVisibility => labelVisibility;
        public Visibility TreeVisibility => treeVisibility;
        public string Chevron => expanded ? "\uE70D" : "\uE76C";
        public string ActionLabel => (expanded ? "Collapse " : "Expand ") + Name;

        public void SetPresentation(bool labels, bool tree, bool open)
        {
            if (Set(ref expanded, open, nameof(Expanded)))
            {
                Notify(nameof(Chevron));
                Notify(nameof(ActionLabel));
            }
            Set(ref labelVisibility, labels ? Visibility.Visible : Visibility.Collapsed, nameof(LabelVisibility));
            Set(ref treeVisibility, tree && Location?.CanExpand == true
                ? Visibility.Visible : Visibility.Collapsed, nameof(TreeVisibility));
        }
    }
}
