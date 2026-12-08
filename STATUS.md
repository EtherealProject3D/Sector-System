# Current status

Updated: 2026-12-07 (America/Los_Angeles).
Owner: initial Work development environment.
Scope: resumed FM-000 local setup and interactive validation on the existing foundation.
User resumed Sector after fresh-session Windows folder checks passed and confirmed migrated projects open and work. D: checkout setup and local WinUI launch remain pending.
Branch: feature/fm-000-foundation; integration branch dev; main unchanged.

## Migration copy/mapping success — fresh-session checks pending
User supplied successful recovery output for checkpoint C:\Users\ionre\OneDrive-Migration-Backups\20261207-145731-4cd16f: all 178,211 files and 67,238,092,635 bytes verified using preflight/locked-source/destination/final-source SHA-256; 68,319 copied, 109,885 identical existing, seven incoming conflicts preserved. Targeted Known Folder mappings were written. SourceDeleted=false; old-path references are not repaired. Original OneDrive data and the unexplained system file remain untouched.

Next: user saves work, signs out and back in, then runs that checkpoint's Verify-After-SignIn.ps1. Review resulting Known Folder/cache resolution, then address specific application/shortcut/project/environment references. Migration is not yet fully verified; do not delete OneDrive or backups. Local Sector setup/testing remains deferred until the maintenance verification completes. This checkpoint supersedes earlier stopped-attempt notes below.

## Migration metadata-check correction — 2026-12-07
The second attempt stopped at Slate target/debug/slate_bridge.dll.exp under checkpoint C:\Users\ionre\OneDrive-Migration-Backups\20261207-141431-c35a51. It has 109,892 verified rows (2 newly copied, 109,883 identical existing, seven incoming conflicts preserved), chaining to the first checkpoint. The mapping switch did not start.

Read-only investigation confirmed both DLL/EXP names are NTFS hardlinks to their deps aliases (link count two, identical file identities and SHA-256 hashes). The initial directory inventory had stale November 9 metadata while current handle-visible metadata dated November 24; a metadata mismatch did not establish an active build or user edit. Microsoft documents stale per-link directory metadata: https://learn.microsoft.com/en-us/windows/win32/api/winbase/nf-winbase-createhardlinkw.

OneDrive-Resume-ContentVerified.ps1 replaces the metadata-only source-change guard with file-handle metadata, a preflight SHA-256 baseline, locked-source content comparison, destination hashes and a final source hash pass. Metadata-only differences are accepted; genuine byte changes and project conflicts still stop before switching mappings. It defaults to the latest checkpoint and retains the ownership/conflict/rollback safeguards. Windows PowerShell 5.1 fixture tests passed, including cached metadata, timestamp-only changes and real content changes; actual Slate aliases were read-only verified. User execution/result of this corrected script remain pending. No deletion is approved.

## Windows maintenance checkpoint
Read-only local diagnostics reviewed. Former OneDrive source: 178,211 files, approximately 67.2 GB, no source reparse/offline/recall flags reported. Existing local destinations contain 3,082 file/file collisions and 94 flagged entries (91 node_modules links and three compatibility links). Screenshots also resolves under OneDrive. The unexplained hidden item is a 63-byte system file and must remain untouched.

Prepared a local PowerShell 5.1 copy/hash/restore script with conflict archive, full mapping-key exports, targeted rollback and post-sign-in verifier. Fixture checks passed. **Initial migration stopped safely when Slate's target/debug/slate_bridge.dll changed. The checkpoint has 109,890 verified rows (106,808 copied, 3,075 identical existing, 7 incoming conflicts preserved). The mapping switch did not start; no source files were deleted.** A checkpoint-aware recovery script has been prepared and fixture-tested in Windows PowerShell 5.1; execution and outcome remain pending. It validates ownership of partial project copies, refuses unknown/modified destination files or source deletions, preserves new conflicts and blocks the registry switch for project conflicts requiring review. Pause source builds/Slate before recovery. Windows maintenance remains in progress; workspace development resumed by explicit user instruction. Do not treat the diagnostic review as migration completion. Old application/shortcut/environment references still require targeted review after copying. No deletion is authorized yet.

## Sidebar customization increment
Implemented detached draft editing, custom folder shortcuts, live labels, reordering, visibility, custom-shortcut removal and per-Known-Folder Follow Windows reset. Cancel discards the draft; a failed settings save restores the original live folder list. Successful save refreshes sidebar and open This PC panes. Missing/disconnected absolute targets remain configurable and errors preserve the current listing. This PC/drive root entries remain fixed; customization applies to folder shortcuts.

