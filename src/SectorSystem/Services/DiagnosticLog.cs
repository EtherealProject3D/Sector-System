namespace SectorSystem.Services;
public static class DiagnosticLog
{
    private static readonly object gate = new();
    public static void Unexpected(string stage, Exception error)
    {
        try
        {
            lock(gate)
            {
                var directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SectorSystem", "Diagnostics");
                Directory.CreateDirectory(directory);
                var file = Path.Combine(directory, "crash.log");
                if(File.Exists(file) && new FileInfo(file).Length > 1024 * 1024) File.Move(file, file + ".previous", true);
                File.AppendAllText(file, $"{DateTimeOffset.Now:O} {stage} HR=0x{error.HResult:X8}\n{error}\n\n");
            }
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException) { }
    }
}
