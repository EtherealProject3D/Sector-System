$ErrorActionPreference = 'Stop'
if ($env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_ENVIRONMENT -ne 'github-hosted' -or
    [Environment]::OSVersion.Version.Build -lt 22000 -or
    (Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion').InstallationType -ne 'Client') {
    throw 'Use a disposable GitHub-hosted Windows 11 client VM.'
}
Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes,WindowsBase,System.Windows.Forms
Add-Type @"
using System;
using System.Runtime.InteropServices;
public static class Sd012Input {
    [DllImport("user32.dll", SetLastError=true)] public static extern IntPtr OpenInputDesktop(uint flags, bool inherit, uint access);
    [DllImport("user32.dll")] public static extern bool CloseDesktop(IntPtr desktop);
    [DllImport("user32.dll")] public static extern bool AttachThreadInput(uint source, uint target, bool attach);
    [DllImport("kernel32.dll")] public static extern uint GetCurrentThreadId();
    public static bool Activate(IntPtr hwnd) {
        uint pid;
        uint foregroundThread = GetWindowThreadProcessId(GetForegroundWindow(), out pid);
        uint self = GetCurrentThreadId();
        bool attached = self != foregroundThread && foregroundThread != 0 && AttachThreadInput(self, foregroundThread, true);
        try { return SetForegroundWindow(hwnd); }
        finally { if (attached) AttachThreadInput(self, foregroundThread, false); }
    }
    [DllImport("user32.dll")] public static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
    public static uint ForegroundProcess() {
        uint pid;
        GetWindowThreadProcessId(GetForegroundWindow(), out pid);
        return pid;
    }
    [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hwnd);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr hwnd, int cmd);
    [DllImport("user32.dll")] public static extern void mouse_event(uint flags, uint x, uint y, uint data, UIntPtr extra);
    [DllImport("user32.dll")] public static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
}
"@
$null = [Sd012Input]::SetThreadDpiAwarenessContext([IntPtr](-4))
$desktop = [Windows.Automation.AutomationElement]::RootElement
$children = [Windows.Automation.TreeScope]::Children
$descendants = [Windows.Automation.TreeScope]::Descendants
$nameProperty = [Windows.Automation.AutomationElement]::NameProperty
$typeProperty = [Windows.Automation.AutomationElement]::ControlTypeProperty
$idProperty = [Windows.Automation.AutomationElement]::ProcessIdProperty
$classProperty = [Windows.Automation.AutomationElement]::ClassNameProperty
$selectionPattern = [Windows.Automation.SelectionItemPattern]::Pattern

