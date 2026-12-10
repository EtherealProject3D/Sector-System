using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;

namespace SectorSystem;

internal static class Program
{
    private const int FilenameExceedsRange = 206;
    private const string RetryPathVariable = "SECTOR_STARTUP_RETRY_PATH";

    [STAThread]
    private static int Main(string[] args)
    {
        string directory = AppContext.BaseDirectory;
        string? executable = Environment.ProcessPath;
        bool retried = executable is not null && string.Equals(
            Environment.GetEnvironmentVariable(RetryPathVariable), executable, StringComparison.OrdinalIgnoreCase);
        if (retried) Environment.SetEnvironmentVariable(RetryPathVariable, null);

        var starting = true;
        try
        {
            LoadPortableRuntime(directory);
            WinRT.ComWrappersSupport.InitializeComWrappers();
            Microsoft.UI.Xaml.Application.Start(parameter =>
            {
                starting = false;
                var queue = Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread();
                SynchronizationContext.SetSynchronizationContext(
                    new Microsoft.UI.Dispatching.DispatcherQueueSynchronizationContext(queue));
                _ = new App();
            });
            return 0;
        }
        catch (Exception error) when (starting && IsPathTooLong(error))
        {
            if (!retried && executable is not null)
            {
                try { return RelaunchFromShortPath(executable, directory, args); }
                catch (Exception retryError) when (retryError is IOException or UnauthorizedAccessException or Win32Exception)
                {
                    Services.DiagnosticLog.Unexpected("Long-path startup retry", retryError);
                }
            }

            MessageBoxW(0, "Windows could not load Sector System from this folder. Extract the ZIP to a shorter local folder and open SectorSystem.exe there.", "Sector System", 0x10);
            return FilenameExceedsRange;
        }
    }

    private static bool IsPathTooLong(Exception error) =>
        error is PathTooLongException or Win32Exception { NativeErrorCode: FilenameExceedsRange }
        || error.HResult == unchecked((int)0x800700CE);

    private static void LoadPortableRuntime(string directory)
    {
        // Keep the bundled runtime loaded for the lifetime of this process, as the SDK auto-initializer does.
        Environment.SetEnvironmentVariable("MICROSOFT_WINDOWSAPPRUNTIME_BASE_DIRECTORY", directory);
        Environment.SetEnvironmentVariable("MICROSOFT_WINDOWSAPPRUNTIME_BASE_DIRECTORY_PID",
            Environment.ProcessId.ToString(CultureInfo.InvariantCulture));

        const uint SearchDllDirectoryAndSystem32 = 0x100 | 0x800;
        string library = Path.Combine(directory, "Microsoft.WindowsAppRuntime.dll");
        if (LoadLibraryExW(library, 0, SearchDllDirectoryAndSystem32) == 0)
            throw new Win32Exception(Marshal.GetLastWin32Error());
    }

    private static int RelaunchFromShortPath(string executable, string directory, string[] args)
    {
        var temporary = Directory.CreateTempSubdirectory("SectorApp-");
        string alias = Path.Combine(temporary.FullName, "app");
        try
        {
            string childPath = Path.Combine(alias, Path.GetFileName(executable));
            if (childPath.Length >= executable.Length)
                throw new PathTooLongException("The temporary directory does not shorten the application path.");

            StartupDirectoryAlias.Create(alias, directory);
            var start = new ProcessStartInfo(childPath)
            {
                UseShellExecute = false,
                WorkingDirectory = Environment.CurrentDirectory
            };
            start.Environment[RetryPathVariable] = childPath;
            foreach (string argument in args) start.ArgumentList.Add(argument);

            using var child = Process.Start(start) ?? throw new IOException("Could not restart Sector System.");
            child.WaitForExit();
            return child.ExitCode;
        }
        finally
        {
            // Non-recursive deletion removes the junction itself and never traverses the application files.
            try
            {
                try { Directory.Delete(alias); }
                catch (DirectoryNotFoundException) { }
                temporary.Delete();
            }
            catch (Exception cleanupError) when (cleanupError is IOException or UnauthorizedAccessException)
            {
                Services.DiagnosticLog.Unexpected("Long-path startup cleanup", cleanupError);
            }
        }
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern nint LoadLibraryExW(string filename, nint file, uint flags);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int MessageBoxW(nint owner, string text, string caption, uint type);
}
