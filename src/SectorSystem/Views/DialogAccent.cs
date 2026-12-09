using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace SectorSystem.Views;

internal static class DialogAccent
{
    public static void Apply(FrameworkElement scope)
    {
        var accent = (SolidColorBrush)Application.Current.Resources["SectorAccentBrush"];
        var foreground = (SolidColorBrush)Application.Current.Resources["SectorOnAccentBrush"];
        var resources = scope.Resources;
        resources["TextControlBorderBrushFocused"] = accent;
        resources["TextControlElevationBorderFocusedBrush"] = accent;
        resources["TextControlSelectionHighlightColor"] = accent;
        resources["AccentFillColorSelectedTextBackgroundBrush"] = accent;
        foreach (var state in new[] { "", "PointerOver", "Pressed" })
        {
            resources["AccentButtonBackground" + state] = accent;
            resources["AccentButtonForeground" + state] = foreground;
            resources["CheckBoxCheckBackgroundFillChecked" + state] = accent;
            resources["CheckBoxCheckBackgroundStrokeChecked" + state] = accent;
            resources["CheckBoxCheckGlyphForegroundChecked" + state] = foreground;
        }
    }

    public static void Apply(TextBox input)
    {
        var accent = (SolidColorBrush)Application.Current.Resources["SectorAccentBrush"];
        input.SelectionHighlightColor = accent;
        input.Resources["TextControlBorderBrushFocused"] = accent;
        input.Resources["TextControlElevationBorderFocusedBrush"] = accent;
    }
}
