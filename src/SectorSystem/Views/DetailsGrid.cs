using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace SectorSystem.Views;

public sealed class DetailsGrid : Grid
{
    private BrowserPane? pane;

    public DetailsGrid()
    {
        for (int i = 0; i < 4; i++) ColumnDefinitions.Add(new());
        Loaded += (_, _) =>
        {
            for (DependencyObject? element = this; element != null; element = VisualTreeHelper.GetParent(element))
            {
                if (element is not BrowserPane browser) continue;
                pane = browser;
                pane.WidthsChanged += UpdateWidths;
                UpdateWidths();
                break;
            }
        };
        Unloaded += (_, _) =>
        {
            if (pane != null) pane.WidthsChanged -= UpdateWidths;
            pane = null;
        };
    }

    private void UpdateWidths()
    {
        if (pane == null) return;
        for (int i = 0; i < 4; i++)
            ColumnDefinitions[i].Width = new GridLength(pane.Widths[i]);
    }
}
