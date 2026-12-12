using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using SectorSystem.Models;
using SectorSystem.Services;
using Windows.ApplicationModel.DataTransfer;

namespace SectorSystem.Views;

public sealed partial class BrowserPane
{
    private AppSettings options = new();
    private InterfaceDensity? appliedDensity;
    private Style? detailsRowStyle;
    private Style? contentRowStyle;
    private DensityMetrics Spacing => DensityMetrics.For(options.Density);
    public event Action? OptionsChanged;
    internal event Action? DetailsLayoutChanged;
    internal DetailsColumn[] DetailsColumnOrder => options.DetailsColumnOrder;
    internal double DetailsWidth(DetailsColumn column) => options.DetailsWidths[(int)column];
    internal bool IsDetailsColumnVisible(DetailsColumn column) => options.IsDetailsColumnVisible(column);

    internal void ConfigureOptions(AppSettings settings)
    {
        options = settings;
        RefreshOptions();
    }

    internal void RefreshOptions()
    {
        UpdateDriveLayout();
        ApplyCommandVisibility();
        var bindings = options.KeyboardShortcuts;
        ToolTipService.SetToolTip(BackButton, BrowserShortcuts.Caption(bindings, "Back"));
        ToolTipService.SetToolTip(ForwardButton, BrowserShortcuts.Caption(bindings, "Forward"));
        ToolTipService.SetToolTip(ParentButton, BrowserShortcuts.Caption(bindings, "Parent"));
        ToolTipService.SetToolTip(RefreshButton, BrowserShortcuts.Caption(bindings, "Refresh"));
        ToolTipService.SetToolTip(EditAddressSpace, BrowserShortcuts.Caption(bindings, "Address"));
        ToolTipService.SetToolTip(SearchToggle, BrowserShortcuts.Caption(bindings, "Search", "Search this folder"));
        ToolTipService.SetToolTip(CreateFolderButton, BrowserShortcuts.Caption(bindings, "NewFolder"));
        ToolTipService.SetToolTip(UndoTransferButton, BrowserShortcuts.Caption(bindings, "UndoTransfer"));
        ToolTipService.SetToolTip(RedoTransferButton, BrowserShortcuts.Caption(bindings, "RedoTransfer"));
        UpdateInspector();
        if (appliedDensity != options.Density)
        {
            appliedDensity = options.Density;
            var spacing = Spacing;
            detailsRowStyle = RowStyle(spacing.RowHeight, HorizontalAlignment.Left);
            contentRowStyle = RowStyle(spacing.RowHeight, HorizontalAlignment.Stretch);
            ApplyRowStyle();
            ApplySearchView();

            NavigationToolbar.MinHeight = spacing.NavigationHeight;
            NavigationToolbar.Padding = new Thickness(0, 0, 0, spacing.NavigationBottomPadding);
            AddressField.MinHeight = spacing.AddressHeight;
            foreach (var button in NavigationButtons.Children.OfType<Button>())
            {
                button.Width = button.Height = button.MinHeight = spacing.NavigationButtonSize;
                button.Padding = new Thickness((spacing.NavigationButtonSize - 20) / 2);
            }
            CommandToolbar.MinHeight = DriveViewButton.MinHeight = spacing.CommandHeight;
            foreach (var command in FileCommands.PrimaryCommands.OfType<AppBarButton>())
                command.MinHeight = spacing.CommandHeight;

            if (ViewModel.View == ItemView.Content)
            {
                appliedView = null;
                ApplyView();
            }
        }
        DetailsLayoutChanged?.Invoke();
        SizeIconPanel();
        SizeIconPanel(SearchResultGrid, searchView);
    }

