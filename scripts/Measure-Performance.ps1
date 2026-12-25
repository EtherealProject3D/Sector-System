[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Executable,
    [int]$Trials = 3,
    [int[]]$ItemCounts = @(325, 5000),
    [int]$PhotoCount = 48,
    [string]$OutputPath,
    [switch]$StartupOnly,
    [switch]$Interactions,
    [switch]$Extended,
    [ValidateSet('File', 'Folder')][string]$FirstMenu,
    [switch]$ImmediateMenu,
    [ValidateSet('txt', 'pdf', 'zip', 'png', 'exe')][string]$MenuFileType = 'txt'
)
$ErrorActionPreference = 'Stop'
if ($Extended -and !$Interactions) { throw '-Extended requires -Interactions. Use -Trials 1 for one five-minute run.' }
if ($Interactions -and ($StartupOnly -or $FirstMenu)) { throw 'Choose just one benchmark.' }
if (($FirstMenu -and $StartupOnly) -or ($ImmediateMenu -and !$FirstMenu)) { throw 'Invalid benchmark mode.' }
if ($PSBoundParameters.ContainsKey('MenuFileType') -and $FirstMenu -ne 'File') { throw 'Choose -FirstMenu File to select a file type.' }
if ($Trials -lt 1 -or (!$StartupOnly -and
    (!$ItemCounts.Count -or @($ItemCounts | Where-Object { $_ -lt 1 }).Count -or $PhotoCount -lt 1))) {
    throw 'The benchmark requires positive trial and fixture counts.'
}
$exe = Get-Item -LiteralPath $Executable
if ($exe.Name -ine 'SectorSystem.exe') { throw 'Supply the built SectorSystem.exe.' }
$asset = Join-Path $exe.DirectoryName 'Assets\SectorFolder.png'
if (!$StartupOnly -and !(Test-Path -LiteralPath $asset -PathType Leaf)) { throw 'The app output is missing Assets\SectorFolder.png.' }

