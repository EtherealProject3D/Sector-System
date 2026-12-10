[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Executable,
    [string]$ProcDump
)
$ErrorActionPreference = 'Stop'
$exe = Get-Item -LiteralPath $Executable
if ($exe.Name -ine 'SectorSystem.exe') { throw 'Supply the built SectorSystem.exe.' }
$debugger = if ($ProcDump) { Get-Item -LiteralPath $ProcDump }
if ($debugger -and $debugger.Name -notin @('procdump.exe', 'procdump64.exe')) {
    throw 'Supply the Sysinternals ProcDump executable.'
}

$id = [guid]::NewGuid().ToString('N')
$directory = [IO.Directory]::CreateDirectory((Join-Path $env:LOCALAPPDATA "SectorSystem\Diagnostics\Capture-$id"))
$previous = $env:SECTOR_CRASH_CAPTURE
try {
    $env:SECTOR_CRASH_CAPTURE = $id
    Write-Host "Local capture directory: $($directory.FullName)"
    if ($debugger) {
        Push-Location -LiteralPath $exe.DirectoryName
        try {
            & $debugger.FullName -ma -e -n 1 -x $directory.FullName $exe.FullName
            if ($LASTEXITCODE -ne 0) { throw "ProcDump exited with code $LASTEXITCODE." }
        } finally { Pop-Location }
    } else {
        $process = Start-Process -FilePath $exe.FullName -WorkingDirectory $exe.DirectoryName -WindowStyle Normal -PassThru
        try {
            Write-Host "Sector System process: $($process.Id)"
            $process.WaitForExit()
            Write-Host ('Sector System exit code: 0x{0:X8}' -f $process.ExitCode)
        } finally { $process.Dispose() }
    }
} finally { $env:SECTOR_CRASH_CAPTURE = $previous }

Get-ChildItem -LiteralPath $directory.FullName -File | Select-Object Name, Length, LastWriteTime
