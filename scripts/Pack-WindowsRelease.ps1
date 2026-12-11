param([Parameter(Mandatory)][string]$OutputDirectory, [switch]$Smoke)
$ErrorActionPreference = 'Stop'
$output = [IO.Path]::GetFullPath($OutputDirectory)
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    $project = 'src/SectorSystem/SectorSystem.csproj'
    $commit = git rev-parse HEAD
    if ($LASTEXITCODE -ne 0) { throw 'Could not resolve the Git build source.' }
    $changes = git status --porcelain --untracked-files=normal
    if ($LASTEXITCODE -ne 0 -or $changes) { throw 'Build the release ZIP from a clean checkout.' }
    $version = ([xml](Get-Content src/SectorSystem/Version.props -Raw)).Project.PropertyGroup.Version
    $settings = '/p:Configuration=Release', '/p:Platform=x64', '/p:RuntimeIdentifier=win-x64',
        '/p:SelfContained=true', '/p:PublishSingleFile=false'
    $vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio/Installer/vswhere.exe'
    $msbuild = & $vswhere -latest -products '*' -version '[17.0,18.0)' -requires Microsoft.Component.MSBuild -find 'MSBuild/**/Bin/MSBuild.exe' | Select-Object -First 1
    if (!$msbuild) { throw 'Visual Studio 2022 MSBuild is required to publish WinUI.' }
    $publish = Join-Path ([IO.Path]::GetTempPath()) ("SectorSystem-Publish-" + [guid]::NewGuid().ToString('N'))
    & $msbuild $project /restore /t:Publish @settings "/p:PublishDir=$publish" "/p:RestoreConfigFile=$((Get-Location).Path)\NuGet.Config" /verbosity:minimal /nologo
    if ($LASTEXITCODE -ne 0) { throw 'Self-contained WinUI publish failed.' }
    # The unpackaged build output also contains the compiled XBF and PRI files.
    $target = & $msbuild $project @settings /getProperty:TargetPath /nologo
    if ($LASTEXITCODE -ne 0) { throw 'Could not find the Release build output.' }
    $build = Split-Path -Parent $target
    $updater = [IO.Directory]::CreateTempSubdirectory('SectorSystem-UpdaterPublish-')
    try {
        dotnet publish 'src/SectorSystem.Updater/SectorSystem.Updater.csproj' -c Release -o $updater.FullName --configfile NuGet.Config --nologo
        if ($LASTEXITCODE) { throw 'Windows updater publish failed.' }
        $helper = Join-Path $updater.FullName 'SectorSystem.Updater.exe'
        Copy-Item -LiteralPath $helper -Destination (Join-Path $build 'SectorSystem.Updater.exe')
    } finally {
        [IO.File]::Delete((Join-Path $updater.FullName 'SectorSystem.Updater.exe'))
        [IO.File]::Delete((Join-Path $updater.FullName 'SectorSystem.Updater.pdb'))
        $updater.Delete()
    }
    $exe = Get-Item -LiteralPath (Join-Path $build 'SectorSystem.exe')
    if ($exe.VersionInfo.ProductVersion -cne "$version+$commit") {
        throw "Unexpected x64 release build identity: $($exe.VersionInfo.ProductVersion)"
    }
    $bytes = [IO.File]::ReadAllBytes($exe.FullName)
    $peHeader = [BitConverter]::ToInt32($bytes, 0x3c)
    if ([BitConverter]::ToUInt16($bytes, $peHeader + 4) -ne 0x8664) { throw 'The application is not x64.' }
    $null = [IO.Directory]::CreateDirectory($output)
    $zip = Join-Path $output "SectorSystem-v$version-win-x64.zip"
    python "$PSScriptRoot\release_zip.py" $zip --create-from $build
    if ($LASTEXITCODE -ne 0) { throw 'Release ZIP creation or verification failed.' }
    Write-Host "Packaged $($exe.VersionInfo.ProductVersion)."
    if ($Smoke) {
        $extract = Join-Path $output 'AutomatedExtract'
        Expand-Archive -LiteralPath $zip -DestinationPath $extract
        python "$PSScriptRoot\release_zip.py" $zip --extracted $extract
        if ($LASTEXITCODE -ne 0) { throw 'The automated extraction differs from the ZIP.' }
        $application = Start-Process -FilePath (Join-Path $extract 'SectorSystem.exe') -WorkingDirectory $extract -PassThru
        try {
            $deadline = [DateTime]::UtcNow.AddSeconds(20)
            do {
                Start-Sleep -Milliseconds 250
                $application.Refresh()
            } until ($application.HasExited -or $application.MainWindowHandle -ne 0 -or [DateTime]::UtcNow -ge $deadline)
            if ($application.HasExited -or !$application.MainWindowHandle) { throw 'The extracted application did not open a window.' }
            if (!$application.CloseMainWindow() -or !$application.WaitForExit(8000)) { throw 'The extracted application did not exit cleanly.' }
            Write-Host 'Extracted application launch and close passed. Explorer Extract All remains a separate acceptance check.'
        } finally {
            if (!$application.HasExited) { Stop-Process -Id $application.Id }
        }

        $pathFixture = [IO.Directory]::CreateTempSubdirectory('SectorSystem-PathSmoke-')
        try {
            $label = 'Long folder ' + [char]0x03a9 + '-'
            $padding = 240 - (Join-Path $pathFixture.FullName "$label\SectorSystem.exe").Length
            if ($padding -lt 0) { throw 'The temporary path is too long to construct the 240-character fixture.' }
            $deepExtract = Join-Path $pathFixture.FullName ($label + ('x' * $padding))
            Expand-Archive -LiteralPath $zip -DestinationPath $deepExtract
            $deepExe = Join-Path $deepExtract 'SectorSystem.exe'
            $startup = & "$PSScriptRoot\Measure-Performance.ps1" -Executable $deepExe -StartupOnly -Trials 1 |
                Out-String | ConvertFrom-Json
            if ($startup.Trials.Count -ne 1 -or $startup.Trials[0].StartupReadyMs -le 0) {
                throw 'The 240-character packaged startup did not render.'
            }
            Write-Host 'Extracted application rendered and closed at a 240-character executable path.'
        } finally {
            $resolved = Get-Item -LiteralPath $pathFixture.FullName
            $temp = [IO.Path]::TrimEndingDirectorySeparator([IO.Path]::GetTempPath())
            if ([IO.Path]::GetDirectoryName($resolved.FullName) -ne $temp -or
                $resolved.FullName -ne $pathFixture.FullName -or $resolved.Name -notlike 'SectorSystem-PathSmoke-*' -or
                ($resolved.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
                throw 'Unexpected packaged path test cleanup directory.'
            }
            [IO.Directory]::Delete($resolved.FullName, $true)
        }
    }
} finally {
    Pop-Location
}