    private static Style RowStyle(double height, HorizontalAlignment alignment) => new(typeof(ListViewItem))
    {
        Setters =
        {
            new Setter(MinHeightProperty, height),
            new Setter(MarginProperty, new Thickness(0, 0, 16, 0)),
            new Setter(HorizontalAlignmentProperty, alignment),
            new Setter(Control.PaddingProperty, new Thickness(0)),
            new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch),
            new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center)
        }
    };

    private void ApplyRowStyle()
    {
        // Keep the unused space after the Details columns available for background gestures.
        var style = ViewModel.View == ItemView.Content ? contentRowStyle : detailsRowStyle;
        if (style is not null && !ReferenceEquals(ItemsList.ItemContainerStyle, style))
            ItemsList.ItemContainerStyle = style;
    }

    private ListViewBase DriveList => options.ClassicDriveLayout ? ClassicDriveList : DriveGrid;

    private void UpdateDriveLayout()
    {
        bool showDrives = ViewModel.IsThisPc;
        var visible = DriveList;
        ListViewBase hidden = ReferenceEquals(visible, DriveGrid) ? ClassicDriveList : DriveGrid;
        if (showDrives && hidden.Visibility == Visibility.Visible)
        {
            var selection = hidden.SelectedItem;
            hidden.SelectedItem = null;
            visible.SelectedItem = selection;
        }
        hidden.Visibility = Visibility.Collapsed;
        visible.Visibility = showDrives ? Visibility.Visible : Visibility.Collapsed;
        if (showDrives) UpdateFileControls();
    }

    internal async Task VerifyDriveLayoutsAsync()
    {
        var view = new MenuFlyout();
        PopulateViewChoices(view.Items);
        var choices = view.Items.OfType<MenuFlyoutSubItem>().Single(item => item.Text == "Drive layout");
        if (choices.Items[0] is not RadioMenuFlyoutItem { IsChecked: true } ||
            choices.Items.Count != 2 || view.Items.OfType<MenuFlyoutSubItem>().Count() != 2 ||
            view.Items.OfType<ToggleMenuFlyoutItem>().Count() != 2 ||
            ViewModel.Entries.Count == 0 || ViewModel.Entries.Any(entry => !entry.IsDrive))
            throw new InvalidOperationException("This PC must default to cards and offer two drives-only layouts.");

        var originalWidth = MaxWidth;
        var selectedDrive = ViewModel.Entries[0];
        DriveGrid.SelectedItem = selectedDrive;
        try
        {
            MaxWidth = 260;
            options.ClassicDriveLayout = true;
            RefreshOptions();
            ClassicDriveList.ScrollIntoView(selectedDrive);
            await Task.Delay(120);
            UpdateLayout();

            var row = ClassicDriveList.ContainerFromIndex(0);
            if (DriveGrid.Visibility != Visibility.Collapsed || ClassicDriveList.Visibility != Visibility.Visible ||
                ClassicDriveList.Items.Count != ViewModel.Entries.Count || !ReferenceEquals(ClassicDriveList.SelectedItem, selectedDrive) ||
                row is null || !Find<TextBlock>(row).Any(text => text.Text == selectedDrive.Name && text.TextWrapping == TextWrapping.Wrap) ||
                !Find<TextBlock>(row).Any(text => text.Text == selectedDrive.Detail && text.TextWrapping == TextWrapping.Wrap) ||
                !Find<ProgressBar>(row).Any(bar => bar.ActualHeight >= 8 && bar.ActualWidth > 0))
                throw new InvalidOperationException("Classic This PC did not render a selected drive, wrapped labels, and capacity at narrow width.");
        }
        finally
        {
            options.ClassicDriveLayout = false;
            MaxWidth = originalWidth;
            RefreshOptions();
        }

        if (DriveGrid.Visibility != Visibility.Visible || ClassicDriveList.Visibility != Visibility.Collapsed ||
            !ReferenceEquals(DriveGrid.SelectedItem, selectedDrive))
            throw new InvalidOperationException("Switching back to cards did not retain the selected drive.");
    }

    internal async Task VerifyDetailsLayoutAsync()
    {
        ItemsList.ScrollIntoView(ViewModel.Entries[0]);
        await Task.Delay(150);
        ItemsList.UpdateLayout();
        var header = (DetailsGrid)ItemsList.Header;
        var container = ItemsList.ContainerFromIndex(0) as ListViewItem;
        var row = container is null ? null : Find<DetailsGrid>(container).FirstOrDefault();
        if (row is null) throw new InvalidOperationException("Missing first rendered Details row.");
        var name = header.Children.OfType<Button>().Single(button => Equals(button.Tag, DetailsColumn.Name));
        var size = header.Children.OfType<Button>().Single(button => Equals(button.Tag, DetailsColumn.Bytes));
        var modified = header.Children.OfType<Button>().Single(button => Equals(button.Tag, DetailsColumn.Modified));
        var sizeText = row.Children.OfType<TextBlock>().Single(text => Grid.GetColumn(text) == Grid.GetColumn(size));
        var order = DetailsColumnOrder;
        var hidden = options.HiddenDetailsColumns;
        double previous = DetailsWidth(DetailsColumn.Name);
        double previousSize = DetailsWidth(DetailsColumn.Bytes);
        try
        {
            SetDetailsWidth(DetailsColumn.Name, previous == 420 ? 380 : 420);
            SetDetailsWidth(DetailsColumn.Bytes, 800);
            FitDetailsColumn(DetailsColumn.Bytes, size.FontSize);
            if (DetailsWidth(DetailsColumn.Bytes) >= 800 || !size.CanDrag || !size.AllowDrop)
                throw new InvalidOperationException("Details headers must allow fit, drag and drop.");
            MoveDetailsColumn(DetailsColumn.Name, DetailsColumn.Bytes, after: true);
            SetDetailsColumnVisibility(DetailsColumn.Modified, visible: false);
            await Task.Delay(80);
            ItemsList.UpdateLayout();
            int nameSlot = Grid.GetColumn(name);
            int sizeSlot = Grid.GetColumn(size);
            int modifiedSlot = Grid.GetColumn(modified);
            double expected = DetailsWidth(DetailsColumn.Name);
            if (nameSlot <= sizeSlot || Math.Abs(header.ColumnDefinitions[nameSlot].ActualWidth - expected) > 1 ||
                Math.Abs(row.ColumnDefinitions[nameSlot].ActualWidth - expected) > 1 ||
                Grid.GetColumn(row.Children.OfType<Grid>().Single()) != nameSlot)
                throw new InvalidOperationException("The Name header, row and width must move together.");

            if (modified.Visibility != Visibility.Collapsed || header.ColumnDefinitions[modifiedSlot].ActualWidth > 0.5 ||
                row.ColumnDefinitions[modifiedSlot].ActualWidth > 0.5 || sizeText.TextAlignment != TextAlignment.Right ||
                Grid.GetColumn(sizeText) != sizeSlot || header.Children.OfType<Thumb>().Any(grip => grip.Width < 14))
                throw new InvalidOperationException("Details visibility, numeric alignment or resize targets did not apply.");

            var menu = BuildDetailsColumnMenu(DetailsColumn.Name);
            if (menu.Items.OfType<ToggleMenuFlyoutItem>().Single(item => item.Text == "Date modified").IsChecked ||
                menu.Items.OfType<ToggleMenuFlyoutItem>().Single(item => item.Text == "Name").IsEnabled)
                throw new InvalidOperationException("Details header menu must show hidden columns and keep Name visible.");

            ApplySort(nameof(DetailsColumn.Bytes), true);
            await Task.Delay(80);
            ItemsList.UpdateLayout();
            var displayedArrow = Find<Viewbox>(size).SingleOrDefault();
            var angle = (displayedArrow?.Child.RenderTransform as RotateTransform)?.Angle;
            if (!ReferenceEquals(header, ItemsList.Header) || displayedArrow?.Visibility != Visibility.Visible || angle != 180)
                throw new InvalidOperationException($"Details sort indicator: same header={ReferenceEquals(header, ItemsList.Header)}, visibility={displayedArrow?.Visibility}, angle={angle}.");
        }
        finally
        {
            options.DetailsColumnOrder = order;
            options.HiddenDetailsColumns = hidden;
            SetDetailsWidth(DetailsColumn.Name, previous);
            SetDetailsWidth(DetailsColumn.Bytes, previousSize);
            ApplySort(nameof(DetailsColumn.Name), false);
        }
    }

    private void BuildDetailsHeader()
    {
        const string dragFormat = "SectorSystem.DetailsColumn";
        DetailsColumn? draggedColumn = null;
        var header = new DetailsGrid { Margin = new Thickness(0, 0, 0, 3), HorizontalAlignment = HorizontalAlignment.Left };
        foreach (var column in Enum.GetValues<DetailsColumn>())
        {
            var label = ColumnLabel(column);
            var button = new Button
            {
                Tag = column,
                Content = CreateDetailsHeading(column),
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
                Padding = new Thickness(column == DetailsColumn.Name ? 36 : 8, 2, 12, 2),
                Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent),
                BorderThickness = new Thickness(0),
                CanDrag = true,
                AllowDrop = true
            };
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(button, label);
            button.Click += (_, _) => ApplySort(column.ToString(), sort == column.ToString() && !descending);
            button.ContextRequested += (_, args) => OpenDetailsColumnMenu(button, column, args);
            button.DragStarting += (_, args) =>
            {
                draggedColumn = column;
                args.Data.SetData(dragFormat, label);
                args.Data.RequestedOperation = DataPackageOperation.Move;
            };
            button.DropCompleted += (_, _) => draggedColumn = null;
            button.DragOver += (_, args) =>
            {
                if (!args.DataView.Contains(dragFormat)) return;
                args.Handled = true;
                if (draggedColumn is not { } source || source == column) return;
                args.AcceptedOperation = DataPackageOperation.Move;
                args.DragUIOverride.IsContentVisible = false;
                args.DragUIOverride.Caption = args.GetPosition(button).X >= button.ActualWidth / 2
                    ? $"Move after {label}" : $"Move before {label}";
            };
            button.Drop += (_, args) =>
            {
                if (!args.DataView.Contains(dragFormat)) return;
                args.Handled = true;
                if (draggedColumn is { } source)
                    MoveDetailsColumn(source, column, args.GetPosition(button).X >= button.ActualWidth / 2);
            };
            Grid.SetColumn(button, (int)column);
            header.Children.Add(button);

            var grip = new Thumb
            {
                Width = 14,
                HorizontalAlignment = HorizontalAlignment.Right,
                Template = (ControlTemplate)Resources["DetailsResizeGrip"]
            };
            ToolTipService.SetToolTip(grip, "Drag to resize or double-click to fit");
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(grip, "Resize " + label);
            grip.ContextRequested += (_, args) => OpenDetailsColumnMenu(grip, column, args);
            grip.DragDelta += (_, args) => SetDetailsWidth(column, DetailsWidth(column) + args.HorizontalChange);
            grip.DragCompleted += (_, _) => OptionsChanged?.Invoke();
            grip.AddHandler(UIElement.DoubleTappedEvent, new DoubleTappedEventHandler((_, args) =>
            {
                FitDetailsColumn(column, button.FontSize);
                args.Handled = true;
            }), true);
            Grid.SetColumn(grip, (int)column);
            header.Children.Add(grip);
        }
        ItemsList.Header = header;
        UpdateDetailsSortIndicators();
    }

    private static string ColumnLabel(DetailsColumn column) => column switch
    {
        DetailsColumn.Modified => "Date modified",
        DetailsColumn.Kind => "Type",
        DetailsColumn.Bytes => "Size",
        _ => "Name"
    };

    private static Grid CreateDetailsHeading(DetailsColumn column)
    {
        bool right = column == DetailsColumn.Bytes;
        var label = new TextBlock
        {
            Text = ColumnLabel(column),
            VerticalAlignment = VerticalAlignment.Center,
            TextAlignment = right ? TextAlignment.Right : TextAlignment.Left,
            TextTrimming = TextTrimming.CharacterEllipsis
        };
        var arrow = new Viewbox
        {
            Width = 12,
            Height = 12,
            Margin = right ? new Thickness(0, 0, 5, 0) : new Thickness(5, 0, 0, 0),
            Visibility = Visibility.Collapsed,
            Child = new SymbolIcon(Symbol.Up)
            {
                Foreground = (Brush)Application.Current.Resources["SectorAccentBrush"],
                RenderTransformOrigin = new Windows.Foundation.Point(0.5, 0.5),
                RenderTransform = new RotateTransform()
            }
        };
        var content = new Grid();
        content.ColumnDefinitions.Add(new() { Width = right ? GridLength.Auto : new GridLength(1, GridUnitType.Star) });
        content.ColumnDefinitions.Add(new() { Width = right ? new GridLength(1, GridUnitType.Star) : GridLength.Auto });
        Grid.SetColumn(label, right ? 1 : 0);
        Grid.SetColumn(arrow, right ? 0 : 1);
        content.Children.Add(label);
        content.Children.Add(arrow);
        return content;
    }

    private void UpdateDetailsSortIndicators()
    {
        if (ItemsList.Header is not DetailsGrid header) return;
        foreach (var button in header.Children.OfType<Button>())
        {
            var column = (DetailsColumn)button.Tag;
            bool sorted = sort == column.ToString();
            var arrow = ((Grid)button.Content).Children.OfType<Viewbox>().Single();
            arrow.Visibility = sorted ? Visibility.Visible : Visibility.Collapsed;
            ((RotateTransform)arrow.Child.RenderTransform).Angle = descending ? 180 : 0;
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetItemStatus(button,
                sorted ? (descending ? "Sorted descending" : "Sorted ascending") : "");
        }
    }

    private void OpenDetailsColumnMenu(FrameworkElement target, DetailsColumn column, ContextRequestedEventArgs args)
    {
        args.Handled = true;
        ShowContextMenu(BuildDetailsColumnMenu(column), target, args);
    }

    private MenuFlyout BuildDetailsColumnMenu(DetailsColumn column)
    {
        var menu = new MenuFlyout();
        var visible = DetailsColumnOrder.Where(IsDetailsColumnVisible).ToArray();
        int index = Array.IndexOf(visible, column);
        var left = new MenuFlyoutItem { Text = "Move left", IsEnabled = index > 0 };
        var right = new MenuFlyoutItem { Text = "Move right", IsEnabled = index >= 0 && index < visible.Length - 1 };
        if (left.IsEnabled) left.Click += (_, _) => MoveDetailsColumn(column, visible[index - 1], after: false);
        if (right.IsEnabled) right.Click += (_, _) => MoveDetailsColumn(column, visible[index + 1], after: true);
        menu.Items.Add(left);
        menu.Items.Add(right);
        menu.Items.Add(new MenuFlyoutSeparator());

        foreach (var candidate in Enum.GetValues<DetailsColumn>())
        {
            var toggle = new ToggleMenuFlyoutItem
            {
                Text = ColumnLabel(candidate),
                IsChecked = IsDetailsColumnVisible(candidate),
                IsEnabled = candidate != DetailsColumn.Name
            };
            toggle.Click += (_, _) => SetDetailsColumnVisibility(candidate, toggle.IsChecked);
            menu.Items.Add(toggle);
        }
        return menu;
    }

    private void MoveDetailsColumn(DetailsColumn source, DetailsColumn target, bool after)
    {
        if (options.MoveDetailsColumn(source, target, after)) CommitDetailsLayout();
    }

    private void SetDetailsColumnVisibility(DetailsColumn column, bool visible)
    {
        if (options.SetDetailsColumnVisibility(column, visible)) CommitDetailsLayout();
    }

    private void CommitDetailsLayout()
    {
        DetailsLayoutChanged?.Invoke();
        OptionsChanged?.Invoke();
    }

    private void SetDetailsWidth(DetailsColumn column, double width)
    {
        options.DetailsWidths[(int)column] = Math.Clamp(width, 64, 2048);
        DetailsLayoutChanged?.Invoke();
    }

    private void FitDetailsColumn(DetailsColumn column, double fontSize)
    {
        var measure = new TextBlock { FontSize = fontSize };
        var values = ViewModel.Entries.Select(entry => column switch
        {
            DetailsColumn.Name => entry.Name,
            DetailsColumn.Modified => entry.ModifiedText,
            DetailsColumn.Kind => entry.Kind,
            _ => entry.SizeText
        }).Append(ColumnLabel(column)).Distinct();
        double largest = 0;
        foreach (var value in values)
        {
            measure.Text = value;
            measure.Measure(new Windows.Foundation.Size(double.PositiveInfinity, double.PositiveInfinity));
            largest = Math.Max(largest, measure.DesiredSize.Width);
        }
        double padding = column == DetailsColumn.Name ? 48 : 20;
        SetDetailsWidth(column, Math.Ceiling(largest) + padding + 17);
        OptionsChanged?.Invoke();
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
        FileCommandStatus("Folder created");
    }
}
