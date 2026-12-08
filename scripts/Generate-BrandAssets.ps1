param([string]$Source = 'D:\Chat-GPT\Sector System\Logo\Neon Blue Layered Folder Icon.png')
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$expected = 'DABE0ACAF4A35468A6285F1F71258DCF4034F53C1C49071DEB8C9B29F3268AF6'
if ((Get-FileHash -LiteralPath $Source -Algorithm SHA256).Hash -ne $expected) { throw 'Unexpected logo source; original artwork must be reviewed.' }
$output = Join-Path (Split-Path $PSScriptRoot -Parent) 'src\SectorSystem\Assets'
[IO.Directory]::CreateDirectory($output) | Out-Null
$original = [Drawing.Image]::FromFile($Source)
try {
    $frames = @()
    foreach ($size in @(16,20,24,32,40,48,64,128,256)) {
        $bitmap = New-Object Drawing.Bitmap($size,$size,[Drawing.Imaging.PixelFormat]::Format32bppArgb)
        $graphics = [Drawing.Graphics]::FromImage($bitmap)
        $stream = New-Object IO.MemoryStream
        try {
            $graphics.Clear([Drawing.Color]::Transparent)
            $graphics.CompositingQuality = [Drawing.Drawing2D.CompositingQuality]::HighQuality
            $graphics.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
            $graphics.PixelOffsetMode = [Drawing.Drawing2D.PixelOffsetMode]::HighQuality
            $scale = [Math]::Min($size / $original.Width, $size / $original.Height)
            $w = [single]($original.Width * $scale); $h = [single]($original.Height * $scale)
            $rectangle = New-Object Drawing.RectangleF(([single](($size-$w)/2)),([single](($size-$h)/2)),$w,$h)
            $graphics.DrawImage($original,$rectangle)
            $bitmap.Save($stream,[Drawing.Imaging.ImageFormat]::Png)
            $bytes = $stream.ToArray()
            $frames += [pscustomobject]@{ Size=$size; Bytes=$bytes }
            if ($size -eq 64) { [IO.File]::WriteAllBytes((Join-Path $output 'SectorLogo.png'),$bytes) }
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
} finally { $original.Dispose() }
if ((Get-FileHash -LiteralPath $Source -Algorithm SHA256).Hash -ne $expected) { throw 'Original logo hash changed.' }
Write-Host 'Generated nine-size ICO and 64px header PNG; original logo unchanged.'
