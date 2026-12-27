#Requires -Version 5.1
param([Parameter(Mandatory)][string]$Executable)
$ErrorActionPreference = 'Stop'
if ($env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_ENVIRONMENT -ne 'github-hosted' -or
    $env:GITHUB_JOB -ne 'association-refresh' -or $env:RUNNER_OS -ne 'Windows') {
    throw 'Association changes are restricted to the disposable Windows association-refresh job.'
}

Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, WindowsBase, System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System;
using System.IO;
using System.Drawing;
using System.Runtime.InteropServices;

public static class AssociationProbe {
    [DllImport("shell32.dll")]
    static extern void SHChangeNotify(int eventId, uint flags, IntPtr a, IntPtr b);
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct FileInfo {
        public IntPtr icon;
        public int index;
        public uint attributes;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string display;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)] public string type;
    }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr SHGetFileInfo(string path, uint attributes, out FileInfo info, uint length, uint flags);

    // Standard association notification from the registrar. No message goes directly to Sector.
    public static void Notify() { SHChangeNotify(0x08000000, 0x1000, IntPtr.Zero, IntPtr.Zero); }

    public static string TypeName(string path) {
        FileInfo info;
        if (SHGetFileInfo(path, 0, out info, (uint)Marshal.SizeOf(typeof(FileInfo)), 0x400) == IntPtr.Zero)
            throw new InvalidOperationException("Shell type lookup failed.");
        return info.type;
    }

    // A flat opaque ICO makes the test independent of Windows theme and Shell artwork.
    public static void WriteIcon(string path, bool green) {
        const int n = 64, mask = n * n / 8;
        using (var w = new BinaryWriter(File.Open(path, FileMode.CreateNew))) {
            w.Write(new byte[] {0,0,1,0,1,0,n,n,0,0,1,0,32,0});
            w.Write(40 + n * n * 4 + mask); w.Write(22);
            w.Write(40); w.Write(n); w.Write(n * 2); w.Write((short)1); w.Write((short)32);
            w.Write(0); w.Write(n * n * 4); w.Write(new byte[16]);
            for (int i = 0; i < n*n; i++) w.Write(green ? 0xff10ef20u : 0xffed10dcu);
            w.Write(new byte[mask]);
        }
    }

    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr icon);
    [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr hwnd, IntPtr dc, uint flags);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hwnd, out RECT rect);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hwnd);
    [DllImport("user32.dll")] public static extern IntPtr SetThreadDpiAwarenessContext(IntPtr value);
    struct RECT { public int left, top, right, bottom; }

    public static string ShellColor(string path) {
        FileInfo info;
        if (SHGetFileInfo(path, 0, out info, (uint)Marshal.SizeOf(typeof(FileInfo)), 0x100) == IntPtr.Zero)
            throw new InvalidOperationException("Shell icon lookup failed.");
        try {
            using (var b = Icon.FromHandle(info.icon).ToBitmap())
                return b.GetPixel(b.Width/2, b.Height/2).ToString();
        } finally { DestroyIcon(info.icon); }
    }

    static int[] Colors(Bitmap b, Rectangle area) {
        int green = 0, magenta = 0, nonBlack = 0;
        area.Intersect(new Rectangle(Point.Empty, b.Size));
        for (int j = area.Top; j < area.Bottom; j++) for (int i = area.Left; i < area.Right; i++) {
            var c = b.GetPixel(i,j);
            if (c.G > 185 && c.R < 65 && c.B < 85) green++;
            if (c.G < 65 && c.R > 190 && c.B > 170) magenta++;
            if (c.G + c.R + c.B > 0) nonBlack++;
        }
        return new int[]{green,magenta,nonBlack};
    }

    public static int[] CountPixels(IntPtr hwnd, int x, int y, int width, int height) {
        RECT r;
        if (!GetWindowRect(hwnd, out r)) throw new InvalidOperationException("Window is gone.");
        using (var b = new Bitmap(r.right-r.left, r.bottom-r.top)) {
            using (var g = Graphics.FromImage(b)) {
                var dc = g.GetHdc();
                try { PrintWindow(hwnd, dc, 2); } finally { g.ReleaseHdc(dc); }
            }
            var area = new Rectangle(x-r.left,y-r.top,width,height);
            var counts = Colors(b, area);
            if (counts[0] + counts[1] >= 150) return counts;
            using (var g = Graphics.FromImage(b)) g.CopyFromScreen(r.left, r.top, 0, 0, b.Size);
            var screen = Colors(b, area);
            return screen[0]+screen[1] >= 150 ? screen : counts;
        }
    }
}
'@

function Wait-SectorProbe([string]$description, [scriptblock]$probe, [int]$timeout = 30) {
    $deadline = [datetime]::UtcNow.AddSeconds($timeout)
    do {
        if ($sector.HasExited) { throw "Sector exited with $($sector.ExitCode)." }
        $value = & $probe
        if ($value) { return $value }
        Start-Sleep -Milliseconds 200
    } while ([datetime]::UtcNow -lt $deadline)
    throw "Timeout waiting for $description."
}

function Set-ProbeValue([string]$key, [string]$value) {
    $entry = [Microsoft.Win32.Registry]::CurrentUser.CreateSubKey("Software\Classes\$key")
    try { $entry.SetValue('', $value, [Microsoft.Win32.RegistryValueKind]::String) }
    finally { $entry.Dispose() }
}

