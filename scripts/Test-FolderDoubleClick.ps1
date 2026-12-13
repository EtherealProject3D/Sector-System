param([Parameter(Mandatory)][string]$Executable)
$ErrorActionPreference = 'Stop'
if ($env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_ENVIRONMENT -ne 'github-hosted') {
    throw 'This test requires a disposable GitHub-hosted Windows profile.'
}
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
Add-Type @"
using System;
using System.Runtime.InteropServices;
public static class FolderClickProbe {
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr window);
    [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] public static extern void mouse_event(uint flags, uint x, uint y, uint data, IntPtr extra);
}
"@

function Wait-For($description, [scriptblock]$probe) {
    $deadline = [DateTime]::UtcNow.AddSeconds(75)
    do {
        $result = & $probe
        if ($result) { return $result }
        Start-Sleep -Milliseconds 250
    } while ([DateTime]::UtcNow -lt $deadline)
    throw "Timed out waiting for $description."
}

function Find-Element($parent, [string]$name) {
    $condition = New-Object Windows.Automation.PropertyCondition(
        [Windows.Automation.AutomationElement]::NameProperty, $name)
    $parent.FindFirst([Windows.Automation.TreeScope]::Descendants, $condition)
}


function Find-ProcessWindows([int]$processId) {
    $condition = [Windows.Automation.PropertyCondition]::new(
        [Windows.Automation.AutomationElement]::ProcessIdProperty, $processId)
    $desktop.FindAll([Windows.Automation.TreeScope]::Children, $condition)
}

function Use-Button($parent, [string]$name) {
    $button = Wait-For $name { Find-Element $parent $name }
    $button.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
}

