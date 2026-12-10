param(
    [ValidateSet('Stock', 'Wrap', 'LayoutChange', 'Records', 'SectorTile', 'Focus', 'TitleBar')]
    [string]$Mode = 'Stock',
    [ValidateRange(1, 20)][int]$Cycles = 3,
    [ValidateRange(3, 60)][int]$TimeoutSeconds = 10,
    [ValidateSet('Icons', 'List')][string]$FirstProbe = 'Icons',
    [switch]$SkipAutomation,
    [ValidateRange(1, 20000)][int]$IconCount = 20000,
    [switch]$SingleGrid,
    [ValidateRange(-1, 4)][double]$CacheLength = -1,
    [switch]$WrapListView,
    [switch]$KeyboardCheck,
    [string]$ProcDumpPath
)

$ErrorActionPreference = 'Stop'
if ($KeyboardCheck -and ($Mode -eq 'Stock' -or $SingleGrid)) {
    throw 'The keyboard check requires a horizontal List tab.'
}
$appPath = Join-Path $PSScriptRoot 'App\bin\x64\Debug\net9.0-windows10.0.19041.0\win-x64\WinUiTabRepro.exe'
$probePath = Join-Path $PSScriptRoot 'Probe\bin\Debug\net9.0-windows\AutomationProbe.exe'
if (!(Test-Path -LiteralPath $appPath) -or !(Test-Path -LiteralPath $probePath)) {
    throw 'Build the x64 WinUI app and the AutomationProbe project first. See README.md.'
}

$runDir = Join-Path ([IO.Path]::GetTempPath()) "WinUiTabRepro-$([guid]::NewGuid().ToString('N'))"
$null = New-Item -ItemType Directory -Path $runDir
$heartbeatPath = Join-Path $runDir 'heartbeat.json'

function Read-Heartbeat {
    try {
        $share = [IO.FileShare]::ReadWrite -bor [IO.FileShare]::Delete
        $file = [IO.File]::Open($heartbeatPath, [IO.FileMode]::Open, [IO.FileAccess]::Read, $share)
        $reader = [IO.StreamReader]::new($file)
        try { $reader.ReadToEnd() | ConvertFrom-Json }
        finally { $reader.Dispose() }
    }
    catch [IO.IOException] {}
}

function Wait-ForTab([string]$Tab, [int]$AfterTick) {
    $timer = [Diagnostics.Stopwatch]::StartNew()
    do {
        $app.Refresh()
        if ($app.HasExited) { throw "Target exited with code $($app.ExitCode)." }
        $heartbeat = Read-Heartbeat
        if ($heartbeat -and $heartbeat.Tick -gt $AfterTick -and $heartbeat.Active -eq $Tab -and $heartbeat.Ready) {
            return $heartbeat
        }
        Start-Sleep -Milliseconds 100
    } while ($timer.Elapsed.TotalSeconds -lt $TimeoutSeconds)
    throw "Timed out waiting for $Tab. Last heartbeat: $($heartbeat | ConvertTo-Json -Compress)"
}

function Wait-ListKeyboardState([scriptblock]$Condition) {
    $timer = [Diagnostics.Stopwatch]::StartNew()
    do {
        $app.Refresh()
        if ($app.HasExited) { throw "Target exited with code $($app.ExitCode)." }
        $heartbeat = Read-Heartbeat
        if ($heartbeat -and $heartbeat.KeyboardTracked -and (& $Condition $heartbeat)) { return $heartbeat }
        Start-Sleep -Milliseconds 100
    } while ($timer.Elapsed.TotalSeconds -lt $TimeoutSeconds)
    throw "Timed out waiting for the requested keyboard state. Last heartbeat: $($heartbeat | ConvertTo-Json -Compress)"
}

