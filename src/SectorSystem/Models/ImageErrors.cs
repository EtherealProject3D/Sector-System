namespace SectorSystem.Services;
public static class ImageErrors
{
    public static bool IsRecoverable(Exception ex) => ex is IOException or UnauthorizedAccessException or ArgumentException
        or InvalidOperationException or OperationCanceledException or System.Runtime.InteropServices.COMException;
}
