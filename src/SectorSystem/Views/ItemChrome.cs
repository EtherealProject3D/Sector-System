using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;

namespace SectorSystem.Views;

internal static class ItemChrome
{
    public static void Track(ListViewBase list, Func<bool> rounded, Action<SelectorItem>? updateRow = null)
    {
        list.ContainerContentChanging += (_, args) =>
        {
            if (args.InRecycleQueue) return;
            // Phase one runs after the presenter and the row template are assigned.
            args.RegisterUpdateCallback(1, (_, changed) =>
            {
                if (changed.InRecycleQueue || changed.ItemContainer is not SelectorItem container) return;
                Apply(container, rounded());
                updateRow?.Invoke(container);
            });
        };
    }

    public static void Refresh(ListViewBase list, bool rounded, Action<SelectorItem>? updateRow = null)
    {
        if (list.ItemsPanelRoot is not Panel panel) return;
        foreach (var item in panel.Children.OfType<SelectorItem>())
        {
            Apply(item, rounded);
            updateRow?.Invoke(item);
        }
    }

    private static void Apply(SelectorItem item, bool rounded)
    {
        if (VisualTreeHelper.GetChildrenCount(item) > 0 && VisualTreeHelper.GetChild(item, 0) is ListViewItemPresenter presenter)
            presenter.CornerRadius = new CornerRadius(rounded ? 6 : 0);
    }
}