function Invoke-ListKeyboardCheck {
    Add-Type -AssemblyName System.Windows.Forms
    if (!('WinUiTabRepro.ForegroundWindow' -as [type])) {
        Add-Type -Namespace WinUiTabRepro -Name ForegroundWindow -MemberDefinition '[System.Runtime.InteropServices.DllImport("user32.dll")] public static extern System.IntPtr GetForegroundWindow();'
    }
    function Send-ListKeys([string]$Keys) {
        $app.Refresh()
        $window = $app.MainWindowHandle
        if ($window -eq [IntPtr]::Zero -or [WinUiTabRepro.ForegroundWindow]::GetForegroundWindow() -ne $window) {
            throw 'The fixture needs keyboard focus for this check.'
        }
        [System.Windows.Forms.SendKeys]::SendWait($Keys)
    }

    [IO.File]::WriteAllText((Join-Path $runDir 'focus-list'), '')
    $null = Wait-ListKeyboardState { param($state) $state.FocusedIndex -eq 0 }
    Send-ListKeys ' '
    $null = Wait-ListKeyboardState { param($state) $state.Selected.Count -eq 1 }
    Send-ListKeys '+{DOWN}'
    $selected = Wait-ListKeyboardState { param($state) $state.Selected.Count -eq 2 -and $state.FocusedIndex -eq 1 }
    Send-ListKeys '^{RIGHT 8}'
    $scrolled = Wait-ListKeyboardState { param($state) $state.HorizontalOffset -gt 0 -and $state.FocusedIndex -gt 1 }
    if (Compare-Object $selected.Selected $scrolled.Selected) { throw 'Control+Right changed the selected range.' }
    [pscustomobject]@{
        SelectedItems = $scrolled.Selected
        FocusedIndex = $scrolled.FocusedIndex
        HorizontalOffset = $scrolled.HorizontalOffset
        RealizedItems = $scrolled.Realized
    }
}

$oldMode = $env:WINUI_TAB_REPRO_MODE
$oldDir = $env:WINUI_TAB_REPRO_DIR
$oldIconCount = $env:WINUI_TAB_REPRO_ICON_COUNT
$oldSingleGrid = $env:WINUI_TAB_REPRO_SINGLE_GRID
$oldCache = $env:WINUI_TAB_REPRO_CACHE_LENGTH
$oldWrapListView = $env:WINUI_TAB_REPRO_WRAP_LISTVIEW
try {
    $env:WINUI_TAB_REPRO_MODE = $Mode
    $env:WINUI_TAB_REPRO_DIR = $runDir
    $env:WINUI_TAB_REPRO_ICON_COUNT = $IconCount
    $env:WINUI_TAB_REPRO_SINGLE_GRID = if ($SingleGrid) { '1' } else { '0' }
    $env:WINUI_TAB_REPRO_CACHE_LENGTH = if ($CacheLength -ge 0) { $CacheLength.ToString([Globalization.CultureInfo]::InvariantCulture) }
    $env:WINUI_TAB_REPRO_WRAP_LISTVIEW = if ($WrapListView) { '1' } else { '0' }
    $app = Start-Process -FilePath $appPath -PassThru -WindowStyle Normal
}
finally {
    $env:WINUI_TAB_REPRO_MODE = $oldMode
    $env:WINUI_TAB_REPRO_DIR = $oldDir
    $env:WINUI_TAB_REPRO_ICON_COUNT = $oldIconCount
    $env:WINUI_TAB_REPRO_SINGLE_GRID = $oldSingleGrid
    $env:WINUI_TAB_REPRO_CACHE_LENGTH = $oldCache
    $env:WINUI_TAB_REPRO_WRAP_LISTVIEW = $oldWrapListView
}

