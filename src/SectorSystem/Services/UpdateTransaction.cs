using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SectorSystem.Services;

internal sealed record UpdateBuild(string Version, string Identity, string Executable, string Sha256,
    string? Package = null, string? PackageSha256 = null, string? ProductCode = null)
{
    public bool Installed => ProductCode is not null;
}

internal sealed record UpdatePlan(int ParentPid, long ParentStarted, UpdateBuild From, UpdateBuild To,
    bool Rollback, string Store, bool VerifyWindow = true);

internal sealed record UpdateHistory(UpdateBuild Current, UpdateBuild Previous);

[JsonSerializable(typeof(UpdatePlan))]
[JsonSerializable(typeof(UpdateHistory))]
internal sealed partial class UpdateJson : JsonSerializerContext;

internal static class UpdateTransaction
{
    public const string ProductFamily = "{e71529a9-9637-48d1-bd0d-ee58bbf9b8e9}";
    public const string ApplicationExe = "SectorSystem.exe";
    public const string HelperExe = "SectorSystem.Updater.exe";

    public static string InstalledExecutable => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Programs", "SectorSystem", ApplicationExe);

    public static string Hash(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream));
    }

    public static bool Matches(string path, string digest) =>
        File.Exists(path) && string.Equals(Hash(path), digest, StringComparison.OrdinalIgnoreCase);

    public static string FileIdentity(string path) =>
        FileVersionInfo.GetVersionInfo(path).ProductVersion ?? throw new IOException("Application identity is missing.");

    public static bool IsInstalled(string code) => MsiQueryProductStateW(code) == 5;

    public static string? InstalledProduct()
    {
        var code = new char[39];
        for (uint index = 0; ; index++)
        {
            uint result = MsiEnumRelatedProductsW(ProductFamily, 0, index, code);
            if (result == 259) return null; // ERROR_NO_MORE_ITEMS
            if (result != 0) throw new IOException($"Windows could not read the installer registration ({result}).");
            string product = new(code, 0, 38);
            if (IsInstalled(product)) return product;
        }
    }

    public static (string Code, string Family, string Version, string Comment) ReadPackage(string path)
    {
        uint result = MsiOpenDatabaseW(path, 0, out uint database);
        if (result != 0) throw new IOException($"Windows could not inspect the installer ({result}).");
        try
        {
            return (ReadProperty(database, "ProductCode"), ReadProperty(database, "UpgradeCode"),
                ReadProperty(database, "ProductVersion"), ReadProperty(database, "ARPCOMMENTS"));
        }
        finally { MsiCloseHandle(database); }
    }

    public static UpdateHistory? LoadHistory(string store, bool installed, string executable, string identity)
    {
        try
        {
            string file = HistoryPath(store, installed);
            if (!File.Exists(file)) return null;
            var history = JsonSerializer.Deserialize(File.ReadAllText(file), UpdateJson.Default.UpdateHistory);
            return history is not null && history.Current.Identity == identity &&
                SamePath(history.Current.Executable, executable) && history.Previous.Installed == installed
                ? history : null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
        { return null; }
    }

    public static bool SamePath(string first, string second) =>
        string.Equals(Path.GetFullPath(first), Path.GetFullPath(second), StringComparison.OrdinalIgnoreCase);

    public static void SaveText(string path, string text)
    {
        string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, text);
            File.Move(temporary, path, overwrite: true);
        }
        finally { File.Delete(temporary); }
    }

    public static string ResultPath(string store, bool installed) =>
        Path.Combine(store, installed ? "installed-result.txt" : "portable-result.txt");

    private static string HistoryPath(string store, bool installed) =>
        Path.Combine(store, installed ? "installed-history.json" : "portable-history.json");

    public static void VerifyExecutable(UpdateBuild build)
    {
        if (!Matches(build.Executable, build.Sha256) || FileIdentity(build.Executable) != build.Identity)
            throw new IOException($"Sector System {build.Version} is missing or has changed.");
    }

    public static void VerifyInstaller(UpdateBuild build, string productFamily = ProductFamily)
    {
        if (build.Package is not { } package || build.PackageSha256 is not { } hash || !Matches(package, hash))
            throw new IOException($"The verified installer for {build.Version} is missing or has changed.");
        var info = ReadPackage(package);
        if (!SameInstallerCode(info.Family, productFamily) ||
            !SameInstallerCode(info.Code, build.ProductCode) ||
            info.Comment != $"Sector System {build.Version}")
            throw new IOException("The installer registration does not match this update.");
    }

    private static bool SameInstallerCode(string first, string? second) =>
        Guid.TryParse(first, out var actual) && Guid.TryParse(second, out var expected) && actual == expected;

    public static void Run(UpdatePlan plan, string productFamily = ProductFamily, string? installedExecutable = null)
    {
        using var mutex = new Mutex(false, @"Local\SectorSystem.UpdateManager");
        bool held;
        try { held = mutex.WaitOne(0); }
        catch (AbandonedMutexException) { held = true; }
        if (!held) throw new IOException("Another Sector System update is in progress.");
        try
        {
            WaitForParent(plan.ParentPid, plan.ParentStarted);
            if (plan.From.Installed != plan.To.Installed) throw new IOException("The update package type has changed.");
            VerifyExecutable(plan.From);
            if (plan.From.Installed)
                plan = plan with { To = ApplyInstalled(plan, productFamily, installedExecutable ?? InstalledExecutable) };
            else
            {
                VerifyExecutable(plan.To);
                if (plan.VerifyWindow)
                {
                    try { Launch(plan.To); }
                    catch
                    {
                        Launch(plan.From);
                        throw;
                    }
                }
            }
            SaveText(HistoryPath(plan.Store, plan.To.Installed),
                JsonSerializer.Serialize(new UpdateHistory(plan.To, plan.From), UpdateJson.Default.UpdateHistory));
            SaveText(ResultPath(plan.Store, plan.To.Installed),
                $"{(plan.Rollback ? "Restored" : "Updated to")} Sector System {plan.To.Version}.");
        }
        finally { mutex.ReleaseMutex(); }
    }

    private static UpdateBuild ApplyInstalled(UpdatePlan plan, string productFamily, string installedExecutable)
    {
        VerifyInstaller(plan.From, productFamily);
        VerifyInstaller(plan.To, productFamily);
        if (!SamePath(plan.From.Executable, installedExecutable) || !SamePath(plan.To.Executable, installedExecutable) ||
            !IsInstalled(plan.From.ProductCode!) || IsInstalled(plan.To.ProductCode!))
            throw new IOException("The installed product changed before the update could start.");
        try
        {
            if (plan.Rollback) Msi("/x", plan.From.ProductCode!);
            Msi("/i", plan.To.Package!);
            if (!IsInstalled(plan.To.ProductCode!) || IsInstalled(plan.From.ProductCode!))
                throw new IOException("Windows did not switch to the requested installer.");
            if (plan.To.Sha256.Length == 0)
            {
                if (FileIdentity(plan.To.Executable) != plan.To.Identity)
                    throw new IOException("The installed build has an unexpected identity.");
                plan = plan with { To = plan.To with { Sha256 = Hash(plan.To.Executable) } };
            }
            VerifyExecutable(plan.To);
            if (plan.VerifyWindow) Launch(plan.To);
            return plan.To;
        }
        catch (Exception applyError)
        {
            try
            {
                if (IsInstalled(plan.To.ProductCode!)) Msi("/x", plan.To.ProductCode!);
                if (!IsInstalled(plan.From.ProductCode!)) Msi("/i", plan.From.Package!);
                VerifyExecutable(plan.From);
                if (plan.VerifyWindow) Launch(plan.From);
            }
            catch (Exception restoreError)
            {
                throw new IOException($"Update stopped. Windows could not restore the previous installer. {restoreError.Message}", applyError);
            }
            throw new IOException($"Update stopped. The previous installation is available. {applyError.Message}", applyError);
        }
    }

    private static void Msi(string action, string argument)
    {
        var start = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "msiexec.exe"))
        { UseShellExecute = false, CreateNoWindow = true };
        foreach (string token in new[] { action, argument, "/qn", "/norestart" }) start.ArgumentList.Add(token);
        using var child = Process.Start(start) ?? throw new IOException("Could not start Windows Installer.");
        child.WaitForExit();
        if (child.ExitCode != 0)
            throw new IOException($"Windows Installer returned {child.ExitCode}.");
    }

    private static void Launch(UpdateBuild build)
    {
        using var child = Process.Start(new ProcessStartInfo(build.Executable)
        {
            UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(build.Executable)!
        }) ?? throw new IOException("Could not start Sector System.");
        var timer = Stopwatch.StartNew();
        while (timer.Elapsed < TimeSpan.FromSeconds(25))
        {
            child.Refresh();
            if (child.HasExited) break;
            if (child.MainWindowHandle != 0) return;
            Thread.Sleep(150);
        }
        if (!child.HasExited) { child.Kill(); child.WaitForExit(); }
        throw new IOException($"Sector System {build.Version} did not open a window.");
    }

    private static void WaitForParent(int pid, long started)
    {
        if (pid == 0) return;
        var timer = Stopwatch.StartNew();
        try
        {
            using var parent = Process.GetProcessById(pid);
            if (parent.StartTime.ToUniversalTime().Ticks == started && !parent.WaitForExit(30000))
                throw new IOException("Close the running Sector System window and try again.");
        }
        catch (ArgumentException) { } // The initiating process already exited.
        if (timer.Elapsed >= TimeSpan.FromSeconds(30))
            throw new IOException("Sector System did not exit in time.");
    }

    private static string ReadProperty(uint database, string name)
    {
        uint view = 0, record = 0;
        try
        {
            if (MsiDatabaseOpenViewW(database, $"SELECT \x60Value\x60 FROM \x60Property\x60 WHERE \x60Property\x60 = '{name}'", out view) != 0 ||
                MsiViewExecute(view, 0) != 0 || MsiViewFetch(view, out record) != 0)
                throw new IOException($"The installer does not contain {name}.");
            uint length = 512;
            var buffer = new char[length];
            if (MsiRecordGetStringW(record, 1, buffer, ref length) != 0)
                throw new IOException($"The installer contains invalid {name} metadata.");
            return new string(buffer, 0, (int)length);
        }
        finally
        {
            if (record != 0) MsiCloseHandle(record);
            if (view != 0) MsiCloseHandle(view);
        }
    }

    [DllImport("msi.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int MsiQueryProductStateW(string productCode);
    [DllImport("msi.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern uint MsiEnumRelatedProductsW(string upgradeCode, uint reserved, uint index, [Out] char[] code);
    [DllImport("msi.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern uint MsiOpenDatabaseW(string path, nint persist, out uint database);
    [DllImport("msi.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern uint MsiDatabaseOpenViewW(uint database, string query, out uint view);
    [DllImport("msi.dll")] private static extern uint MsiViewExecute(uint view, uint record);
    [DllImport("msi.dll")] private static extern uint MsiViewFetch(uint view, out uint record);
    [DllImport("msi.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern uint MsiRecordGetStringW(uint record, uint field, [Out] char[] buffer, ref uint length);
    [DllImport("msi.dll")] private static extern uint MsiCloseHandle(uint handle);
}
