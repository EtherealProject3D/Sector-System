using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using SectorSystem.Models;
using SectorSystem.Services;

namespace SectorSystem.Views;

public sealed partial class BrowserPane
{
    private static readonly (FileGroup Group, string Label)[] FilterCategories =
    [
        (FileGroup.Folders, "Folders"), (FileGroup.Images, "Images"), (FileGroup.Videos, "Videos"),
        (FileGroup.Audio, "Audio"), (FileGroup.Documents, "Documents"), (FileGroup.Pdf, "PDFs"),
        (FileGroup.Archives, "Compressed"), (FileGroup.Applications, "Apps & installers"),
        (FileGroup.Shortcuts, "Shortcuts"), (FileGroup.Other, "Other"), (FileGroup.Custom, "Extensions")
    ];

    internal event Action<string, ViewFilter>? SaveViewFilter;
    internal event Action<string[]>? PinFolders;

    private void InitializeViewFilters()
    {
        FilterButton.Flyout = FilterFlyout();
        SearchTypeButton.Flyout = FilterFlyout();
        bool? compact = null;
        SearchToolbar.SizeChanged += (_, args) =>
        {
            bool narrow = args.NewSize.Width < 480;
            if (narrow == compact) return;
            compact = narrow;
            SearchFiltersButton.Content = narrow ? new FontIcon { Glyph = "\uE9E9", FontSize = 16 } : "Filters";
            SearchViewButton.Content = narrow ? new SymbolIcon(Symbol.View) : "View";
            ToolTipService.SetToolTip(SearchFiltersButton, "Search filters");
            ToolTipService.SetToolTip(SearchViewButton, "Search results view");
        };
        UpdateFilterIndicator();
    }

    private void UpdateFilterIndicator()
    {
        var filter = ViewModel.Filter;
        var labels = FilterCategories.Select(pair =>
        {
            string name = pair.Group == FileGroup.Custom ? filter.Extensions : pair.Label;
            return filter.Include.HasFlag(pair.Group) ? "Include " + name :
                filter.Exclude.HasFlag(pair.Group) ? "Exclude " + name : null;
        }).Where(text => text is not null);
        string title = filter.Active ? string.Join(" · ", labels) : "Filter by file type";
        foreach (Control button in new Control[] { FilterButton, SearchTypeButton })
        {
            ToolTipService.SetToolTip(button, title);
            AutomationProperties.SetItemStatus(button, filter.Active ? title : "");
            if (filter.Active)
            {
                button.BorderBrush = (Brush)Application.Current.Resources["SectorAccentBrush"];
                button.BorderThickness = new Thickness(2);
            }
            else
            {
                button.ClearValue(Control.BorderBrushProperty);
                button.ClearValue(Control.BorderThicknessProperty);
            }
        }
        FilterButton.Icon = new SymbolIcon(filter.Active ? Symbol.Accept : Symbol.Filter);
        SearchTypeButton.Content = new SymbolIcon(filter.Active ? Symbol.Accept : Symbol.Filter);
    }

    private Flyout FilterFlyout()
    {
        var content = new StackPanel { Spacing = 8, Width = 338 };
        var flyout = new Flyout { Content = content };
        Action? save = null;
        flyout.Opening += (_, _) =>
        {
            content.Children.Clear();
            save = BuildFilterEditor(content, ViewModel.Location);
        };
        flyout.Closed += (_, _) =>
        {
            save?.Invoke();
            save = null;
            content.Children.Clear();
        };
        return flyout;
    }

