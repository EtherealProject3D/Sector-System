namespace SectorSystem.Services;
public static class DiagnosticLog
{
    private static readonly object gate = new();
    private const int CaptureLimit = 64 * 1024;
    private static string? capturePath;
    internal static bool Capturing => capturePath is not null;

    internal static void StartCapture()
    {
        var id = Environment.GetEnvironmentVariable("SECTOR_CRASH_CAPTURE");
        if (!Guid.TryParseExact(id, "N", out var captureId)) return;

        var directory = Path.Combine(DiagnosticsDirectory, $"Capture-{captureId:N}");
        if (!Directory.Exists(directory)) return;

        capturePath = Path.Combine(directory, $"sector-{Environment.ProcessId}.log");
        Capture("process-start", $"build={BuildInformation.Current.Identity}; architecture={BuildInformation.Current.Architecture}");
    }

    internal static void Capture(string stage, string? details = null)
    {
        if (capturePath is not { } path) return;

        try
        {
            lock (gate)
            {
                Rotate(path, CaptureLimit);
                File.AppendAllText(path, $"{DateTimeOffset.Now:O} pid={Environment.ProcessId} {stage} {details}{Environment.NewLine}");
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
    }

    private static string DiagnosticsDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SectorSystem", "Diagnostics");

    private static void Rotate(string path, int limit)
    {
        if (File.Exists(path) && new FileInfo(path).Length >= limit)
            File.Move(path, path + ".previous", true);
    }

    public static void Unexpected(string stage, Exception error)
    {
        Capture("managed-error", $"stage={stage}; type={error.GetType().Name}; HRESULT=0x{error.HResult:X8}");
        try
        {
            lock(gate)
            {
                Directory.CreateDirectory(DiagnosticsDirectory);
                var file = Path.Combine(DiagnosticsDirectory, "crash.log");
                Rotate(file, 1024 * 1024);
                File.AppendAllText(file, $"{DateTimeOffset.Now:O} {stage} HR=0x{error.HResult:X8}\n{error}\n\n");
            }
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException) { }
    }
}
