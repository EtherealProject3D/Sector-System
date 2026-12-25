param([Parameter(Mandatory)][string]$Executable)
$ErrorActionPreference = 'Stop'
if ($env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_ENVIRONMENT -ne 'github-hosted') {
    throw 'This test requires a disposable GitHub-hosted Windows profile.'
}
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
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

function Invoke-ExplorerFolder($window, [string]$name) {
    $root = [Windows.Automation.AutomationElement]::FromHandle([IntPtr]$window.HWND)
    $item = Wait-For "Explorer folder $name" { Find-Element $root $name }
    $pattern = $null
    if (!$item.TryGetCurrentPattern([Windows.Automation.InvokePattern]::Pattern, [ref]$pattern)) {
        throw 'Explorer did not expose the folder item default action through UI Automation.'
    }
    $pattern.Invoke()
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
$sector = Start-Process -FilePath $path -WorkingDirectory (Split-Path $path) -PassThru
$settings = $null
try {
    $desktop = [Windows.Automation.AutomationElement]::RootElement
    $gear = Wait-For 'Sector Settings button' {
        if ($sector.HasExited) { throw "Sector exited with $($sector.ExitCode)." }
        $condition = [Windows.Automation.PropertyCondition]::new(
            [Windows.Automation.AutomationElement]::AutomationIdProperty, 'SettingsButton')
        foreach ($window in (Find-ProcessWindows $sector.Id)) {
            $button = $window.FindFirst([Windows.Automation.TreeScope]::Descendants, $condition)
            if ($button) { return $button }
        }
    }
    $gear.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
    $settings = Wait-For 'Sector settings window' {
        Find-ProcessWindows $sector.Id | Where-Object { $_.Current.Name -like 'Settings*' } | Select-Object -First 1
    }
    $category = Wait-For 'File operations category' { Find-Element $settings 'File operations' }
    $category.GetCurrentPattern([Windows.Automation.SelectionItemPattern]::Pattern).Select()

    $enable = Wait-For 'folder opt-in' { Find-Element $settings 'Use Sector to open folders' }
    $restore = Wait-For 'restore action' { Find-Element $settings 'Restore File Explorer' }
    if (!$enable.Current.IsEnabled -or $restore.Current.IsEnabled -or
        ((@(Read-FolderDefaults) -join [Environment]::NewLine) -cne $baseline)) {
        throw 'Opening File operations should leave the stock folder default untouched.'
    }
    Write-Host 'Sector Settings opened to File operations with the override off.'
    Start-Process "$env:WINDIR\explorer.exe" -ArgumentList ('"{0}"' -f $fixture)
    $explorer = Wait-For 'Explorer fixture parent' { Find-Explorer $fixture }
    Use-Button $settings 'Use Sector to open folders'
    $null = Wait-For 'Sector folder registration' {
        [Microsoft.Win32.Registry]::GetValue('HKEY_CLASSES_ROOT\Directory\shell', '', '') -eq
            'EtherealProject3D.SectorSystem.DefaultFolder'
    }
    Write-Host 'Sector registered as the default filesystem folder action in the disposable profile.'
    $null = Wait-For 'restore button after opt-in' { $restore.Current.IsEnabled -and !$enable.Current.IsEnabled }
    Invoke-ExplorerFolder $explorer $childName
    $findSectorTarget = {
        foreach ($process in (Get-Process SectorSystem -ErrorAction SilentlyContinue)) {
            if ($process.Id -ne $sector.Id) {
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
        Write-Host 'Explorer item activation opened the exact folder in Sector.'
    } elseif (Find-Explorer $child) {
        Write-Host 'Explorer item activation opened the folder inside File Explorer while the override was active.'
    } else {
        Write-Host 'Explorer item activation produced no observable folder window.'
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
    $null = Wait-For 'buttons after restore' { $enable.Current.IsEnabled -and !$restore.Current.IsEnabled }
    Write-Host 'Restore File Explorer recovered the original per-user and effective registry values.'

    $entry = $shell.NameSpace($fixture).ParseName($childName)
    $entry.InvokeVerb()
    $null = Wait-For 'the restored File Explorer folder via the Shell default action' { Find-Explorer $child }
    Write-Host 'After restore, the Shell default action opened the target folder in File Explorer.'
    $alreadyOpen = Find-Explorer $child
    if ($alreadyOpen) { $alreadyOpen.Navigate($fixture) }
    if (!(Find-Explorer $fixture)) {
        Start-Process "$env:WINDIR\explorer.exe" -ArgumentList ('"{0}"' -f $fixture)
    }
    $explorer = Wait-For 'Explorer fixture parent after restore' { Find-Explorer $fixture }
    Invoke-ExplorerFolder $explorer $childName
    $null = Wait-For 'the restored File Explorer folder' { Find-Explorer $child }
    Write-Host 'The post-restore Explorer item activation opened the target in File Explorer.'
    if (!$clickOpenedSector) { throw 'Sector did not redirect the Explorer item activation.' }

} finally {
    if ($settings -and [Microsoft.Win32.Registry]::GetValue('HKEY_CLASSES_ROOT\Directory\shell', '', '') -eq
            'EtherealProject3D.SectorSystem.DefaultFolder') {
        Use-Button $settings 'Restore File Explorer'
    }
}
