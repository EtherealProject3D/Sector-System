namespace SectorSystem.Services;
public static class NavigationErrors
{
    public static string Describe(string path, Exception error) => error switch
    {
        UnauthorizedAccessException => $"You do not have permission to open '{path}'. Choose another folder.",
        DirectoryNotFoundException or DriveNotFoundException => $"Folder unavailable: '{path}'. It may have moved or its drive may be disconnected. Reconnect it and try again, or edit the shortcut in Sidebar folders.",
        ArgumentException or NotSupportedException => $"Invalid folder address: '{path}'. Enter a full folder path.",
        IOException => $"Could not open '{path}'. Check that the drive or network location is available and try again. {error.Message}",
        _ => $"Could not open '{path}': {error.Message}"
    };
}