    // Build only while open. Changes affect this pane immediately. Save at most
    // once on dismissal, including when the last rule was cleared.
    private Action BuildFilterEditor(StackPanel content, string folder)
    {
        var applied = ViewModel.Filter;
        bool canSave = ViewModel.IsFileSystem && Path.IsPathFullyQualified(folder);
        bool saved = canSave && options.FilterFor(folder).Active;
        var remember = new CheckBox { Content = "Remember filters for this folder", IsChecked = saved };
        var clear = new Button { Content = "Clear filters", Padding = new Thickness(10, 4, 10, 4) };
        var heading = new Grid();
        heading.Children.Add(new TextBlock { Text = "View filters", FontSize = 18,
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center });
        clear.HorizontalAlignment = HorizontalAlignment.Right;
        heading.Children.Add(clear);
        content.Children.Add(heading);
        content.Children.Add(new TextBlock { Text = "Include any selected type. Exclude takes priority.",
            FontSize = 13, TextWrapping = TextWrapping.Wrap });
        var rows = new StackPanel { Spacing = 3 };
        var extensions = new TextBox { PlaceholderText = "Extensions, e.g. .jpg, .webp", MaxLength = 256,
            Text = applied.Extensions, IsSpellCheckEnabled = false, IsTextPredictionEnabled = false };
        AutomationProperties.SetName(extensions, "Custom file extensions");
        var error = new TextBlock { TextWrapping = TextWrapping.Wrap, Visibility = Visibility.Collapsed };
        var buttons = new List<(FileGroup Group, int State, ToggleButton Button)>();
        bool changed = false, updating = false;
        var include = applied.Include;
        var exclude = applied.Exclude;
        foreach (var (group, label) in FilterCategories)
        {
            var row = new Grid();
            row.Children.Add(new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center, FontSize = 13 });
            var choices = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 2,
                HorizontalAlignment = HorizontalAlignment.Right };
            foreach (var (mode, text) in new[] { (0, "All"), (1, "Include"), (2, "Exclude") })
            {
                var button = new ToggleButton { Content = text, Width = mode == 0 ? 44 : 76,
                    FontSize = 13, MinWidth = 0, Padding = new Thickness(4, 3, 4, 3) };
                AutomationProperties.SetName(button, text + " " + label);
                button.Click += (_, _) =>
                {
                    include = mode == 1 ? include | group : include & ~group;
                    exclude = mode == 2 ? exclude | group : exclude & ~group;
                    Apply();
                    if (group == FileGroup.Custom && mode != 0 && extensions.Text.Length == 0)
                        extensions.Focus(FocusState.Programmatic);
                };
                buttons.Add((group, mode, button));
                choices.Children.Add(button);
            }
            row.Children.Add(choices);
            rows.Children.Add(row);
        }
        rows.Children.Add(extensions);
        rows.Children.Add(error);
        content.Children.Add(new ScrollViewer { Content = rows,
            MaxHeight = Math.Clamp((XamlRoot?.Size.Height ?? 600) - 180, 100, 408),
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollMode = ScrollMode.Disabled });
        content.Children.Add(remember);
        clear.Click += (_, _) =>
        {
            include = exclude = FileGroup.None;
            updating = true;
            extensions.Text = "";
            updating = false;
            remember.IsChecked = false;
            Apply();
        };
        extensions.TextChanged += (_, _) =>
        {
            if (updating) return;
            if (string.IsNullOrWhiteSpace(extensions.Text))
            {
                include &= ~FileGroup.Custom;
                exclude &= ~FileGroup.Custom;
            }
            else if (!exclude.HasFlag(FileGroup.Custom)) include |= FileGroup.Custom;
            Apply();
        };
        Sync();
        return () =>
        {
            if (!canSave || (!changed && saved == (remember.IsChecked == true))) return;
            if (saved || remember.IsChecked == true)
                SaveViewFilter?.Invoke(folder, remember.IsChecked == true ? applied : ViewFilter.All);
        };

        void Sync()
        {
            foreach (var (group, mode, button) in buttons)
                button.IsChecked = mode == (include.HasFlag(group) ? 1 : exclude.HasFlag(group) ? 2 : 0);
            clear.IsEnabled = (include | exclude) != 0 || (saved && remember.IsChecked == true) || extensions.Text.Length > 0;
            remember.IsEnabled = canSave && (applied.Active || saved);
        }

        void Apply()
        {
            if (ViewModel.Location != folder) return;
            try
            {
                var next = new ViewFilter(include, exclude, extensions.Text).Normalize();
                error.Visibility = Visibility.Collapsed;
                if (next != applied)
                {
                    ViewModel.SetFilter(next);
                    applied = next;
                    changed = true;
                }
            }
            catch (ArgumentException ex)
            {
                error.Text = ex.Message;
                error.Visibility = Visibility.Visible;
            }
            Sync();
        }
    }
}
