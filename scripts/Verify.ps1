param([switch]$Launch, [switch]$CloseAfterSmokeTest)
$ErrorActionPreference = 'Stop'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$testSettings = $null
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    $project = 'src/SectorSystem/SectorSystem.csproj'
    $buildProperties = '/p:Configuration=Debug', '/p:Platform=x64'
    dotnet restore $project --configfile NuGet.Config -p:Platform=x64
    if ($LASTEXITCODE -ne 0) { throw 'Application restore failed.' }
    $vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio/Installer/vswhere.exe'
    if (!(Test-Path -LiteralPath $vswhere)) { throw 'Visual Studio Installer/vswhere is required for WinUI MSBuild tasks.' }
    $msbuild = & $vswhere -latest -products '*' -version '[17.0,18.0)' -requires Microsoft.Component.MSBuild -find 'MSBuild/**/Bin/MSBuild.exe' | Select-Object -First 1
    if (!$msbuild) { throw 'Visual Studio 2022 MSBuild was not found.' }
    & $msbuild $project /t:Build @buildProperties /verbosity:minimal /nologo
    if ($LASTEXITCODE -ne 0) { throw 'Application build failed.' }
    $application = & $msbuild $project @buildProperties /getProperty:TargetPath /nologo
    if ($LASTEXITCODE -ne 0) { throw 'Cannot locate the built application.' }
    $assembly = Get-Item -LiteralPath $application
    $exe = Get-Item -LiteralPath ([IO.Path]::ChangeExtension($assembly.FullName, '.exe'))
    $identity = $exe.VersionInfo.ProductVersion
    $pattern = '^(?<version>(?<numeric>[0-9]+\.[0-9]+\.[0-9]+)(?:-[0-9A-Za-z-]+(?:\.[0-9A-Za-z-]+)*)?)\+(?<commit>[0-9a-f]{40}|[0-9a-f]{64}|unknown)(?:\.(?<state>dirty|unversioned)\.[0-9a-f]{32})?$'
    if ($identity -cnotmatch $pattern) { throw "Invalid executable product version: $identity" }
    $version = $Matches.version
    $numericVersion = "$($Matches.numeric).0"
    $commit = $Matches.commit
    $state = if ($Matches.state) { $Matches.state } else { 'clean' }
    $native = $exe.VersionInfo
    if ($native.FileVersion -ne $numericVersion -or
        $assembly.VersionInfo.FileVersion -ne $numericVersion -or
        $assembly.VersionInfo.ProductVersion -cne $identity -or
        [Reflection.AssemblyName]::GetAssemblyName($assembly.FullName).Version.ToString() -ne $numericVersion) {
        throw "Build version mismatch between the assembly and Windows executable: $identity"
    }
    if ($commit -ne 'unknown') {
        $head = git --no-optional-locks rev-parse --verify HEAD
        if ($LASTEXITCODE -ne 0 -or $head -cne $commit) { throw "Embedded commit does not match Git HEAD: $commit" }
        $changes = @(git --no-optional-locks status --porcelain --untracked-files=normal)
        if ($LASTEXITCODE -ne 0 -or (($changes.Count -gt 0) -ne ($state -eq 'dirty'))) {
            throw "Embedded source state does not match the Git working tree: $state"
        }
    } elseif ($state -ne 'unversioned') {
        throw 'The application has no Git revision and is missing the unversioned build marker.'
    }
    if ($env:GITHUB_ACTIONS -eq 'true' -and ($env:GITHUB_SHA -cne $commit -or $state -ne 'clean')) {
        throw "CI expected a clean build of $env:GITHUB_SHA. Found $identity."
    }
    Write-Host "Verified build: Sector System $version | commit $commit | $state | Windows file version $numericVersion"
    Write-Host "Product version: $identity"
    dotnet restore tests/SectorSystem.CoreChecks --configfile NuGet.Config
    if ($LASTEXITCODE -ne 0) { throw 'Core check restore failed.' }
    dotnet run --project tests/SectorSystem.CoreChecks --no-restore
    if ($LASTEXITCODE -ne 0) { throw 'Core checks failed.' }
    if ($Launch) {
        $launchStarted = [DateTime]::UtcNow
        $previewReport = $null
        $previousPreviewReport = $env:SECTOR_VERIFY_PREVIEWS
        try {
            if ($CloseAfterSmokeTest) {
                $previewReport = Join-Path ([IO.Path]::GetTempPath()) ('SectorSystem-Preview-' + [guid]::NewGuid().ToString('N') + '.json')
                $testSettings = $previewReport + '.settings.json'
                $env:SECTOR_VERIFY_PREVIEWS = $previewReport
            }
            $process = Start-Process -FilePath $exe.FullName -PassThru
        } finally { $env:SECTOR_VERIFY_PREVIEWS = $previousPreviewReport }
        Start-Sleep -Seconds 3
        if ($process.HasExited) { throw "Application exited during startup: $($process.ExitCode)" }
        $process.Refresh()
        if ($process.MainWindowHandle -eq 0) {
            if ($CloseAfterSmokeTest -and !$process.HasExited) { Stop-Process -Id $process.Id }
            throw 'Process survived but no top-level application window was detected.'
        }
        Write-Host "Launch smoke passed: process $($process.Id), window handle $($process.MainWindowHandle)."
        if ($CloseAfterSmokeTest) {
            $deadline = [DateTime]::UtcNow.AddSeconds(50)
            while (!(Test-Path -LiteralPath $previewReport) -and !$process.HasExited -and [DateTime]::UtcNow -lt $deadline) {
                Start-Sleep -Milliseconds 250
            }
            $previewPassed = $false
            if (Test-Path -LiteralPath $previewReport) {
                try {
                    $preview = Get-Content -LiteralPath $previewReport -Raw | ConvertFrom-Json
                    $previewPassed = $preview.CustomPng -eq $true -and $preview.PhotoThumbnail -eq $true -and $preview.IconRefresh -eq $true -and $preview.BlueFolder -eq $true -and $preview.ViewTemplates -eq $true -and $preview.NavigationStress -eq $true -and $preview.NavigationSymbols -eq $true -and $preview.DriveBars -eq $true -and $preview.DragData -eq $true -and $preview.UiPolish -eq $true -and $preview.HiddenItems -eq $true -and $preview.SearchViews -eq $true -and $preview.Pass4Inspector -eq $true -and $preview.SettingsWindow -eq $true -and $preview.TitleBar -eq $true
                    Write-Host ('Preview smoke report: ' + ($preview | ConvertTo-Json -Compress))
                } finally { [IO.File]::Delete($previewReport) }
            }
            if ($process.HasExited) {
                if ($env:GITHUB_ACTIONS -eq 'true') {
                    $sectorLog = Join-Path $env:LOCALAPPDATA 'SectorSystem/Diagnostics/crash.log'
                    if (Test-Path -LiteralPath $sectorLog) { Get-Content -LiteralPath $sectorLog -Tail 35 }
                }
                throw "Sector exited during the UI checks with code $($process.ExitCode)."
            }
            $null = $process.CloseMainWindow()
            if (!$process.WaitForExit(5000)) {
                Stop-Process -Id $process.Id
                throw 'Application did not close cleanly; settings persistence is unverified.'
            }
            if (!$previewPassed) { throw 'One or more rendered Windows smoke checks failed. See the preview report above.' }
            Write-Host 'Preview smoke passed: custom PNG, real photo thumbnail, icon-only mode and association refresh, Sector blue folder, hidden items in both themes across all eight views and search, and 40 navigation/recycling cycles.'
            $settingsPath = $testSettings
            if (!(Test-Path -LiteralPath $settingsPath)) { throw 'Application did not write settings on close.' }
            if ((Get-Item -LiteralPath $settingsPath).LastWriteTimeUtc -lt $launchStarted.AddSeconds(-1)) {
                throw 'Settings were not updated by this application session.'
            }
            $saved = Get-Content -LiteralPath $settingsPath -Raw | ConvertFrom-Json
            if ($saved.RememberWindow) {
                if ($null -eq $saved.Window -or $saved.Window.Bounds.Width -le 0 -or
                    $saved.Window.Bounds.Height -le 0 -or $saved.Window.Scale -le 0) {
                    throw 'Window placement was not persisted on close.'
                }
                Write-Host 'Window persistence smoke passed: normal bounds and DPI saved on close.'
            } else {
                Write-Host 'Window persistence is disabled in user preferences; geometry check skipped.'
            }
        } else {
            Write-Host 'Confirm visible window and complete TESTING.md checks.'
        }
    }
} finally {
    Pop-Location
    if ($testSettings) { [IO.File]::Delete($testSettings) }
}
