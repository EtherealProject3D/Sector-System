using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using SectorSystem.Models;

namespace SectorSystem.Views;

public sealed class DetailsGrid : Grid
{
    private BrowserPane? pane;
    private (FrameworkElement Element, DetailsColumn Column)[]? cells;

    public DetailsGrid()
    {
        foreach (var _ in Enum.GetValues<DetailsColumn>()) ColumnDefinitions.Add(new());
        Loaded += (_, _) =>
        {
            if (pane is not null) return;
            // Capture the declared column IDs before applying the user’s display order.
            cells ??= Children.OfType<FrameworkElement>().Select(element => (element, (DetailsColumn)GetColumn(element))).ToArray();
            for (DependencyObject? element = this; element != null; element = VisualTreeHelper.GetParent(element))
            {
                if (element is not BrowserPane browser) continue;
                pane = browser;
                pane.DetailsLayoutChanged += UpdateLayoutColumns;
                UpdateLayoutColumns();
                break;
            }
        };
        Unloaded += (_, _) =>
        {
            if (pane != null) pane.DetailsLayoutChanged -= UpdateLayoutColumns;
            pane = null;
        };
    }

    private void UpdateLayoutColumns()
    {
        if (pane is null || cells is null) return;
        var order = pane.DetailsColumnOrder;
        for (int slot = 0; slot < order.Length; slot++)
        {
            var column = order[slot];
            ColumnDefinitions[slot].Width = new GridLength(
                pane.IsDetailsColumnVisible(column) ? pane.DetailsWidth(column) : 0);
        }

        foreach (var (element, column) in cells)
        {
            var slot = Array.IndexOf(order, column);
            if (GetColumn(element) != slot) SetColumn(element, slot);
            var visibility = pane.IsDetailsColumnVisible(column) ? Visibility.Visible : Visibility.Collapsed;
            if (element.Visibility != visibility) element.Visibility = visibility;
        }
    }
}
