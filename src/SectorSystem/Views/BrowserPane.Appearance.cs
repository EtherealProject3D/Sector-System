using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using SectorSystem.Models;

namespace SectorSystem.Views;

public sealed partial class BrowserPane
{
    private bool roundedSelection = true;
    private bool alternateDetailsRows;

    private void InitializeItemAppearance()
    {
        ItemChrome.Track(ItemsList, () => roundedSelection, ShadeDetailsRow);
        ItemChrome.Track(IconGrid, () => roundedSelection);
        ItemChrome.Track(DriveGrid, () => roundedSelection);
        ItemChrome.Track(ClassicDriveList, () => roundedSelection);
        ItemChrome.Track(SearchResultList, () => roundedSelection);
        ItemChrome.Track(SearchResultGrid, () => roundedSelection);
        SearchResultGrid.ContainerContentChanging += UpdateItemAccessibility;
        ItemsList.ContainerContentChanging += UpdateItemAccessibility;
        IconGrid.ContainerContentChanging += UpdateItemAccessibility;
        SearchResultList.ContainerContentChanging += UpdateItemAccessibility;
        ItemsList.SelectionChanged += (_, changes) =>
        {
            if (updatingMarqueeSelection || !alternateDetailsRows || ViewModel.View != ItemView.Details) return;
            if (changes.AddedItems.Count + changes.RemovedItems.Count > 8)
            {
                UpdateDetailsSelectionShading();
                return;
            }
            foreach (var item in changes.AddedItems.Concat(changes.RemovedItems))
                if (ItemsList.ContainerFromItem(item) is SelectorItem row) ShadeDetailsRow(row);
        };
    }

    private void UpdateItemAccessibility(ListViewBase sender, ContainerContentChangingEventArgs args)
    {
        // Publish metadata once per realized row. The visual cells remain available
        // in the raw tree without multiplying the controls a client must inspect.
        var entry = args.InRecycleQueue ? null : args.Item as FileEntry;
        var search = sender == SearchResultList || sender == SearchResultGrid;
        AutomationProperties.SetFullDescription(args.ItemContainer, entry?.DescribeItem(search) ?? "");
        AutomationProperties.SetItemStatus(args.ItemContainer, entry?.IsHidden == true ? "Hidden" : "");
    }

    private void UpdateDetailsSelectionShading()
    {
        if (!alternateDetailsRows || ViewModel.View != ItemView.Details || ItemsList.ItemsPanelRoot is not Panel panel)
            return;

        foreach (var item in panel.Children.OfType<SelectorItem>()) ShadeDetailsRow(item);
    }

    internal void RefreshTypeDescriptions()
    {
        if (!IsLoaded) return;
        foreach (var list in new ListViewBase[] { ItemsList, IconGrid, SearchResultList, SearchResultGrid })
        {
            if (list.ItemsPanelRoot is not Panel panel) continue;
            bool search = list == SearchResultList || list == SearchResultGrid;
            foreach (var row in panel.Children.OfType<SelectorItem>())
                if (row.Content is FileEntry entry)
                    AutomationProperties.SetFullDescription(row, entry.DescribeItem(search));
        }
        if (options.ShowPreviewPane || options.ShowMetadataPane) UpdateInspector();
    }

    internal void SetItemAppearance(AppearanceSettings appearance)
    {
        ViewModel.PhotoThumbnails = appearance.PhotoThumbnails;
        if (roundedSelection == appearance.RoundedSelection && alternateDetailsRows == appearance.AlternateDetailsRows) return;

        roundedSelection = appearance.RoundedSelection;
        alternateDetailsRows = appearance.AlternateDetailsRows;
        ItemChrome.Refresh(ItemsList, roundedSelection, ShadeDetailsRow);
        ItemChrome.Refresh(IconGrid, roundedSelection);
        ItemChrome.Refresh(DriveGrid, roundedSelection);
        ItemChrome.Refresh(ClassicDriveList, roundedSelection);
        ItemChrome.Refresh(SearchResultList, roundedSelection);
        ItemChrome.Refresh(SearchResultGrid, roundedSelection);
    }

