using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using SectorSystem.Models;
using SectorSystem.Services;

namespace SectorSystem.Views;

public sealed partial class BrowserPane
{
    private AppSettings options = new();
    public event Action? OptionsChanged;
    internal event Action? WidthsChanged;
    internal double[] Widths => options.DetailsWidths;
    private readonly ToggleMenuFlyoutItem compact = new() { Text = "Compact spacing" };

    internal void ConfigureOptions(AppSettings settings)
    {
        options = settings;
        RefreshOptions();
    }

    internal void RefreshOptions()
    {
        compact.IsChecked = options.CompactSpacing;
        ItemsList.ItemContainerStyle = new Style(typeof(ListViewItem))
        {
            Setters =
            {
                new Setter(MinHeightProperty, options.CompactSpacing ? 28d : 40d),
                new Setter(Control.PaddingProperty, new Thickness(0)),
                new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch)
            }
        };
        WidthsChanged?.Invoke();
        SizeIconPanel();
    }

    internal async Task VerifyDetailsLayoutAsync()
    {
        ItemsList.ScrollIntoView(ViewModel.Entries[0]);
        await Task.Delay(150);
        ItemsList.UpdateLayout();
        var header = (DetailsGrid)ItemsList.Header;
        var container = ItemsList.ContainerFromIndex(0) as ListViewItem;
        var row = container == null ? null : Find<DetailsGrid>(container).FirstOrDefault();
        if (row == null) throw new InvalidOperationException($"Missing first Details row in {ItemsList.ActualWidth} x {ItemsList.ActualHeight} viewport.");
        double previous = Widths[0];
        try
        {
            Widths[0] = previous == 420 ? 380 : 420;
            WidthsChanged?.Invoke();
            await Task.Delay(80);
            ItemsList.UpdateLayout();
            if (Math.Abs(header.ColumnDefinitions[0].ActualWidth - Widths[0]) > 1 ||
                Math.Abs(row.ColumnDefinitions[0].ActualWidth - Widths[0]) > 1)
                throw new InvalidOperationException($"Expected {Widths[0]}, header {header.ColumnDefinitions[0].ActualWidth}, first row {row.ColumnDefinitions[0].ActualWidth}.");
        }
        finally { Widths[0] = previous; WidthsChanged?.Invoke(); }
    }

    private void BuildDetailsHeader()
    {
        var header = new DetailsGrid { Margin = new Thickness(0,0,0,3), HorizontalAlignment=HorizontalAlignment.Left };
        string[] labels = ["Name", "Date modified", "Type", "Size"];
        string[] keys = ["Name", "Modified", "Kind", "Bytes"];
        for (int i = 0; i < 4; i++)
        {
            int column = i;
            var button = new Button
            {
                Content = labels[i] + (sort == keys[i] ? (descending ? " ↓" : " ↑") : ""),
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = i == 3 ? HorizontalAlignment.Right : HorizontalAlignment.Left,
                Padding = new Thickness(i == 0 ? 36 : 8, 2, 10, 2),
                Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent),
                BorderThickness = new Thickness(0)
            };
            button.Click += (_, _) =>
            {
                descending = sort == keys[column] && !descending;
                sort = keys[column];
                ViewModel.SortEntries(sort, descending);
                BuildDetailsHeader();
            };
            Grid.SetColumn(button, i);
            header.Children.Add(button);
            var grip = new Thumb { Width = 8, HorizontalAlignment = HorizontalAlignment.Right };
            ToolTipService.SetToolTip(grip, "Drag to resize or double-click to fit");
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(grip, "Resize " + labels[i]);
            grip.DragDelta += (_, args) =>
            {
                Widths[column] = Math.Clamp(Widths[column] + args.HorizontalChange, 64, 2048);
                WidthsChanged?.Invoke();
            };
            grip.DragCompleted += (_, _) => OptionsChanged?.Invoke();
            grip.AddHandler(UIElement.DoubleTappedEvent, new Microsoft.UI.Xaml.Input.DoubleTappedEventHandler((_,args) =>
            {
                var measure = new TextBlock { FontSize = button.FontSize };
                double largest = 0;
                var values = ViewModel.Entries.Select(entry => column switch
                {
                    0 => entry.Name, 1 => entry.ModifiedText, 2 => entry.Kind, _ => entry.SizeText
                }).Append(labels[column] + " ↓").Distinct();
                foreach (string value in values)
                {
                    measure.Text = value;
                    measure.Measure(new Windows.Foundation.Size(double.PositiveInfinity, double.PositiveInfinity));
                    largest = Math.Max(largest, measure.DesiredSize.Width);
                }
                Widths[column] = Math.Clamp(Math.Ceiling(largest) + (column == 0 ? 52 : 24), 64, 2048);
                WidthsChanged?.Invoke();
                OptionsChanged?.Invoke();
                args.Handled = true;
            }), true);
            Grid.SetColumn(grip, i);
            header.Children.Add(grip);
        }
        ItemsList.Header = header;
    }

    private async void NewFolder_Click(object sender, RoutedEventArgs e) => await NewFolderAsync();

    public async Task NewFolderAsync()
    {
        if (ViewModel.IsThisPc || !ViewModel.CanRefresh || XamlRoot == null) return;
        string parent = ViewModel.Location;
        var name = new TextBox { Header = "Folder name", Text = "New folder" };
        var error = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var panel = new StackPanel { Spacing = 8 };
        panel.Children.Add(name);
        panel.Children.Add(error);
        var dialog = new ContentDialog { Title = "New folder", Content = panel, XamlRoot = XamlRoot,
            PrimaryButtonText = "Create", CloseButtonText = "Cancel", DefaultButton = ContentDialogButton.Primary };
        DialogAccent.Apply(dialog);
        DialogAccent.Apply(name);
        dialog.Opened += (_, _) => { name.Focus(FocusState.Programmatic); name.SelectAll(); };
        string? created = null;
        dialog.PrimaryButtonClick += (_, args) =>
        {
            try { created = ItemOperations.CreateFolder(parent, name.Text); }
            catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException)
            { error.Text = ex.Message; args.Cancel = true; }
        };
        modal?.Invoke(true);
        try { await dialog.ShowAsync(); }
        finally { modal?.Invoke(false); }
        if (created == null || ViewModel.Location != parent) return;
        await ViewModel.RefreshAsync();
        var entry = ViewModel.Entries.FirstOrDefault(item => item.FullPath.Equals(created, StringComparison.OrdinalIgnoreCase));
        if (entry == null) return;
        ListViewBase list = ViewModel.IsPhotoView ? IconGrid : ItemsList;
        list.SelectedItem = entry;
        list.ScrollIntoView(entry);
    }
}
