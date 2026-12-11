# Windows release packaging

## Build and verify the candidate

Use a clean checkout of the release candidate or approved tag, Visual Studio 2022 MSBuild, the SDK listed in README.md, and Python 3.11 or later. Run these checks on Windows x64.

```powershell
./scripts/Verify.ps1 -Launch -CloseAfterSmokeTest
./scripts/Pack-WindowsRelease.ps1 -OutputDirectory C:\SectorRelease
```

The packager uses the full WinUI Release build output so that the compiled XBF and PRI resources, bundled .NET and Windows App SDK, and Sector assets are present. The ZIP uses conventional Deflate with normalized paths, local headers with recorded sizes and CRCs, and a single central directory without ZIP64. The packager validates the headers, required files and all entry CRCs, compares the full payload with the build directory, and writes the SHA-256 sidecar.

GitHub's Windows release ZIP workflow runs the packager, checks the extracted payload, launches the extracted app, checks first render and clean exit at a 240-character executable path, and uploads the ZIP and sidecar. Use the exact candidate archive for desktop acceptance. The outer GitHub Actions artifact is a container for these two files.

## Windows installer candidate

Build the portable ZIP first from the same clean checkout, then run:

~~~powershell
./scripts/Pack-WindowsInstaller.ps1 -ZipPath C:\SectorRelease\SectorSystem-v0.6.4-dev.1-win-x64.zip -OutputDirectory C:\SectorRelease
~~~

The script checks the ZIP checksum and executable identity, builds the MSI with pinned WiX 6.0.2, and administratively extracts the MSI to compare each installed file with the ZIP. The output includes the MSI and its SHA-256 sidecar. GitHub's Windows release ZIP workflow uploads the MSI and ZIP as separate artifacts from the same build.

Open the MSI to install for the current user. Start Sector System from the Start menu. Manage or uninstall it from Settings > Apps > Installed apps. Application files install under %LOCALAPPDATA%\Programs\SectorSystem. Portable and installed copies use the same %LOCALAPPDATA%\SectorSystem\settings.json. Windows Installer owns only the installed application payload, its Start menu entry and installer registration.

Pass -PreviousZipPath with an earlier clean, checksummed ZIP to run the isolated MSI lifecycle. This authors both test installers from the corresponding ZIPs. The temporary installer identity gives the test its own registration, Start menu shortcut and file directory. Application startup runs against a disposable settings file.

The Windows Installer version sorts the application release channels using its three numeric fields. The third field is application patch × 1,000 plus a channel offset of 0 for dev, 200 for preview, 400 for rc and 999 for the final version, plus the prerelease build number where applicable. About Sector and artifact filenames use the application version. Use a new development number for each distributed installer build. [Windows Installer version comparison](https://learn.microsoft.com/en-us/windows/desktop/msi/upgrade-table)

## Update Manager release assets

Publish the corresponding x64 ZIP and MSI as assets on the same versioned GitHub Release. Use the filenames produced by the package scripts. Update Manager checks the latest stable publication, verifies the GitHub SHA-256 asset digest, and resolves the release tag to the application commit. Git tags and Actions artifacts are checkpoints and candidates.

About Sector offers a manual check and a separate install action. For an isolated GitHub update test, publish a baseline and a newer build as prereleases with matching MSI and ZIP assets, then select Include test prereleases in About Sector before checking. MSI updates need a verified copy of the running version's MSI, either retained from a previous Update Manager transaction or available as a GitHub Release asset. This preparation happens before Windows changes the installed copy. Rollback reinstalls the retained MSI. The portable path opens the updated app from a new sibling folder and keeps the existing copy for rollback. Both formats keep using the same profile settings.

To exercise the lifecycle on Windows, pass an earlier ZIP and its sidecar as -PreviousZipPath to Pack-WindowsInstaller.ps1 when packaging a build with the updater. The script runs the upgrade and rollback engine against a separate MSI family and tests the portable helper against extracted ZIP copies. [GitHub Releases API](https://docs.github.com/en/rest/releases/releases#get-the-latest-release)

## File Explorer acceptance

In File Explorer on Windows 11, open the actual release ZIP and confirm that SectorSystem.exe and the Assets and Views folders are visible. Use Explorer's **Extract All** to a new folder, then run SectorSystem.exe from that folder. In Settings → About Sector confirm the application version, x64 architecture, clean source state, and full expected Git commit. Confirm the existing preferences still load and that opening and closing the app preserves those preferences.

Run the archive comparison against the Explorer output, using the hash from the sidecar.

```powershell
python scripts/release_zip.py C:\SectorRelease\SectorSystem-v0.5.8-win-x64.zip --sha256 <sha256> --extracted C:\SectorRelease\ExplorerExtract
```

Record the Windows build, ZIP hash, extraction outcome, application identity, and settings check in TESTING.md. Automated extraction checks supplement the actual Explorer test.

## After upload

Download a fresh copy of the exact ZIP from the GitHub Releases asset URL. Run the same checksum and archive validation and repeat Explorer open, Extract All, launch, and About on the downloaded ZIP. Record the release URL and evidence. For an Actions candidate, download the artifact from GitHub and repeat the checks on the inner application ZIP before asking for acceptance. Obtain the user's acceptance before stable promotion and final tagging. Preserve older tags and assets.

Apply the downloaded-artifact verification and launch checks to future installer and Update Manager payloads as those delivery paths are developed.
