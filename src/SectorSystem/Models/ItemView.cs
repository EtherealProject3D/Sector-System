namespace SectorSystem.Models;
public enum ItemView { ExtraLargeIcons, LargeIcons, MediumIcons, SmallIcons, List, Details, Tiles, Content }
public static class ViewMetrics
{
    public const int DefaultIconStep = 1;
    public const int MaximumIconStep = 3;

    public static int? IconStep(ItemView view) => view switch
    {
        ItemView.SmallIcons => 0, ItemView.MediumIcons => 1,
        ItemView.LargeIcons => 2, ItemView.ExtraLargeIcons => 3, _ => null
    };

    public static ItemView IconViewAt(int step) => Math.Clamp(step, 0, MaximumIconStep) switch
    {
        0 => ItemView.SmallIcons,
        1 => ItemView.MediumIcons,
        2 => ItemView.LargeIcons,
        _ => ItemView.ExtraLargeIcons
    };

    public static int IconSize(ItemView view) => view switch
    { ItemView.ExtraLargeIcons => 256, ItemView.LargeIcons => 96, ItemView.MediumIcons => 48, ItemView.SmallIcons or ItemView.List or ItemView.Details => 20, _ => 48 };
    public static bool IsGrid(ItemView view) => view is ItemView.ExtraLargeIcons or ItemView.LargeIcons or ItemView.MediumIcons or ItemView.SmallIcons or ItemView.List or ItemView.Tiles;
}
