#Requires -Version 7.0
param([Parameter(Mandatory)][string]$Executable)
$ErrorActionPreference = 'Stop'
if ($env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_ENVIRONMENT -ne 'github-hosted' -or
    $env:GITHUB_JOB -ne 'folder-activation') {
    throw 'Only the disposable Windows 11 package job may run this desktop contrast test.'
}

# Preserve the runner's scheme and every unrelated accessibility flag.
Add-Type -TypeDefinition @"
using System;
using System.Runtime.InteropServices;
using System.ComponentModel;

[StructLayout(LayoutKind.Sequential)]
public struct ContrastState {
    public uint size, flags;
    public IntPtr scheme;

    [DllImport("user32.dll", EntryPoint="SystemParametersInfoW", SetLastError=true, ExactSpelling=true)]
    static extern bool Apply(uint action, uint size, ref ContrastState state, uint options);
    // Read flags once. Leave scheme selection to Windows on both transitions.
    // Never pass a scheme pointer returned by GET back to SET or free it after SET.
    static uint ReadFlags() {
        var value = new ContrastState { size = (uint)Marshal.SizeOf<ContrastState>() };
        if (!Apply(0x42, value.size, ref value, 0)) throw new Win32Exception();
        return value.flags;
    }
    static readonly uint initialFlags = ReadFlags();

    public static void Set(bool enable) {
        var value = new ContrastState {
            size = (uint)Marshal.SizeOf<ContrastState>(),
            flags = enable ? initialFlags | 1u : initialFlags & ~1u
        };
        if (!Apply(0x43, value.size, ref value, 2)) throw new Win32Exception();
    }
}
"@

function Read-SectorMenu {
    $report = & "$PSScriptRoot/Measure-Performance.ps1" -Executable $Executable -FirstMenu File -Trials 1 | ConvertFrom-Json
    $sample = $report.Trials[0]
    Write-Host "High contrast $($sample.HighContrast), native theme $($sample.MenuTheme), entries $($sample.FirstCommands)"
    if ($null -eq $sample.HighContrast -or !$sample.MenuTheme) { throw 'No menu theme evidence.' }
    if ($sample.HighContrast -and $sample.MenuTheme -notin 'Default','System') { throw 'Menu forced a theme in high contrast.' }
    if (!$sample.HighContrast -and $sample.MenuTheme -notin 'ForceDark','ForceLight','System') { throw 'Menu retained contrast fallback.' }
    $sample
}

$initial = Read-SectorMenu
try {
    [ContrastState]::Set(!$initial.HighContrast)
    $changed = Read-SectorMenu
    if ($changed.HighContrast -eq $initial.HighContrast) { throw 'The packaged app did not observe the contrast change.' }
} finally {
    [ContrastState]::Set($initial.HighContrast)
}
$restored = Read-SectorMenu
if ($restored.HighContrast -ne $initial.HighContrast -or $restored.MenuTheme -ne $initial.MenuTheme) {
    throw 'The original menu mode did not return.'
}