function Read-FolderDefaults {
    foreach ($hive in 'ClassesRoot', 'CurrentUser') {
        $root = if ($hive -eq 'ClassesRoot') { [Microsoft.Win32.Registry]::ClassesRoot } else { [Microsoft.Win32.Registry]::CurrentUser }
        $prefix = if ($hive -eq 'CurrentUser') { 'Software\Classes\' } else { '' }
        foreach ($class in 'Directory', 'Folder', 'Drive') {
            foreach ($suffix in '\shell', '\shell\open\command', '\shell\explore\command') {
                $key = $root.OpenSubKey($prefix + $class + $suffix)
                if (!$key) { "$hive/$class/$suffix missing"; continue }
                try {
                    $values = foreach ($name in ($key.GetValueNames() | Sort-Object)) {
                        "$name=$($key.GetValue($name))"
                    }
                    "$hive/$class/$suffix $($values -join '|')"
                } finally { $key.Dispose() }
            }
        }
    }
}

function Find-Explorer([string]$path) {
    foreach ($window in $shell.Windows()) {
        if ($window.Document.Folder.Self.Path -eq $path) { return $window }
    }
}

function Double-ClickFolder($window, [string]$name) {
    $handle = [IntPtr]$window.HWND
    $root = [Windows.Automation.AutomationElement]::FromHandle($handle)
    $null = [FolderClickProbe]::SetForegroundWindow($handle)
    $item = Wait-For "Explorer folder $name" { Find-Element $root $name }
    $point = $item.GetClickablePoint()
    if (![FolderClickProbe]::SetCursorPos([int]$point.X, [int]$point.Y)) {
        throw 'Could not position the pointer on the Explorer folder.'
    }
    foreach ($click in 1..2) {
        [FolderClickProbe]::mouse_event(2, 0, 0, 0, [IntPtr]::Zero)
        [FolderClickProbe]::mouse_event(4, 0, 0, 0, [IntPtr]::Zero)
        Start-Sleep -Milliseconds 90
    }
}

$path = (Resolve-Path -LiteralPath $Executable).Path
$baseline = @(Read-FolderDefaults) -join [Environment]::NewLine
$shell = New-Object -ComObject Shell.Application
$fixture = Join-Path $env:RUNNER_TEMP ('Sector folder probe ' + [guid]::NewGuid().ToString('N'))
$childName = 'Open in Sector probe'
$marker = 'Sector found this exact folder.txt'
$child = Join-Path $fixture $childName
[IO.Directory]::CreateDirectory($child) | Out-Null
[IO.File]::WriteAllText((Join-Path $child $marker), 'folder double-click fixture')
$env:SECTOR_TEST_FOLDER_DEFAULT = '1'
$prototype = Start-Process -FilePath $path -WorkingDirectory (Split-Path $path) -PassThru
Remove-Item Env:\SECTOR_TEST_FOLDER_DEFAULT
$settings = $null
try {
    $desktop = [Windows.Automation.AutomationElement]::RootElement
    $gear = Wait-For 'Sector Settings button' {
        if ($prototype.HasExited) { throw "Sector exited with $($prototype.ExitCode)." }
        $condition = [Windows.Automation.PropertyCondition]::new(
            [Windows.Automation.AutomationElement]::AutomationIdProperty, 'SettingsButton')
        foreach ($window in (Find-ProcessWindows $prototype.Id)) {
            $button = $window.FindFirst([Windows.Automation.TreeScope]::Descendants, $condition)
            if ($button) { return $button }
        }
    }
    $gear.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
    $settings = Wait-For 'Sector settings window' {
        Find-ProcessWindows $prototype.Id | Where-Object { $_.Current.Name -like 'Settings*' } | Select-Object -First 1
    }
    $category = Wait-For 'File operations category' { Find-Element $settings 'File operations' }
    $category.GetCurrentPattern([Windows.Automation.SelectionItemPattern]::Pattern).Select()

    Write-Host 'Sector Settings opened to File operations.'
    Start-Process "$env:WINDIR\explorer.exe" -ArgumentList ('"{0}"' -f $fixture)
    $explorer = Wait-For 'Explorer fixture parent' { Find-Explorer $fixture }
    Use-Button $settings 'Use Sector to open folders'
    $null = Wait-For 'Sector folder registration' {
        [Microsoft.Win32.Registry]::GetValue('HKEY_CLASSES_ROOT\Directory\shell', '', '') -eq
            'EtherealProject3D.SectorSystem.DefaultFolder'
    }
    Write-Host 'Sector registered as the default filesystem folder action in the disposable profile.'
    Double-ClickFolder $explorer $childName
    $findSectorTarget = {
        foreach ($process in (Get-Process SectorSystem -ErrorAction SilentlyContinue)) {
            if ($process.Id -ne $prototype.Id) {
                foreach ($root in (Find-ProcessWindows $process.Id)) {
                    $element = Find-Element $root $marker
                    if ($element) { return $element }
                }
            }
        }
    }
    $clickOpenedSector = $false
    $openDeadline = [DateTime]::UtcNow.AddSeconds(18)
    do {
        if (& $findSectorTarget) { $clickOpenedSector = $true; break }
        if (Find-Explorer $child) { break }
        Start-Sleep -Milliseconds 250
    } while ([DateTime]::UtcNow -lt $openDeadline)
    if ($clickOpenedSector) {
        Write-Host 'Explorer double-click opened the exact folder in Sector.'
    } elseif (Find-Explorer $child) {
        Write-Host 'Explorer double-click opened the folder inside File Explorer while the override was active.'
    } else {
        Write-Host 'Explorer double-click produced no observable folder window.'
    }

    $shellOpenedSector = $false
    if (!$clickOpenedSector) {
        $entry = $shell.NameSpace($fixture).ParseName($childName)
        $entry.InvokeVerb()
        $shellDeadline = [DateTime]::UtcNow.AddSeconds(18)
        do {
            if (& $findSectorTarget) { $shellOpenedSector = $true; break }
            Start-Sleep -Milliseconds 250
        } while ([DateTime]::UtcNow -lt $shellDeadline)
        Write-Host "Shell default verb opened Sector: $shellOpenedSector"
    }

    Use-Button $settings 'Restore File Explorer'
    $null = Wait-For 'the exact original folder defaults' {
        ((@(Read-FolderDefaults) -join [Environment]::NewLine) -ceq $baseline)
    }
    Write-Host 'Restore File Explorer recovered the original per-user and effective registry values.'

    $alreadyOpen = Find-Explorer $child
    if ($alreadyOpen) { $alreadyOpen.Navigate($fixture) }
    if (!(Find-Explorer $fixture)) {
        Start-Process "$env:WINDIR\explorer.exe" -ArgumentList ('"{0}"' -f $fixture)
    }
    $explorer = Wait-For 'Explorer fixture parent after restore' { Find-Explorer $fixture }
    Double-ClickFolder $explorer $childName
    $null = Wait-For 'the restored File Explorer folder' { Find-Explorer $child }
    Write-Host 'The post-restore double-click opened the target in File Explorer.'
    if (!$clickOpenedSector) { throw 'The prototype did not redirect the Explorer double-click.' }

    # The ordinary default command remains Explorer after restoring.
    $entry = $shell.NameSpace($fixture).ParseName($childName)
    $entry.InvokeVerb()
} finally {
    if ($settings -and [Microsoft.Win32.Registry]::GetValue('HKEY_CLASSES_ROOT\Directory\shell', '', '') -eq
            'EtherealProject3D.SectorSystem.DefaultFolder') {
        Use-Button $settings 'Restore File Explorer'
    }
}
