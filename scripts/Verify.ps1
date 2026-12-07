param([switch]$Launch)
$ErrorActionPreference = 'Stop'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    dotnet restore src/SectorSystem/SectorSystem.csproj --configfile NuGet.Config -p:Platform=x64
    if ($LASTEXITCODE -ne 0) { throw 'Application restore failed.' }
    dotnet build src/SectorSystem/SectorSystem.csproj --no-restore -c Debug -p:Platform=x64
    if ($LASTEXITCODE -ne 0) { throw 'Application build failed.' }
    dotnet restore tests/SectorSystem.CoreChecks --configfile NuGet.Config
    if ($LASTEXITCODE -ne 0) { throw 'Core check restore failed.' }
    dotnet run --project tests/SectorSystem.CoreChecks --no-restore
    if ($LASTEXITCODE -ne 0) { throw 'Core checks failed.' }
    if ($Launch) {
        $exe = Get-ChildItem src/SectorSystem/bin -Recurse -Filter SectorSystem.exe |
            Where-Object FullName -Match 'Debug' | Select-Object -First 1
        if (!$exe) { throw 'Build output executable not found.' }
        $process = Start-Process -FilePath $exe.FullName -PassThru
        Start-Sleep -Seconds 3
        if ($process.HasExited) { throw "Application exited during startup: $($process.ExitCode)" }
        Write-Host "Process running: $($process.Id). Confirm visible window and complete TESTING.md checks."
    }
} finally { Pop-Location }
