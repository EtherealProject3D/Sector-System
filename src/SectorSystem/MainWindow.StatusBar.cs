using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using SectorSystem.Models;
using SectorSystem.Views;

namespace SectorSystem;

public sealed partial class MainWindow
{
    private bool updatingStatusViews;

    private BrowserPane? StatusBrowser
    {
        get
        {
            if (SelectedTab is not { } tab || !paneViews.TryGetValue(tab, out var pair)) return null;
            return ReferenceEquals(tab.ActivePane, tab.Right) ? pair.Right : pair.Left;
        }
    }

    private void UpdateSelectionText()
    {
        var browser = StatusBrowser;
        var tab = SelectedTab;
        var prefix = tab?.DualPane == true ? (ReferenceEquals(tab.ActivePane, tab.Right) ? "Right  ·  " : "Left  ·  ") : "";
        string text = browser is null ? "" : prefix + browser.Summary;
        if (SelectionStatus.Text != text) SelectionStatus.Text = text;
    }

    private void UpdateSelectionStatus()
    {
        UpdateSelectionText();
        var browser = StatusBrowser;
        updatingStatusViews = true;
        try
        {
            var enabled = browser?.CanChooseFolderView == true;
            var iconStep = browser?.IconStep;
            var view = browser?.ViewModel.View;
            StatusDetailsButton.IsEnabled = StatusListButton.IsEnabled = StatusIconsButton.IsEnabled = enabled;
            StatusDetailsButton.IsChecked = enabled && view == ItemView.Details;
            StatusListButton.IsChecked = enabled && view == ItemView.List;
            StatusIconsButton.IsChecked = iconStep.HasValue;
            StatusIconSize.IsEnabled = iconStep.HasValue;
            StatusIconSize.Value = iconStep ?? ViewMetrics.DefaultIconStep;
            var label = iconStep.HasValue ? $"{ViewMetrics.IconSize(view!.Value)} px icons" : "Switch to Icons view to resize";
            AutomationProperties.SetHelpText(StatusIconSize, label);
            ToolTipService.SetToolTip(StatusIconSize, label);
        }
        finally { updatingStatusViews = false; }
    }

    private void StatusDetails_Click(object sender, RoutedEventArgs args) => ChooseStatusView(ItemView.Details);
    private void StatusList_Click(object sender, RoutedEventArgs args) => ChooseStatusView(ItemView.List);
    private void StatusIcons_Click(object sender, RoutedEventArgs args)
    {
        if (StatusBrowser?.IconStep is int step) ChooseStatusView(ViewMetrics.IconViewAt(step));
        else ChooseStatusView(ViewMetrics.IconViewAt(ViewMetrics.DefaultIconStep));
    }

    private void ChooseStatusView(ItemView view)
    {
        StatusBrowser?.ChooseView(view);
        UpdateSelectionStatus();
    }

    private void StatusIconSize_ValueChanged(object sender, RangeBaseValueChangedEventArgs args)
    {
        if (!updatingStatusViews && StatusIconSize is { IsEnabled: true })
            StatusBrowser?.SetIconStep((int)Math.Round(args.NewValue));
    }

    private void StatusLayout_SizeChanged(object sender, SizeChangedEventArgs args) =>
        ArrangeStatusLayout(args.NewSize.Width);

    private void VerifyStatusViews(ViewModels.PaneViewModel pane)
    {
        var original = pane.View;
        try
        {
            pane.View = ItemView.MediumIcons;
            if (StatusIconsButton.IsChecked != true || !StatusIconSize.IsEnabled ||
                StatusIconSize.Value != ViewMetrics.DefaultIconStep)
                throw new InvalidOperationException("Status view controls must follow the active folder and its saved size.");
            pane.View = ItemView.Details;
            if (StatusDetailsButton.IsChecked != true || StatusIconSize.IsEnabled)
                throw new InvalidOperationException("The size slider must be disabled in Details.");
            ArrangeStatusLayout(420);
            if (Grid.GetRow(StatusViewTools) != 1 || Grid.GetRow(Status) != 1 ||
                Grid.GetRow(SelectionStatus) != 0)
                throw new InvalidOperationException("Narrow status layout must retain the summary, feedback and view controls.");
        }
        finally
        {
            pane.View = original;
            ArrangeStatusLayout(StatusLayout.ActualWidth);
        }
    }

    private void ArrangeStatusLayout(double width)
    {
        bool narrow = width < 730;
        Grid.SetRow(StatusViewTools, narrow ? 1 : 0);
        Grid.SetColumn(StatusViewTools, narrow ? 0 : 1);
        Grid.SetColumnSpan(StatusViewTools, narrow ? 2 : 1);
        Grid.SetColumnSpan(StatusTextLayout, narrow ? 2 : 1);

        bool stackText = width < 440;
        Grid.SetRow(Status, stackText ? 1 : 0);
        Grid.SetColumn(Status, stackText ? 0 : 1);
        Grid.SetColumnSpan(Status, stackText ? 2 : 1);
        Grid.SetColumnSpan(SelectionStatus, stackText ? 2 : 1);
        Status.HorizontalAlignment = stackText ? HorizontalAlignment.Left : HorizontalAlignment.Right;
    }
}
