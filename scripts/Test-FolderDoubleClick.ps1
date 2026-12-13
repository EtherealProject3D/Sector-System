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
    $deadline = [DateTime]::UtcNow.AddSeconds(25)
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
$prototype = Start-Process -FilePath $path -PassThru
Remove-Item Env:\SECTOR_TEST_FOLDER_DEFAULT
$settings = $null
try {
    $app = Wait-For 'Sector main window' {
        $prototype.Refresh()
        if ($prototype.HasExited) { throw "Sector exited with $($prototype.ExitCode)." }
        if ($prototype.MainWindowHandle -ne [IntPtr]::Zero) {
            [Windows.Automation.AutomationElement]::FromHandle($prototype.MainWindowHandle)
        }
    }
    Use-Button $app 'Settings'
    $desktop = [Windows.Automation.AutomationElement]::RootElement
    $settings = Wait-For 'Sector settings' {
        $windows = $desktop.FindAll([Windows.Automation.TreeScope]::Children,
            [Windows.Automation.Condition]::TrueCondition)
        foreach ($window in $windows) {
            if ($window.Current.ProcessId -eq $prototype.Id -and $window.Current.Name -like 'Settings*') {
                $window
                break
            }
        }
    }
    $category = Wait-For 'File operations category' { Find-Element $settings 'File operations' }
    $category.GetCurrentPattern([Windows.Automation.SelectionItemPattern]::Pattern).Select()

    Start-Process "$env:WINDIR\explorer.exe" -ArgumentList ('"{0}"' -f $fixture)
    $explorer = Wait-For 'Explorer fixture parent' { Find-Explorer $fixture }
    Use-Button $settings 'Use Sector to open folders'
    $null = Wait-For 'Sector folder registration' {
        [Microsoft.Win32.Registry]::GetValue('HKEY_CLASSES_ROOT\Directory\shell', '', '') -eq
            'EtherealProject3D.SectorSystem.DefaultFolder'
    }
    Double-ClickFolder $explorer $childName
    $null = Wait-For 'the expected file rendered in a second Sector window' {
        foreach ($process in (Get-Process SectorSystem -ErrorAction SilentlyContinue)) {
            if ($process.Id -ne $prototype.Id -and $process.MainWindowHandle -ne [IntPtr]::Zero -and $process.Path -eq $path) {
                $root = [Windows.Automation.AutomationElement]::FromHandle($process.MainWindowHandle)
                $element = Find-Element $root $marker
                if ($element) { $element; break }
            }
        }
    }
    Write-Host 'Folder double-click opened the exact filesystem folder in Sector.'

    Use-Button $settings 'Restore File Explorer'
    $null = Wait-For 'the exact original folder defaults' {
        ((@(Read-FolderDefaults) -join [Environment]::NewLine) -ceq $baseline)
    }
    $explorer = Wait-For 'Explorer fixture parent after restore' { Find-Explorer $fixture }
    Double-ClickFolder $explorer $childName
    $null = Wait-For 'the restored File Explorer folder' { Find-Explorer $child }
    Write-Host 'Restore File Explorer recovered the baseline and the next double-click opened File Explorer.'
} finally {
    if ($settings -and [Microsoft.Win32.Registry]::GetValue('HKEY_CLASSES_ROOT\Directory\shell', '', '') -eq
            'EtherealProject3D.SectorSystem.DefaultFolder') {
        Use-Button $settings 'Restore File Explorer'
    }
}
