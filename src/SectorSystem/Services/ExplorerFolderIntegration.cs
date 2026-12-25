using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32;

namespace SectorSystem.Services;

[SupportedOSPlatform("windows")]
internal static class ExplorerFolderIntegration
{
    internal const string Verb = "EtherealProject3D.SectorSystem.OpenFolder";
    internal const string OwnerValue = "SectorSystem.Owner";
    internal const string Owner = "EtherealProject3D.SectorSystem";
    internal const string PathArgument = "--open-folder";
    private const string UserClasses = @"Software\Classes";
    private const string UserShell = UserClasses + @"\Directory\shell";
    private const string CreatedDirectory = "SectorSystem.CreatedDirectory";
    private const string CreatedShell = "SectorSystem.CreatedShell";
    private const string EffectiveShell = @"Directory\shell";

    public static StartupLocation? ReadFolderArgument(string[] arguments)
    {
        if (arguments.Length == 0 || arguments[0] != PathArgument) return null;
        return arguments is [_, var path] && StartupPolicy.TryNormalizeFolder(path, out var directory)
            ? new(directory)
            : new(FileSystemBrowser.ThisPc, "Explorer did not supply a valid folder.");
    }

    public static string? RegisteredExecutable()
    {
        using var user = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Registry64);
        using var shell = user.OpenSubKey(UserShell);
        return shell is null ? null : ReadRegistration(shell);
    }

    public static void SetEnabled(string? executable) => UpdateShell((user, classes) =>
    {
        if (executable is null) RemoveRegistration(user);
        else AddRegistration(user, classes, executable);
    });

    public static void SetFolderDefault(string? executable) => UpdateShell((user, classes) =>
    {
        if (executable is null) RestoreFolderDefault(user);
        else EnableFolderDefault(user, classes, executable);
    });

    private static void UpdateShell(Action<RegistryKey, RegistryKey> change)
    {
        using var gate = new Mutex(false, @"Local\EtherealProject3D.SectorSystem.OpenFolderRegistration");
        bool entered;
        try { entered = gate.WaitOne(TimeSpan.FromSeconds(2)); }
        catch (AbandonedMutexException) { entered = true; }
        if (!entered) throw new IOException("Another Sector window is updating the Explorer command.");
        try
        {
            using var user = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Registry64);
            using var classes = RegistryKey.OpenBaseKey(RegistryHive.ClassesRoot, RegistryView.Registry64);
            change(user, classes);
            SHChangeNotify(0x08000000, 0, 0, 0); // SHCNE_ASSOCCHANGED, SHCNF_IDLIST
        }
        finally { gate.ReleaseMutex(); }
    }

    internal static void AddRegistration(RegistryKey user, RegistryKey classes, string executable)
    {
        using var effective = classes.OpenSubKey(EffectiveShell);
        using var originalDirectory = classes.OpenSubKey("Directory");
        using var userDirectory = user.OpenSubKey(UserClasses + @"\Directory");
        using var userShell = user.OpenSubKey(UserShell);
        using var originalVerb = userShell?.OpenSubKey(Verb);
        using var effectiveVerb = effective?.OpenSubKey(Verb);
        if (effectiveVerb is not null) RequireOwner(effectiveVerb);
        if (originalVerb is not null) RequireOwner(originalVerb);
        if (!HasIndependentDefault(effective))
            throw new IOException("The current folder action cannot be verified. Windows defaults were preserved.");

        string? originalDefault = effective!.GetValue("") as string;
        var originalDirectoryKeys = Subkeys(originalDirectory);
        var originalShellKeys = Subkeys(effective);
        bool madeDirectory = userDirectory is null;
        bool madeShell = userShell is null;
        if (originalVerb is not null)
        {
            using var shell = user.OpenSubKey(UserShell, writable: true)!;
            WriteRegistration(shell, effective, executable);
            return;
        }

        try
        {
            using var shell = user.CreateSubKey(UserShell);
            WriteRegistration(shell, effective, executable);
            using var merged = classes.OpenSubKey(EffectiveShell);
            using var mergedDirectory = classes.OpenSubKey("Directory");
            if (merged is null || !string.Equals(originalDefault, merged.GetValue("") as string, StringComparison.Ordinal) ||
                !originalDirectoryKeys.SequenceEqual(Subkeys(mergedDirectory), StringComparer.OrdinalIgnoreCase) ||
                !originalShellKeys.SequenceEqual(Subkeys(merged), StringComparer.OrdinalIgnoreCase))
                throw new IOException("Adding the command would change an existing Windows folder action.");
            if (!string.Equals(ReadRegistration(merged), executable, StringComparison.OrdinalIgnoreCase))
                throw new IOException("Windows did not make the Explorer command available.");

            using var verb = shell.OpenSubKey(Verb, writable: true)!;
            verb.SetValue(CreatedDirectory, madeDirectory ? 1 : 0);
            verb.SetValue(CreatedShell, madeShell ? 1 : 0);
        }
        catch
        {
            using (var shell = user.OpenSubKey(UserShell, writable: true))
            {
                using var verb = shell?.OpenSubKey(Verb);
                if (verb?.GetValue(OwnerValue) as string == Owner) WriteRegistration(shell!, null, null);
            }
            RemoveEmptyParents(user, madeDirectory, madeShell);
            throw;
        }
    }

    private static string[] Subkeys(RegistryKey? key) => key?.GetSubKeyNames()
        .Where(name => !string.Equals(name, Verb, StringComparison.OrdinalIgnoreCase))
        .Order(StringComparer.OrdinalIgnoreCase).ToArray() ?? [];

    internal static void RemoveRegistration(RegistryKey user)
    {
        bool madeDirectory, madeShell;
        using (var shell = user.OpenSubKey(UserShell, writable: true))
        {
            using var verb = shell?.OpenSubKey(Verb);
            if (verb is null) return;
            RequireOwner(verb);
            madeDirectory = verb.GetValue(CreatedDirectory) is 1;
            madeShell = verb.GetValue(CreatedShell) is 1;
            WriteRegistration(shell!, null, null);
        }
        RemoveEmptyParents(user, madeDirectory, madeShell);
    }

    private static void RemoveEmptyParents(RegistryKey user, bool directory, bool shell)
    {
        if (shell) RemoveIfEmpty(user, UserShell);
        if (directory) RemoveIfEmpty(user, UserClasses + @"\Directory");
    }

    private static void RemoveIfEmpty(RegistryKey user, string path)
    {
        using (var key = user.OpenSubKey(path))
            if (key is not { ValueCount: 0, SubKeyCount: 0 }) return;
        user.DeleteSubKey(path, throwOnMissingSubKey: false);
    }

    internal static string? ReadRegistration(RegistryKey shell)
    {
        using var verb = shell.OpenSubKey(Verb);
        if (verb is null) return null;
        RequireOwner(verb);
        return verb.GetValue("SectorSystem.Executable") as string ?? "";
    }

    internal static void WriteRegistration(RegistryKey shell, RegistryKey? effective, string? executable)
    {
        if (executable is not null && !HasIndependentDefault(effective))
            throw new IOException("The current folder action cannot be verified. Windows defaults were preserved.");

        using (var existing = shell.OpenSubKey(Verb))
        {
            if (existing is not null) RequireOwner(existing);
        }
        if (executable is null)
        {
            shell.DeleteSubKeyTree(Verb, throwOnMissingSubKey: false);
            return;
        }

        if (!Path.IsPathFullyQualified(executable) || !File.Exists(executable) ||
            !string.Equals(Path.GetFileName(executable), "SectorSystem.exe", StringComparison.OrdinalIgnoreCase))
            throw new IOException("Open a copy of Sector System with a valid executable to add the command.");

        using var verb = shell.CreateSubKey(Verb);
        verb.SetValue(OwnerValue, Owner, RegistryValueKind.String);
        // Keep a partially written command out of the menu.
        verb.SetValue("ProgrammaticAccessOnly", "", RegistryValueKind.String);
        verb.SetValue("", "Open in Sector", RegistryValueKind.String);
        verb.SetValue("MultiSelectModel", "Single", RegistryValueKind.String);
        verb.SetValue("SectorSystem.Executable", executable, RegistryValueKind.String);
        using var command = verb.CreateSubKey("command");
        command.SetValue("", FolderCommand(executable), RegistryValueKind.String);
        verb.DeleteValue("ProgrammaticAccessOnly");
    }

    private static bool HasIndependentDefault(RegistryKey? shell)
    {
        if (shell is null) return false;
        string? current = shell.GetValue("") as string;
        if (string.Equals(current, "none", StringComparison.OrdinalIgnoreCase)) return true;

        if (string.IsNullOrEmpty(current)) current = "open";
        if (current.Contains('\\') || string.Equals(current, Verb, StringComparison.OrdinalIgnoreCase))
            return false;
        using var fallback = shell.OpenSubKey(current);
        return fallback is not null;
    }

    private static void RequireOwner(RegistryKey verb)
    {
        if (!string.Equals(verb.GetValue(OwnerValue) as string, Owner, StringComparison.Ordinal))
            throw new IOException("An existing Explorer command uses Sector's name. It was left unchanged.");
    }

    internal const string DefaultVerb = "EtherealProject3D.SectorSystem.DefaultFolder";
    internal enum FolderAction { Available, Unavailable, CurrentCopy, OtherCopy, Superseded }

    public static FolderAction GetFolderAction(string? executable)
    {
        using var user = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Registry64);
        using var classes = RegistryKey.OpenBaseKey(RegistryHive.ClassesRoot, RegistryView.Registry64);
        return ReadFolderAction(user, classes, executable);
    }

    internal static FolderAction ReadFolderAction(RegistryKey user, RegistryKey classes, string? executable)
    {
        using var shell = user.OpenSubKey(UserShell);
        using var verb = shell?.OpenSubKey(DefaultVerb);
        using var effective = classes.OpenSubKey(EffectiveShell);
        using var effectiveVerb = effective?.OpenSubKey(DefaultVerb);
        if (verb is not null)
        {
            RequireOwner(verb);
            if (!Equals(shell!.GetValue(""), DefaultVerb) || !Equals(effective?.GetValue(""), DefaultVerb))
                return FolderAction.Superseded;

            using var command = effectiveVerb?.OpenSubKey("command");
            return executable is not null && string.Equals(command?.GetValue("") as string,
                FolderCommand(executable), StringComparison.OrdinalIgnoreCase)
                ? FolderAction.CurrentCopy : FolderAction.OtherCopy;
        }

        // Only an absent per-user default can be restored by removing our value.
        using var explorerOpen = classes.OpenSubKey(@"Folder\shell\open\command");
        if (shell?.GetValue("") is not null || effectiveVerb is not null || explorerOpen is null ||
            !string.Equals(effective?.GetValue("") as string, "none", StringComparison.OrdinalIgnoreCase))
            return FolderAction.Unavailable;
        return FolderAction.Available;
    }

    private static string FolderCommand(string executable) => $"\"{executable}\" {PathArgument} \"%1\\.\"";

    internal static void EnableFolderDefault(RegistryKey user, RegistryKey classes, string executable)
    {
        if (!Path.IsPathFullyQualified(executable) || !File.Exists(executable) ||
            !string.Equals(Path.GetFileName(executable), "SectorSystem.exe", StringComparison.OrdinalIgnoreCase))
            throw new IOException("This copy of Sector cannot be registered.");

        if (ReadFolderAction(user, classes, executable) != FolderAction.Available)
            throw new IOException("Windows already has a folder action. Sector left it unchanged.");

        using var directory = user.OpenSubKey(UserClasses + @"\Directory");
        using var existingShell = user.OpenSubKey(UserShell);
        bool madeDirectory = directory is null;
        bool madeShell = existingShell is null;
        directory?.Dispose();
        existingShell?.Dispose();
        try
        {
            using var shell = user.CreateSubKey(UserShell);
            using var verb = shell.CreateSubKey(DefaultVerb);
            verb.SetValue(OwnerValue, Owner);
            verb.SetValue(CreatedDirectory, madeDirectory ? 1 : 0);
            verb.SetValue(CreatedShell, madeShell ? 1 : 0);
            verb.SetValue("", "Open folder in Sector");
            verb.SetValue("MultiSelectModel", "Single");
            using var command = verb.CreateSubKey("command");
            command.SetValue("", FolderCommand(executable));
            if (shell.GetValue("") is not null)
                throw new IOException("The folder action changed. Sector left the new default in place.");
            shell.SetValue("", DefaultVerb);

            using var merged = classes.OpenSubKey(EffectiveShell);
            using var mergedCommand = merged?.OpenSubKey(DefaultVerb + @"\command");
            if (!Equals(merged?.GetValue(""), DefaultVerb) ||
                !Equals(mergedCommand?.GetValue(""), command.GetValue("")))
                throw new IOException("Windows did not accept the Sector folder action.");
        }
        catch
        {
            RestoreFolderDefault(user);
            RemoveEmptyParents(user, madeDirectory, madeShell);
            throw;
        }
    }

    internal static void RestoreFolderDefault(RegistryKey user)
    {
        bool madeDirectory, madeShell;
        using (var shell = user.OpenSubKey(UserShell, writable: true))
        {
            using (var verb = shell?.OpenSubKey(DefaultVerb))
            {
                if (verb is null) return;
                RequireOwner(verb);
                madeDirectory = verb.GetValue(CreatedDirectory) is 1;
                madeShell = verb.GetValue(CreatedShell) is 1;
            }

            if (string.Equals(shell!.GetValue("") as string, DefaultVerb, StringComparison.OrdinalIgnoreCase))
                shell.DeleteValue("", throwOnMissingValue: false);
            shell.DeleteSubKeyTree(DefaultVerb);
        }
        RemoveEmptyParents(user, madeDirectory, madeShell);
    }

    public static void OpenInExplorer(string folder)
    {
        if (!StartupPolicy.TryNormalizeFolder(folder, out var path) || !Directory.Exists(path))
            throw new DirectoryNotFoundException("The current folder is unavailable.");

        Marshal.ThrowExceptionForHR(SHParseDisplayName(path, 0, out var item, 0, out _));
        try { Marshal.ThrowExceptionForHR(SHOpenFolderAndSelectItems(item, 0, 0, 0)); }
        finally { Marshal.FreeCoTaskMem(item); }
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int SHParseDisplayName(string path, nint bindingContext, out nint item, uint attributes, out uint result);
    [DllImport("shell32.dll", ExactSpelling = true)]
    private static extern int SHOpenFolderAndSelectItems(nint folder, uint count, nint items, uint flags);
    [DllImport("shell32.dll", ExactSpelling = true)]
    private static extern void SHChangeNotify(int eventId, uint flags, nint item1, nint item2);
}