function Condition($Property, $Value) { [Windows.Automation.PropertyCondition]::new($Property, $Value) }
function Name-Is($Name) { Condition $nameProperty $Name }
function Wait-For([string]$What, [scriptblock]$Probe, [int]$Seconds=16) {
    $end = [DateTime]::UtcNow.AddSeconds($Seconds)
    do {
        $result = & $Probe
        if ($result) { return $result }
        Start-Sleep -Milliseconds 160
    } while ([DateTime]::UtcNow -lt $end)
    throw "Timed out waiting for $What"
}
function Move-Pointer([double]$X, [double]$Y) {
    if (![Sd012Input]::SetCursorPos([int]$X,[int]$Y)) { throw 'Cannot position the input pointer.' }
}
function Mouse-Tap([bool]$Right) {
    $down,$up = if ($Right) { 8,16 } else { 2,4 }
    [Sd012Input]::mouse_event($down,0,0,0,[UIntPtr]::Zero)
    Start-Sleep -Milliseconds 65
    [Sd012Input]::mouse_event($up,0,0,0,[UIntPtr]::Zero)
}
function Set-Key([byte]$Key,[bool]$Up) {
    [Sd012Input]::keybd_event($Key,0,([uint32]$Up * 2),[UIntPtr]::Zero)
}
function Press-Key([byte]$Key,[byte]$Modifier=0) {
    if ($Modifier) { Set-Key $Modifier $false }
    try {
        Set-Key $Key $false
        Start-Sleep -Milliseconds 50
        Set-Key $Key $true
    } finally { if ($Modifier) { Set-Key $Modifier $true } }
}
function Get-Row($List,[string]$File) {
    $text = $List.FindFirst($descendants,(Name-Is $File))
    if (!$text) { return }
    $walker = [Windows.Automation.TreeWalker]::RawViewWalker
    while ($text -and $text.Current.ControlType -ne [Windows.Automation.ControlType]::ListItem) {
        $text = $walker.GetParent($text)
    }
    if ($text -and !$text.Current.IsOffscreen) { return $text }
}
function Is-Selected($Row) {
    $Row.GetCurrentPattern($selectionPattern).Current.IsSelected
}
function Active-Menu {
    foreach ($popup in $desktop.FindAll($children,(Condition $classProperty '#32768'))) {
        if ($popup.Current.ProcessId -eq $process.Id -and !$popup.Current.IsOffscreen) { return $popup }
    }
}
function Assert-Anchor($Menu,[double]$X,[double]$Y) {
    $bounds = $Menu.Current.BoundingRectangle
    $dx = [Math]::Min([Math]::Abs($bounds.Left-$X),[Math]::Abs($bounds.Right-$X))
    $dy = [Math]::Min([Math]::Abs($bounds.Top-$Y),[Math]::Abs($bounds.Bottom-$Y))
    if ($dx -gt 72 -or $dy -gt 72) {
        throw "Native menu was misplaced. Expected near ($X,$Y), got $bounds."
    }
}
function Assert-Pair($First,$Second,$Other,[string]$When) {
    if (!(Is-Selected $First) -or !(Is-Selected $Second) -or (Is-Selected $Other)) {
        throw "The original two-item selection did not survive $When."
    }
}
function Click-NativeCopy($Menu) {
    $commands = $Menu.FindAll($descendants,(Condition $typeProperty ([Windows.Automation.ControlType]::MenuItem)))
    $copy = $commands | Where-Object { $_.Current.Name -match '^&?Copy(?:\t.*)?$' } | Select-Object -First 1
    if (!$copy) { throw "The native menu Copy command was unavailable. Items: $(($commands | ForEach-Object {$_.Current.Name}) -join ' | ')" }
    $box = $copy.Current.BoundingRectangle
    Move-Pointer ($box.Left + $box.Width / 2) ($box.Top + $box.Height / 2)
    Mouse-Tap $false
}
function Assert-Copy([string[]]$Expected,[string]$Method) {
    $first = $Expected | Sort-Object
    $null = Wait-For "Shell Copy to place both files on the clipboard after $Method" {
        $actual = [Windows.Forms.Clipboard]::GetFileDropList()
        if ($actual.Count -gt 0) {
            if ((($actual | Sort-Object) -join '|') -cne ($first -join '|')) { throw "Shell Copy targeted the wrong files after $Method. Actual: $($actual -join ', ')" }
            return $true
        }
    }
}

$exe = Get-ChildItem -LiteralPath ./portable -Filter SectorSystem.exe -Recurse -File | Select-Object -First 1
if (!$exe -or $exe.VersionInfo.ProductVersion -notlike '0.6.5-dev.2+dfcb04d*') { throw 'Incorrect verification build.' }
$fixture = New-Item -ItemType Directory -Path (Join-Path $env:RUNNER_TEMP 'Sector SD-012')
1..9 | ForEach-Object { [IO.File]::WriteAllText((Join-Path $fixture.FullName "fixture-$_.txt"), "fixture $_") }
$pref = New-Item -ItemType Directory -Force -Path (Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'SectorSystem')
@{ DualPane=$true; DefaultFolderView=5; Startup=1; StartupFolder=$fixture.FullName; RememberWindow=$false } |
    ConvertTo-Json | Set-Content -LiteralPath (Join-Path $pref.FullName 'settings.json') -Encoding UTF8