    internal async Task VerifyItemAppearanceAsync()
    {
        ViewModel.View = ItemView.MediumIcons;
        if (!StepIcons(1) || ViewModel.View != ItemView.LargeIcons)
            throw new InvalidOperationException("Wheel sizing did not advance to Large icons.");
        SetIconStep(ViewMetrics.DefaultIconStep);
        IconGrid.ScrollIntoView(ViewModel.Entries[0]);
        await Task.Delay(120);
        UpdateLayout();
        var first = IconGrid.ContainerFromIndex(0);
        if (ViewModel.View != ItemView.MediumIcons || first is null ||
            !Find<TextBlock>(first).Any(label =>
                Equals(ToolTipService.GetToolTip(label), ViewModel.Entries[0].Name)))
            throw new InvalidOperationException("Icon sizing did not reset or the full filename tooltip is missing.");

        var originalDensity = options.Density;
        try
        {
            foreach (var density in Enum.GetValues<InterfaceDensity>())
            {
                options.Density = density;
                RefreshOptions();
                foreach (var mode in new[] { ItemView.MediumIcons, ItemView.LargeIcons })
                {
                    ViewModel.View = mode;
                    IconGrid.ScrollIntoView(ViewModel.Entries[0]);
                    var (firstIcon, firstLabel) = await WaitForIconTileAsync(0, density, mode);
                    var (nextIcon, nextLabel) = await WaitForIconTileAsync(1, density, mode);
                    double iconDelta = firstIcon.TransformToVisual(IconGrid).TransformPoint(default).Y -
                        nextIcon.TransformToVisual(IconGrid).TransformPoint(default).Y;
                    double labelDelta = firstLabel.TransformToVisual(IconGrid).TransformPoint(default).Y -
                        nextLabel.TransformToVisual(IconGrid).TransformPoint(default).Y;
                    if (Math.Abs(iconDelta) > 0.5 || Math.Abs(labelDelta) > 0.5 ||
                        firstLabel.TextWrapping != TextWrapping.WrapWholeWords || firstLabel.MaxLines != 2 ||
                        firstLabel.TextTrimming != TextTrimming.CharacterEllipsis)
                        throw new InvalidOperationException($"Icon frames or filename lines are misaligned in {density} {mode}.");
                }
            }
        }
        finally
        {
            options.Density = originalDensity;
            RefreshOptions();
        }

        ViewModel.View = ItemView.Details;
        ItemsList.ScrollIntoView(ViewModel.Entries[1]);
        await Task.Delay(120);
        UpdateLayout();
        var even = ItemsList.ContainerFromIndex(0) as SelectorItem;
        var odd = ItemsList.ContainerFromIndex(1) as SelectorItem;
        if (even?.ContentTemplateRoot is not DetailsGrid evenRow || odd?.ContentTemplateRoot is not DetailsGrid oddRow)
            throw new InvalidOperationException("Could not realize the first two Details rows.");
        var presenter = Find<ListViewItemPresenter>(odd).First();
        if (presenter.CornerRadius.TopLeft != 6)
            throw new InvalidOperationException("Rounded selection was not applied when the row appeared.");
        SetItemAppearance(new AppearanceSettings { RoundedSelection = false, AlternateDetailsRows = true });
        if (presenter.CornerRadius.TopLeft != 0 || evenRow.Background is not null || oddRow.Background is null)
            throw new InvalidOperationException("Square selection or alternating Details rows did not apply.");
        odd.IsSelected = true;
        if (oddRow.Background is not null)
            throw new InvalidOperationException("A selected row must use the selection background.");
        odd.IsSelected = false;
        SetItemAppearance(new AppearanceSettings());
    }

