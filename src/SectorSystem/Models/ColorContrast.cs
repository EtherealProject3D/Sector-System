namespace SectorSystem.Models;

internal static class ColorContrast
{
    public static uint ReadableOn(uint background) =>
        Ratio(0, background) >= Ratio(0xffffff, background) ? 0u : 0xffffffu;

    public static uint Ensure(uint foreground, uint background, double minimum) =>
        Ratio(foreground, background) >= minimum ? foreground : ReadableOn(background);

    public static double Ratio(uint first, uint second)
    {
        double a = Luminance(first);
        double b = Luminance(second);
        return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
    }

    private static double Luminance(uint rgb) =>
        0.2126 * Linear((rgb >> 16) & 255) + 0.7152 * Linear((rgb >> 8) & 255) + 0.0722 * Linear(rgb & 255);

    private static double Linear(uint value)
    {
        double channel = value / 255d;
        return channel <= 0.04045 ? channel / 12.92 : Math.Pow((channel + 0.055) / 1.055, 2.4);
    }
}
