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
    Assert-DevTest (!$result.FolderCommandUpdated -and !$result.FolderCommandMatches -and !$result.ContextCommandUpdated -and
        $ws.CreateShortcut($link).TargetPath -eq $new) 'Shortcut updates without re-enabling a restored folder action'

    $contextVerb = 'EtherealProject3D.SectorSystem.OpenFolder'
    $metadata = 'SectorSystem.Executable'
    foreach ($shell in $user,$stale) {
        $shell.SetValue('', $verb)
        $item = $shell.CreateSubKey($contextVerb)
        $item.SetValue('SectorSystem.Owner', $owner)
        $item.SetValue($metadata, $old)
        $item.SetValue('SectorSystem.CreatedShell', 1)
        $child = $item.CreateSubKey('command')
        $child.SetValue('', $before)
        $child.Dispose()
        $item.Dispose()
    }
    $context = $user.OpenSubKey($contextVerb, $true)
    $launch = $context.OpenSubKey('command', $true)
    $result = Set-SectorDevTargets $link $new $new $new $reader $reader $old
    Assert-DevTest ($result.ContextCommandUpdated -and $result.ContextCommandMatches -and !$result.FolderCommandUpdated -and
        $result.FolderCommandMatches -and $launch.GetValue('') -eq $after -and $context.GetValue($metadata) -eq $new -and
        $context.GetValue('SectorSystem.CreatedShell') -eq 1 -and !$result.ShortcutBackup) 'Context-only catch-up updates Settings and the launch command'

    $result = Set-SectorDevTargets $link $old $new $new $reader $reader
    Assert-DevTest ($result.ContextCommandUpdated -and $result.FolderCommandUpdated -and
        $result.ContextCommandMatches -and $result.FolderCommandMatches -and $ws.CreateShortcut($link).TargetPath -eq $old) 'Both opted-in commands follow the shortcut'
    $failed = $false
    try { Set-SectorDevTargets $link $new $old $old $reader $stale }
    catch { if ($_.Exception.Message -notlike 'Windows did not accept*') { throw }; $failed = $true }
    Assert-DevTest ($failed -and $ws.CreateShortcut($link).TargetPath -eq $old -and $command.GetValue('') -eq $before -and
        $launch.GetValue('') -eq $before -and $context.GetValue($metadata) -eq $old) 'Failed verification rolls back both commands, metadata and shortcut'

    $user.DeleteValue('')
    $result = Set-SectorDevTargets $link $new $old $old $reader $reader
    Assert-DevTest ($result.ContextCommandUpdated -and !$result.FolderCommandUpdated -and $null -eq $user.GetValue('') -and
        $command.GetValue('') -eq $before) 'Open in Sector follows independently after restoring File Explorer'
    $result = Set-SectorDevTargets $link $new $new $new $reader $reader
    Assert-DevTest ($result.ContextCommandMatches -and !$result.ContextCommandUpdated) 'Repeated context deployment is a no-op'

    $user.SetValue('', $verb)
    $command.SetValue('', $after)
    foreach ($reason in 'foreign owner','disabled','other copy','mismatched metadata','delegated command') {
        switch ($reason) {
            'foreign owner' { $context.SetValue('SectorSystem.Owner','Other') }
            'disabled' { $context.SetValue('ProgrammaticAccessOnly','') }
            'other copy' { $launch.SetValue('', $other); $context.SetValue($metadata, 'C:\Other\SectorSystem.exe') }
            'mismatched metadata' { $context.SetValue($metadata, $old) }
            'delegated command' { $launch.SetValue('DelegateExecute','Other') }
        }
        $original = $launch.GetValue('')
        $stored = $context.GetValue($metadata)
        $result = Set-SectorDevTargets $link $old $new $new $reader $reader
        Assert-DevTest ($result.FolderCommandUpdated -and !$result.ContextCommandUpdated -and $launch.GetValue('') -eq $original -and
            $context.GetValue($metadata) -eq $stored) "Keep context registration untouched for $reason"
        $context.SetValue('SectorSystem.Owner',$owner)
        $context.DeleteValue('ProgrammaticAccessOnly', $false)
        $launch.DeleteValue('DelegateExecute', $false)
        $launch.SetValue('', $after)
        $context.SetValue($metadata, $new)
        $null = Set-SectorDevTargets $link $new $old $old $reader $reader
    }
} finally {
    foreach ($handle in $launch,$context,$reader,$command,$action,$user,$stale,$root) {
        if ($handle) { $handle.Dispose() }
    }
    if ($dir.Name -like 'SectorDevLink-*' -and $dir.Parent.FullName -eq [IO.Path]::TrimEndingDirectorySeparator([IO.Path]::GetTempPath())) {
        [Microsoft.Win32.Registry]::CurrentUser.DeleteSubKeyTree($fixture, $false)
        [IO.Directory]::Delete($dir.FullName, $true)
    }
}
