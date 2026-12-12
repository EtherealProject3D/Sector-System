param([Parameter(Mandatory=$true)][string]$PortableRoot)

$ErrorActionPreference = 'Stop'
if ($env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_ENVIRONMENT -ne 'github-hosted' -or
    [Environment]::OSVersion.Version.Build -lt 22000 -or (Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion').InstallationType -ne 'Client') {
    throw 'This test must run on a disposable GitHub-hosted Windows 11 client VM.'
}
Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
$desktop = [Windows.Automation.AutomationElement]::RootElement
$verb = 'EtherealProject3D.SectorSystem.OpenFolder'
$owned = "HKCU:\Software\Classes\Directory\shell\$verb"

function Wait-For($Description, [scriptblock]$Probe) {
    $deadline = [DateTime]::UtcNow.AddSeconds(24)
    do {
        $value = & $Probe
        if ($value) { return $value }
        Start-Sleep -Milliseconds 270
    } while ([DateTime]::UtcNow -lt $deadline)
    throw "Timed out waiting for $Description."
}

function Condition($Property, $Value) {
    [Windows.Automation.PropertyCondition]::new($Property, $Value)
}

function Find-Name($Element, [string]$Name) {
    $Element.FindFirst([Windows.Automation.TreeScope]::Descendants,
        (Condition ([Windows.Automation.AutomationElement]::NameProperty) $Name))
}

function Process-Windows([int]$ProcessId) {
    foreach ($window in $desktop.FindAll([Windows.Automation.TreeScope]::Children,
        (Condition ([Windows.Automation.AutomationElement]::ProcessIdProperty) $ProcessId))) { $window }
}

function Use-Button($Button) {
    $Button.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
}

function Default-Snapshot {
    $snapshot = [ordered]@{}
    foreach ($class in 'Directory', 'Folder', 'Drive') {
        foreach ($suffix in 'shell', 'shell\open', 'shell\open\command', 'shell\explore', 'shell\explore\command') {
            $key = "$class\$suffix"
            $item = [Microsoft.Win32.Registry]::ClassesRoot.OpenSubKey($key)
            try {
                $snapshot[$key] = if ($item) {
                    foreach ($name in ($item.GetValueNames() | Sort-Object)) {
                        [pscustomobject]@{ Name = $name; Data = $item.GetValue($name); Type = [string]$item.GetValueKind($name) }
                    }
                }
            } finally { if ($item) { $item.Dispose() } }
        }
    }
    return ($snapshot | ConvertTo-Json -Depth 10 -Compress)
}

function Get-FolderItem {
    $shell = New-Object -ComObject Shell.Application
    $shell.NameSpace($fixture.FullName).ParseName($target.Name)
}

function Get-SectorVerb {
    $item = Get-FolderItem
    if (!$item) { throw 'Windows Shell could not resolve the fixture folder.' }
    foreach ($entry in $item.Verbs()) {
        if (([string]$entry.Name).Replace('&', '').Trim() -eq 'Open in Sector') { return $entry }
    }
}

function Assert-Default([string]$Stage) {
    if ((Default-Snapshot) -cne $before) { throw "Effective shell defaults changed $Stage." }
}

$build = Get-ChildItem -LiteralPath $PortableRoot -Filter SectorSystem.exe -Recurse -File | Select-Object -First 1
if (!$build -or $build.VersionInfo.ProductVersion -notlike '0.6.5-dev.2+dfcb04d*') { throw 'Expected the exact previously packaged 0.6.5-dev.2 commit.' }
Write-Output "Windows build $([Environment]::OSVersion.Version.Build), app $($build.VersionInfo.ProductVersion)"
$fixture = New-Item -ItemType Directory -Path (Join-Path $env:RUNNER_TEMP 'Sector shell acceptance')
$target = New-Item -ItemType Directory -Path (Join-Path $fixture.FullName 'Folder with spaces')
$sentinel = 'exact-folder-' + [guid]::NewGuid().ToString('N') + '.txt'
[IO.File]::WriteAllText((Join-Path $target.FullName $sentinel), 'Folder targeting proof.')
$before = Default-Snapshot
$editor = $null
$remove = $null
try {
    if ((Test-Path -LiteralPath $owned) -or (Get-SectorVerb)) { throw 'The optional Explorer menu entry already exists in the fresh profile.' }
    Write-Output 'PASS: Open in Sector is absent by default.'

    $editor = Start-Process -FilePath $build.FullName -WorkingDirectory $build.DirectoryName -PassThru
    $gear = Wait-For 'Sector Settings button' {
        foreach ($window in (Process-Windows $editor.Id)) {
            $button = $window.FindFirst([Windows.Automation.TreeScope]::Descendants,
                (Condition ([Windows.Automation.AutomationElement]::AutomationIdProperty) 'SettingsButton'))
            if ($button) { return $button }
        }
    }
    Use-Button $gear
    $settings = Wait-For 'Sector Settings window' {
        Process-Windows $editor.Id | Where-Object { $_.Current.Name -like 'Settings*' } | Select-Object -First 1
    }
    $category = Wait-For 'File operations category' { Find-Name $settings 'File operations' }
    $category.GetCurrentPattern([Windows.Automation.SelectionItemPattern]::Pattern).Select()
    $add = Wait-For 'Add Explorer command button' { Find-Name $settings 'Add Explorer command' }
    Use-Button $add

    $entry = Wait-For 'Open in Sector in the live Shell verb list' { Get-SectorVerb }
    if (!(Test-Path -LiteralPath $owned)) { throw 'The Shell command was not registered under the disposable user.' }
    Assert-Default 'after adding Open in Sector'
    Write-Output 'PASS: Settings added Open in Sector to the live folder context-menu verb list. Defaults are identical.'

    $entry.DoIt()
    $null = Wait-For 'a new Sector window showing the unique target file' {
        foreach ($candidate in (Get-Process -Name SectorSystem -ErrorAction SilentlyContinue | Where-Object Id -ne $editor.Id)) {
            foreach ($view in (Process-Windows $candidate.Id)) {
                $exact = Find-Name $view $sentinel
                if ($exact) { return $exact }
            }
        }
    }
    Write-Output 'PASS: Windows Shell invoked Open in Sector and Sector displayed the file found only in the exact folder with spaces.'

    (Get-FolderItem).InvokeVerb()
    $class = Condition ([Windows.Automation.AutomationElement]::ClassNameProperty) 'CabinetWClass'
    $null = Wait-For 'File Explorer opening the target with the default Shell action' {
        foreach ($window in $desktop.FindAll([Windows.Automation.TreeScope]::Children, $class)) {
            if ($window.Current.Name -eq $target.Name -or (Find-Name $window $target.Name)) { return $window }
        }
    }
    Write-Output 'PASS: The default folder action still opened the selected folder in File Explorer.'

    $remove = Wait-For 'Remove Explorer command button' { Find-Name $settings 'Remove Explorer command' }
    Use-Button $remove
    $null = Wait-For 'owned registry key and live menu verb removal' {
        if (!(Test-Path -LiteralPath $owned) -and !(Get-SectorVerb)) { return $true }
    }
    Assert-Default 'after removing Open in Sector'
    Write-Output 'PASS: Settings removed the live command. The effective defaults remained byte-for-byte identical.'
} finally {
    if ((Test-Path -LiteralPath $owned) -and $settings) {
        $cleanup = Find-Name $settings 'Remove Explorer command'
        if ($cleanup -and $cleanup.Current.IsEnabled) { Use-Button $cleanup }
    }
    if ($editor -and !$editor.HasExited) { $null = $editor.CloseMainWindow() }
}
