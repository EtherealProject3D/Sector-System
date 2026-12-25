using System.Runtime.InteropServices;

namespace SectorSystem.Services;

// Windows draws the classic popup separately from the DWM title bar.
// These optional UXTheme exports aren't a published contract. Keep their use
// process-local, restrict it to Windows 11 and leave high contrast to Windows.
internal static class NativeMenuTheme
{
    internal enum Mode { Default, AllowDark, ForceDark, ForceLight }
    internal static Mode? Applied { get; private set; }
    private static bool unavailable;

    internal static void Apply(bool dark, bool highContrast)
    {
        if (unavailable || !OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000)) return;
        var mode = highContrast ? Mode.Default : dark ? Mode.ForceDark : Mode.ForceLight;
        if (Applied == mode) return;
        try
        {
            SetPreferredAppMode(mode);
            FlushMenuThemes();
            Applied = mode;
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
            unavailable = true;
        }
    }

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("uxtheme.dll", EntryPoint = "#135", ExactSpelling = true)]
    private static extern Mode SetPreferredAppMode(Mode mode);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("uxtheme.dll", EntryPoint = "#136", ExactSpelling = true)]
    private static extern void FlushMenuThemes();
}