$process = Start-Process -FilePath $exe.FullName -WorkingDirectory $exe.DirectoryName -PassThru
try {
    $window = Wait-For 'Sector window' {
        foreach ($top in $desktop.FindAll($children,(Condition $idProperty $process.Id))) {
            if ($top.Current.NativeWindowHandle -and $top.Current.Name -like '*Sector*') { return $top }
        }
    } 28
    $hwnd = [IntPtr]$window.Current.NativeWindowHandle
    $null = [Sd012Input]::ShowWindow($hwnd,3)
    $null = [Sd012Input]::SetWindowPos($hwnd,[IntPtr](-1),0,0,0,0,0x43)
    $foreground = [Sd012Input]::ForegroundProcess()
    $inputDesktop = [Sd012Input]::OpenInputDesktop(0,$false,1)
    $desktopError = [Runtime.InteropServices.Marshal]::GetLastWin32Error()
    Write-Output "Fixture PID $($process.Id), session $($process.SessionId), harness session $((Get-Process -Id $PID).SessionId), foreground PID $foreground, input desktop reachable $($inputDesktop -ne [IntPtr]::Zero), error $desktopError."
    if ($inputDesktop -ne [IntPtr]::Zero) { $null = [Sd012Input]::CloseDesktop($inputDesktop) }
    $null = [Sd012Input]::Activate($hwnd)
    if ([Sd012Input]::ForegroundProcess() -ne $process.Id) {
        $frame = $window.Current.BoundingRectangle
        Move-Pointer ($frame.Left+$frame.Width/2) ($frame.Top+28)
        Mouse-Tap $false
    }
    if ([Sd012Input]::ForegroundProcess() -ne $process.Id) { Start-Sleep -Milliseconds 300 }
    Write-Output 'Fixture window owns the foreground.' 
    $lists = @(Wait-For 'both Details panes' {
        $found = @($window.FindAll($descendants,(Name-Is 'Folder contents')) | Where-Object { !$_.Current.IsOffscreen })
        if ($found.Count -eq 2 -and (Get-Row $found[0] 'fixture-4.txt') -and (Get-Row $found[1] 'fixture-7.txt')) {
            return ($found | Sort-Object {$_.Current.BoundingRectangle.Left})
        }
    })
    Write-Output "Windows build $([Environment]::OSVersion.Version.Build) / $($exe.VersionInfo.ProductVersion) / both Details panes rendered"
    foreach ($index in 0,1) {
        $side = @('left','right')[$index]
        $list = $lists[$index]
        $firstNumber = @(2,5)[$index]
        $secondNumber = $firstNumber+1
        $firstFile = "fixture-$firstNumber.txt"
        $secondFile = "fixture-$secondNumber.txt"
        $paths = @((Join-Path $fixture.FullName $firstFile),(Join-Path $fixture.FullName $secondFile))
        foreach ($method in 'right-click','Shift+F10') {
            $a = Get-Row $list $firstFile
            $b = Get-Row $list $secondFile
            $other = Get-Row $list 'fixture-1.txt'
            $aBox = $a.Current.BoundingRectangle
            $bBox = $b.Current.BoundingRectangle
            Move-Pointer ($aBox.Left+48) ($aBox.Top+$aBox.Height/2)
            Mouse-Tap $false
            Start-Sleep -Milliseconds 120
            Move-Pointer ($bBox.Left+48) ($bBox.Top+$bBox.Height/2)
            Set-Key 0x11 $false
            try { Mouse-Tap $false } finally { Set-Key 0x11 $true }
            $null = Wait-For "$side multi-selection" { (Is-Selected $a) -and (Is-Selected $b) }
            for ($attempt=0; $attempt -lt 2; $attempt++) {
                [Windows.Forms.Clipboard]::SetText('SD-012 fixture clipboard marker')
                if ($method -eq 'right-click') {
                    $x=$bBox.Left+48
                    $y=$bBox.Top+$bBox.Height/2
                    Move-Pointer $x $y
                    Mouse-Tap $true
                } else {
                    $x=$bBox.Left+8
                    $y=$bBox.Top+$bBox.Height/2
                    $away=$lists[1-$index].Current.BoundingRectangle
                    Move-Pointer ($away.Left+$away.Width/2) ($away.Top+$away.Height/2)
                    Press-Key 0x79 0x10
                }
                $menu = Wait-For "the native menu in the $side pane via $method" { Active-Menu }
                Assert-Anchor $menu $x $y
                if ($attempt -eq 0) {
                    Press-Key 0x1B
                    $null = Wait-For "Escape to close the $side $method menu" { !(Active-Menu) }
                    Assert-Pair $a $b $other "$side $method Escape"
                    Write-Output "PASS $side $method anchor and Escape retained both selected files."
                } else {
                    Click-NativeCopy $menu
                    $null = Wait-For "native Copy to close the $side $method menu" { !(Active-Menu) }
                    Assert-Copy $paths "$side $method"
                    Write-Output "PASS $side $method native Copy targeted exactly both selected files."
                }
            }
        }
    }
} finally {
    if (Active-Menu) { Press-Key 0x1B }
    if (!$process.HasExited) { $null = $process.CloseMainWindow() }
}
