#Requires -Version 7.0
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/DevShortcut.ps1"
$dir = [IO.Directory]::CreateTempSubdirectory('SectorDevLink-')
$fixture = 'Software\' + $dir.Name
$verb = 'EtherealProject3D.SectorSystem.DefaultFolder'
$owner = 'EtherealProject3D.SectorSystem'
$old = Join-Path $dir.FullName 'test old\SectorSystem.exe'
$new = Join-Path $dir.FullName 'test new\SectorSystem.exe'
$before = '"' + $old + '" --open-folder "%1\."'
$after = '"' + $new + '" --open-folder "%1\."'
$link = Join-Path $dir.FullName 'test.lnk'
$ws = New-Object -ComObject WScript.Shell
function Assert-DevTest($condition, $label) {
    if (!$condition) { throw "Failed: $label" }
    Write-Host "PASS: $label"
}
function New-TestCommand($key) {
    $key.SetValue('', $verb)
    $action = $key.CreateSubKey($verb)
    $action.SetValue('SectorSystem.Owner', $owner)
    $command = $action.CreateSubKey('command')
    $command.SetValue('', $before)
    $command.Dispose()
    $action.Dispose()
}

try {
    foreach ($path in $old, $new) {
        $null = [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($path))
        [IO.File]::WriteAllText($path, '')
    }
    $lnk = $ws.CreateShortcut($link)
    $lnk.TargetPath = $old
    $lnk.WorkingDirectory = [IO.Path]::GetDirectoryName($old)
    $lnk.Save()

    $root = [Microsoft.Win32.Registry]::CurrentUser.CreateSubKey($fixture)
    $user = $root.CreateSubKey('User')
    $stale = $root.CreateSubKey('Stale')
    New-TestCommand $user
    New-TestCommand $stale
    $action = $user.OpenSubKey($verb, $true)
    $command = $action.OpenSubKey('command', $true)
    $reader = $root.OpenSubKey('User')

    $failed = $false
    try { Set-SectorDevTargets $link $new $old $old $reader $stale }
    catch { if ($_.Exception.Message -notlike 'Windows did not accept*') { throw }; $failed = $true }
    Assert-DevTest ($failed -and $ws.CreateShortcut($link).TargetPath -eq $old -and $command.GetValue('') -eq $before) 'Stale merged command rolls back both targets'

    $result = Set-SectorDevTargets $link $new $old $old $reader $reader
    Assert-DevTest ($result.FolderCommandUpdated -and $result.FolderCommandMatches -and
        $command.GetValue('') -eq $after -and $ws.CreateShortcut($link).TargetPath -eq $new -and
        [IO.File]::Exists($result.ShortcutBackup)) 'Shortcut and owned command move together with a backup'
    $command.SetValue('', $before)
    $result = Set-SectorDevTargets $link $new $new $old $reader $reader
    Assert-DevTest ($result.FolderCommandUpdated -and !$result.ShortcutBackup -and $command.GetValue('') -eq $after) 'Catch-up preserves an already correct shortcut'
    $result = Set-SectorDevTargets $link $new $new $new $reader $reader
    Assert-DevTest (!$result.FolderCommandUpdated -and $result.FolderCommandMatches) 'Repeated deployment changes nothing'

    $action.SetValue('SectorSystem.Owner','Other')
    $result = Set-SectorDevTargets $link $old $new $new $reader $reader
    Assert-DevTest (!$result.FolderCommandUpdated -and $command.GetValue('') -eq $after) 'Foreign owner preserved'
    $action.SetValue('SectorSystem.Owner',$owner)
    $other = '"C:\Other\SectorSystem.exe" --open-folder "%1\."'
    $command.SetValue('', $other)
    $result = Set-SectorDevTargets $link $new $old $old $reader $reader
    Assert-DevTest (!$result.FolderCommandUpdated -and $command.GetValue('') -eq $other) 'Different registered copy preserved'
    $command.SetValue('', $after)
    $user.SetValue('', 'Other')
    $result = Set-SectorDevTargets $link $old $new $new $reader $reader
    Assert-DevTest (!$result.FolderCommandUpdated -and $user.GetValue('') -eq 'Other' -and $command.GetValue('') -eq $after) 'Superseding default preserved'
    $result = Set-SectorDevTargets $link $new $old $old $null $null
    Assert-DevTest (!$result.FolderCommandUpdated -and !$result.FolderCommandMatches -and
        $ws.CreateShortcut($link).TargetPath -eq $new) 'Shortcut updates without re-enabling a restored folder action'
} finally {
    foreach ($handle in $reader,$command,$action,$user,$stale,$root) {
        if ($handle) { $handle.Dispose() }
    }
    if ($dir.Name -like 'SectorDevLink-*' -and $dir.Parent.FullName -eq [IO.Path]::TrimEndingDirectorySeparator([IO.Path]::GetTempPath())) {
        [Microsoft.Win32.Registry]::CurrentUser.DeleteSubKeyTree($fixture, $false)
        [IO.Directory]::Delete($dir.FullName, $true)
    }
}
