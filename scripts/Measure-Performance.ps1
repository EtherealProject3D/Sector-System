[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Executable,
    [int]$Trials = 3,
    [int[]]$ItemCounts = @(325, 5000),
    [int]$PhotoCount = 48,
    [string]$OutputPath,
    [switch]$StartupOnly
)
$ErrorActionPreference = 'Stop'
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
    if ($StartupOnly) {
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
                if (!$process.WaitForExit(120000)) {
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
                if ($StartupOnly) {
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
    $json = [pscustomobject]@{ SchemaVersion = 1; Build = $exe.VersionInfo.ProductVersion; Trials = $samples } |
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
