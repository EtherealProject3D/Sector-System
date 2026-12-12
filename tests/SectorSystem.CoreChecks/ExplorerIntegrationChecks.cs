using System.Runtime.Versioning;
using Microsoft.Win32;
using SectorSystem.Services;

internal static class ExplorerIntegrationChecks
{
    public static void Run(string root, Action<bool, string> check)
    {
        if (!OperatingSystem.IsWindows()) return;

        string folder = Directory.CreateDirectory(Path.Combine(root, "Explorer handoff with spaces")).FullName;
        check(ExplorerFolderIntegration.ReadFolderArgument([]) is null, "ordinary startup uses the configured folder");
        check(ExplorerFolderIntegration.ReadFolderArgument(["--open-folder", folder + Path.DirectorySeparatorChar + "."])?.Location == folder,
            "Explorer command normalizes a quoted folder with spaces and the trailing slash safeguard");
        var invalid = ExplorerFolderIntegration.ReadFolderArgument(["--open-folder", "relative-folder"]);
        check(invalid?.Location == FileSystemBrowser.ThisPc && invalid.Warning is not null,
            "invalid Explorer command path falls back to This PC with a warning");

        RunRegistryChecks(root, folder, check);
    }

    [SupportedOSPlatform("windows")]
    private static void RunRegistryChecks(string root, string folder, Action<bool, string> check)
    {
        string fixture = $@"Software\EtherealProject3D.SectorIntegrationTest-{Guid.NewGuid():N}";
        string executable = Path.Combine(folder, "SectorSystem.exe");
        File.WriteAllBytes(executable, []);
        string secondCopy = Path.Combine(Directory.CreateDirectory(Path.Combine(root, "Second Sector copy")).FullName, "SectorSystem.exe");
        File.WriteAllBytes(secondCopy, []);

        try
        {
            using var test = Registry.CurrentUser.CreateSubKey(fixture);
            using var classes = test.CreateSubKey(@"Software\Classes");
            using var shell = classes.CreateSubKey(@"Directory\shell");
            using var openCommand = shell.CreateSubKey(@"open\command");
            shell.SetValue("", "none");
            openCommand.SetValue("", "original command");

            check(ExplorerFolderIntegration.ReadRegistration(shell) is null, "Open in Sector starts out absent");
            ExplorerFolderIntegration.AddRegistration(test, classes, executable);
            using (var verb = shell.OpenSubKey(ExplorerFolderIntegration.Verb)!)
            using (var command = verb.OpenSubKey("command")!)
            {
                check(Equals(verb.GetValue(""), "Open in Sector") && Equals(verb.GetValue("MultiSelectModel"), "Single") &&
                      Equals(command.GetValue(""), $"\"{executable}\" --open-folder \"%1\\.\""),
                    "Open in Sector registers a quoted single-folder command");
            }

            ExplorerFolderIntegration.AddRegistration(test, classes, secondCopy);
            check(ExplorerFolderIntegration.ReadRegistration(shell) == secondCopy,
                "another Sector copy can explicitly take over the owned command");
            ExplorerFolderIntegration.RemoveRegistration(test);
            check(ExplorerFolderIntegration.ReadRegistration(shell) is null && Equals(shell.GetValue(""), "none") &&
                  Equals(openCommand.GetValue(""), "original command"),
                "removing the command preserves the default and built-in open action");

            shell.SetValue("", ExplorerFolderIntegration.Verb);
            check(Refuses(() => ExplorerFolderIntegration.AddRegistration(test, classes, executable)) &&
                  ExplorerFolderIntegration.ReadRegistration(shell) is null,
                "registration refuses an explicit default that already points to the Sector verb");
            shell.SetValue("", "none");

            using (var foreign = shell.CreateSubKey(ExplorerFolderIntegration.Verb))
                foreign.SetValue("", "foreign command");
            check(Refuses(() => ExplorerFolderIntegration.AddRegistration(test, classes, executable)) &&
                  Refuses(() => ExplorerFolderIntegration.RemoveRegistration(test)),
                "a command belonging to another application cannot be overwritten or removed");

            using var ambiguous = test.CreateSubKey("AmbiguousShell");
            check(Refuses(() => ExplorerFolderIntegration.WriteRegistration(ambiguous, ambiguous, executable)) &&
                  ambiguous.SubKeyCount == 0 && ambiguous.ValueCount == 0,
                "registration refuses to become the implicit default folder action");
        }
        finally { Registry.CurrentUser.DeleteSubKeyTree(fixture, throwOnMissingSubKey: false); }
    }

    private static bool Refuses(Action action)
    {
        try { action(); return false; }
        catch (IOException) { return true; }
    }
}
