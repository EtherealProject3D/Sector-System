using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace SectorSystem.Views;

public sealed class FolderCommandBar : CommandBar
{
    public FolderCommandBar() => DefaultStyleKey = typeof(CommandBar);

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        // Keep the bar at pane width so the native overflow layout still has room to measure.
        if (GetTemplateChild("PrimaryItemsControl") is FrameworkElement primary)
            primary.HorizontalAlignment = HorizontalAlignment.Left;
    }
}
