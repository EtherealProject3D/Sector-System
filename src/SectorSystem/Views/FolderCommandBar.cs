using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace SectorSystem.Views;

public sealed class FolderCommandBar : CommandBar
{
    public FolderCommandBar() => DefaultStyleKey = typeof(CommandBar);

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        // Use the overflow layout from the first template pass, even before its visual state is applied.
        if (GetTemplateChild("ContentControlColumnDefinition") is ColumnDefinition contentColumn)
            contentColumn.Width = GridLength.Auto;
        if (GetTemplateChild("PrimaryItemsControlColumnDefinition") is ColumnDefinition primaryColumn)
            primaryColumn.Width = new GridLength(1, GridUnitType.Star);
        if (GetTemplateChild("PrimaryItemsControl") is FrameworkElement primary)
            primary.HorizontalAlignment = HorizontalAlignment.Left;
    }

    internal bool PrimaryItemsAreAligned =>
        GetTemplateChild("PrimaryItemsControl") is FrameworkElement { HorizontalAlignment: HorizontalAlignment.Left };

    internal bool HasVisibleOverflow =>
        GetTemplateChild("MoreButton") is FrameworkElement { Visibility: Visibility.Visible, ActualWidth: > 0 };
}
