# Deployment only. The caller supplies open Directory\shell keys so tests never
# need to change the user's real Windows folder associations.
function Set-SectorDevTargets {
    param(
        [string]$Shortcut, [string]$Executable, [string]$OldTarget, [string]$RegisteredTarget,
        [Microsoft.Win32.RegistryKey]$UserShell, [Microsoft.Win32.RegistryKey]$EffectiveShell
    )
    $verb = 'EtherealProject3D.SectorSystem.DefaultFolder'
    $before = '"' + $RegisteredTarget + '" --open-folder "%1\."'
    $after = '"' + $Executable + '" --open-folder "%1\."'
    $links = New-Object -ComObject WScript.Shell

    function Test-SectorCommand($shell, $expected) {
        if (!$shell -or $shell.GetValue('') -cne $verb) { return $false }
        $action = $shell.OpenSubKey($verb)
        $command = $null
        try {
            if (!$action -or $action.GetValue('SectorSystem.Owner') -cne 'EtherealProject3D.SectorSystem') { return $false }
            $command = $action.OpenSubKey('command')
            return ($command -and $command.GetValue('') -eq $expected -and
                $command.GetValueKind('') -eq [Microsoft.Win32.RegistryValueKind]::String -and
                $null -eq $command.GetValue('DelegateExecute'))
        } finally {
            if ($command) { $command.Dispose() }
            if ($action) { $action.Dispose() }
        }
    }

    function Assert-SectorLink($path, $target) {
        if (!(Test-Path -LiteralPath $path -PathType Leaf)) { throw 'Missing development shortcut.' }
        $link = $links.CreateShortcut($path)
        if ($link.TargetPath -ne $target -or $link.Arguments -or
            $link.WorkingDirectory -ne [IO.Path]::GetDirectoryName($target)) {
            throw 'Unexpected development shortcut. Check its target, arguments and working directory.'
        }
        return $link
    }

    $follow = (Test-SectorCommand $UserShell $before) -and (Test-SectorCommand $EffectiveShell $before)
    $id = [guid]::NewGuid().ToString('N')
    $stage = Join-Path ([IO.Path]::GetDirectoryName($Shortcut)) "Sector Dev $id.lnk"
    $oldFolder = [IO.Directory]::GetParent($OldTarget)
    $backup = Join-Path $oldFolder.Parent.FullName ($oldFolder.Name + "-$id.lnk.backup")
    $replaced = $false
    $changed = $false
    $key = $null
    try {
        $link = Assert-SectorLink $Shortcut $OldTarget
        if ($OldTarget -ne $Executable) {
            $newLink = $links.CreateShortcut($stage)
            $newLink.TargetPath = $Executable
            $newLink.WorkingDirectory = [IO.Path]::GetDirectoryName($Executable)
            $newLink.IconLocation = "$Executable,0"
            $newLink.Description = "Sector System Dev ($([IO.Directory]::GetParent($Executable).Name))"
            $newLink.WindowStyle = $link.WindowStyle
            $newLink.Save()
            $null = Assert-SectorLink $stage $Executable
            $null = Assert-SectorLink $Shortcut $OldTarget
            [IO.File]::Copy($Shortcut, $backup)
            [IO.File]::Replace($stage, $Shortcut, [NullString]::Value)
            $replaced = $true
        }
        if ($follow -and $before -ne $after) {
            $key = $UserShell.OpenSubKey("$verb\command", $true)
            if (!$key -or !(Test-SectorCommand $UserShell $before) -or !(Test-SectorCommand $EffectiveShell $before)) {
                throw 'The folder command changed during deployment.'
            }
            $key.SetValue('', $after, [Microsoft.Win32.RegistryValueKind]::String)
            $changed = $true
            if (!(Test-SectorCommand $UserShell $after) -or !(Test-SectorCommand $EffectiveShell $after)) {
                throw 'Windows did not accept the new folder target.'
            }
        }
        $null = Assert-SectorLink $Shortcut $Executable
        [pscustomobject]@{
            Shortcut = $Executable
            ShortcutBackup = if ($replaced) { $backup }
            FolderCommandUpdated = $changed
            FolderCommandMatches = (Test-SectorCommand $UserShell $after) -and (Test-SectorCommand $EffectiveShell $after)
        }
    } catch {
        try {
            if ($changed -and $key.GetValue('') -eq $after) { $key.SetValue('', $before) }
        } finally {
            if ($replaced -and $links.CreateShortcut($Shortcut).TargetPath -eq $Executable) {
                [IO.File]::Copy($backup, $Shortcut, $true)
            }
        }
        throw
    } finally {
        if ($key) { $key.Dispose() }
        if ([IO.File]::Exists($stage)) { [IO.File]::Delete($stage) }
    }
}