$results = [Collections.Generic.List[object]]::new()
$runError = $null
$keyboardResult = $null
try {
    $heartbeat = Wait-ForTab 'Icons' 0
    $steps = @('Icons') + (@('List', 'Icons') * $Cycles)
    if ($SingleGrid) { $steps = @('Icons') }
    elseif ($FirstProbe -eq 'List') { $steps = $steps[1..($steps.Count - 1)] }
    for ($step = 0; $step -lt $steps.Count; $step++) {
        $tab = $steps[$step]
        if ($heartbeat.Active -ne $tab) {
            [IO.File]::WriteAllText((Join-Path $runDir 'switch.tmp'), $tab)
            [IO.File]::Move((Join-Path $runDir 'switch.tmp'), (Join-Path $runDir 'switch'))
            $heartbeat = Wait-ForTab $tab $heartbeat.Tick
        }
        Start-Sleep -Milliseconds 900
        $heartbeat = Wait-ForTab $tab $heartbeat.Tick
        if ($KeyboardCheck -and $tab -eq 'List' -and !$keyboardResult) {
            $keyboardResult = Invoke-ListKeyboardCheck
            $heartbeat = Read-Heartbeat
        }
        if ($SkipAutomation) {
            $results.Add([pscustomobject]@{
                Step = $step
                Tab = $tab
                Status = 'Responsive'
                Heartbeat = $heartbeat.Tick
                RealizedItems = $heartbeat.Realized
                CacheLength = $heartbeat.CacheLength
                Width = $heartbeat.WindowWidth
                Height = $heartbeat.WindowHeight
                Scale = $heartbeat.Scale
            })
            continue
        }
        $app.Refresh()
        $automationId = if ($tab -eq 'List') { 'ListRows' } else { 'IconRows' }
        $reportPath = Join-Path $runDir "probe-$step.json"
        $errorPath = Join-Path $runDir "probe-$step.stderr.txt"
        $arguments = @($app.MainWindowHandle.ToInt64(), $automationId, ('"' + $reportPath + '"'))
        $probe = Start-Process -FilePath $probePath -ArgumentList $arguments -PassThru -WindowStyle Hidden -RedirectStandardError $errorPath
        $finished = $probe.WaitForExit($TimeoutSeconds * 1000)
        if (!$finished) {
            Stop-Process -InputObject $probe -ErrorAction SilentlyContinue
        }
        $after = Read-Heartbeat
        $app.Refresh()
        $status = if ($app.HasExited) { "Exited ($($app.ExitCode))" }
        elseif (!$finished -and (!$after -or $after.Tick -le $heartbeat.Tick + 1)) { 'Frozen' }
        elseif (!$finished) { 'ClientTimeout' }
        elseif ($probe.ExitCode -eq 0) { 'Responsive' }
        else { "ProbeError ($($probe.ExitCode))" }
        $report = if (Test-Path -LiteralPath $reportPath) {
            Get-Content -LiteralPath $reportPath -Raw | ConvertFrom-Json
        }
        $results.Add([pscustomobject]@{
            Step = $step
            Tab = $tab
            Status = $status
            HeartbeatBefore = $heartbeat.Tick
            HeartbeatAfter = $after.Tick
            RealizedItems = $heartbeat.Realized
            CacheLength = $heartbeat.CacheLength
            Width = $heartbeat.WindowWidth
            Height = $heartbeat.WindowHeight
            Scale = $heartbeat.Scale
            Probe = $report
        })
        if ($status -ne 'Responsive') { break }
    }
}
catch {
    $runError = $_.Exception.Message
}
finally {
    $app.Refresh()
    if (!$app.HasExited) {
        $failed = $runError -or @($results | Where-Object Status -ne 'Responsive').Count -gt 0
        if ($failed -and $ProcDumpPath) {
            $dumpPath = Join-Path $runDir 'target.dmp'
            $dumpArgs = @('-accepteula', '-mm', $app.Id, ('"' + $dumpPath + '"'))
            $dump = Start-Process -FilePath $ProcDumpPath -ArgumentList $dumpArgs -PassThru -WindowStyle Hidden
            if (!$dump.WaitForExit(8000)) { Stop-Process -InputObject $dump -ErrorAction SilentlyContinue }
        }
        [IO.File]::WriteAllText((Join-Path $runDir 'finish'), '')
        if (!$app.WaitForExit(2500)) {
            Stop-Process -InputObject $app -ErrorAction SilentlyContinue
        }
    }
}
$result = [pscustomobject]@{ Mode = $Mode; IconCount = $IconCount; SingleGrid = [bool]$SingleGrid; WrapListView = [bool]$WrapListView; FirstProbe = $FirstProbe; AutomationEnabled = !$SkipAutomation; RunDirectory = $runDir; Error = $runError; Steps = $results; Keyboard = $keyboardResult }
$json = $result | ConvertTo-Json -Depth 6
[IO.File]::WriteAllText((Join-Path $runDir 'result.json'), $json)
$json
if ($runError -or @($results | Where-Object Status -ne 'Responsive').Count -gt 0) { exit 1 }
