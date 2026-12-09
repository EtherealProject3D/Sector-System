namespace SectorSystem.Models;

public enum SidebarGroup { Browse, QuickAccess, Drives }

public sealed class SidebarLayout
{
    public const double DefaultWidth = 196;
    public const double MinimumWidth = 144;
    public const double MaximumWidth = 360;
    public const double RailWidth = 56;

    public double Width { get; set; } = DefaultWidth;
    public bool IconsOnly { get; set; }
    public bool ShowFolderTree { get; set; }
    public SidebarGroup[] CollapsedGroups { get; set; } = [];

    public double WidthFor(double limit)
    {
        if (IconsOnly || limit < MinimumWidth) return RailWidth;
        return Math.Min(Width, limit);
    }

    internal bool Repair()
    {
        var width = double.IsFinite(Width) ? Math.Clamp(Width, MinimumWidth, MaximumWidth) : DefaultWidth;
        var groups = (CollapsedGroups ?? []).Where(Enum.IsDefined).Distinct().ToArray();
        var repaired = Width != width || CollapsedGroups is null || !CollapsedGroups.SequenceEqual(groups);
        Width = width;
        CollapsedGroups = groups;
        return repaired;
    }

    public void ToggleGroup(SidebarGroup group)
    {
        CollapsedGroups = CollapsedGroups.Contains(group)
            ? CollapsedGroups.Where(value => value != group).ToArray()
            : [.. CollapsedGroups, group];
    }
}