    internal async Task VerifyHiddenItemAppearanceAsync()
    {
        var original = ViewModel.Location;
        var originalView = ViewModel.View;
        var originalTheme = RequestedTheme;
        var fixture = Directory.CreateTempSubdirectory("Sector-Hidden-");
        var hiddenFolder = fixture.CreateSubdirectory("Sample hidden folder");
        var hiddenFile = Path.Combine(fixture.FullName, "Sample hidden photo.png");
        try
        {
            fixture.CreateSubdirectory("Sample ordinary folder");
            File.WriteAllText(Path.Combine(fixture.FullName, "Sample ordinary file.txt"), "");
            File.Copy(Path.Combine(AppContext.BaseDirectory, "Assets", "SectorFolder.png"), hiddenFile);
            File.SetAttributes(hiddenFile, File.GetAttributes(hiddenFile) | FileAttributes.Hidden);
            hiddenFolder.Attributes |= FileAttributes.Hidden;
            await ViewModel.NavigateAsync(fixture.FullName);
            if (ViewModel.Entries.Count != 2 || ViewModel.Entries.Any(entry => entry.IsHidden))
                throw new InvalidOperationException("Hidden items appeared while the visibility option was off.");

            ViewModel.SetItemVisibility(true, false);
            if (ViewModel.Entries.Count != 4 || ViewModel.Entries.Count(entry => entry.IsHidden) != 2)
                throw new InvalidOperationException("The visibility option did not reveal the hidden file and folder.");

            foreach (var theme in new[] { ElementTheme.Light, ElementTheme.Dark })
            {
                RequestedTheme = theme;
                foreach (var view in Enum.GetValues<ItemView>())
                {
                    ViewModel.View = view;
                    var list = ViewModel.IsPhotoView ? (ListViewBase)IconGrid : ItemsList;
                    foreach (var entry in ViewModel.Entries)
                        await VerifyHiddenItemAsync(list, entry, $"{theme} {view}");
                }

                await ViewModel.SearchAsync("sample");
                try
                {
                    if (ViewModel.SearchResults.Count != 4)
                        throw new InvalidOperationException("Search did not return the four hidden-item fixtures.");
                    foreach (var entry in ViewModel.SearchResults)
                        await VerifyHiddenItemAsync(SearchResultsView, entry, $"{theme} search");
                }
                finally { ViewModel.ExitSearch(); }
            }
        }
        finally
        {
            RequestedTheme = originalTheme;
            ViewModel.SetItemVisibility(false, false);
            ViewModel.View = originalView;
            if (original.Length > 0) await ViewModel.NavigateAsync(original);
            fixture.Delete(recursive: true);
        }
    }

    private async Task VerifyHiddenItemAsync(ListViewBase list, FileEntry entry, string surface)
    {
        list.ScrollIntoView(entry);
        var deadline = DateTime.UtcNow.AddSeconds(2);
        var expectedOpacity = entry.IsHidden ? 0.55 : 1.0;
        var expectedStatus = entry.IsHidden ? "Hidden" : "";
        do
        {
            await Task.Delay(30);
            UpdateLayout();
            if (list.ContainerFromItem(entry) is SelectorItem container &&
                Find<ShellIcon>(container).FirstOrDefault(icon => icon.Path == entry.FullPath) is { } icon &&
                Find<TextBlock>(container).FirstOrDefault(label => label.Text == entry.Name) is { } label &&
                Math.Abs(icon.Opacity - expectedOpacity) < 0.001 && label.Opacity == 1 &&
                AutomationProperties.GetItemStatus(container) == expectedStatus &&
                AutomationProperties.GetFullDescription(container) == entry.DescribeItem(list == SearchResultList || list == SearchResultGrid))
            {
                if (entry.IsHidden)
                {
                    container.IsSelected = true;
                    if (!container.IsSelected || Math.Abs(icon.Opacity - expectedOpacity) >= 0.001 || label.Opacity != 1)
                        throw new InvalidOperationException($"Selected hidden item appearance changed in {surface}.");
                    container.IsSelected = false;
                }
                return;
            }
        }
        while (DateTime.UtcNow < deadline);

        throw new InvalidOperationException($"Hidden item icon, filename or automation status is incorrect for {entry.Name} in {surface}.");
    }

    private async Task<(ShellIcon Icon, TextBlock Label)> WaitForIconTileAsync(int index, InterfaceDensity density, ItemView view)
    {
        var entry = ViewModel.Entries[index];
        var deadline = DateTime.UtcNow.AddSeconds(2);
        do
        {
            await Task.Delay(40);
            IconGrid.UpdateLayout();
            if (IconGrid.ContainerFromIndex(index) is DependencyObject tile &&
                Find<ShellIcon>(tile).FirstOrDefault() is { } icon &&
                Find<TextBlock>(tile).FirstOrDefault(label => label.Text == entry.Name) is { } label)
                return (icon, label);
        }
        while (DateTime.UtcNow < deadline);

        throw new InvalidOperationException($"Icon tile {index} did not bind to its entry in {density} {view}.");
    }

    private void ShadeDetailsRow(SelectorItem container)
    {
        if (container.ContentTemplateRoot is not DetailsGrid row) return;
        int index = ItemsList.IndexFromContainer(container);
        bool shade = alternateDetailsRows && ViewModel.View == ItemView.Details && index >= 0 &&
            index % 2 == 1 && !container.IsSelected;
        row.Background = shade ? (Brush)Application.Current.Resources["SectorAlternateRowBrush"] : null;
    }
}
