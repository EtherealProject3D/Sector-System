# Handoffs

## 2026-12-06 — FM-000 initial foundation
Branch: feature/fm-000-foundation. Use the current branch head as the exact checkpoint; this entry ships in that commit.
Base: main 1edc4572b1a0cb6c21d9e92437f6e6db59d5212e.

Source is under src/SectorSystem. Models and ViewModels contain tab/pane state; services isolate Known Folder lookup and settings; Views contain browsing UI. MainWindow currently handles composition and settings-dialog plumbing; further command extraction can follow as functionality grows.

Nine core checks compile and pass locally and in CI. Local WinUI restore remains blocked by DNS, but Windows CI at cba534d5e2ca3f29a06ca8e3d7285776c6a4e8ef compiled the full app and passed launch smoke with a top-level window detected. [Build/launch evidence](https://github.com/EtherealProject3D/Sector-System/actions/runs/47768694125). This does not establish visible interactive UI quality. Do not label this release-ready. The verification script now uses Visual Studio 2022 MSBuild; plain dotnet build failed to locate PRI packaging tasks.

Requested working copy D:\Chat-GPT\Sector System could be listed but Git access was denied. Do not replace it or copy over existing work. Inspect it first, establish its Git state, then fetch/check out the remote feature branch safely. Logo contains Neon Blue Layered Folder Icon.png and Neon Blue Layered Folder Icon.pcraft; leave originals unchanged and verify hashes before/after future import.

Next actions:
1. Fetch and inspect remote branch/PR and current CI result.
2. Run scripts/Verify.ps1 -Launch with network and Windows tooling available.
3. Preserve the passing CI baseline; fix any local or interactive findings on this feature branch and update evidence.
4. Complete TESTING manual checks, including system themes and redirected Known Folders.
5. Create application icon derivatives in a separate asset location; record provenance.
6. Integrate into dev only after validation; keep main unchanged.

## Maintenance HOLD — 2026-12-06
User requested Sector System implementation HOLD until Windows Known Folders are restored from former OneDrive paths and files are safely migrated. Start with read-only diagnostics and review output before migration. Preserve repositories and uncommitted work, skip unexplained reparse points/placeholders, retain conflict versions, back up registry mappings, and require user approval before deleting leftover OneDrive. No migration has been executed in this environment. Resume existing feature branch after verified maintenance; preserve Logo and main.

## Workspace development resumed during maintenance
User authorized "sector it" while migration runs. Continue on feature/fm-000-foundation. Work only in the session workspace and Windows CI; do not build/launch the application locally, alter migrating trees, establish the D: checkout or touch Logo until maintenance is finished. No stable promotion.

Current increment: per-pane in-memory navigation history, guarded async loads, preserved tab/pane controls and focus, folder tab titles, keyboard commands, This PC drives/capacity/Known Folders, clearer Known Folder mode labels and preview. CI passed: [run](https://github.com/EtherealProject3D/Sector-System/actions/runs/47776754966) at 3b62ee02c32ed15d4073c4e05d26f250123ee82f; full application compiled, 31 core checks passed and top-level-window launch smoke passed. No local application build or launch was performed. Maintenance completion and Windows 11 interactive testing remain outstanding.

## 2026-12-07 — startup and window preferences
FM-003/FM-007 implemented on the existing feature branch. Default startup is now This PC; custom startup also applies to new tabs. Unavailable custom locations fall back asynchronously with a visible warning. Only explicit configuration, normal window bounds, monitor work area, DPI and maximized state persist; never last-visited paths/history/workspace tabs.

Settings schema is additive. Legacy Known Folder/pane preferences survive; corrupt settings are backed up before replacement. WindowStateService adapts native Win32 monitor/DPI and AppWindow changes to pure WindowLayout geometry. Local build/launch remains deferred during migration. Windows CI passed: [run](https://github.com/EtherealProject3D/Sector-System/actions/runs/47779160397), source commit 1259f16bb94625d224774035f616ee2aa6563d29; full WinUI compilation, all 59 checks, launch/clean close and fresh bounds/DPI settings save. This validates startup/save smoke, not interactive restart or physical monitor changes. Verify Windows 11 monitor changes, 150% scaling, maximize/minimize/restart and preference cancel behavior after maintenance.

## 2026-12-07 — Known Folder/sidebar customization
FM-005/FM-006 increment: SidebarEditor owns cloned draft entries and commits transactionally to Sector settings. SidebarFoldersDialog supports add/rename/reorder/hide/remove custom shortcuts and independent Follow Windows resets for Known Folders. Built-in catalog entries can be hidden; removal applies only to custom shortcut configuration. KnownFolder custom identities and flags survive settings upgrade. This PC refreshes after a successful save; async listing failures retain prior state with actionable messages.

Windows CI passed: [run](https://github.com/EtherealProject3D/Sector-System/actions/runs/47781207585) at 935d47c3a443cf10c444178c2052cb7ec76c1cbd; full WinUI compilation, all 87 core checks, launch/clean-close and window-placement save smoke. Interactive dialog behavior remains unverified. Local application build/launch, D: setup, Logo integration and Windows maintenance verification remain deferred. After maintenance test multi-edit Cancel, failed-save recovery, disabled custom reset/remove rules, offline UNC targets, This PC refresh and dialog keyboard focus at 150% scaling. Do not treat CI startup smoke as dialog interaction validation.
