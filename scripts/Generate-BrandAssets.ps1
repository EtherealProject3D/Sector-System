param([string]$Source = 'D:\Chat-GPT\Sector System\Logo\Neon Blue Layered Folder Icon.png')
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
if (-not ('SectorLogoCrop' -as [type])) {
    Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System.Drawing;
public static class SectorLogoCrop {
    public static Rectangle Bounds(Bitmap image) {
        int left=image.Width, top=image.Height, right=-1, bottom=-1;
        for(int y=0;y<image.Height;y++) for(int x=0;x<image.Width;x++)
            if(image.GetPixel(x,y).A>8) { left=System.Math.Min(left,x); top=System.Math.Min(top,y); right=System.Math.Max(right,x); bottom=System.Math.Max(bottom,y); }
        if(right<left) throw new System.InvalidOperationException("Logo has no visible pixels.");
        left=System.Math.Max(0,left-2); top=System.Math.Max(0,top-2);
        right=System.Math.Min(image.Width-1,right+2); bottom=System.Math.Min(image.Height-1,bottom+2);
        return Rectangle.FromLTRB(left,top,right+1,bottom+1);
    }
}
'@
}
$expected = 'DABE0ACAF4A35468A6285F1F71258DCF4034F53C1C49071DEB8C9B29F3268AF6'
if ((Get-FileHash -LiteralPath $Source -Algorithm SHA256).Hash -ne $expected) { throw 'Unexpected logo source; original artwork must be reviewed.' }
$output = Join-Path (Split-Path $PSScriptRoot -Parent) 'src\SectorSystem\Assets'
[IO.Directory]::CreateDirectory($output) | Out-Null
$original = [Drawing.Image]::FromFile($Source)
$cropped = $null
try {
    $bounds = [SectorLogoCrop]::Bounds($original)
    $cropped = $original.Clone($bounds,[Drawing.Imaging.PixelFormat]::Format32bppArgb)
    Write-Host "Visible source crop: $bounds (original unchanged)."
    $frames = @()
    foreach ($size in @(16,20,24,32,40,48,64,128,256,512)) {
        $bitmap = New-Object Drawing.Bitmap($size,$size,[Drawing.Imaging.PixelFormat]::Format32bppArgb)
        $graphics = [Drawing.Graphics]::FromImage($bitmap)
        $stream = New-Object IO.MemoryStream
        try {
            $graphics.Clear([Drawing.Color]::Transparent)
            $graphics.CompositingQuality = [Drawing.Drawing2D.CompositingQuality]::HighQuality
            $graphics.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
            $graphics.PixelOffsetMode = [Drawing.Drawing2D.PixelOffsetMode]::HighQuality
            $scale = [Math]::Min($size / $cropped.Width, $size / $cropped.Height)
            $w = [single]($cropped.Width * $scale); $h = [single]($cropped.Height * $scale)
            $rectangle = New-Object Drawing.RectangleF(([single](($size-$w)/2)),([single](($size-$h)/2)),$w,$h)
            $graphics.DrawImage($cropped,$rectangle)
            $bitmap.Save($stream,[Drawing.Imaging.ImageFormat]::Png)
            $bytes = $stream.ToArray()
            if ($size -le 256) { $frames += [pscustomobject]@{ Size=$size; Bytes=$bytes } }
            if ($size -eq 64) { [IO.File]::WriteAllBytes((Join-Path $output 'SectorLogo.png'),$bytes) }
            if ($size -eq 512) { [IO.File]::WriteAllBytes((Join-Path $output 'SectorFolder.png'),$bytes) }
        } finally { $stream.Dispose(); $graphics.Dispose(); $bitmap.Dispose() }
    }
    $ico = New-Object IO.MemoryStream
    $writer = New-Object IO.BinaryWriter($ico)
    try {
        $writer.Write([uint16]0); $writer.Write([uint16]1); $writer.Write([uint16]$frames.Count)
        $offset = 6 + 16 * $frames.Count
        foreach ($frame in $frames) {
            $dimension = if ($frame.Size -eq 256) { 0 } else { $frame.Size }
            $writer.Write([byte]$dimension); $writer.Write([byte]$dimension)
            $writer.Write([byte]0); $writer.Write([byte]0)
            $writer.Write([uint16]1); $writer.Write([uint16]32)
            $writer.Write([uint32]$frame.Bytes.Length); $writer.Write([uint32]$offset)
            $offset += $frame.Bytes.Length
        }
        foreach ($frame in $frames) { $writer.Write([byte[]]$frame.Bytes) }
        [IO.File]::WriteAllBytes((Join-Path $output 'SectorSystem.ico'),$ico.ToArray())
    } finally { $writer.Dispose(); $ico.Dispose() }
} finally { if ($cropped) { $cropped.Dispose() }; $original.Dispose() }
if ((Get-FileHash -LiteralPath $Source -Algorithm SHA256).Hash -ne $expected) { throw 'Original logo hash changed.' }
Write-Host 'Generated nine-size ICO and 64px header PNG; original logo unchanged.'
