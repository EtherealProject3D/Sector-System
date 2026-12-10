# Windows release packaging

## Build and verify the candidate

Use a clean checkout of the release candidate or approved tag, Visual Studio 2022 MSBuild, the SDK listed in README.md, and Python 3.11 or later. Run these checks on Windows x64.

```powershell
./scripts/Verify.ps1 -Launch -CloseAfterSmokeTest
./scripts/Pack-WindowsRelease.ps1 -OutputDirectory C:\SectorRelease
```

The packager uses the full WinUI Release build output so that the compiled XBF and PRI resources, bundled .NET and Windows App SDK, and Sector assets are present. The ZIP uses conventional Deflate with normalized paths, local headers with recorded sizes and CRCs, and a single central directory without ZIP64. The packager validates the headers, required files and all entry CRCs, compares the full payload with the build directory, and writes the SHA-256 sidecar.

GitHub's Windows release ZIP workflow runs the packager, checks the extracted payload, launches the extracted app, checks first render and clean exit at a 240-character executable path, and uploads the ZIP and sidecar. Use the exact candidate archive for desktop acceptance. The outer GitHub Actions artifact is a container for these two files.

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