$fixture = [IO.Directory]::CreateTempSubdirectory('SectorSystem-Perf-')
$previous = $env:SECTOR_PERF_ROOT
try {
    if ($Interactions) {
        if ($Extended) { [IO.File]::WriteAllText((Join-Path $fixture.FullName 'extended'), '') }
        $directory = $fixture.CreateSubdirectory('Interactions')
        for ($i = 0; $i -lt 1000; $i++) {
            $null = $directory.CreateSubdirectory(('Folder-{0:D4}' -f $i))
        }
    } elseif ($FirstMenu) {
        $menu = $fixture.CreateSubdirectory('Menu')
        if ($FirstMenu -eq 'Folder') {
            $null = $menu.CreateSubdirectory('SampleFolder')
        } else {
            $file = Join-Path $menu.FullName "sample.$MenuFileType"
            switch ($MenuFileType) {
                'txt' { [IO.File]::WriteAllText($file, 'Sample for right-clicking.') }
                'exe' { [IO.File]::Copy($exe.FullName, $file) }
                'png' { [IO.File]::Copy($asset, $file) }
                'zip' {
                    $archive = [IO.Compression.ZipFile]::Open($file, 'Create')
                    try { $null = $archive.CreateEntry('sample.txt') }
                    finally { $archive.Dispose() }
                }
                'pdf' {
                    # One blank page. All characters are ASCII, so indices are byte offsets.
                    $pdf = "%PDF-1.4`n"
                    $objects = @('<< /Type /Catalog /Pages 2 0 R >>',
                        '<< /Type /Pages /Count 1 /Kids [3 0 R] >>',
                        '<< /Type /Page /Parent 2 0 R /MediaBox [0 0 200 200] /Resources << >> >>')
                    $xref = "xref`n0 4`n0000000000 65535 f `n"
                    for ($n = 0; $n -lt $objects.Length; $n++) {
                        $xref += $pdf.Length.ToString('D10') + " 00000 n `n"
                        $pdf += "$($n + 1) 0 obj`n$($objects[$n])`nendobj`n"
                    }
                    $pdf += $xref + "trailer`n<< /Root 1 0 R /Size 4 >>`nstartxref`n$($pdf.Length)`n%%EOF`n"
                    [IO.File]::WriteAllText($file, $pdf, [Text.Encoding]::ASCII)
                }
            }
        }
        if ($ImmediateMenu) { [IO.File]::WriteAllText((Join-Path $fixture.FullName 'immediate'), '') }
    } elseif ($StartupOnly) {
        [IO.File]::WriteAllText((Join-Path $fixture.FullName 'startup-only'), '')
    } else {
        foreach ($count in ($ItemCounts | Select-Object -Unique)) {
            $directory = [IO.Directory]::CreateDirectory((Join-Path $fixture.FullName "Listings\$count"))
            for ($i = 0; $i -lt $count; $i++) {
                [IO.File]::WriteAllText((Join-Path $directory.FullName ('Item-{0:D6}.txt' -f $i)), '')
            }
        }
        $photos = [IO.Directory]::CreateDirectory((Join-Path $fixture.FullName 'Photos'))
        for ($i = 0; $i -lt $PhotoCount; $i++) {
            [IO.File]::Copy($asset, (Join-Path $photos.FullName ('Photo-{0:D6}.png' -f $i)))
        }
    }

    $env:SECTOR_PERF_ROOT = $fixture.FullName
    $report = Join-Path $fixture.FullName 'report.json'
    $samples = @(
        for ($trial = 1; $trial -le $Trials; $trial++) {
            [IO.File]::Delete($report)
            [IO.File]::Delete((Join-Path $fixture.FullName 'settings.json'))
            $process = Start-Process -FilePath $exe.FullName -WorkingDirectory $exe.DirectoryName -WindowStyle Normal -PassThru
            try {
                if (!$process.WaitForExit((120000 + 320000 * [int]$Extended.IsPresent))) {
                    $null = $process.CloseMainWindow()
                    if (!$process.WaitForExit(4000)) { Stop-Process -Id $process.Id }
                    throw "Benchmark trial $trial timed out."
                }
                if (!(Test-Path -LiteralPath $report -PathType Leaf)) {
                    throw "Benchmark trial $trial exited with code $($process.ExitCode) without writing a report."
                }
                $sample = Get-Content -LiteralPath $report -Raw | ConvertFrom-Json
                if ($sample.Error) { throw "Benchmark trial $trial failed. $($sample.Error) $($sample.StackTrace)" }
                if ($process.ExitCode -ne 0 -or $sample.Build -cne $exe.VersionInfo.ProductVersion) {
                    throw "Benchmark trial $trial exited abnormally or used a different build."
                }
                if ($Interactions) {
                    if ($sample.Count -ne 1000 -or @($sample.Samples).Count -ne (12 + 50 * [int]$Extended.IsPresent)) {
                        throw "Incomplete interaction trial $trial."
                    }
                } elseif ($FirstMenu) {
                    if ($sample.MenuTarget -ne $FirstMenu -or $sample.FirstCommands -lt 1 -or $sample.RepeatCommands -lt 1 -or
                        $sample.FirstMenuMs -le 0 -or $sample.RepeatMenuMs -le 0 -or !$sample.Warmup) {
                        throw "Benchmark trial $trial did not prepare both native menus."
                    }
                } elseif ($StartupOnly) {
                    if (!$sample.StartupStagesMs -or $sample.StartupReadyMs -lt $sample.FirstFrameMs) {
                        throw "Benchmark trial $trial did not report the initial rendered drive view."
                    }
                } elseif (@($sample.Listings).Count -ne 2 * @($ItemCounts | Select-Object -Unique).Count -or
                    @($sample.Thumbnails).Count -ne 2) {
                    throw "Benchmark trial $trial did not report all listing and thumbnail samples."
                }
                $sample
            } finally { $process.Dispose() }
        }
    )
    $result = [ordered]@{ SchemaVersion = 1; Build = $exe.VersionInfo.ProductVersion; Trials = $samples }
    if ($Interactions) {
        $summary = [ordered]@{}
        foreach ($metric in 'SelectionMs', 'NextFrameMs', 'ChangedMenuMs', 'BindMs', 'QueryMs') {
            $values = @($samples.Samples.$metric | Sort-Object)
            $mid = [int]($values.Count / 2)
            $summary[$metric] = [ordered]@{
                Median = ($values[$mid - 1] + $values[$mid]) / 2
                P95 = $values[[Math]::Ceiling($values.Count * .95) - 1]
                Max = $values[-1]
            }
        }
        $result['Interactions'] = $summary
    }
    $json = [pscustomobject]$result |
        ConvertTo-Json -Depth 8
    if ($OutputPath) { Set-Content -LiteralPath $OutputPath -Value $json -Encoding utf8 }
    $json
} finally {
    $env:SECTOR_PERF_ROOT = $previous
    $resolved = (Get-Item -LiteralPath $fixture.FullName).FullName
    $temp = [IO.Path]::TrimEndingDirectorySeparator([IO.Path]::GetTempPath())
    if ([IO.Path]::GetDirectoryName($resolved) -ne $temp -or $resolved -ne $fixture.FullName -or
        $fixture.Name -notlike 'SectorSystem-Perf-*') { throw 'Unexpected benchmark cleanup path.' }
    [IO.Directory]::Delete($resolved, $true)
}
