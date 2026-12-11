[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$ZipPath,
    [Parameter(Mandatory)][string]$OutputDirectory,
    [string]$PreviousZipPath
)

$ErrorActionPreference = 'Stop'
$repository = Split-Path $PSScriptRoot -Parent
$archive = (Get-Item -LiteralPath $ZipPath).FullName
$previous = if ($PreviousZipPath) { (Get-Item -LiteralPath $PreviousZipPath).FullName }
$output = [IO.Path]::GetFullPath($OutputDirectory)
$scratch = [IO.Directory]::CreateTempSubdirectory('SectorSystem-Msi-')
$family = 'e71529a9-9637-48d1-bd0d-ee58bbf9b8e9'
$productionName = 'Sector System'
$productionFolder = 'SectorSystem'
$wixVersion = '6.0.2'
$wix = Join-Path $scratch.FullName 'tools\wix.exe'
$verifyZip = Join-Path $PSScriptRoot 'release_zip.py'
$msiexec = Join-Path ([Environment]::SystemDirectory) 'msiexec.exe'

function Test-ArchivePayload($Zip, $Directory) {
    & python $verifyZip $Zip --extracted $Directory | Out-Host
    if ($LASTEXITCODE) { throw "The packaged payload does not match $Zip." }
}

function Get-Payload($Zip, $FolderName) {
    $sidecar = Get-Content -LiteralPath "$Zip.sha256" -Raw
    if ($sidecar -notmatch '^(?<hash>[a-fA-F0-9]{64})  (?<name>[^\r\n]+)\s*$' -or
        $Matches.name -cne [IO.Path]::GetFileName($Zip)) {
        throw "The ZIP checksum sidecar is invalid for $Zip."
    }
    & python $verifyZip $Zip --sha256 $Matches.hash | Out-Host
    if ($LASTEXITCODE) { throw "Portable ZIP verification failed for $Zip." }
    $path = Join-Path $scratch.FullName $FolderName
    Expand-Archive -LiteralPath $Zip -DestinationPath $path
    Test-ArchivePayload $Zip $path
    $exe = Get-Item -LiteralPath (Join-Path $path 'SectorSystem.exe')
    if ($exe.VersionInfo.ProductVersion -cnotmatch '^(?<version>(?<major>\d+)\.(?<minor>\d+)\.(?<patch>\d+)(?:-(?<stage>dev|preview|rc)\.(?<build>[1-9]\d*))?)\+(?<commit>[a-f0-9]{40})$') {
        throw "Require a clean versioned application payload. Found $($exe.VersionInfo.ProductVersion)."
    }
    $version = $Matches.version
    $commit = $Matches.commit
    $major = [int]$Matches.major
    $minor = [int]$Matches.minor
    $patch = [int]$Matches.patch
    $build = [int]$Matches.build
    $offset = switch ($Matches.stage) { 'dev' { 0 } 'preview' { 200 } 'rc' { 400 } default { 999 } }
    # MSI compares exactly three numeric fields. Keep prereleases ordered below their final release.
    if ($major -gt 255 -or $minor -gt 255 -or $patch -gt 64 -or $build -gt 199) {
        throw "The application version exceeds the Windows Installer version mapping: $version."
    }
    $bytes = [IO.File]::ReadAllBytes($exe.FullName)
    $pe = [BitConverter]::ToInt32($bytes, 0x3c)
    if ([BitConverter]::ToUInt16($bytes, $pe + 4) -ne 0x8664) { throw 'The payload is not x64.' }
    [pscustomobject]@{
        Zip = $Zip; Path = $path; Version = $version; Commit = $commit
        MsiVersion = "$major.$minor.$($patch * 1000 + $offset + $build)"
    }
}

function New-Package($Payload, $UpgradeCode, $Name, $Folder, $RegistryKey, $Msi) {
    $generated = [IO.Path]::ChangeExtension($Msi, '.wxs')
    $productCode, $shortcutGuid = & python -c 'import sys, uuid; n=uuid.UUID(sys.argv[1]); print(uuid.uuid5(n, "product:" + sys.argv[2])); print(uuid.uuid5(n, "start-menu"))' $UpgradeCode $Payload.MsiVersion
    if ($LASTEXITCODE) { throw 'Could not generate Windows Installer identifiers.' }
    & python (Join-Path $PSScriptRoot 'installer_payload.py') $Payload.Path $generated $UpgradeCode $RegistryKey
    if ($LASTEXITCODE) { throw 'Could not author the installer payload.' }
    try {
        & $wix build -arch x64 -d "ProductName=$Name" -d "InstallName=$Folder" -d "RegistryKey=$RegistryKey" -d "UpgradeCode=$UpgradeCode" -d "ProductCode=$productCode" -d "ShortcutGuid=$shortcutGuid" -d "MsiVersion=$($Payload.MsiVersion)" -d "ApplicationVersion=$($Payload.Version)" -d "Payload=$($Payload.Path)" -out $Msi (Join-Path $repository 'installer\SectorSystem.wxs') $generated | Out-Host
        if ($LASTEXITCODE) { throw "WiX could not build $Msi." }
    } finally {
        [IO.File]::Delete($generated)
    }
    ([guid]$productCode).ToString('B').ToUpperInvariant()
}

