namespace SectorSystem.Services;
public static class ItemOperations
{
    [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet=System.Runtime.InteropServices.CharSet.Unicode, SetLastError=true)]
    private static extern bool CreateDirectoryW(string path, IntPtr securityAttributes);

    public static string CreateFolder(string parent, string name)
    {
        if (!Path.IsPathFullyQualified(parent) || !Directory.Exists(parent))
            throw new DirectoryNotFoundException("Open an existing folder first.");
        if (!IsValidWindowsName(name))
            throw new ArgumentException("Enter a valid Windows folder name.");
        var target = Path.Combine(parent, name);
        if (!CreateDirectoryW(target, IntPtr.Zero))
        {
            var error = System.Runtime.InteropServices.Marshal.GetLastWin32Error();
            throw new IOException(error is 80 or 183 ? "That name already exists. Choose another name." : new System.ComponentModel.Win32Exception(error).Message);
        }
        return target;
    }

    internal static bool IsValidWindowsName(string name) =>
        !string.IsNullOrWhiteSpace(name) && name.Length <= 255 && !name.EndsWith('.') && !name.EndsWith(' ') &&
        !name.Any(character => character < ' ' || "<>:\"/\\|?*".Contains(character)) &&
        !System.Text.RegularExpressions.Regex.IsMatch(name,
            @"^(CON|PRN|AUX|NUL|CONIN\$|CONOUT\$|(?:COM|LPT)[0-9¹²³]) *(\.|$)",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant);

    [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode,
        SetLastError = true, ExactSpelling = true)]
    private static extern bool MoveFileExW(string source, string target, uint flags);

    internal static void MoveWithoutOverwrite(string source, string target, bool directory)
    {
        if (OperatingSystem.IsWindows())
        {
            // Keep the move on the same volume and leave replacement disabled.
            if (!MoveFileExW(source, target, 0))
                throw new IOException(new System.ComponentModel.Win32Exception(
                    System.Runtime.InteropServices.Marshal.GetLastWin32Error()).Message);
        }
        else if (directory) Directory.Move(source, target);
        else File.Move(source, target);
    }

    public static string Rename(string source, string name)
    {
        var leaf = name.Trim();
        if (leaf.Length == 0 || leaf is "." or ".." || leaf.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0
            || leaf.Contains('/') || leaf.Contains('\\')) throw new ArgumentException("Enter a valid file name, without a folder path.");
        source = Path.GetFullPath(source);
        var target = Path.Combine(Path.GetDirectoryName(source) ?? throw new ArgumentException("A drive root cannot be renamed here."), leaf);
        if (source == target) return source;
        if (Directory.Exists(source)) Directory.Move(source, target);
        else File.Move(source, target); // Never overwrite an existing destination.
        return target;
    }
}