No files are moved/deleted and no Windows mappings are changed. Windows CI passed: full WinUI compilation, 87 core checks, launch/clean-close and window-placement save smoke. [Evidence](https://github.com/EtherealProject3D/Sector-System/actions/runs/47781207585), source commit 935d47c3a443cf10c444178c2052cb7ec76c1cbd. Interactive sidebar dialog validation remains pending; local application build/launch remains deferred during migration.

## Startup/window increment
Implemented This PC/custom-folder startup preferences, async unavailable-folder fallback, normal bounds and maximized-state persistence with opt-out, DPI-aware monitor-work-area restoration and migration of legacy preferences. Window geometry is captured in memory on native steady-state changes and saved on clean close/preference saves. Minimized coordinates do not replace restore bounds. Damaged preference originals are retained before replacement. Browsing history and workspace tabs are never persisted.

Windows CI passed for this increment: full WinUI compilation, 59 regression checks (including 100 monitor/DPI/saved-state combinations), application launch, clean close and fresh window-geometry settings save. [Evidence](https://github.com/EtherealProject3D/Sector-System/actions/runs/47779160397), source commit 1259f16bb94625d224774035f616ee2aa6563d29. Runtime restart/restore, maximize/minimize and physical multi-monitor/150% scaling checks remain pending. No local application build/launch performed during migration.

## Previous navigation increment
Back/Forward/Up/Refresh per pane with in-memory history, cancellation and latest-request protection; persistent pane controls across layout changes; remembered active pane per tab; folder-based tab headers; Ctrl+T/Ctrl+W, Ctrl+L, Alt+arrows and F5; This PC drive/capacity and Known Folder listing; clearer location-mode labels and path preview. Regression checks expanded. Windows CI passed for this increment: full WinUI compilation, 31 core checks and top-level-window launch smoke. No local application build/launch performed during migration.

## Implemented source
- Unpackaged x64 WinUI application, native controls and Mica/system theme resources.
- Independent tabs and two independently modeled browsing panes; single/dual layout per tab.
- Async folder enumeration, directory navigation, address entry, parent navigation and visible errors.
- Sidebar with visible Known Folders and drive roots.
- Known Folder resolution through SHGetKnownFolderPath, with Sector-only local/custom alternatives.
- Settings dialog for per-folder visibility, label, mode, custom path and order; atomic settings-file replacement.
- Shared coordination documents, solution, verification script and CI definition.

## Verification
Baseline: core C# build passed with zero warnings/errors; 9 baseline behavior checks passed locally.
Local WinUI restore failed with NU1301 (api.nuget.org DNS unavailable). Windows CI subsequently restored and compiled the full application, passed all 9 checks, and launched it with a top-level window detected (process 1904, handle 196788). Evidence: [successful run](https://github.com/EtherealProject3D/Sector-System/actions/runs/47768694125), commit cba534d5e2ca3f29a06ca8e3d7285776c6a4e8ef. CI uses Visual Studio 2022 MSBuild for required PRI packaging tasks. Visible interactive UI review remains pending. FM-000 remains in progress and v0.1.0 is not released.

Navigation increment evidence: [Windows CI run](https://github.com/EtherealProject3D/Sector-System/actions/runs/47776754966), implementation commit 3b62ee02c32ed15d4073c4e05d26f250123ee82f. All 31 core checks passed; application process 7288 survived startup with top-level window handle 131290, then the smoke test closed it. This is CI startup evidence, not Windows 11 interactive UI approval. No local build or launch was performed during migration.

## Environment blockers
Requested D:\Chat-GPT\Sector System is outside this session's writable scope; Git operations there are denied. Work is in a session workspace copy and published through the GitHub connector. Shell GitHub DNS also fails. Original Logo files remain untouched at the requested directory and are not present remotely. GitHub main currently has no server-enforced branch protection; agent policy preserves it, but administrator configuration remains outstanding.

## Resume checkpoint — 2026-12-07
All nine post-sign-in Known Folder resolution checks passed; no OneDrive User Shell Folders or Shell Folders cache mappings remain. User confirmed migrated projects open and work. Original OneDrive data and migration backups remain retained; targeted old application/shortcut/environment reference review and explicit cleanup approval remain separate unfinished maintenance tasks.

Current core sources built locally with zero warnings/errors using `dotnet build tests/SectorSystem.CoreChecks --no-restore`; all 87 checks passed. Local `scripts/Verify.ps1 -Launch` stopped at restore because this session cannot access the user NuGet configuration under AppData/Roaming/NuGet. No local WinUI compile or launch success is claimed.

Added `scripts/Resume-Local.ps1` for execution in the user's normal Windows PowerShell session. Its PS5.1 read-only preflight passed: D: contains only Logo, and both original files were hashed without modification. It initializes/fetches the existing repository, checks out feature/fm-000-foundation, permits only fast-forward updates, refuses tracked changes/unexpected origins/reparse points/remote Logo collisions, verifies logo preservation, then runs the existing build/check/visible-launch command. It does not push or promote main. Full setup has not been run.

## Next
Run `powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Resume-Local.ps1` from a copy of that script accessible to the user. Complete local WinUI compilation and visible UI testing at D:\\Chat-GPT\\Sector System. Keep the existing foundation; do not recreate it. Finish icon derivatives and the manual acceptance matrix before integrating into dev. Keep main unchanged and do not delete OneDrive leftovers.
