namespace SectorSystem.Models;
public enum ItemView { ExtraLargeIcons, LargeIcons, MediumIcons, SmallIcons, List, Details, Tiles, Content }
public static class ViewMetrics
{
    public static int IconSize(ItemView view) => view switch
    { ItemView.ExtraLargeIcons => 256, ItemView.LargeIcons => 96, ItemView.MediumIcons => 48, ItemView.SmallIcons or ItemView.List or ItemView.Details => 20, _ => 48 };
    public static bool IsGrid(ItemView view) => view is ItemView.ExtraLargeIcons or ItemView.LargeIcons or ItemView.MediumIcons or ItemView.SmallIcons or ItemView.List or ItemView.Tiles;
}
