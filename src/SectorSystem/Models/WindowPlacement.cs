namespace SectorSystem.Models;

public sealed record ScreenRect(int X, int Y, int Width, int Height);
public sealed record WindowPlacement(ScreenRect Bounds, ScreenRect WorkArea, double Scale, bool Maximized = false);

public static class WindowLayout
{
    public static bool IsUsable(WindowPlacement? value) => value is not null
        && value.Bounds is { Width: > 0 and <= 100000, Height: > 0 and <= 100000 }
        && value.WorkArea is { Width: > 0 and <= 100000, Height: > 0 and <= 100000 }
        && FitsCoordinates(value.Bounds) && FitsCoordinates(value.WorkArea)
        && double.IsFinite(value.Scale) && value.Scale is >= 0.5 and <= 8;

    private static bool FitsCoordinates(ScreenRect rectangle) =>
        (long)rectangle.X + rectangle.Width <= int.MaxValue && (long)rectangle.Y + rectangle.Height <= int.MaxValue;

    // All rectangles are screen coordinates in physical pixels; Scale is DPI / 96.
    public static ScreenRect Restore(WindowPlacement? saved, ScreenRect workArea, double scale)
    {
        if (workArea.Width <= 0 || workArea.Height <= 0) throw new ArgumentException("Monitor work area must be positive.");
        if (!double.IsFinite(scale) || scale is < 0.5 or > 8) scale = 1;
        if (!IsUsable(saved)) saved = null;
        var width = (int)Math.Clamp(Math.Round((saved is null ? 1100 : saved.Bounds.Width / saved.Scale) * scale),
            Math.Min(640 * scale, workArea.Width), workArea.Width);
        var height = (int)Math.Clamp(Math.Round((saved is null ? 720 : saved.Bounds.Height / saved.Scale) * scale),
            Math.Min(400 * scale, workArea.Height), workArea.Height);
        var x = saved is null ? workArea.X + (workArea.Width - width) / 2d
            : workArea.X + ((double)saved.Bounds.X - saved.WorkArea.X) * scale / saved.Scale;
        var y = saved is null ? workArea.Y + (workArea.Height - height) / 2d
            : workArea.Y + ((double)saved.Bounds.Y - saved.WorkArea.Y) * scale / saved.Scale;
        return new((int)Math.Clamp(Math.Round(x), workArea.X, (long)workArea.X + workArea.Width - width),
            (int)Math.Clamp(Math.Round(y), workArea.Y, (long)workArea.Y + workArea.Height - height), width, height);
    }
}
