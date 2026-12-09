namespace SectorSystem.Models;

public enum InterfaceDensity { Compact, Standard, Comfortable }

public readonly record struct DensityMetrics(
    double RowHeight, double ListTileHeight, double NavigationButtonSize, double AddressHeight,
    double NavigationBottomPadding, double CommandHeight, double SidebarButtonHeight, int ContentVerticalPadding)
{
    public double NavigationHeight => Math.Max(NavigationButtonSize, AddressHeight) + NavigationBottomPadding + 1;

    public static DensityMetrics For(InterfaceDensity density) => density switch
    {
        InterfaceDensity.Compact => new(28, 32, 28, 34, 2, 40, 28, 4),
        InterfaceDensity.Comfortable => new(50, 48, 38, 42, 9, 52, 40, 12),
        _ => new(40, 40, 32, 34, 7, 44, 32, 8)
    };
}