function Set-ProbeAssociation([int]$index) {
    Set-ProbeValue $ext $ids[$index]
    [AssociationProbe]::Notify()
    $actual = [AssociationProbe]::TypeName($file)
    Write-Host "Shell resolved $ext to $actual, center pixel $([AssociationProbe]::ShellColor($file))"
    if ($actual -cne $labels[$index]) { throw 'Windows did not resolve the requested registration.' }
}

function Confirm-ProbeIcon([int]$index) {
    $timer = [Diagnostics.Stopwatch]::StartNew()
    $script:counts = @(0,0)
    try {
        $null = Wait-SectorProbe "rendered $($labels[$index]) icon" {
            $r = $item.Current.BoundingRectangle
            if ($r.IsEmpty -or $r.Width -lt 16 -or $r.Height -lt 16) { return $false }
            $script:counts = [AssociationProbe]::CountPixels($hwnd, $r.Left, $r.Top, $r.Width, $r.Height)
            $counts[$index] -ge 150 -and $counts[1-$index] -lt 10
        }
    } finally {
        Write-Host "Sector PID $($sector.Id), green pixels $($counts[0]), magenta pixels $($counts[1]), nonblack $($counts[2]), observed after $($timer.ElapsedMilliseconds) ms"
    }
    if (!$selection.Current.IsSelected -or $item.Current.Name -cne $leaf -or
        ($item.GetRuntimeId() -join '.') -ne $rowId -or $sector.MainWindowHandle -ne $hwnd) {
        throw 'The same selected item and window must survive the association switch.'
    }
}

$path = (Resolve-Path -LiteralPath $Executable).Path
Write-Host "Testing $((Get-Item -LiteralPath $path).VersionInfo.ProductVersion)"
$id = [guid]::NewGuid().ToString('N')
$ext = '.sct' + $id.Substring(0, 10)
$ids = @("Sector.Test.$id.Green", "Sector.Test.$id.Magenta")
$labels = @('Sector test green', 'Sector test magenta')
$keys = @($ext) + $ids
foreach ($key in $keys) {
    if (Test-Path -LiteralPath "Registry::HKEY_CLASSES_ROOT\$key") { throw 'Unexpected existing registration.' }
}
$fixture = Join-Path $env:RUNNER_TEMP "Sector-Association-$id"
$folder = Join-Path $fixture 'Listing'
$leaf = "Sample$ext"
$file = Join-Path $folder $leaf
$sector = $null
try {
    [void][IO.Directory]::CreateDirectory($folder)
    [IO.File]::WriteAllText($file, 'Disposable association fixture')
    $apps = @("$env:WINDIR\System32\notepad.exe", "$env:WINDIR\System32\OpenWith.exe")
    foreach ($i in 0,1) {
        if (!(Test-Path -LiteralPath $apps[$i])) { throw "Missing test handler $($apps[$i])." }
        $icon = Join-Path $fixture "$i.ico"
        [AssociationProbe]::WriteIcon($icon, ($i -eq 0))
        Set-ProbeValue $ids[$i] $labels[$i]
        Set-ProbeValue "$($ids[$i])\DefaultIcon" ('{0},0' -f $icon)
        Set-ProbeValue "$($ids[$i])\shell\open\command" ('"{0}" "%1"' -f $apps[$i])
    }
    Set-ProbeAssociation 0
    $sector = Start-Process -FilePath $path -WorkingDirectory (Split-Path $path) -ArgumentList ('--open-folder "{0}"' -f $folder) -PassThru
    $hwnd = Wait-SectorProbe 'main window' {
        $sector.Refresh()
        if ($sector.MainWindowHandle -ne 0) { $sector.MainWindowHandle }
    } 75
    [void][AssociationProbe]::SetThreadDpiAwarenessContext([IntPtr](-4))
    [void][AssociationProbe]::SetForegroundWindow($hwnd)
    $window = [Windows.Automation.AutomationElement]::FromHandle($hwnd)
    $name = [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::NameProperty, $leaf)
    $item = Wait-SectorProbe 'sample tile' { $window.FindFirst([Windows.Automation.TreeScope]::Descendants, $name) } 60
    $selection = $item.GetCurrentPattern([Windows.Automation.SelectionItemPattern]::Pattern)
    $selection.Select()
    $rowId = $item.GetRuntimeId() -join '.'
    Write-Host "Selected $($item.Current.Name) at $($item.Current.BoundingRectangle), window $($window.Current.BoundingRectangle)"
    Confirm-ProbeIcon 0
    foreach ($i in 1,0) {
        Set-ProbeAssociation $i
        Confirm-ProbeIcon $i
    }
    Write-Host 'PASS: same selected item showed green, magenta, green without navigation, F5 or restart.'
} finally {
    try {
        if ($sector -and !$sector.HasExited) {
            [void]$sector.CloseMainWindow()
            if (!$sector.WaitForExit(10000)) { throw 'Sector did not close.' }
        }
    } finally {
        foreach ($key in $keys) {
            [Microsoft.Win32.Registry]::CurrentUser.DeleteSubKeyTree("Software\Classes\$key", $false)
        }
        [AssociationProbe]::Notify()
        foreach ($key in $keys) {
            if (Test-Path -LiteralPath "Registry::HKEY_CLASSES_ROOT\$key") { throw 'Fixture registration was not removed.' }
        }
        Write-Host 'Removed the disposable extension and both test classes.'
    }
}
