# Testing

## Commands
```powershell
./scripts/Verify.ps1
./scripts/Verify.ps1 -Launch
```
Open SectorSystem.sln in Visual Studio 2022 with Debug/x64 as an alternative.

## Actual local evidence — 2026-12-06
- SDK detected: 9.0.319.
- Initial restore: denied access to user NuGet configuration.
- Retried with workspace APPDATA/NUGET_PACKAGES, explicit NuGet.Config and workload resolver disabled: NU1301, api.nuget.org DNS unavailable.
- Core-check project restore succeeded (no external packages).
- Core-check build with UseSharedCompilation=false: **passed, 0 warnings, 0 errors**.
- Core execution: **9 checks passed**: pane listing, right-pane independence, tab independence, failed-location preservation, failed-listing preservation, parent navigation, custom path resolution, original-local resolution, unique default Known Folder IDs.
- WinUI C#/XAML compilation: **not reached**.
- Application launch: **not reached; no executable produced**.
- CI is defined; its outcome must be read separately before claiming a WinUI pass.

## Required interactive checks
- Visible window opens without exceptions; light/dark theme, Mica fallback, keyboard focus, scaling and resize behave correctly.
- Open two tabs; navigate both independently and close tabs, including the final tab.
- Toggle dual pane, navigate each side, switch tabs and toggle layout; pane paths/listings remain independent.
- Enter valid, missing, inaccessible, UNC and root paths; verify errors and parent handling.
- Known Folders follow actual Windows redirection (including OneDrive when Windows uses it).
- Change visibility, label, order and all three modes; restart and verify preferences; cancel leaves settings unchanged.
- Missing original-local folders and invalid custom paths do not modify Windows or lose current listing.
- Drive readiness/permission failures are visible and do not crash the application.
- Confirm no stock Explorer changes and no browsing paths persisted.
- Verify application icon once derivative integration is complete.

Process-survival checks alone do not prove visible or usable UI. Record actual visible launch evidence before closing FM-000.
