using Microsoft.UI.Xaml;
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
        ItemsList.SelectionChanged += (_, _) =>
        {
            if (!updatingMarqueeSelection) UpdateDetailsSelectionShading();
        };
    }

    private void UpdateDetailsSelectionShading()
    {
        if (!alternateDetailsRows || ViewModel.View != ItemView.Details || ItemsList.ItemsPanelRoot is not Panel panel)
            return;

        foreach (var item in panel.Children.OfType<SelectorItem>()) ShadeDetailsRow(item);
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
