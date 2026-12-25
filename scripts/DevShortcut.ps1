# Deployment only. The caller supplies open Directory\shell keys so tests never
# need to change the user's real Windows folder associations.
function Set-SectorDevTargets {
    param(
        [string]$Shortcut, [string]$Executable, [string]$OldTarget, [string]$RegisteredTarget,
        [Microsoft.Win32.RegistryKey]$UserShell, [Microsoft.Win32.RegistryKey]$EffectiveShell,
        [string]$ContextTarget = $OldTarget
    )
    $folderVerb = 'EtherealProject3D.SectorSystem.DefaultFolder'
    $contextVerb = 'EtherealProject3D.SectorSystem.OpenFolder'
    $metadata = 'SectorSystem.Executable'
    $links = New-Object -ComObject WScript.Shell
    $writes = [Collections.Generic.Stack[object]]::new()

    function Get-SectorCommand($target) { '"' + $target + '" --open-folder "%1\."' }

    function Test-SectorCommand($shell, $verb, $target) {
        if (!$shell -or ($verb -eq $folderVerb -and $shell.GetValue('') -cne $verb)) { return $false }
        $action = $shell.OpenSubKey($verb)
        $command = $null
        try {
            if (!$action -or $action.GetValue('SectorSystem.Owner') -cne 'EtherealProject3D.SectorSystem') { return $false }
            if ($verb -eq $contextVerb -and (
                $null -ne $action.GetValue('ProgrammaticAccessOnly') -or $null -ne $action.GetValue('LegacyDisable') -or
                $action.GetValue($metadata) -ne $target -or $action.GetValueKind($metadata) -ne [Microsoft.Win32.RegistryValueKind]::String)) {
                return $false
            }
            $command = $action.OpenSubKey('command')
            return ($command -and $command.GetValue('') -eq (Get-SectorCommand $target) -and
                $command.GetValueKind('') -eq [Microsoft.Win32.RegistryValueKind]::String -and
                $null -eq $command.GetValue('DelegateExecute'))
        } finally {
            if ($command) { $command.Dispose() }
            if ($action) { $action.Dispose() }
        }
    }

    function Test-SectorRegistration($verb, $target) {
        return (Test-SectorCommand $UserShell $verb $target) -and (Test-SectorCommand $EffectiveShell $verb $target)
    }

    function Set-SectorValue($path, $name, $before, $after) {
        $key = $UserShell.OpenSubKey($path, $true)
        if (!$key) { throw 'The registration disappeared during deployment.' }
        $writes.Push([pscustomobject]@{ Key = $key; Name = $name; Before = $before; After = $after; Written = $false })
        if ($key.GetValue($name) -ne $before) { throw 'The registration changed during deployment.' }
        $key.SetValue($name, $after, [Microsoft.Win32.RegistryValueKind]::String)
        $writes.Peek().Written = $true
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

    $targets = [ordered]@{ $folderVerb = $RegisteredTarget; $contextVerb = $ContextTarget }
    $follow = @($targets.Keys | Where-Object { $targets[$_] -ne $Executable -and (Test-SectorRegistration $_ $targets[$_]) })
    $id = [guid]::NewGuid().ToString('N')
    $stage = Join-Path ([IO.Path]::GetDirectoryName($Shortcut)) "Sector Dev $id.lnk"
    $oldFolder = [IO.Directory]::GetParent($OldTarget)
    $backup = Join-Path $oldFolder.Parent.FullName ($oldFolder.Name + "-$id.lnk.backup")
    $replaced = $false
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
        foreach ($verb in $follow) {
            $previous = $targets[$verb]
            if (!(Test-SectorRegistration $verb $previous)) { throw 'The folder command changed during deployment.' }
            Set-SectorValue "$verb\command" '' (Get-SectorCommand $previous) (Get-SectorCommand $Executable)
            if ($verb -eq $contextVerb) {
                # Settings identifies the registered copy by this value.
                Set-SectorValue $verb $metadata $previous $Executable
            }
        }
        foreach ($verb in $follow) {
            if (!(Test-SectorRegistration $verb $Executable)) { throw "Windows did not accept the new target for $verb." }
        }
        $null = Assert-SectorLink $Shortcut $Executable
        [pscustomobject]@{
            Shortcut = $Executable
            ShortcutBackup = if ($replaced) { $backup }
            FolderCommandUpdated = $follow -contains $folderVerb
            FolderCommandMatches = Test-SectorRegistration $folderVerb $Executable
            ContextCommandUpdated = $follow -contains $contextVerb
            ContextCommandMatches = Test-SectorRegistration $contextVerb $Executable
        }
    } catch {
        try {
            foreach ($write in $writes) {
                try {
                    if ($write.Written -and $write.Key.GetValue($write.Name) -eq $write.After) {
                        $write.Key.SetValue($write.Name, $write.Before)
                    }
                } catch { Write-Warning "Could not roll back $($write.Key.Name). $_" }
            }
        } finally {
            if ($replaced -and $links.CreateShortcut($Shortcut).TargetPath -eq $Executable) {
                [IO.File]::Copy($backup, $Shortcut, $true)
            }
        }
        throw
    } finally {
        foreach ($write in $writes) { $write.Key.Dispose() }
        if ([IO.File]::Exists($stage)) { [IO.File]::Delete($stage) }
    }
}
