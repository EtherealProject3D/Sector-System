#Requires -Version 7.0
# Run after verifying the extracted dev payload. This never opts a user in.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Executable,
    # For a one-time catch-up when the shortcut was already updated independently.
    [string]$PreviousRegisteredExecutable,
    [string]$PreviousContextExecutable
)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/DevShortcut.ps1"
$root = Join-Path $env:LOCALAPPDATA 'Programs\SectorSystemDev'
$shortcut = Join-Path ([Environment]::GetFolderPath('DesktopDirectory')) 'Sector System Dev.lnk'

function Resolve-SectorDevBuild([string]$path) {
    if (![IO.Path]::IsPathFullyQualified($path)) { throw 'Expected a fully qualified dev path.' }
    $file = Get-Item -LiteralPath $path
    if ($file.Name -ne 'SectorSystem.exe' -or $file.Directory.Parent.FullName -ne $root -or
        ($file.Attributes -bor $file.Directory.Attributes -bor $file.Directory.Parent.Attributes) -band [IO.FileAttributes]::ReparsePoint -or
        $file.VersionInfo.ProductVersion -cnotmatch '^(\d+\.\d+\.\d+-dev\.\d+)\+([0-9a-f]{7})[0-9a-f]{33}$' -or
        $file.Directory.Name -cne "$($Matches[1])-$($Matches[2])") {
        throw "Expected a clean versioned Sector dev copy under $root."
    }
    $file.FullName
}

if (!('SectorDevNotify' -as [type])) {
    Add-Type -TypeDefinition 'using System;using System.Runtime.InteropServices;public static class SectorDevNotify{[DllImport("shell32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]public static extern void SHChangeNotify(int evt,uint flags,string item,IntPtr other);}'
}
$gate = [Threading.Mutex]::new($false, 'Local\EtherealProject3D.SectorSystem.OpenFolderRegistration')
$entered = $false
$user = $effective = $null
try {
    try { $entered = $gate.WaitOne(2000) } catch [Threading.AbandonedMutexException] { $entered = $true }
    if (!$entered) { throw 'Another Sector window is updating the folder command.' }
    $target = Resolve-SectorDevBuild $Executable
    $link = (New-Object -ComObject WScript.Shell).CreateShortcut($shortcut)
    $old = Resolve-SectorDevBuild $link.TargetPath
    $registered = $old
    if ($PreviousRegisteredExecutable -or $PreviousContextExecutable) {
        if ($target -ne $old) { throw 'Catch-up requires an already updated shortcut.' }
    }
    $context = $old
    if ($PreviousRegisteredExecutable) { $registered = Resolve-SectorDevBuild $PreviousRegisteredExecutable }
    if ($PreviousContextExecutable) { $context = Resolve-SectorDevBuild $PreviousContextExecutable }
    $user = [Microsoft.Win32.Registry]::CurrentUser.OpenSubKey('Software\Classes\Directory\shell')
    $effective = [Microsoft.Win32.Registry]::ClassesRoot.OpenSubKey('Directory\shell')
    $result = Set-SectorDevTargets $shortcut $target $old $registered $user $effective $context
    if ($result.FolderCommandUpdated -or $result.ContextCommandUpdated) { [SectorDevNotify]::SHChangeNotify(0x08000000, 0, $null, [IntPtr]::Zero) }
    if ($result.ShortcutBackup) { [SectorDevNotify]::SHChangeNotify(0x2000, 0x1005, $shortcut, [IntPtr]::Zero) }
    $result
} finally {
    if ($effective) { $effective.Dispose() }
    if ($user) { $user.Dispose() }
    if ($entered) { $gate.ReleaseMutex() }
    $gate.Dispose()
}