function Invoke-Msi($Arguments, $Label, [int[]]$Expected = @(0)) {
    $log = Join-Path $scratch.FullName "$Label.log"
    $process = Start-Process -FilePath $msiexec -ArgumentList "$Arguments /qn /norestart /l*v `"$log`"" -WindowStyle Hidden -PassThru
    try {
        if (!$process.WaitForExit(180000)) { throw "Windows Installer timed out. See $log." }
        if ($process.ExitCode -notin $Expected) { throw "Windows Installer returned $($process.ExitCode). See $log." }
    } finally { $process.Dispose() }
}

function Test-PackagedLaunch($Exe, $SettingsFile) {
    $fixture = Split-Path -Parent $SettingsFile
    $report = Join-Path $fixture 'report.json'
    [IO.File]::Delete($report)
    $previousEnv = $env:SECTOR_PERF_ROOT
    try {
        $env:SECTOR_PERF_ROOT = $fixture
        $process = Start-Process -FilePath $Exe -WorkingDirectory (Split-Path -Parent $Exe) -WindowStyle Normal -PassThru
    } finally { $env:SECTOR_PERF_ROOT = $previousEnv }
    try {
        if (!$process.WaitForExit(45000)) { throw 'The installed application did not finish the rendered startup test.' }
        $startup = Get-Content -LiteralPath $report -Raw | ConvertFrom-Json
        if ($process.ExitCode -ne 0 -or $startup.Error -or $startup.StartupReadyMs -le 0 -or
            $startup.Build -cne (Get-Item -LiteralPath $Exe).VersionInfo.ProductVersion) {
            throw "The installed application failed startup. $($startup.Error)"
        }
        $saved = Get-Content -LiteralPath $SettingsFile -Raw | ConvertFrom-Json
        if ($saved.Density -ne 2 -or $saved.RememberWindow -ne $false) {
            throw 'The installed application did not preserve the seeded preferences.'
        }
    } finally {
        if (!$process.HasExited) {
            $null = $process.CloseMainWindow()
            if (!$process.WaitForExit(4000)) { Stop-Process -Id $process.Id }
        }
        $process.Dispose()
    }
}

function Test-UpgradeLifecycle($Before, $After) {
    if (-not ('SectorInstallerTest.WindowsInstaller' -as [type])) {
        Add-Type -TypeDefinition @"
using System.Runtime.InteropServices;
namespace SectorInstallerTest {
    public static class WindowsInstaller {
        [DllImport("msi.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        public static extern int MsiQueryProductStateW(string productCode);
    }
}
"@
    }
    $installed = 5 # INSTALLSTATE_DEFAULT
    if ([version]$Before.MsiVersion -ge [version]$After.MsiVersion) { throw 'The upgrade needs an older portable ZIP.' }
    $testFamily = [guid]::NewGuid().ToString()
    $id = $testFamily.Substring(0, 8)
    $name = "Sector System Installer Test $id"
    $folder = "SectorSystem-MsiTest-$id"
    $key = "Software\EtherealProject3D\$folder"
    $install = Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) "Programs\$folder"
    $link = Join-Path ([Environment]::GetFolderPath('Programs')) "$name.lnk"
    $oldMsi = Join-Path $scratch.FullName 'Previous.msi'
    $newMsi = Join-Path $scratch.FullName 'Upgrade.msi'
    $preferences = [IO.Directory]::CreateTempSubdirectory('SectorSystem-Perf-')
    $settings = Join-Path $preferences.FullName 'settings.json'
    [IO.File]::WriteAllText($settings, '{"Density":2,"RememberWindow":false}')
    [IO.File]::WriteAllText((Join-Path $preferences.FullName 'startup-only'), '')
    try {
        $oldProduct = New-Package $Before $testFamily $name $folder $key $oldMsi
        $newProduct = New-Package $After $testFamily $name $folder $key $newMsi
        $original = (Get-FileHash -LiteralPath $settings).Hash
        Invoke-Msi "/i `"$oldMsi`"" 'InstallPrevious'
        Test-ArchivePayload $Before.Zip $install
        if ((Get-FileHash -LiteralPath $settings).Hash -ne $original) { throw 'The initial install modified settings.' }
        if (!(Test-Path -LiteralPath $link -PathType Leaf)) { throw 'The Start menu shortcut is missing.' }
        Test-PackagedLaunch (Join-Path $install 'SectorSystem.exe') $settings
        $saved = (Get-FileHash -LiteralPath $settings).Hash

        $exe = Join-Path $install 'SectorSystem.exe'
        $helper = Join-Path $After.Path 'SectorSystem.Updater.exe'
        $useUpdater = Test-Path -LiteralPath $helper -PathType Leaf
        $state = Join-Path $scratch.FullName 'InstalledUpdateState'
        $coreChecks = Join-Path $repository 'tests/SectorSystem.CoreChecks'
        $previousIdentity = "$($Before.Version)+$($Before.Commit)"
        $currentIdentity = "$($After.Version)+$($After.Commit)"
        if ($useUpdater) {
            dotnet run --project $coreChecks -- --update-transaction upgrade $exe $oldMsi $newMsi $previousIdentity $currentIdentity $testFamily $state
            if ($LASTEXITCODE) { throw 'Installed Update Manager upgrade failed.' }
        } else {
            Invoke-Msi "/i `"$newMsi`"" 'Upgrade'
        }
        Test-ArchivePayload $After.Zip $install
        if ((Get-FileHash -LiteralPath $settings).Hash -ne $saved) { throw 'The upgrade modified settings.' }
        if ([SectorInstallerTest.WindowsInstaller]::MsiQueryProductStateW($oldProduct) -eq $installed -or
            [SectorInstallerTest.WindowsInstaller]::MsiQueryProductStateW($newProduct) -ne $installed) {
            throw 'Upgrade did not replace the existing Windows Installer registration.'
        }
        Invoke-Msi "/i `"$oldMsi`"" 'RejectDowngrade' @(1603)
        if (!(Select-String -LiteralPath (Join-Path $scratch.FullName 'RejectDowngrade.log') -SimpleMatch 'A newer version of Sector System is already installed.' -Quiet)) {
            throw 'The older installer failed for a reason other than the downgrade guard.'
        }
        Test-ArchivePayload $After.Zip $install
        Test-PackagedLaunch (Join-Path $install 'SectorSystem.exe') $settings
        $saved = (Get-FileHash -LiteralPath $settings).Hash

        if ($useUpdater) {
            dotnet run --project $coreChecks -- --update-transaction rollback $exe $oldMsi $newMsi $previousIdentity $currentIdentity $testFamily $state
            if ($LASTEXITCODE) { throw 'Installed Update Manager rollback failed.' }
            Test-ArchivePayload $Before.Zip $install
            if ((Get-FileHash -LiteralPath $settings).Hash -ne $saved) { throw 'Installed rollback modified settings.' }
            Test-PackagedLaunch $exe $settings
            $saved = (Get-FileHash -LiteralPath $settings).Hash
            # The earlier installer has been restored and should uninstall cleanly.
            Invoke-Msi "/x `"$oldMsi`"" 'UninstallRestored'
            $uninstalledProduct = $oldProduct

            $portable = Join-Path $scratch.FullName 'PortableUpdateState'
            Test-PackagedLaunch (Join-Path $Before.Path 'SectorSystem.exe') $settings
            $saved = (Get-FileHash -LiteralPath $settings).Hash
            dotnet run --project $coreChecks -- --portable-update $Before.Path $After.Zip $currentIdentity $helper $portable
            if ($LASTEXITCODE) { throw 'Detached portable Update Manager test failed.' }
            if ((Get-FileHash -LiteralPath $settings).Hash -ne $saved) { throw 'Portable rollback modified settings.' }
            Test-PackagedLaunch (Join-Path $portable 'Next\SectorSystem.exe') $settings
            Test-PackagedLaunch (Join-Path $Before.Path 'SectorSystem.exe') $settings
            $saved = (Get-FileHash -LiteralPath $settings).Hash
        } else {
            Invoke-Msi "/x `"$newMsi`"" 'Uninstall'
            $uninstalledProduct = $newProduct
        }
        if ((Test-Path -LiteralPath $install) -or (Test-Path -LiteralPath $link) -or
            [SectorInstallerTest.WindowsInstaller]::MsiQueryProductStateW($uninstalledProduct) -eq $installed -or
            (Get-FileHash -LiteralPath $settings).Hash -ne $saved) {
            throw 'Uninstall left installed files, shortcut, or registration, or modified settings.'
        }
        Invoke-Msi "/i `"$newMsi`"" 'FreshInstallCandidate'
        Test-ArchivePayload $After.Zip $install
        if ((Get-FileHash -LiteralPath $settings).Hash -ne $saved -or
            !(Test-Path -LiteralPath $link -PathType Leaf)) {
            throw 'Fresh installation did not preserve settings or create the Start menu shortcut.'
        }
        Test-PackagedLaunch (Join-Path $install 'SectorSystem.exe') $settings
        $saved = (Get-FileHash -LiteralPath $settings).Hash
        Invoke-Msi "/x `"$newMsi`"" 'UninstallCandidate'
        if ((Test-Path -LiteralPath $install) -or (Test-Path -LiteralPath $link) -or
            [SectorInstallerTest.WindowsInstaller]::MsiQueryProductStateW($newProduct) -eq $installed -or
            (Get-FileHash -LiteralPath $settings).Hash -ne $saved) {
            throw 'Uninstall of the freshly installed candidate did not preserve the expected state.'
        }
        Write-Host "Fresh install, upgrade, downgrade guard, uninstall, settings preservation and installed startup passed ($($Before.Version) -> $($After.Version))."
    } finally {
        foreach ($msi in @($newMsi, $oldMsi)) {
            if (Test-Path -LiteralPath $msi) {
                $nameForLog = [IO.Path]::GetFileNameWithoutExtension($msi)
                Invoke-Msi "/x `"$msi`"" "Cleanup-$nameForLog" @(0, 1605)
            }
        }
        # The fixture contains only the three known files created by the startup test.
        foreach ($nameForFile in @('settings.json', 'report.json', 'startup-only')) {
            [IO.File]::Delete((Join-Path $preferences.FullName $nameForFile))
        }
        $preferences.Delete()
    }
}

Push-Location $repository
$completed = $false
try {
    $commit = git rev-parse HEAD
    if ($LASTEXITCODE) { throw 'Could not resolve the installer source commit.' }
    $changes = git status --porcelain --untracked-files=normal
    if ($LASTEXITCODE -or $changes) { throw 'Build the installer from a clean checkout.' }
    $version = ([xml](Get-Content -LiteralPath 'src/SectorSystem/Version.props' -Raw)).Project.PropertyGroup.Version
    $candidate = Get-Payload $archive 'CandidatePayload'
    if ($candidate.Version -cne $version -or $candidate.Commit -cne $commit) {
        throw 'The verified portable ZIP does not match this installer checkout.'
    }
    dotnet tool install wix --version $wixVersion --tool-path (Split-Path -Parent $wix) --configfile NuGet.Config
    if ($LASTEXITCODE) { throw 'Could not restore the pinned WiX tool.' }

    $package = Join-Path $scratch.FullName "SectorSystem-v$version-win-x64.msi"
    $null = New-Package $candidate $family $productionName $productionFolder 'Software\EtherealProject3D\SectorSystem\Installer' $package
    $admin = Join-Path $scratch.FullName 'AdministrativeImage'
    Invoke-Msi "/a `"$package`" TARGETDIR=`"$admin`"" 'ExtractMsi'
    $exe = @(Get-ChildItem -LiteralPath $admin -Filter 'SectorSystem.exe' -File -Recurse)
    if ($exe.Count -ne 1) { throw 'Expected one application in the MSI administrative image.' }
    Test-ArchivePayload $candidate.Zip $exe[0].DirectoryName
    if ($previous) { Test-UpgradeLifecycle (Get-Payload $previous 'PreviousPayload') $candidate }

    $null = [IO.Directory]::CreateDirectory($output)
    $destination = Join-Path $output ([IO.Path]::GetFileName($package))
    [IO.File]::Copy($package, $destination)
    $hash = (Get-FileHash -LiteralPath $destination -Algorithm SHA256).Hash.ToLowerInvariant()
    [IO.File]::WriteAllText("$destination.sha256", "$hash  $([IO.Path]::GetFileName($destination))" + [Environment]::NewLine)
    Write-Host "Verified MSI $destination"
    $completed = $true
} finally {
    Pop-Location
    if ($completed) {
        $resolved = Get-Item -LiteralPath $scratch.FullName
        if ($resolved.FullName -ne $scratch.FullName -or
            $resolved.Parent.FullName -ne [IO.Path]::TrimEndingDirectorySeparator([IO.Path]::GetTempPath()) -or
            $resolved.Name -notlike 'SectorSystem-Msi-*' -or
            ($resolved.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
            throw 'Unexpected installer temporary directory.'
        }
        $resolved.Delete($true)
    } else {
        Write-Warning "Installer build and test logs remain in $($scratch.FullName)."
    }
}
