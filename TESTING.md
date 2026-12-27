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
- Local WinUI C#/XAML compilation and launch: **not reached** because of restore failure.

## Windows CI evidence — 2026-12-06
Commit: cba534d5e2ca3f29a06ca8e3d7285776c6a4e8ef.
[Successful Windows build and launch run](https://github.com/EtherealProject3D/Sector-System/actions/runs/47768694125).

Initial CI attempt restored packages but plain dotnet build failed with MSB4062 loading Microsoft.Build.Packaging.Pri.Tasks. Verify.ps1 now locates Visual Studio 2022 MSBuild via vswhere.

Final CI run:
- Full WinUI C#/XAML application build: **passed**, output SectorSystem.dll and app executable.
- Core checks: **9 passed**.
- Actual launch: **smoke passed**; process 1904 remained alive and top-level window handle 196788 was detected, then the test closed it.
- Runner: Windows Server 2022; this is not a Windows 11 visual/theme/scaling review.
- PowerShell verification script syntax and XML well-formedness also checked locally.

CI process/window detection establishes startup smoke only. The interactive checks below remain required.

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

## Navigation/tab increment — Windows CI passed
No local application build or launch is performed while user migration is running. Source XML is well formed. Windows CI completed successfully: [run](https://github.com/EtherealProject3D/Sector-System/actions/runs/47776754966), implementation commit 3b62ee02c32ed15d4073c4e05d26f250123ee82f. WinUI/XAML compilation passed, all 31 core checks passed, and launch smoke detected process 7288 with top-level window handle 131290 before closing it. Local application compilation/launch remain deliberately deferred during migration. Interactive checks below remain pending.

New automated cases: history branching and bounds; failed Back/Forward target state; refresh/same-location behavior; empty address; pane independence; retained models/listings/history on layout toggle; folder tab titles; active-pane rules; stale request completion; close-during-load; This PC configured folder visibility/path and drive capacity bounds.

New interactive checks after maintenance:
- Ctrl+T opens one tab; Ctrl+W closes the selected tab and replaces the final tab safely.
- Focus right pane, switch tabs and return; sidebar/keyboard actions still target that pane.
- Toggle dual/single/dual: paths, history, control instances, selection and scroll remain stable where visible.
- Navigate A/B/C, Back to B, open D: Forward disabled. Failed targets preserve cursor/listing.
- Alt+Left/Right/Up, F5 and Ctrl+L work with list/address focus; application accelerators do not act behind the Known Folders dialog.
- This PC shows visible configured folders and drive capacities, handles unready drives and participates in history.
- Known Folder mode labels, enabled custom-path input, path preview, cancel and saved preferences behave correctly.

## Startup/window increment — Windows CI passed
No local compilation or launch during the user's Windows migration. XAML is well formed and verification PowerShell syntax passes. [Successful Windows CI run](https://github.com/EtherealProject3D/Sector-System/actions/runs/47779160397), source commit 1259f16bb94625d224774035f616ee2aa6563d29: full WinUI compilation passed; all 59 core checks passed; launch smoke detected process 6612 with top-level window handle 196782; clean close and a freshly written settings file with normal bounds and DPI passed. The geometry invariant check covers 100 combinations. Native restart/restore, maximize/minimize sequences and physical monitor changes remain interactive checks; CI smoke does not establish those outcomes.

New regression coverage: default/custom/invalid/unavailable startup; failed fallback and closed-tab guards; same/removed/negative-origin monitors; taskbar offsets; 150% DPI scaling; tiny screens; malformed scale/coordinates; 100 geometry combinations; settings round trip, opt-out, no history persistence, legacy schema and damaged-data preservation.

Interactive checks after maintenance:
- Save This PC/custom startup, restart and open new tabs; each starts at the configured location. Delete/disconnect custom target and verify visible fallback.
- Cancel either settings dialog; preferences and current browsing remain unchanged. Keyboard tab commands must not act behind a dialog.
- Move/resize, close/reopen; normal bounds return. Maximize then reopen; restoring down uses normal bounds.
- Minimize a normal/maximized window and close it; reopening is visible, using the last normal/maximized choice.
- Test 150% ultrawide scaling, a negative-origin secondary monitor, changed DPI/resolution, taskbar edges and unplugged monitors.
- Disable window persistence; close/reopen uses safe default bounds. Confirm existing Known Folder/pane preferences remain intact.

## Sidebar customization increment — Windows CI passed
Source XAML/project XML is well formed. No local application build/launch is performed during migration. [Successful Windows CI run](https://github.com/EtherealProject3D/Sector-System/actions/runs/47781207585), source commit 935d47c3a443cf10c444178c2052cb7ec76c1cbd: full WinUI compilation passed; all 87 checks passed; launch smoke detected process 6796 with top-level window handle 196748; clean-close/fresh window-placement settings save passed. No interactive dialog or physical multi-monitor claims follow from these smoke results.

New checks cover draft isolation/discard; add/remove/reorder bounds; reset independence; disconnected-path retention; validation; persistence failure rollback; saved identity/order/visibility; unrelated preference preservation; notification bindings; legacy/custom-data repair; This PC shortcut errors and retained listing on failed navigation.

Interactive checks after maintenance:
- Edit several entries, add/remove/reorder custom shortcuts and press Cancel: live sidebar and persisted settings remain unchanged.
- Save changes and restart: labels, order, visibility, custom identity/path and unrelated startup/window preferences remain intact.
- Reset a renamed/hidden/reordered Known Folder to Follow Windows: only location mode/path resets. Custom shortcuts cannot use this reset.
- Remove a custom shortcut: its files remain. Hide/unhide built-in Known Folders. This PC and drive root sections remain available.
- Enter invalid/blank paths and names: Save stays open with a clear validation error. Missing/disconnected absolute paths are allowed.
- Try a disconnected UNC shortcut and an inaccessible folder: no UI-thread directory existence probe in the editor, async navigation error preserves listing/history.
- Confirm sidebar and every open This PC pane refresh after Save and dialog keyboard focus behaves correctly at 150% scaling.


## 2026-12-07 — local resume verification
- Windows PowerShell 5.1: `scripts/Resume-Local.ps1 -CheckOnly` passed against the actual D: destination; no changes performed; both original Logo files hashed.
- Current-source `dotnet build tests/SectorSystem.CoreChecks --no-restore` passed, zero warnings/errors; executing its newly rebuilt DLL passed all 87 checks.
- `scripts/Verify.ps1 -Launch` failed at restore: access denied to the user's roaming NuGet configuration. No local WinUI compile/launch or interactive result is established.
- The resume script's mutation/build path still needs local execution outside the session restriction. It preserves tracked work and original Logo, uses fast-forward Git updates, and leaves the visible application open for the manual matrix above.


## Resume helper recursion correction
The initial local setup failed before Git initialization: PowerShell resolved `git` to the case-insensitive `Git` function and recursed. Renamed the helper to Invoke-SectorGit and resolve the first git.exe application explicitly for every native call. Windows PowerShell 5.1 fixture verification passed for actual Git initialization, array argument forwarding, branch/status queries and nonzero-exit propagation. Read-only D: preflight passed again; original logos unchanged. Complete local restore/build/launch remains pending.


## 2026-12-07 — user local foundation evidence
Source 8871feca484c4c8996505263baf0808c09f05756 at D:\Chat-GPT\Sector System: user's transcript confirms full WinUI compile, 87 checks and launch smoke (process 8784, handle 460744). User screenshot confirms visible window with restored local folder paths. User confirms folder browsing, independent tabs and dual-pane browsing. Settings Save/Cancel/restart, maximized/normal restoration, physical monitor changes and all keyboard combinations remain separate checks.

## Branding and sidebar polish
Source 4f6f2ac83546fb5fbc5588525d9d498366f1bbcf. Current-source core build passed locally with zero warnings/errors; all 87 checks passed. Generate-BrandAssets.ps1 ran under Windows PowerShell 5.1, retained the original PNG hash, and generated nine ICO frames (16/20/24/32/40/48/64/128/256), all successfully decoded. XAML is well-formed XML. ICO and header PNG hashes are in ASSETS.md.

Desktop automation could not initialize: "Managed execution requires a usable CODEX_CLI_PATH." No new automated UI interaction or physical monitor result is claimed. Local D: build remains user-executed because this session's write/Git scope excludes it.

Interactive review of updated build:
- Verify executable/title-bar/taskbar and command-bar branding; light/dark theme and 150% scaling remain readable.
- Click a sidebar target, navigate Back/Forward/Up, switch tabs and focus each dual pane: highlight follows the active pane's exact location. A child folder has no misleading root selection. A failed navigation must retain the previous highlight.
- Confirm folder/file/drive glyphs, compact rows and drive bars; no missing-icon/resource errors.
- Rename/reorder/hide a folder in the sidebar dialog and Cancel: no live/persisted change. Save a change, restart and verify persistence, then restore the preferred setting.
- Save a startup choice, close/reopen and verify new tabs; resize/move and restart, then maximize/restart/restore down. Review remaining multi-monitor edge cases in the earlier matrix.


Windows CI passed for source 4f6f2ac83546fb5fbc5588525d9d498366f1bbcf: full WinUI compilation, all 87 core checks, top-level-window launch smoke (process 7756, handle 131702), clean close and fresh normal-bounds/DPI settings save. [Build/launch evidence](https://github.com/EtherealProject3D/Sector-System/actions/runs/47986225922). This is automated startup/persistence evidence; updated interactive review remains pending.


## Compact UI and Windows Shell icons — 2026-12-07
Source 2bb52d027432838523ffd2245da2b670e9bf09f6. Local current-source core compilation passed with zero warnings/errors; all 92 checks passed. Coverage now asserts drives-only This PC content, ordinary folder/file listing retention, drive/filesystem view visibility and notifications. Real Windows Shell/GDI checks returned visible 32x32 RGBA icons for This PC's PIDL, a folder, an existing .txt file and a missing .txt association fallback. XAML parsed successfully. Both original Logo hashes remain unchanged.

Former tests for folders/shortcuts in This PC were replaced because the user explicitly removed those entries from that view. Sidebar configuration and Known Folder resolution tests remain. Historical sections above describe superseded builds.

Interactive review after update:
- This PC contains only the available drives, with adaptive cards; Known Folders and saved shortcuts remain accessible in the left sidebar.
- Compare Known Folder, drive and registered-file-type icons with Explorer. On icon-provider failure, fallback remains visible and browsing remains responsive. Rapid navigation/recycled rows must not display a previous item's icon.
- Narrow/resize and toggle dual panes: drive cards wrap to each pane, address controls remain usable, plus creates an independent tab and the dual-pane control preserves state.
- Open Settings (gear) > Startup and window / Sidebar folders; ensure both dialogs and Ctrl+T/Ctrl+W/Ctrl+L/Alt navigation remain usable. Review Save/Cancel/restart behavior from the earlier matrix.
- Check the title bar follows Windows light/dark mode, readable focus/selection at 150% scaling, and keyboard access through the tab-strip controls.

Desktop automation remains unavailable in this environment; no new visual approval is inferred from automated launch smoke.

Windows CI passed for source 2bb52d027432838523ffd2245da2b670e9bf09f6: full WinUI compilation, all 92 checks (including actual Shell icon extraction), launch smoke (process 2112, handle 131566), clean close and fresh window-placement/DPI settings save. [Evidence](https://github.com/EtherealProject3D/Sector-System/actions/runs/47989423205). Updated visual approval remains pending.


## Appearance, custom icons and photo previews — 2026-12-07
Final source: 82b0bdf9d89730ecd04829e509c028552c8f018f. Local core compilation passed with zero warnings/errors and 107 checks. Added coverage for appearance defaults, detached drafts, normalized color persistence, draft reference isolation, invalid color rejection, failed-save rollback, custom icon persistence/invalid path/reset, photo extension policy, grid/list visibility and malformed preference recovery.

Asset generator executed under Windows PowerShell 5.1. Visible source bounds were X=99/Y=324/1849x1400, with a two-pixel source margin and alpha threshold >8. Only derived files changed; both original hashes still match ASSETS.md. XAML XML and verification-script syntax checks passed.

The WinUI launch smoke now opts into a temporary report for three real rendering-service checks: custom PNG decode, actual photo preview from a local PNG and Sector blue substitution for an ordinary folder. The temporary report is uniquely named, atomically written and deleted by the verification script. Normal app launches do not enable this probe. CI also checks all core behavior, top-level window, clean close and fresh normal-bounds/DPI settings save.

Interactive acceptance pending:
- Browse/Quick access/Drives headings and vertical/horizontal pane boundaries remain visible in light/dark themes; grouped selection follows active pane and keyboard navigation still works.
- Sidebar folders uses "Show in sidebar" only. Set a PNG/JPEG/BMP/ICO custom icon, Save and restart; reset to default and Cancel drafts. Invalid/unavailable icon files should fall back without breaking browsing. Picker failures show an inline error and allow manual path input.
- Appearance: System/Light/Dark; custom accent/window/sidebar/text colors; color picker, reset, Save, Cancel and restart. Save failures keep the dialog open and preserve prior live preferences. Colors affect Sector only.
- Blue-folder option replaces ordinary Shell folders with approved blue artwork; specialized drive/Known Folder/custom Shell icons remain unless overridden. Disabling restores the native generic folder icon. Inspect taskbar/header crop at 150% scaling.
- Open a local Pictures folder: image grid shows generated previews, names remain readable, non-images retain icons. Disable previews to restore the compact list. Rapid navigation must not show stale thumbnails; F5 clears the preview cache. Unavailable/offline/recall placeholders retain a file icon. HEIC/WebP/AVIF preview availability depends on installed Windows codecs; decode failures retain native file icons.

Desktop automation remains unavailable; compile/launch and service probes do not constitute interactive visual approval.


Windows CI passed for source 82b0bdf9d89730ecd04829e509c028552c8f018f: full WinUI compilation, all 107 core checks, launch smoke, actual custom PNG/photo preview/Sector blue-folder rendering, clean close and fresh window-placement/DPI settings save. [Evidence](https://github.com/EtherealProject3D/Sector-System/actions/runs/47992325154). These checks do not establish visual, picker or physical monitor acceptance.


## Explorer-style interaction revision — 2026-12-07
Source 123485a5e951f579e67d615b6a121f2666758a55. Current core build passed locally with zero warnings/errors and 119 checks. New checks cover the eight view choices and relative sizes, pane/tab independence, default view persistence, Windows library reference normalization, actual file metadata, Shell image-factory results larger than 32px, resource-icon rasterization, native context-menu construction (no command invocation) and rename preservation/conflict/path confinement.

The launch verification now also instantiates all eight view templates and the swatch Appearance dialog; the runtime probe must report ViewTemplates=true in addition to real PNG/photo/blue-folder results. Source artwork remains unchanged; the derived blue-folder PNG is now 512px for high-DPI/extra-large views.

Manual review still required:
- Each color row is a swatch: click, choose a color, reset that role, Cancel and Save/restart. Appearance Save must preserve the chosen default view.
- Sidebar folders > Windows icons opens the standard Windows Change Icon dialog, showing the current library's icons; Browse selects other Windows libraries or ICO files. Custom image remains separate. Cancel keeps the draft icon; Save/restart retains a resource index or custom image. Reset restores the default.
- Compare .lnk/.exe/file-association icons at 150% and extra-large view with Explorer; high-resolution sources should be used where the provider supplies them. Legacy artwork may still have limited resolution.
- Check Extra large/Large/Medium/Small icons, top-to-bottom List, Details, Tiles and Content per pane; views must remain independent through dual-pane/tab changes, and the selected default should apply to new panes/relaunch. Check Details columns, size/date/type, sorting and horizontal scrolling at narrow widths.
- Double-click or Enter opens a folder/file/shortcut; a single click selects. Right-click and Shift+F10 open a real classic Windows Shell item menu. Background right-click offers view choices. Exercise native actions and rename on disposable test items; verify rename Cancel, invalid input and existing-name conflict handling. No native command was invoked by automated tests.
- Native item menus are the classic Show more options surface, not Windows 11's compact menu. Multi-selection command aggregation, reorderable/resizable Details columns and application-wide undo for Sector's rename prompt are not yet parity claims. View names/layout support does not establish full Explorer feature parity.


Windows CI passed for source 123485a5e951f579e67d615b6a121f2666758a55: full WinUI compilation, all 119 core checks, launch smoke, custom PNG/photo/blue-folder rendering, all eight view templates and swatch-dialog construction, clean close and fresh window placement/DPI save. [Evidence](https://github.com/EtherealProject3D/Sector-System/actions/runs/47996771976). Native menu/picker interaction and visual parity remain pending; no native command was invoked by automated tests.


## Navigation crash regression — 2026-12-07
Source 512caa5b10cee2cfae8b11724fdc680e7e30e2fe. User-local failure: navigating several folders terminated Sector. WER signature: combase.dll / 0x80000013 (RO_E_CLOSED), matching two earlier failures. This is evidence of closed-object failure, not a managed stack identifying a single call site. Prior launch/template smoke did not exercise repeated real navigation and therefore did not establish navigation stability.

Local current-source core build passed, zero warnings/errors, 123 checks. New tests verify disposal/cancellation/RO_E_CLOSED classify as recoverable image failures while OutOfMemoryException and AccessViolationException remain fatal.

Image caches now store managed pixels/encoded bytes, with new WinUI sources per consumer. Unload invalidates active requests before detach/cleanup; unloaded controls are not updated. Unexpected XAML/runtime errors are logged locally without marking global unhandled exceptions handled.

Extended WinUI smoke: 40 actual directory/view switches over two owned Temp subfolders, each containing 12 app-PNG copies and 12 generated text files, then restore the prior pane view/location. The fixture is intentionally retained because decoder work may still hold file handles. No user project or photo directories are part of the automated stress. The existing PNG/photo/blue-folder, eight-template, launch/clean-close and placement-save checks still run.

User-local confirmation remains pending: repeat the previously crashing navigation, switch views and tabs with image folders loading, and close/reopen. If still failing, use the new local Diagnostics/crash.log plus WER/dumps to identify the exact failing call; do not infer resolution from this test alone.


Windows CI passed for source 512caa5b10cee2cfae8b11724fdc680e7e30e2fe: full WinUI compilation, 123 checks, launch, PNG/photo/blue-folder rendering, eight view templates, NavigationStress=true for 40 real directory/view recycling cycles, clean close and fresh placement/DPI save. [Evidence](https://github.com/EtherealProject3D/Sector-System/actions/runs/47998323234). User-local crash revalidation remains pending.


## Drive bars, sidebar options and transfers — 2026-12-07
Source 5355907c391b0ee6ac1b2dc8272760d8a824dd05. Local source build passed with zero warnings/errors and 132 core checks. Nine new checks cover default transfer effects, same-parent move/self-copy/overlap rejection, actual native copy preserving source bytes, keep-both collision behavior, directory/.git metadata copying and actual move preservation. All transfers use owned test fixtures; quiet operations disable undo-record flags and no user files are touched.

WinUI runtime checks now also assert Back/Forward/Up/Refresh SymbolIcon values are present, every visible DeterminateProgressBarIndicator is at least 8 logical pixels high, a selected sidebar entry opens the matching draft, and a deferred DataPackage StorageItems provider round-trips a native file/folder pair. The 40 folder/view recycling cycles and all previous image/template/launch/persistence checks remain.

Manual checks pending:
- At 150% scaling, verify visible navigation arrows and thicker 10px capacity bars in normal/dual views.
- Right-click or Shift+F10 a Known Folder/custom shortcut: options select that entry; icon/reset/reorder/hide work; removing a custom shortcut keeps its files. Save/Cancel and failed-save rollback still work. Fixed This PC/drive anchors retain their intended rules.
- Drag disposable files/folders within a pane, between panes, onto a sidebar folder/drive and to/from Explorer. Ctrl copies; Shift moves; default same-volume move/cross-volume copy matches the displayed effect. Multi-selection drag should include all selected files.
- Confirm conflicting names preserve both versions, including folders. Cancel a multi-item transfer and refresh/review partial results; native cancellation is not atomic rollback. Test unavailable destinations and link-containing folders for preflight rejection.
- Verify source/destination listings after transfers; external drag completion refreshes the source view. Native undo is recorded for user transfers, but a Sector Ctrl+Z/background Undo interface remains outside this increment.
- Windows blocks drag across differing process integrity levels (for example elevated Sector versus normal Explorer); use a normal user launch for interoperability checks. No OS security setting is changed by the application.

No physical pointer gesture or external Explorer drop was simulated by CI. The runtime data-package check and native file-engine fixtures establish those components separately.


Windows CI passed for source 5355907c391b0ee6ac1b2dc8272760d8a824dd05: full WinUI compilation, 132 checks including native copy/move/conflict/Git-metadata fixtures, launch, image/templates, 40 navigation cycles, navigation symbols, selected sidebar dialog, StorageItems drag round-trip and actual indicator heights of 10px. Clean close and fresh placement/DPI save passed. [Evidence](https://github.com/EtherealProject3D/Sector-System/actions/runs/48002450855). Physical pointer and external Explorer drag gestures remain manual acceptance.


## 2026-12-07 - UI feedback follow-up
Source: d54cdf63e5a0396c78e07d6fcb4acb4098735b14 on feature/fm-000-foundation. Custom accent brushes now supply checked/hover/pressed checkbox and pane-toggle states, including popup dialogs, with contrasting glyph/text colors. Disabled states retain native semantics. Compact Small icons/List containers use explicit zero minimum height, padding and centered content within 40px rows to avoid clipping. Dual-pane browsing has a separate right Quick access sidebar sharing configured entries but owning its own selection/navigation target; edits refresh both sides and hiding the right pane preserves its state. Pointer context menus in blank areas and sidebars pass their local event position to the flyout, while keyboard requests retain anchored placement. Root accelerator tooltips are hidden to prevent the spurious Ctrl+T badge; shortcuts remain active.

Local 132 core checks and Windows full build/launch passed. Rendered custom checkbox/toggle accent, compact-row sizing and right-sidebar target checks passed (UiPolish=true); physical pointer positioning, both sidebars, 150% scaling and live color changes require user acceptance. Main and original Logo unchanged.

Manual acceptance: set an obvious custom accent, Save, then inspect checked pane toggle, checked appearance/sidebar checkboxes and hover/press states in Light and Dark; Cancel must discard color edits. At 150% scale inspect Small icons and List at normal/maximized and dual-pane widths without vertical clipping. Use each sidebar to navigate to a different folder, right-click/edit/drop on each, hide/show the right pane and reopen a tab; selections and pane locations stay independent. Right-click blank space near each corner and in scrolled lists; menu opens beside pointer or shifts only to fit work area. Shift+F10 remains anchored and Ctrl+T still creates one tab without an accelerator badge.

Direct workspace WinUI build was attempted with Visual Studio MSBuild; it remains blocked by NU1301 / api.nuget.org DNS resolution in this environment. Windows CI supplies full compilation and launch evidence. Local core execution completed all 132 checks.


Windows CI passed for source d54cdf63e5a0396c78e07d6fcb4acb4098735b14: full WinUI compilation, 132 core checks, launch, rendered custom checkbox/toggle accent and compact Small icons/List layout (UiPolish=true), right-sidebar structure/target checks, 40 directory/view recycling cycles, navigation symbols, 10px drive indicators, StorageItems payload round-trip, clean close and placement/DPI persistence. [Evidence](https://github.com/EtherealProject3D/Sector-System/actions/runs/48005696320). Pointer placement, both sidebar gestures and 150% scale visual acceptance remain local checks.


## 2026-12-07 - second-pane crash follow-up
The user reports a crash when opening the second pane after the sidebar increment. Latest readable WER reports a native 0x8000FFFF / E_UNEXPECTED failure (StackHash), rather than the prior 0x80000013 image failure. No app crash.log was present at the normal LocalAppData location. WER does not identify an exact managed source frame; do not claim a proven root cause.

Source a9475ceb8fa299bd7ede151342785dcf4a274894: retain an explicit right-layout reference and toggle that wrapper alone, keeping the BrowserPane's own visibility stable. Reuse unchanged item templates across Loaded events instead of replacing live templates twice on reveal. Skip drive-card sizing for zero/narrow viewports and avoid redundant layout writes. The WinUI smoke now invokes the actual dual-pane toggle handler 24 times with layout/dispatcher yields, asserting a measurable right browser and sidebar when open, and restores the original mode. Prior structure-only verification missed this interaction.

Local core checks and Windows CI results are recorded below. User-local reopening and repeated dual-pane toggles remain required; main and original Logo unchanged.

Acceptance: reopen the updated build, enable/disable dual panes repeatedly from both This PC and a photo folder, navigate independently using both sidebars, switch tabs, resize, close and reopen. If native termination recurs, retain the timestamp and WER dump; the HRESULT alone does not locate its cause. The earlier UiPolish=true result did not cover toggling; this revision adds 24 actual handler calls.

Windows CI passed full compilation, 132 core checks, actual launch, UiPolish=true including 24 real dual-pane toggle handler calls with nonzero browser/sidebar layout assertions, 40 navigation/recycling cycles and all existing image/icon/drag/bar checks, then clean close and placement/DPI persistence. Source a9475ceb8fa299bd7ede151342785dcf4a274894. [Evidence](https://github.com/EtherealProject3D/Sector-System/actions/runs/48006709082). This is a tested lifecycle mitigation; exact native source stack and user-local crash resolution remain unconfirmed.


## 2026-12-07 - resizable panes and sidebar height
Source 5712cdd57870b1bec9ef762df187d9c7f14e5b42: stretch the TabView content presenter and BrowserPane content in both directions so the right sidebar and browser use the full content height. Right sidebar width matches the left (196 logical pixels). Each tab owns a draggable 8px divider; dragging within 12 logical pixels of the complete-window midpoint snaps to center, including the outer left sidebar in the calculation. Double-click/Home centers, arrow keys resize. Width limits keep both sides usable and relax proportionally on narrow windows. Split ratio is retained per tab in memory across window resize, tab switching and single/dual toggles; new tabs/relaunch start centered. No browsing-history/workspace persistence added.

Expanded UiPolish smoke checks full-height right sidebar plus center snapping, off-center resize and both extreme bounds during the existing 24 dual-pane toggles. Local/CI results recorded below; physical drag/double-click and 150% scale remain user acceptance.

Manual: maximize/restore and resize vertically; both pane sidebars reach the bottom and scroll to every shortcut. Drag divider across center slowly and rapidly, release outside app, double-click to center, and use Tab then Left/Right/Home. Resize to a narrow window and expand again; neither pane should vanish. Toggle pane 2, switch tabs and return; ratio and locations remain per-tab, with no fresh navigation or control recreation.

Initial Windows compile caught CS0509 because the pinned WinUI Thumb type is sealed. Corrected the divider to compose Thumb inside a UserControl. Final build/render evidence below supersedes that failed intermediate attempt.

Windows CI passed for 5712cdd57870b1bec9ef762df187d9c7f14e5b42: full WinUI compilation/launch, all 132 core checks, UiPolish=true including full-height right sidebar, center snap/off-center/extreme-bound resize assertions during 24 pane toggles, plus existing 40 navigation cycles/image/icon/drag/bar checks and clean close/placement persistence. [Evidence](https://github.com/EtherealProject3D/Sector-System/actions/runs/48008708503). Actual pointer dragging, double-click and 150% scale visual acceptance remain local checks. Main and original Logo unchanged.


## 2026-12-07 - viewport height and persistent folder views
Source e0de70b221202981bc15079c13e3f7553cae459e. User still reports a short right sidebar. Inspection of the pinned WinUI generic.xaml confirms DefaultTabViewStyle sets VerticalAlignment=Top. Earlier content-only stretch and nested-grid height assertions did not catch the short outer TabView. Explicitly stretch Tabs itself; expanded smoke requires sidebar height to track the window's usable root row (within header allowance), not merely its equally short parent. Keep prior content stretch/divider lifecycle guards.

Add explicitly selected per-folder item-view preferences in Sector settings, keyed by normalized absolute path with case-insensitive lookup. Save a view only on the user's view selection, never on ordinary navigation; no visited-folder history, sessions or file contents are stored. Successful navigation/Back/Forward applies the destination preference; failed/obsolete navigation retains the prior view/location. Views are shared across panes/tabs for the same folder and survive restart. Choosing a view no longer changes the global default. Legacy Appearance.View remains readable for compatibility but is no longer used as an implicit default.

DefaultFolderView starts at Medium icons for new/legacy settings without the new property. Settings > Folder views offers all eight layouts with isolated Cancel, validated Save and rollback on failure. Changing the default updates open folders lacking an override; explicit preferences remain intact. Settings saves preserve folder choices and unrelated configuration. Invalid entries are repaired with the existing warning/original-backup mechanism.

Local core compilation/execution passed 144 checks, including 12 new preference/navigation/persistence/failure-recovery cases. Windows build/render evidence below. Original Logo and main unchanged; local visual acceptance remains required.

Manual: maximize/restore and change window height; pane 2 sidebar must reach the bottom status area and scroll fully. Set photo folder A to Large icons and file folder B to Details or List. Navigate between A/B using Back/Forward, use both panes and a new tab, then close/restart: choices remain. Open folder C with no selected preference: Medium initially. Settings > Folder views: Cancel leaves default unchanged; Save List updates C, preserving A/B. Navigation to missing folders retains location/view. Theme/sidebar edits must preserve saved folder preferences.

Windows CI passed for e0de70b221202981bc15079c13e3f7553cae459e: full WinUI compilation/launch, 144 core checks including per-folder persistence/default/migration/navigation/rollback coverage, UiPolish=true including outer TabView height within 2 logical pixels of the root viewport allowance, full-height sidebar plus divider checks during 24 toggles, 40 actual navigation/view cycles, and all existing image/icon/drag/bar and clean-close placement checks. [Evidence](https://github.com/EtherealProject3D/Sector-System/actions/runs/48010694803). Manual acceptance: verify full height at the user's 150% scale and choose/revisit folders through the UI across restart; CI does not establish that visual acceptance.


## Folder creation and Details layout

The core fixtures exercise successful creation, existing-name collisions, invalid child names and layout preference persistence. The launch fixture resizes a column in a realized Details list and measures the header and rows. On the desktop, try Ctrl+Shift+N from each pane, cancel and create, then drag and double-click each column boundary at 150% display scale. Reopen Sector to check widths and compact spacing.

Windows build and launch passed for 3ef67590d1beb8edc07ce091075b6ab644b5decc. All 151 core checks passed. The rendered Details check changed the Name column width and confirmed both the visible first row and header measured the requested width after layout. Physical drag and double-click at 150% remain for desktop acceptance. [Windows verification](https://github.com/EtherealProject3D/Sector-System/actions/runs/48014648637)


## 2026-12-08 dialog accents

Apply Sector’s palette inside native dialogs for checked boxes, default actions and text focus/selection. Windows CI built and launched the application and passed 151 core checks. The rendered Dark dialog verified the checkbox, default Create button, textbox focus border and text selection brush. [Windows verification](https://github.com/EtherealProject3D/Sector-System/actions/runs/48016517854)


## File commands and navigation polish

The pane command bar offers New folder, Cut, Copy, Paste, Rename, Delete and Sort. Selection and clipboard contents determine which commands are available. Commands that do not fit move into overflow. Paste uses the existing Windows transfer validation and preserves both names on collisions. Delete asks first and uses Windows recycling and permanent-delete warnings. Validate destructive command handling with disposable test fixtures only.

Breadcrumbs open ancestors in the same pane. Select the current breadcrumb, the pencil, or Ctrl+L to edit the address. Enter navigates and Escape returns to breadcrumbs. The window status combines item and selection counts with operation feedback. The right sidebar narrows when necessary, with shortcut labels available as tooltips. Both sidebars use consistent group spacing.

Desktop verification uses disposable files. Try copy and cut between panes and between Explorer and Sector, confirm that Paste disables for text-only clipboard content, cancel Delete, then test Recycle Bin behavior on a local drive. Check single-item rename, selection counts, sort changes, navigation through both pane paths, Ctrl+L, and command overflow at 150% Windows scaling.

Windows CI built and launched c486e936d7131c7e5a25a3aabf39a7559e22966b and passed all 151 core checks and UI smoke checks, including the clipboard payload intent and the command bar’s response to selection. Live Explorer clipboard interoperability, native Delete prompts and visual review at 150% remain desktop checks. [Windows CI run](https://github.com/EtherealProject3D/Sector-System/actions/runs/48019328951)

## Pass 1 acceptance plan

Use the existing Windows build and launch verification as a regression baseline. Add targeted checks as each increment lands.

- **Settings:** repeat open from gear/Ctrl+comma, confirm one window and usable browser, resize/maximize/reopen and restart. Verify separate placement and Windows Snap/FancyZones at 150%. Cover Apply then Cancel, OK, title-bar close, category resets, save failure, preview in light/dark themes, and browser edits while a draft is open. Test shortcut drag, keyboard reorder, visibility, icons and all location modes.
- **Browser chrome:** test caption buttons and drag regions while tabs remain clickable. Confirm overflow and address editing in both panes, long breadcrumbs, Ctrl+L/Enter/Escape, keyboard routing and active-pane indication at narrow, maximized and ultrawide sizes.
- **Details and visibility:** verify right-aligned sizes and sort markers, resize/fit, reordered and hidden columns after restart, and old width migration. Test normal, hidden-only, system-only and hidden-plus-system entries, legacy junction listings, and direct access to configured hidden folders.
- **Existing desktop checks:** use disposable files for Explorer cut/copy/paste, drag/drop, Delete confirmation and recycling. Confirm navigation and dual-pane lifecycle stability before integration.


## SP-017 — Dedicated Settings

The gear and Ctrl+comma open one native resizable Settings window. The browser stays available. Settings has independent DPI-aware placement and keeps the native caption and resize controls. General, Appearance, Sidebar folders, Folder views and Pane layouts expose existing preferences and category defaults. File operations, Keyboard shortcuts, Privacy and About are reference pages.

Apply saves the draft and starts a new rollback baseline. OK saves and closes. Cancel or closing the window discards unapplied edits and restores the last applied appearance. Browser view choices, sizing and other unrelated changes made while Settings is open survive Apply. Sidebar context edits made while Settings is open join its draft. The two-column editor keeps visibility, icons, location modes, resolved paths, native drag reordering and keyboard-accessible Move up/Move down buttons.

For desktop acceptance, move and maximize both windows separately, close and reopen Settings, then restart Sector. Confirm Snap and FancyZones with native caption controls at 150%. Preview a theme and color, Apply, make a second preview and Cancel. Test title-bar close, both icon pickers, shortcut drag and keyboard reorder, and edits made in the browser while Settings is open.

Windows CI built and launched fe0b431ae109a7ef003af577dab273fea538522a. All 156 core checks passed. The Settings launch test verified reuse of one window, the selected shortcut, browser refresh while Settings is open, valid separate placement, and preview rollback on close. Core checks cover draft isolation, save failure, commit, preservation of concurrent browser preferences, and the last-applied baseline. Physical input, native Snap/FancyZones, restart placement and the 150% layout remain desktop checks. [Windows verification](https://github.com/EtherealProject3D/Sector-System/actions/runs/48126821992)


### SP-017 local feedback — 2026-12-08

The user confirmed the dedicated Settings window worked in local use after the SP-017 build. This records general acceptance. Individual Snap, FancyZones and DPI scenarios were not separately reported.


## SP-001 — Tabs in the title bar

Tabs, New tab, Dual pane and Settings occupy the browser title strip. Sector branding appears once on the left. The selected tab uses a small accent mark and semibold text, and full tab names remain available in tooltips. The existing TabView retains tab selection and close behavior.

The blank strip next to the controls is the Windows drag target. The caption buttons stay native, with space reserved from Windows' caption insets at the current DPI. Updated layout also stretches the browser content to the status bar. Settings keeps its own separate native window.

Desktop acceptance: drag in the empty strip, double-click it to maximize and restore, hover over the native maximize button for Snap Layouts, then exercise native minimize and close. Open, select and close several tabs by mouse and keyboard at narrow and maximized widths. Verify the strip, Settings and Dual pane at 150% and check margins after moving between monitors. Confirm the selected tab stays visually distinct in light and dark themes.

Windows CI built and launched 636e5b0a470f5c77ae3fb8e2c3e096372978c39f and passed all 156 core checks. The rendered title-bar check verified the drag area and caption clearance at normal and narrow widths, with six tabs and selection changes. The Settings and dual-pane regressions also passed. Physical interaction with native caption buttons, Snap Layouts and the 150% desktop layout remains for local review. [Windows verification](https://github.com/EtherealProject3D/Sector-System/actions/runs/48129615982)


## SP-007 — Grouped pane commands

The pane command bar now starts on the left and groups New folder, Cut/Copy/Paste, Rename/Delete, and Sort/View. WinUI moves groups into the More menu when the pane narrows, starting with Sort/View. Sort and View use the owning pane’s current state when opened. The folder background context menu offers View as a submenu, including when the toolbar button is in overflow. This PC keeps its drive cards and offers Compact spacing from View. File actions and folder view choices appear only in folder listings.

The user reported SP-001 working in local use. SP-021 address bar, SP-003 active-pane indication, SP-004 Details columns, and SP-022 hidden/system visibility are the remaining Pass 1 proposals.

Desktop checks: use two folders with different view and sort choices. Open the View and Sort menus in each pane, resize until More appears, and reopen both from overflow. Check the folder background View submenu at narrow width and This PC’s Compact spacing. Check pointer and keyboard access at 150%.

Windows CI built and launched `b1bce1394706ad3cd3a6e9ed339047e92d3025f4` and passed all 156 core checks. The rendered command bar check verified left alignment and group separators, Sort/View in overflow with New folder still visible at 220 logical pixels, and Compact spacing on This PC. Pointer and keyboard use from the More menu at 150% remain desktop checks. [Windows verification](https://github.com/EtherealProject3D/Sector-System/actions/runs/48172670614)

## SP-021 — Editable breadcrumb address field

Desktop acceptance at 150%: click blank space and the current breadcrumb to edit, then use Ctrl+L, Enter, Escape, and click outside. In a narrow dual-pane layout, open the breadcrumb overflow, choose a hidden ancestor, and confirm that only the owning pane navigates. Try entering an unavailable path and confirm the existing error and current listing.

Windows CI built and launched `e42e1ddecd75500892e8a2bf7bdaa008f5dd20dd`, passed all 156 core checks, and passed the rendered address bar check at 260 logical pixels. It verified the click target beside the breadcrumbs, full-path selection and draft re-selection, cancel and submit behavior, and ancestor navigation through pane history. [Windows verification](https://github.com/EtherealProject3D/Sector-System/actions/runs/48193492525)

Local verification used `dotnet restore` with the local package cache, Visual Studio 2022 MSBuild Debug x64, and `dotnet run --project tests/SectorSystem.CoreChecks --no-restore`. The local WinUI build and all 156 checks passed. The desktop gestures above remain for acceptance.

### SP-021 address editor accent

The address editor uses Sector’s shared accent brush for focus and text selection. The rendered smoke check verifies the focused TextBox border and selection brush after a custom accent is applied to an existing pane.

For desktop acceptance, select a custom accent, click the address field, and check both the underline and text selection. Repeat with Ctrl+L in either pane.

Windows CI built and launched `34554ebfc6827751467969e2440ba08d0eeac06b`, passed 156 core checks, and verified that the address editor’s focused border and text selection brush matched the configured accent. [Windows verification](https://github.com/EtherealProject3D/Sector-System/actions/runs/48203147976)

Visual Studio 2022 MSBuild Debug x64 and all 156 core checks also passed locally.

## SP-003 — Active pane and toolbar alignment

For desktop acceptance at 150%, open This PC and a folder side by side. Click file items, blank space and each sidebar, then Tab between controls. Confirm the accent and status change sides and Ctrl+L edits the active address. Drag the divider and start editing an address to check toolbar alignment. Close and reopen the right pane.

Windows CI built and launched `c11cf0891cc9d76e0e4cda5e56ba5ffe85d628c5` and passed all 156 core checks. The rendered smoke verified matching navigation and command rows across This PC and a folder, including while editing a narrow pane. It also verified real keyboard focus transitions, the active accent and status, the Ctrl+L handler, and the return to single-pane mode. [Windows verification](https://github.com/EtherealProject3D/Sector-System/actions/runs/48204617936)

Local Visual Studio 2022 MSBuild Debug x64 and all 156 core checks passed. Direct pointer input and the user's 150% display layout remain desktop checks.

## SP-004 — Details columns

Desktop acceptance at 150%: use a folder with both files and folders. Resize each column and double-click a resize target to fit it. Drag headers before and after adjacent and distant columns, and use Shift+F10 on a focused header to open its menu. Hide a column, reopen Sector, and show it again to confirm the original width. Check alignment while horizontally scrolling a narrow Details pane.

Windows CI built and launched `a123ce93717796e22b7d338922a5733d71396474` and passed all 160 core checks. The rendered smoke checked the wider resize targets, fit calculation, row/header alignment after reorder and hide, right-aligned sizes, and the updated sort indicator. [Windows verification](https://github.com/EtherealProject3D/Sector-System/actions/runs/48206766948)

Local Visual Studio 2022 MSBuild Debug x64 compilation and all 160 core checks passed. The Work sandbox launch smoke exited before its report with 0xC0000374 on both the new build and a rebuild of the preceding feature branch source. Windows CI completed the launch and UI checks. Physical drag, double-click and narrow horizontal scrolling remain desktop checks.

## SP-022 — Hidden and protected system items

Desktop acceptance at 150%: use a disposable folder with normal, Hidden, System, and Hidden-plus-System entries. Open it in both panes and apply each visibility combination from Settings → Folder views. Check the warning before Apply, cancel a draft, use Restore defaults, restart, and open an existing AppData shortcut with both options off.

Windows CI built and launched `94cc468dbb03585656ac95adc7bad127baa00b11`, passed all 174 core checks, and verified the separate checkboxes and protected-item warning in the Settings window. Tests cover the four attribute combinations, two panes, hidden shortcuts, pending navigation, and saved preferences. [Windows verification](https://github.com/EtherealProject3D/Sector-System/actions/runs/48228344413)

Local Visual Studio 2022 MSBuild Debug x64 compilation and all 174 core checks also passed. Desktop acceptance is pending.

## SP-002 — Sidebar sizing and folder trees

Desktop acceptance at 150%: resize each sidebar with mouse and keyboard, collapse either to icons, expand groups, and open a folder branch. Switch tabs and return, restart Sector, check drive labels and both pane selections, and try a file drop onto a sidebar folder.

Windows CI built and launched `5b4e85ae411f2d23146aaa40c31758e8b2c54bff`, passed all 179 core checks, and verified independent sidebar widths, icon mode restoring the expanded width, lazy folder loading, group collapse and selection restoration. The existing dual-pane, divider and title-bar smoke checks also passed. [Windows verification](https://github.com/EtherealProject3D/Sector-System/actions/runs/48231216151)

The Work environment disconnected before local verification could finish. Mouse resizing, physical file drops into the sidebar, and visual acceptance at 150% remain desktop checks.

### SP-002 sidebar icon recycling fix

Repeatedly collapse and reopen Quick access and Drives on the desktop. Confirm the rendered icons still match This PC, shortcut and drive rows in both label and tree modes.

Windows CI built and launched `ddd05cccbc0b8c96d32f7fe95e6ba358e8898a48` and passed all 179 core checks. The render check verified matching icon inputs and a visible image source for This PC, a PNG shortcut and a drive before and after repeated Quick access and Drives collapse and reopen cycles. [Windows verification](https://github.com/EtherealProject3D/Sector-System/actions/runs/48234668175)

The local WinUI Debug x64 build also compiled. The user’s reported desktop configuration remains to be retested after update.

## SP-008 — Spacing presets

Desktop acceptance at 150%: switch among the three presets in a narrow dual-pane layout, with Small icons, List, Details and Content views. Inspect text and icons for clipping, open the command overflow and address field, and verify both sidebars follow. Check that Settings draft changes take effect on Apply and the choice survives restart.

Windows CI built and launched `134299f37bc73cdeec5930f52584608e1beb4261` and passed all 186 core checks. The rendered checks verified the three presets in a 400-DIP pane, including Small icons, List, Details, the navigation and command toolbars, the sidebar and the Settings selector. [Windows verification](https://github.com/EtherealProject3D/Sector-System/actions/runs/48238996588)

Local Visual Studio 2022 MSBuild Debug x64 and all 186 core checks passed. The local test window reported 120 DPI (125%) and did not complete its smoke run. The 150% desktop check remains pending.

## Pass 2 — Accent, icon views and status bar

- In Settings → Appearance, try an accent preset and a custom accent in both Light and Dark. Tab through controls. Compare selection, focus rings, disabled commands, the address field and the icon-size slider. Toggle rounded selection and alternating Details rows. Check the draft preview, Apply, Cancel and restart.
- Open a folder with long filenames and portrait and landscape photos. Hover a clipped name and compare Small through Extra large. Use Ctrl+wheel and the slider. Enter another folder and revisit the first after restarting Sector.
- At 150% display scale, narrow a dual-pane window and switch focus between panes. Try Details, List and Icons. Confirm the active side, item and selection counts, selected size and operation message remain available. Confirm the folder shortcuts are disabled on This PC.

Windows CI built and launched `be13589326a1ef574a0bea24f635034fffd8b0eb`, passed all 193 core checks and completed rendered UI and window persistence checks. The render checks exercised icon sizing, full filename tooltips, rounded selection, alternating Details rows, and status view controls for active panes and narrow layouts. [Windows verification](https://github.com/EtherealProject3D/Sector-System/actions/runs/48241471364)

Local Visual Studio 2022 MSBuild Debug x64 compilation also passed. Automatic review blocked the separate local core-check command because of a Visual Studio telemetry connection. The CI workflow ran `./scripts/Verify.ps1 -Launch -CloseAfterSmokeTest` with the CLI telemetry opt-out.

Desktop acceptance at 150% remains pending.

## Sidebar toolbar

- Check Dual pane and Settings beside Show folder tree at Compact, Standard and Comfortable. Resize the main sidebar to minimum width and collapse it to the icon rail. Verify the buttons remain accessible and the right sidebar has its own tree control.
- Toggle dual pane with a tab selected, then switch between tabs with different layouts. Check that focusing Settings leaves the pane selection intact and that Ctrl+comma opens Settings. Drag the window using the blank part of the title strip.
- Right-click a file and a folder to confirm the existing full Shell menu opens.

Windows CI built and launched `ae288228935a534090e5fe39515175eb541b2f72`, passed all 193 core checks, and verified window controls fit the expanded sidebar and icon rail. The dual-pane, Settings window and title bar smoke checks also passed. The local Debug x64 build compiled. Desktop acceptance is pending. [Windows verification](https://github.com/EtherealProject3D/Sector-System/actions/runs/48243758324)

## Desktop stabilization

- Select two disposable files in one folder. Right-click either selected file and press Escape. Confirm both remain selected. Open the native menu again, choose Copy, and check a paste into an empty test folder yields both files. Right-click an unselected row and confirm the selection switches to that row.
- Leave the pointer away from the selection, move keyboard focus to a visible file, and use Shift+F10. Verify the native menu opens beside the focused row. Press F5 after changing or removing one selected fixture outside Sector; the remaining file should stay selected with current metadata.
- Open the right pane from single-pane mode. Check New folder aligns with the navigation area in each pane the first time, then narrow either pane and check Sort and View remain available through overflow. Check About Sector shows `0.1.0-preview.1` from the running assembly.

Windows CI built and launched `eb26e8b`, passed all 195 core checks, and passed the rendered UI, Settings, title bar, and window persistence checks. [Windows verification](https://github.com/EtherealProject3D/Sector-System/actions/runs/48250797610)

The rendered regression narrows the pane so its command row is 220 DIPs. It verifies More with Sort and View in overflow, inline View when switching to This PC, and restored folder overflow on Back. The suite also checks the keyboard menu anchor, the selected-item set, refreshed selection metadata, and the version in About.

The local Debug x64 build and all 195 core checks passed. The scripted local UI run on `53d0aa3` detected a window, then exited in Microsoft.UI.Xaml.dll with `0xC000027B` before reporting results. A separate interactive desktop session at 125% and a 2560 × 1540 work area verified two-file selection through right-click and Escape, Shift+F10 placement away from the pointer, F5 retaining selection, initial New folder alignment, narrow More, and the About version. The rebuilt `4c1abbc` preview passed the live narrow folder-to-This PC transition and the return to folder overflow. Desktop acceptance at 150% and on a 32:9 display remains open.

## VER-001–VER-006 — 0.4.0 build identity

- `./scripts/Verify.ps1` checks the WinUI build, all core regressions, the Windows EXE and DLL file and product versions, and the managed assembly version. It compares the embedded commit and dirty marker with Git. CI requires a clean build matching the checked-out SHA. `-Launch -CloseAfterSmokeTest` also verifies the rendered About details and the existing window, Settings, and browser checks.
- Local Debug x64 builds passed all 195 core checks. The application and managed assembly reported file/assembly version `0.4.0.0`, and the EXE and DLL Product Version matched the Git revision and dirty state. Repeated local builds on the same revision produced different dirty build IDs.
- The initial versioned manifest was applied after the Windows App SDK registration merge, which caused a WinUI startup failure. Generating it before the merge restored the native registrations. The corrected build launched and displayed the logo and all build fields. Copy build information placed the exact Product Version and About fields on the Windows clipboard.
- For acceptance, run `./scripts/Verify.ps1 -Launch` in a clean checkout. Compare About, the clipboard report, the EXE Properties → Details tab, and the verification output. Confirm the full Git SHA and the expected channel. Complete the outstanding desktop checks at 150% and 32:9, then obtain explicit approval before tagging `v0.4.0`.

Windows CI built `42a5389a42b603baef5da7cc7ddafc0564c5c751` from a clean checkout and verified Product Version `0.4.0+42a5389a42b603baef5da7cc7ddafc0564c5c751` and Windows File Version `0.4.0.0`. All 195 core checks, launch, rendered About and browser checks, and window persistence passed. [Windows CI](https://github.com/EtherealProject3D/Sector-System/actions/runs/48253449244)

A separate clean local checkout produced the same identity and passed all 195 checks. The scripted launch locally exited with `0xC0000374`. Opening that same executable directly on the desktop succeeded, and About showed the clean Git commit and Release channel. The copied report matched every displayed field and the EXE metadata. The clean build identity differs from the earlier dirty build on `f92d822`.

## 0.5.0-dev.1 — Tab workflows

- Open two tabs with different pane locations and give them optional names. Drag either header in both directions, then use Move tab left and Move tab right from the tab menu. Confirm selection and pane state survive.
- Duplicate a dual-pane tab with the right pane active. Check both locations and views, then navigate the duplicate and reset its name. Confirm the original stays in place with its own name and paths.
- Open the tab menu with right-click and Shift+F10. Check Close tabs to the right, Close other tabs, and closing the last tab. Confirm that a location icon follows active-pane changes and that the title strip still leaves room for native captions.
- The Windows Debug x64 build and 195 core checks passed locally. The rendered Windows suite also exercises the duplicate, move, close-to-right, and close-others paths. Windows CI passed for the first iteration. The subsequent desktop drag and icon fixes are verified below. [Initial Windows run](https://github.com/EtherealProject3D/Sector-System/actions/runs/48256017170)

### 0.5.0-dev.2 — Header drop

On the Windows desktop, dragging a folder tab left and back right changed the order while keeping the folder open and selected. WinUI's default drag lifted the tab but returned it to its previous slot on this desktop. The updated implementation uses captured pointer input on the tab header. The rendered suite exercises the same drop destination calculation.

### 0.5.0-dev.3 — Icons after reorder

Keep the selected tab in the collection during a move. Verify ordinary blue folder artwork remains visible in its pane and the reattached neighbor retains its location icon.

Windows CI verified the clean 0.5.0-dev.3 build at `348fe5e`. All 195 core checks passed, along with launch, the rendered tab and title-bar checks, and window persistence. [Windows CI](https://github.com/EtherealProject3D/Sector-System/actions/runs/48257290930)

On the desktop, mouse drag changed the order while keeping the selected folder and blue artwork visible. The neighboring This PC icon returned after its header was reattached. Right-click and Shift+F10 opened the tab menu. Duplicate and Rename kept the source intact. Close tabs to the right kept its target open, and Ctrl+W on the last tab opened a fresh tab. The 150% and 32:9 checks remain open.

## 0.5.0-dev.4 — Middle-click folder tabs

Middle-click folders in icons, Details, and both sidebars, including a folder tree child. Confirm the current tab keeps its selection and active pane, then select the new tab and verify its location. Middle-click a file and blank space and confirm the tab count stays the same. Try an unavailable shortcut and confirm the selected tab remains open with an error. The rendered Windows suite verifies successful and failed background opens without switching away from the selected tab.

On the local Windows desktop, icon-view folders in both panes, both sidebar drive shortcuts, and a right-pane drive card opened background tabs. The original tab and active pane remained in place. Middle-clicking a file opened no tab. The Debug x64 build and all 195 core checks passed. Windows CI passed for the clean 0.5.0-dev.4 build at `8f08971`, including all 195 core checks, launch, the rendered tab tests, and window persistence. [Windows CI](https://github.com/EtherealProject3D/Sector-System/actions/runs/48258847181)

## 0.5.0-dev.5 — Recursive pane search

- In a folder with nested files, start search with Ctrl+F and Enter. Use a differently capitalized name and verify matching files and folders show their paths in the same pane. Check the other pane remains unchanged.
- Stop a running search, submit a different query, then use Back and confirm the original listing and history return. Open a folder result and check normal navigation resumes.
- Verify that hidden and protected item preferences apply to results and traversal, and that unavailable or linked subfolders are skipped.
- The local Windows build passed all 202 core checks. On the desktop, Ctrl+F found a nested filename in a narrow dual-pane session, the other pane remained at This PC, and the Back button restored the original folder. Windows CI passed for the clean 0.5.0-dev.6 build at `f845a42`, including all 202 core checks, launch, rendered search and window checks, and placement persistence. [Windows CI](https://github.com/EtherealProject3D/Sector-System/actions/runs/48261799071)

## v0.5.7 release verification

Windows CI runs the build identity check, the core checks, and launch, rendered UI, and window persistence smoke tests against the exact main commit before the checkpoint tag is created. The hardware-specific 150% DPI and 32:9 desktop checks remain open. The prior v0.4.0 checkpoint remains available for rollback.

The clean tagged main source db5a6fe82e39270e8624e633f9fa3adae965c9da built as 0.5.7 with Windows file version 0.5.7.0. All 204 core checks, launch, rendered UI, and window persistence passed. The local Windows build also passed the core suite and displayed 0.5.7 in About Sector. [Windows CI](https://github.com/EtherealProject3D/Sector-System/actions/runs/48431378553)

## 0.5.0-dev.7 — Pane transfers and This PC layouts

- In dual-pane mode, open distinct folders with disposable files. Use Other pane in the source pane's command bar to copy a multi-selection, including a filename collision. Verify the original and incoming files are retained. Move a file back from the other pane and verify both listings refresh.
- Verify both commands are unavailable for the same folder or This PC and are absent in single-pane mode.
- In This PC, use View > Drive layout to switch between Cards and Classic list. Verify the selected drive is retained, drive names and capacities wrap at narrow widths, and both panes follow the preference. Reopen Sector to confirm the chosen layout persists.
- The core suite checks preference round-tripping and preservation when an unrelated Settings draft is saved. The rendered Windows smoke suite exercises the actual pane pair and native file transfers, as well as drive layout and selection at a constrained width.

The final local Windows build passed all 204 core checks. In the running desktop app, Other pane copied two selected test files to the right and moved one back to the left. Windows kept the existing file and renamed the incoming one. Both listings refreshed, and switching to single-pane mode hid the command. Classic list showed real drive labels and capacities, survived restart, and appeared in both panes. The desktop session was restored to Cards in single-pane mode.

The first CI run compiled and passed 204 core checks, then hit a WinUI measure failure during rendered smoke. The follow-up kept the transfer entry in the command-bar template, with a flyout for the two operations. CI verified clean 0.5.0-dev.7 source at `f2d67f8`, including all 204 core checks, launch, rendered pane transfer and drive layout, and window persistence tests. The 150% DPI and 32:9 desktop acceptance checks remain open. [Windows CI](https://github.com/EtherealProject3D/Sector-System/actions/runs/48428478055)

## v0.5.7 Windows x64 release ZIP

From a clean detached checkout of v0.5.7, use Visual Studio 2022 MSBuild Publish with Configuration=Release, Platform=x64, RuntimeIdentifier=win-x64, SelfContained=true, and PublishSingleFile=false. Archive the full Release win-x64 build output, excluding SectorSystem.pdb. The first PublishDir-only archive omitted App.xbf, MainWindow.xbf, the two compiled Views XBF files, and SectorSystem.pri. The app failed before opening. The full build output includes those five files and the app-local runtimes.

Extract the archive and compare its files against the build output. Verify executable Product Version and x64 machine type, then open the extracted executable and check About Sector. For this archive the app opened, loaded coreclr.dll, Microsoft.UI.Xaml.dll, and Microsoft.WindowsAppRuntime.dll directly from the extracted directory, and showed Release, x64, clean source, and the exact tagged commit. The clean checkout passed Verify.ps1 with all 204 core checks. The ZIP was exercised on the development desktop. A separate clean-host launch and physical 150% DPI and 32:9 checks remain open.

GitHub serves the ZIP without authentication as a regular release. The anonymous download was 65,928,123 bytes and matched SHA-256 0754decb87492bc3c7a632f3d4c493b16c541ccc1866fe9f5ee914f578c20d92. [GitHub release](https://github.com/EtherealProject3D/Sector-System/releases/tag/v0.5.7) · [Download the Windows x64 ZIP](https://github.com/EtherealProject3D/Sector-System/releases/download/v0.5.7/SectorSystem-v0.5.7-win-x64.zip)

### Remaining desktop checks

- **Clean Windows 11 x64 machine or VM.** Download and extract the entire ZIP. As a standard user, launch SectorSystem.exe on a machine with no separately installed .NET or Windows App SDK runtime. Confirm that This PC and Settings open, About shows v0.5.7 and x64, and the app closes and relaunches.
- **150% display scaling.** Check readability and clipping in Settings, the address bar, and the drive layouts. Narrow either pane and verify command overflow, keyboard focus, and context-menu placement stay usable.
- **32:9 ultrawide.** Maximize on a physical 32:9 display. Test independent pane navigation, divider resize and center snapping, both sidebars, command alignment and overflow, and window placement after reopening.

## SD-028 — Portable ZIP packaging

The original archive contains 542 dot-prefixed paths, including a root dot-directory. Its single central directory used ordinary Deflate for 448 files and stored entries for 94 directories. All names were ASCII. Local headers and central entries use the same paths, and the ZIP has no ZIP64 end records. The full CRC test passed. File Explorer does not handle dot directory path components in ZIP archives. [libarchive issue #2489](https://github.com/libarchive/libarchive/issues/2489)

The public v0.5.7 ZIP and the original local archive were both 65,928,123 bytes and matched SHA-256 0754decb87492bc3c7a632f3d4c493b16c541ccc1866fe9f5ee914f578c20d92. On Windows 11 26H2 build 26300.10248, Explorer displayed an empty ZIP and its actual Extract All wizard rejected it as invalid. A controlled pair from the same Windows tar writer confirmed the cause. Archiving the sample through a dot directory reproduced the error. Passing the sample filename directly produced an archive that Explorer displayed and extracted.

Candidate a714feb3d14a9ae5c2bffa89c4e4c1c2c495f810 passed all 204 core checks, launch, rendered UI, and window persistence in Windows CI. The packaging job verified 448 payload files, required runtimes and WinUI resources, standard Deflate headers and the central directory, and all CRCs. Validator checks rejected the original dot-prefixed archive, an unsupported compression method, a missing payload, and a mismatched CRC. [Windows regression and UI smoke](https://github.com/EtherealProject3D/Sector-System/actions/runs/48446671279) · [Windows packaging run](https://github.com/EtherealProject3D/Sector-System/actions/runs/48446671718)

The GitHub artifact downloaded and matched its container digest. Its inner ZIP was 65,908,177 bytes and matched CI SHA-256 561010d31806481674dd7958b12ff096feda07a22d35ce462b5657ee8ed0600c. Windows Explorer displayed the contents and its Extract All wizard extracted all 448 files byte for byte. Sector opened from the extracted folder and About showed version 0.5.8, x64, clean source, and the expected commit. All 18 existing preference fields matched before and after launch and close. Window placement writes follow normal app behavior. The user confirmed the fix and approved publication. The public asset passed the same native Explorer verification after publication. [Windows x64 candidate artifact](https://github.com/EtherealProject3D/Sector-System/actions/runs/48446671718/artifacts/16353234708)

The anonymous download from GitHub Releases was 65,908,177 bytes with SHA-256 561010d31806481674dd7958b12ff096feda07a22d35ce462b5657ee8ed0600c. Windows 11 26H2 build 26300.10248 opened the ZIP and completed native Extract All. All 448 extracted files matched the archive, the executable launched and reported 0.5.8 x64 from clean commit a714feb3d14a9ae5c2bffa89c4e4c1c2c495f810, and all 18 existing preference fields matched before and after launch and close. Windows main CI also passed. [GitHub release](https://github.com/EtherealProject3D/Sector-System/releases/tag/v0.5.8) · [Download the Windows x64 ZIP](https://github.com/EtherealProject3D/Sector-System/releases/download/v0.5.8/SectorSystem-v0.5.8-win-x64.zip) · [Windows main CI](https://github.com/EtherealProject3D/Sector-System/actions/runs/48452862353)


## Phase 4 Pass 1 — 0.6.0-dev.1

Local Visual Studio 2022 MSBuild and Verify.ps1 compiled the clean Windows Debug x64 build from 58e94308b8e0852020f298b7e40d49d0eae45372. The executable file version was 0.6.0.0 and all 205 core checks passed. Windows CI ran Verify.ps1 with Launch and CloseAfterSmokeTest. It passed all eight rendered views, marquee selection and modifier behavior, spacing and label alignment, native drag payload, 40 navigation and recycling cycles, and window persistence. [Windows CI](https://github.com/EtherealProject3D/Sector-System/actions/runs/48461580440)

The local scripted launch from the build directory encountered the previously recorded 0xC0000374 failure. The same build output launched successfully from a fresh directory on the local desktop. A separate local scripted rendered check produced no report within 48 seconds. In the interactive app, a 120-item fixture verified that a drag starting beyond the last Details column selected six rows. In dual-pane Medium icons, dragging from the gap between tiles selected six items in the right pane and updated its status. One-line, wrapped and truncated filenames kept the blue folder icons aligned in the same row.

### Desktop acceptance follow-up — 2026-12-09

Tested the same 0.6.0-dev.1 source on a 2560 x 1600 Windows desktop with a disposable 325-item folder. Plain marquee selected three expected rows in List and six expected items in Tiles. Content selected three rows from below and two rows from its right gutter in a four-file folder. At 150% scaling the left and right panes each selected six items independently, with their own status and highlights. The 125% display setting was restored.

The four icon sizes displayed both ordinary Windows and Sector blue folder artwork. A folder with a Shell icon override retained its envelope icon across the two settings. Known Folder sidebar icons remained distinct. Large icons stayed aligned next to one-line, wrapped and truncated labels. The tooltip displayed the full text of a truncated name. The original Sector blue setting and Medium view on the fixture were restored.

One test instance closed shortly after a successful List marquee. Windows Application Error reported Microsoft.UI.Xaml.dll and exception 0xC000027B. The same List rectangle and View menu invocation succeeded on a fresh instance. A root cause is still undetermined.

Desktop automation could draw and release an ordinary rectangle. It could not verify that a modifier remained held, send Escape while holding the pointer, or sustain an edge drag. Windows Sticky Keys and Mouse Keys attempts did not produce the required held input and their settings were restored. The automated file drag did not transfer the file. CI still covers modifier selection logic, edge direction and native payload behavior.

### Remaining desktop checks

- Use a physical mouse to exercise Ctrl, Shift and Escape during a drag, hold a rectangle at the vertical and horizontal edges until newly revealed items become selected, and drag a file onto a disposable destination folder to confirm the Shell transfer.
- At 150% DPI, repeat sustained edge scrolling in both panes. Run the full selection and edge checks on a physical 32:9 display.
- Recheck the intermittent List crash with the long folder and record a dump if it recurs.


### List crash investigation and marquee retest — 2026-12-09

The interactive Windows desktop ran the exact clean 0.6.0-dev.1 build from 58e94308b8e0852020f298b7e40d49d0eae45372. Seven repeats of the original rectangle on the same 325-item List fixture selected the expected three rows. Opening View and switching back to Medium icons also worked. The original Microsoft.UI.Xaml.dll minidump records 0xC000027B, but lacks the referenced stowed exception data. Windows also logged that outer code and module offset in earlier builds. An early-startup diagnostic using an extra browser pane logged the same outer code in List and Details, and once before any view switch. Those diagnostic failures do not establish the cause of the original desktop exit. The investigation produced no reproducible List-specific failure to fix.

A temporary x64 diagnostic built from the same source ran twice in the normal rendered browser pane after startup. It passed known coordinates and modifier flags into the production marquee update, then let the production dispatcher timer scroll a 320-file folder. With two baseline selections and one intersected item, Ctrl left one selected and Shift left both selected in List, Details and Medium icons. The scroll timer retained the initial selection and selected newly visible items.

| View | Scroll | Newly visible items selected |
| --- | --- | --- |
| List | Horizontal, 168 DIPs in both runs | 16 in each run |
| Details | Vertical, 144–168 DIPs | 5 and 6 |
| Medium icons | Vertical, 144–192 DIPs | 7 in each run |

These runs exercised live WinUI layout, selection and scroll timing. Physical held-key and mouse input, Escape, native file drop, and physical 32:9 acceptance remain open. Capture a full dump if the original List crash recurs so the stowed HRESULT and originating stack can be recovered.


## Marquee responsiveness — 0.6.0-dev.2

The clean Windows Debug x64 build at 9349aab24d5824ad9df514bfcefd99fd0e9efc8d passed Verify.ps1 and all 205 core checks. The performance code was built from 9d5ed9d. The follow-up commit changes the rendered smoke check and its error reporting. Windows CI passed launch, rendered UI smoke and window persistence. The local scripted smoke separately stopped on the active right-pane focus assertion. [Windows foundation CI](https://github.com/EtherealProject3D/Sector-System/actions/runs/48472603590) · [Windows ZIP CI for the performance code](https://github.com/EtherealProject3D/Sector-System/actions/runs/48471564341)

Temporary diagnostic builds used the normal browser pane at 125% scaling. The same 128 pointer positions reached each view in 16 bursts. The stopwatch spans marquee update calls on the UI thread. It measures selection update work, and does not measure mouse-to-display latency.

| Folder items | View | Updates before / after | Bounds scans before / after | Total update time before / after |
| --- | --- | --- | --- | --- |
| 325 | List | 136 / 14 | 136 / 6 | 2,365 / 53 ms |
| 325 | Details | 136 / 25 | 136 / 23 | 437 / 33 ms |
| 325 | Medium Icons | 128 / 13 | 128 / 2 | 2,185 / 31 ms |
| 5,000 | List | 135 / 17 | 135 / 7 | 1,033 / 64 ms |
| 5,000 | Details | 135 / 23 | 135 / 23 | 500 / 30 ms |
| 5,000 | Medium Icons | 137 / 8 | 137 / 1 | 2,610 / 21 ms |

Ctrl and Shift produced the expected selection in all three views at both sizes. On 325 items, edge scrolling selected 16 newly visible items in List, nine in Details and seven in Medium Icons. At 5,000 items, it selected 16 each in List and Details. Medium Icons moved 72 DIPs during the shorter check and had yet to select another row. A separate 5.5-second hold selected 14 newly visible items after 288 DIPs of vertical scrolling. These runs supplied coordinates and modifier flags inside the app and exercised the real rendering and scroll timer.

A clean desktop copy selected four files in Medium Icons and three expected rows in List on a fresh session. The intermittent Microsoft.UI.Xaml.dll crash with 0xC000027B recurred in two test instances around opening or switching to List. The minidump repeats the earlier fault frame and does not contain the stowed data needed to establish the cause. Physical held-key, Shell drop and 32:9 acceptance still need a desktop pass.


## Phase 4 Pass 2 baseline — 0.6.1-dev.1

The clean Windows x64 build from b1056fa2b4c9a3edd240572fcacd189b92525a23 compiled and passed all 205 core checks. Windows CI passed startup, rendered UI, 40 navigation and recycling cycles, and window persistence. [Windows CI](https://github.com/EtherealProject3D/Sector-System/actions/runs/48475965848)

### Repeat the benchmark

Run this from the repository in PowerShell 7, using the complete build output and the path to its executable.

~~~powershell
.\scripts\Measure-Performance.ps1 -Executable 'C:\path\to\SectorSystem.exe' -OutputPath '.\sector-baseline.json'
~~~

The runner makes synthetic folders and a separate settings file in a temporary workspace. The default is three fresh app processes, 325 and 5,000 text files per folder, and two passes over 48 copies of a bundled PNG. Keep the desktop available while it runs. Compare the same build configuration, display scale, fixture sizes and machine. Each trial reports raw samples, the build identity and the pane dimensions. The operating system file cache stays in its normal state.

| Measure | Median on the development desktop |
| --- | --- |
| Startup through This PC readiness and its next rendering callback | 530 ms |
| 325 items, listing completed / first item frame, Medium Icons | 29 / 162 ms |
| 325 items, listing completed / first item frame, List | 33 / 119 ms |
| 5,000 items, listing completed / first item frame, Medium Icons | 91 / 173 ms |
| 5,000 items, listing completed / first item frame, List | 72 / 170 ms |
| 48 preview requests, empty process cache / second pass | 746 / 34 ms |

The 125% DPI run used an approximately 890 x 621 DIP pane. Across the preview phases the largest sampled private memory value was 174 MiB for the whole process. The SHA-256 of the regular settings file matched before and after all three trials. An additional 20,000-item trial reached the first item frame in 445 ms in Medium Icons and 455 ms in List. With 96 preview requests, the empty-cache pass took 1,772 ms and the second pass took 596 ms. The largest sampled process private memory value was 215 MiB.

### Capture the next List crash

Start an opt-in run, then reproduce the behavior in that window.

~~~powershell
.\scripts\Start-CrashCapture.ps1 -Executable 'C:\path\to\SectorSystem.exe'
~~~

With Microsoft ProcDump already available, add the argument below to capture a full dump when that process fails.

~~~powershell
.\scripts\Start-CrashCapture.ps1 -Executable 'C:\path\to\SectorSystem.exe' -ProcDump 'C:\tools\procdump64.exe'
~~~

The launcher prints the capture directory under SectorSystem\Diagnostics in Local AppData. The trace records the build, process ID, startup, view changes, marquee boundaries and clean close. It omits folder paths and filenames. Keep any dump local for analysis, since a full dump can contain private process memory. Use the matching executable and symbols when opening it in WinDbg. [Microsoft ProcDump](https://learn.microsoft.com/sysinternals/downloads/procdump) · [Microsoft WinUI crash debugging](https://github.com/microsoft/microsoft-ui-xaml/blob/main/docs/external/debugging_crashes.md)

A local 325-item desktop test recorded launch, the List switch, a three-row marquee, the return to Medium Icons and a clean exit. The trace contained no fixture paths or filenames. The crash did not recur during that run, and a ProcDump capture remains unverified on this machine.

## Hidden item appearance — 0.6.1-dev.2

Run `.\scripts\Verify.ps1 -Launch -CloseAfterSmokeTest` on Windows x64. The rendered test uses a temporary folder with a hidden directory and PNG plus an ordinary directory and file. It checks that the default listing excludes hidden entries. With Show hidden items enabled, it verifies icon/thumbnail opacity, full-opacity filenames and UI Automation ItemStatus in all eight views and recursive search in Light and Dark. It also selects the hidden entries and checks that the icon and filename styling remains in effect.

A clean Windows Debug x64 build from 3f57ccd7da5e2fae97d76da40d07c0ba11f85fbc passed all 205 core checks. The first local worktree launch exited with native status 0xC0000374. A fresh copy of the same build showed a top-level window and reported `HiddenItems: true`. The broader local smoke subsequently stopped at the recurring pane-focus assertion. GitHub Windows CI passed the full suite, including launch, the hidden-item test, all other rendered checks, 40 navigation and recycling cycles, and window persistence. The check exercises the automation property in WinUI. Listening to the status in a screen-reader session remains a manual check. [Windows CI](https://github.com/EtherealProject3D/Sector-System/actions/runs/48478525298)

The Windows x64 candidate ZIP from the same source passed archive validation, scripted extraction and launch on GitHub. Its SHA-256 is ba79b432253574da16c2530e89e16edde0b3fa81f063e6fea1861d9544e03cd2. Windows Explorer Extract All and fresh-download acceptance remain release steps. [Candidate artifact](https://github.com/EtherealProject3D/Sector-System/actions/runs/48478524962/artifacts/16368963116)

## Large-folder and thumbnail performance — 0.6.1-dev.3

Run `.\scripts\Measure-Performance.ps1 -Executable <path-to-SectorSystem.exe> -ItemCounts 5000,20000 -PhotoCount 96` using the full Windows x64 build output. Run the baseline and candidate at the same display scaling, window dimensions and build configuration. Use the listing-complete and first-frame measurements, and compare both thumbnail passes and the peak sampled process private memory.

The earlier app published entries separately. The instrumented 20,000-item Windows profile measured about 210 ms publishing items to the UI, compared with approximately 45 to 52 ms enumerating and sorting them in the measured runs. The updated benchmark also scrolls to a distant item, selects it and the first item, refreshes and verifies both selected paths, and sorts the rendered view. The thumbnail queue scenario abandons the earlier requests and measures how soon a new request can return.

The clean 0.6.1-dev.3 Windows x64 application source is 3e92a7a5a489f17f9293cd0730e6adc4923bd970. The comparison used three fresh processes and fresh fixtures per build at 125% DPI, with an approximately 890 x 621 DIP pane. The 0.6.1-dev.2 baseline had temporary timing probes and used the original thumbnail queue. Figures are medians.

| Fixture and view | Listing complete before / after | First item frame before / after |
| --- | ---: | ---: |
| 5,000 items, Medium Icons | 89 / 39 ms | 198 / 140 ms |
| 5,000 items, List | 72 / 28 ms | 191 / 125 ms |
| 20,000 items, Medium Icons | 268 / 59 ms | 388 / 176 ms |
| 20,000 items, List | 302 / 73 ms | 429 / 178 ms |

| Thumbnail measurement | Before / after |
| --- | ---: |
| 96 requests, empty process cache | 1,706 / 1,712 ms |
| 96 requests, second pass | 527 / 41 ms |
| Latest preview after issuing 95 older requests | 247 / 12 ms |
| Median peak sampled process private memory, second pass | 198 / 189 MiB |

The new build canceled all 95 abandoned requests in each queue trial. All 12 rendered folder interactions across the three trials passed scrolling, multi-selection, selection preservation on refresh and descending name sort. One earlier instrumented baseline process exited with native status 0xC0000374 during startup. The following baseline and candidate comparison runs completed, and the intermittent List crash did not recur in the rendered folder interactions.

The clean local build passed 208 core checks. GitHub rebuilt the same commit and passed all 208 checks, desktop launch, rendered UI, 40 navigation and recycling cycles, and window persistence. The candidate ZIP passed archive validation, scripted extraction and launch, with SHA-256 bddd8007fb7d6256f7ae2ae414ebc962d8601d27301d5f2b463dec33f7a47edd. Native Explorer Extract All and fresh-download checks remain release acceptance steps. [Windows CI](https://github.com/EtherealProject3D/Sector-System/actions/runs/48480722964) · [Candidate artifact](https://github.com/EtherealProject3D/Sector-System/actions/runs/48480722948/artifacts/16369597624)

## Startup layout — 0.6.1-dev.4

Use the built Windows x64 executable and run `.\scripts\Measure-Performance.ps1 -Executable <path-to-SectorSystem.exe> -StartupOnly -Trials 8`. This mode starts a fresh process for each trial with isolated settings and records the first composition callback and the first frame with the initial contents realized. In dual-pane mode both visible panes must have a rendered item. It reports process-relative timings for launch, XAML construction, native title-bar setup, settings, placement, pane construction, activation and navigation. Use separate first-copy and repeated-launch measurements with the OS file cache in its normal state.

The clean application source was f0891aa305b90ff500f8f37c6513349cceb3d848. Baseline probes ran the 0.6.1-dev.3 startup path with matching instrumentation. Both used Debug x64, 125% scaling, the default single-pane This PC configuration and isolated settings. The normal settings file hash matched before and after the runs.

| Local measurement | Baseline median | 0.6.1-dev.4 median |
| --- | ---: | ---: |
| Repeated launches, first frame (8 per build) | 483 ms | 477 ms |
| Repeated launches, This PC contents ready (8 per build) | 483 ms | 478 ms |
| First launch of fresh copies, This PC contents ready (4 per build) | 728 ms | 725 ms |

Fresh-copy pairs alternated which build launched first. These used normal Windows file caching and did not simulate a fresh boot. The first pair that launched the baseline first showed 827 vs. 773 ms. The alternating fresh-copy comparison showed a much smaller difference. Treat both median gains as small. The repeated-launch profile reached activation about 12 ms earlier, and the remaining composition time absorbed some of that gain.

The local clean build passed 209 core checks. The actual Windows app rendered This PC classic drives in both panes, opened a custom folder in Details in both panes, opened a custom folder in Content, and fell back to This PC for an unavailable startup folder. The 5,000-item navigation, scrolling, selection, refresh, sort, and 96-thumbnail benchmark also passed. The user deferred physical 150% DPI and 32:9 acceptance until the ultrawide display is available.

GitHub built the same clean source and passed all 209 core checks, launch, rendered UI, 40 navigation and recycling cycles, and window persistence. The candidate ZIP passed archive validation, scripted extraction and launch. The ZIP SHA-256 is 28f64226fe389741f16435c2fb285c63b5d76f5866020cb65491cc6cb43639c6. Native Explorer Extract All and fresh-download acceptance remain release steps. [Windows CI](https://github.com/EtherealProject3D/Sector-System/actions/runs/48653568304) · [Candidate artifact](https://github.com/EtherealProject3D/Sector-System/actions/runs/48653568295/artifacts/16459344246)

## Reliability stress — 0.6.1-dev.4

Tested Windows Debug x64 source f0891aa305b90ff500f8f37c6513349cceb3d848, the same application build that passed 209 core checks and rendered regressions in Windows CI. [Windows CI](https://github.com/EtherealProject3D/Sector-System/actions/runs/48653568304)

| Check | Result |
| --- | --- |
| 24 fresh processes with benchmark-isolated settings | This PC rendered and all 24 closed cleanly |
| Six full benchmark processes with 5,000- and 20,000-item folders | All 24 rendered combinations of folder size and List or Medium Icons passed scrolling, selection, refresh and sorting. The thumbnail queue checks passed. All six processes closed cleanly. |
| 12 interactive Ctrl+T and Ctrl+W cycles | Returned to one tab after each cycle |
| List marquee and View menu on an 18-item fixture | Selected three items and retained them after dismissing View |
| Interactive switch between the 5,000-item List tab and 20,000-item Medium Icons tab | The window became unresponsive in three sessions |

Run `.\scripts\Measure-Performance.ps1 -Executable <path-to-SectorSystem.exe> -StartupOnly -Trials 24` for startup and `.\scripts\Measure-Performance.ps1 -Executable <path-to-SectorSystem.exe> -ItemCounts 5000,20000 -PhotoCount 96 -Trials 6` for directory stress. The desktop retest used generated text files and the regular window. Verify the active tab and item count after switching between the two populated views.

The first hang occurred with ProcDump monitoring unhandled exceptions. The next occurred without an attached debugger. A further control used screenshot observations without requesting the accessibility tree and also became unresponsive during a tab switch. Two full-memory dumps and one control minidump are retained locally. The main UI thread in all three shows WinUI and Windows UI Automation frames, including `UiaGetUpdatedCache` and `UiaNodeFromProvider`. The stacks identify the path active during the hang. The triggering interaction with item virtualization and accessibility clients still needs isolation. Windows logged no Sector Application Error or Application Hang events during the test interval. The three unresponsive test instances were stopped after capture. The earlier 0xC000027B List crash did not recur.

The isolated runs left the regular settings file hash unchanged. The interactive test's temporary folder-view entries were removed and the resulting settings matched the pre-test snapshot. Physical 150% DPI and 32:9 checks remain deferred. Keep the dumps and stack reports on the development machine. [Microsoft ProcDump](https://learn.microsoft.com/sysinternals/downloads/procdump)

## Large-folder List hang investigation — 0.6.1-dev.4

The original Windows x64 build is f0891aa305b90ff500f8f37c6513349cceb3d848. Disposable diagnostic builds started from the same application code, retained the normal WinUI controls, and used an isolated settings file, generated 5,000- and 20,000-item folders, and a matching 1338 × 1226 physical-pixel test window. The baseline diagnostic build passed 209 core checks. One switch from the 20,000-item Medium Icons tab into the 5,000-item List tab visibly rendered the expected contents. Three consecutive external accessibility-tree reads then timed out at approximately three seconds each.

The rapid replay completed 18 programmatic switches and registered external accessibility timeouts during activity. The paced one-switch reproduction is useful for comparing layouts. Keeping panes attached, indexing item lookup, reusing native peers, switching after releasing tab-header pointer capture, and filtering decorative artwork did not establish a fix. Filtering duplicate peers left the settled List query timing out and did not record duplicate peers. The query also timed out in the control that bypassed Shell artwork and started from a rendered List tab. The fixture preserves keyboard and native accessibility paths for further comparisons.

Windows logged Microsoft.UI.Xaml.dll with exception code 0xC000027B in tests with the smaller List container buffer, the pointer-release change, and the Windows App SDK 1.6.9 servicing build. These were experimental builds. The servicing test under ProcDump completed its programmatic switches without capturing an unhandled exception. Available Windows crash minidumps and the previous full hang captures stay local. Downloads of the exact public PDBs did not complete, so the captured stacks identify the native WinUI and UI Automation path without establishing the original faulting WinUI function. [Microsoft WinUI issue #11226](https://github.com/microsoft/microsoft-ui-xaml/issues/11226) · [Windows App SDK 1.6 release notes](https://learn.microsoft.com/en-us/windows/apps/windows-app-sdk/release-notes/windows-app-sdk-1-6)

Continue by reproducing the failure with a minimal WinUI list and tab host and an independent accessibility client. Compare the List and Medium Icons paths before changing application accessibility behavior. Physical 150% DPI and 32:9 checks remain deferred.

## Standalone WinUI tab repro — 0.6.1-dev.4

Build and run the x64 fixture and independent Windows UI Automation client in [tests/WinUiTabRepro](tests/WinUiTabRepro/README.md). The fixture uses Windows App SDK package 1.6.250205002, matching Sector, and generated item labels. The local environment was Windows 11 build 26300.10248 at 100% scaling with a 1338 × 1226 physical-pixel window. The earlier Sector measurements used 125% at that physical size.

| Control | Result |
| --- | --- |
| Stock two-tab host, 5,000-item ListView with 20,000-item GridView | One round trip completed without the independent probe. The probe frequently stalled on the populated GridView. One ListView query succeeded in 5.9 seconds before the return to GridView stalled. |
| Single stock GridView with 20 labels | Independent query completed in about 60 ms. |
| Single stock GridView with 20,000 labels | A run without the independent probe stopped sending UI-thread heartbeats. A second run with the independent probe also timed out. The first run's dump has WinUI and UI Automation frames on the UI thread, including the same exports observed in Sector. |
| Two tabs with a 20-item GridView control and a 5,000-item plain ListView | The switch to List and back completed. The List query returned file labels in about five seconds and the Icons query in about 76 ms. |
| Same reduced pair with a 5,000-item horizontally scrolling GridView in place of ListView | List containers appeared after switching from Icons. In three fresh processes, the independent tree query then exceeded 12 seconds and the UI thread stopped sending heartbeats. Sequential variants adding an orientation change, record bindings, a tile template, focus and custom title bar also stalled. |

The horizontal List control uses stock WinUI controls without Shell artwork or Sector's tab logic. Its post-switch dump shows WinUI and the same `UiaGetUpdatedCache` and `UiaNodeFromProvider` stack labels observed in the earlier Sector captures. One round trip through the reduced horizontal List control completed with the independent probe disabled. The grid-only control shows that a large realized grid can stall without a tab transition. The captures establish a shared native path. Identifying the cause of each stall still requires further comparison. Temporary run reports and dumps remain on the development machine. Both repro executables built locally. The Sector Verify.ps1 run built Windows x64 0.6.1-dev.4 from the c1e47e8 working tree and all 209 core checks passed.

Repeat the reduced horizontal List case on another Windows 11 build and a newer Windows App SDK servicing version. Preserve native accessibility and horizontal List behavior while evaluating a framework update or an application workaround. Physical 150% DPI and 32:9 acceptance remain deferred.

## WinUI SDK comparison — 0.6.1-dev.4

The reduced Wrap case switched from 20 Icons items into a 5,000-item horizontally scrolling GridView. The independent client queried the rendered List. The local trials used Windows 11 build 26300.10248, native x64, a 1338 × 1226 physical-pixel window at 100%, and a 12-second query limit. The [fixture instructions](tests/WinUiTabRepro/README.md#compare-sdk-versions) show the commands and package versions.

| Windows App SDK | Local Windows 11 result |
| --- | --- |
| 1.6.250205002, Sector baseline | In the known-good fixture a 20-item stock GridView responded in about 71 ms. The post-switch Wrap query timed out and the UI-thread heartbeat stalled. |
| 1.6.250602001, version 1.6.9 | The fixture completed one round trip with the probe disabled. One probe trial stalled after List rendered. Other fresh launches exited with 0xC0000374 before the switch. |
| 2.7.2, with Windows SDK Build Tools 10.0.26100.4654 | The fixture completed one round trip with the probe disabled. Three probe trials stalled after List rendered. A separate trial exited with 0xC000027B before the switch, and the small-grid query also hit that exception once. |

The 2.7.2 post-switch dump shows WinUI and Windows UI Automation on the UI thread, including the same `UiaGetUpdatedCache` and `UiaNodeFromProvider` frames seen with Sector's SDK. Both newer SDKs reproduced the stand-alone stall. Startup exits were counted separately. The change adds SDK overrides to the fixture only. [Microsoft Windows App SDK release channels](https://learn.microsoft.com/en-us/windows/apps/windows-app-sdk/release-channels)

All three fixture builds compiled locally and in CI. Sector Verify.ps1 built 0.6.1-dev.4 for Windows x64 from the 5850c6e working tree, and all 209 core checks passed.

### Second Windows 11 build

GitHub Actions ran the self-contained x64 fixture and x64 probe under emulation on Windows 11 25H2 build 26200.9974 Arm64. The runner reported a 1044 × 788 physical-pixel window at 100% and used a 20-second limit. The 20-item grid query and the reduced round trip without the independent probe passed for all three SDKs. Each SDK then produced one post-switch UI-thread stall and two other independent query timeouts with some heartbeat movement. All nine queries timed out after List rendered. Small-grid query times ranged from approximately 481 to 668 ms. These runs confirm reproduction on a second Windows 11 build with a smaller viewport. Native x64 on 25H2 is still untested. [Windows 11 comparison logs](https://github.com/EtherealProject3D/Sector-System/actions/runs/48668196812)

## Viewport-only horizontal List — 0.6.1-dev.5

The List view uses the native GridView and ItemsWrapGrid with CacheLength set to zero. The same grid returns to its default cache in the icon and tile views. This changes the offscreen realization buffer while keeping the native horizontal layout, selection, keyboard navigation, and accessibility providers. [WinUI CacheLength](https://learn.microsoft.com/en-us/windows/windows-app-sdk/api/winrt/microsoft.ui.xaml.controls.itemswrapgrid.cachelength)

Run the reduced 5,000 List / 20 Icons case with `-Mode Wrap -IconCount 20 -FirstProbe List -Cycles 1 -TimeoutSeconds 12`. Compare the default run with `-CacheLength 0`. This desktop was Windows 11 native x64 build 26300.10248 at 100%, with a 1338 × 1226 physical-pixel fixture window and the original 1.6 SDK.

| Check | Result |
| --- | --- |
| Three alternating native GridView control and candidate pairs | Default cache realized 1,204 List items and stalled in all three queries. Zero cache realized 258 items at the same point, 79% fewer, and completed all three queries in 5.0 to 5.1 seconds. The UI Automation client returned named file items, and all three candidate runs returned to Icons. |
| Additional cache controls | The zero-cache native ListView also completed a query. A half-viewport cache still produced a native exit in GridView and a stall in ListView. |
| Keyboard input in the zero-cache GridView | Space and Shift+Down selected the first two files. Ctrl+Right moved focus to item index 345 and scrolled horizontally by 854 DIPs while preserving both selections. A separate keyboard-plus-automation trial preserved both selections at a 374-DIP offset and returned newly visible file names in 7.8 seconds. |
| Sector application A/B with 5,000 List files and 20,000 Medium Icons files | The completed control switched into List and its tree query timed out at 12 seconds while the heartbeat advanced. The two completed prototype trials reported 155 realized List entries and both tree queries returned in about 1.3 seconds. One launch in each mode exited before the switch with 0xC0000374. A follow-up prototype query returned three visible Sector filenames in 1.36 seconds, after one additional startup exit with the same code. The A/B build used isolated settings and identical diagnostic code in both runs. |

The startup exits remain open. The reduced fixture comparison and the rendered Sector trials cover the specific large-folder switch, with physical 150% DPI and 32:9 acceptance deferred.

The 0.6.1-dev.5 Windows x64 build from the 7579ea7 working tree passed all 209 core checks and launched to a native window. The first local rendered smoke hit the previously observed right-pane focus assertion. The prior build and the candidate retry both passed all rendered checks, including native pane focus and 40 navigation and recycling cycles. The 5,000- and 20,000-item benchmark passed distant item scrolling, selection, refresh and sorting in both List and Medium Icons, along with the 24-photo thumbnail checks.

## Startup heap-corruption investigation — 0.6.1-dev.6

Both Windows CI jobs passed for 0.6.1-dev.5 at 4e5fc5a. The clean Windows x64 build passed 209 core checks and the rendered suite. The portable ZIP passed format, payload and SHA-256 validation, then launched and closed from scripted extraction. [Windows CI](https://github.com/EtherealProject3D/Sector-System/actions/runs/48671041130) · [Portable ZIP CI](https://github.com/EtherealProject3D/Sector-System/actions/runs/48671041260)

The local comparison used fresh Windows x64 processes and isolated settings on Windows 11 build 26300.10248. Copies of each build used identical binaries at the different launch paths. Each successful trial reached a rendered first frame and exited cleanly.

| Windows App SDK | Executable path lengths | Startup result |
| --- | --- | --- |
| 1.6.250205002, Sector 0.6.1-dev.5 | 90, 115, 140, 165, 190 and 215 characters, three trials per path | 6 of 18 exited with 0xC0000374. Failures occurred at 140, 165 and 190 characters. At 190 characters two additional runs with a shorter working directory both reproduced the crash. Two short-path controls with that working directory passed. |
| 1.6.250602001, SDK 1.6.9 | 115, 140, 165, 190 and 215 characters, four trials per path | 6 of 20 exited with 0xC0000374. |
| 2.7.2 | Same five paths and four trials per path as 1.6.9 | All 20 rendered and closed cleanly. |

The native exception stacks show heap-corruption detection during frees in different components, including CoreCLR and the graphics setup path. These are detection stacks. The original heap write was not identified. The results support updating the runtime, and they do not establish a single failing path-length threshold. [Related WinUI issue](https://github.com/microsoft/microsoft-ui-xaml/issues/9902) · [Windows App SDK releases](https://learn.microsoft.com/en-us/windows/apps/windows-app-sdk/release-channels)

At a separate 240-character executable path, all three SDK versions exited during runtime loader initialization with 0xE0434352. Windows logged 0x800700CE for Microsoft.WindowsAppRuntime.dll or a dependency. Long paths were disabled by system policy on the test machine. This loader limit is outside the observed heap-corruption improvement. [Windows path limits](https://learn.microsoft.com/en-us/windows/win32/fileio/maximum-file-path-limitation)

The local Sector 0.6.1-dev.6 Windows x64 build from the 4e5fc5a working tree passed Verify.ps1 with launch, 209 core checks, the full rendered suite, 40 navigation and recycling cycles, and window persistence. The 5,000- and 20,000-entry benchmark passed both List and Medium Icons, including distant navigation, selection, refresh and sorting. In three separate runs of the upgraded diagnostic app, switching from 20,000 Medium Icons entries to the 5,000-entry List returned visible filenames in 1.11 to 1.22 seconds with 155 realized items. Physical 150% DPI and 32:9 acceptance remain deferred.

## Long executable path startup — 0.6.1-dev.7

Both Windows CI jobs passed for 0.6.1-dev.6 at b23b2bc. [Windows build and rendered checks](https://github.com/EtherealProject3D/Sector-System/actions/runs/48672427808) · [Portable ZIP validation](https://github.com/EtherealProject3D/Sector-System/actions/runs/48672427917)

On Windows 11 x64 build 26300.10248 with Windows long-path policy off, the verified 0.6.1-dev.6 ZIP reproduced 0xE0434352 at a 240-character executable path. Launching with the extended path prefix produced the same failure. An isolated explicit runtime load succeeded, but WinUI activation then threw PathTooLongException. The same original package rendered from a short junction to that directory.

Sector now handles the path-too-long error before WinUI starts. It retries with an existing Windows short name, then uses a temporary junction if no adequate short name is available. The retry uses the original application files, forwards the arguments and working directory, and returns the child exit code. On normal exit the launcher removes the junction and its empty temporary directory. The fallback applies when startup reaches managed code. Junctions require a local application path and a temporary volume that supports them.

The local 0.6.1-dev.7 Windows x64 build from the b23b2bc working tree passed all 209 core checks and the full rendered suite. The first local runs encountered the known right-pane focus assertion, and the final run passed. The startup comparison passed 3 of 3 runs at each of 110, 190, 240 and 248 characters, with spaces and Unicode in the paths. The full rendered smoke also passed from the 240-character path through the junction after the generic blue-folder check was pointed at the ordinary Assets subdirectory. The 5,000-file List and Medium Icons benchmark passed at the long path, and the junction was removed after normal exit. A restricted-token probe confirmed junction creation and removal without administrator membership. On the same token the app reached a rendered window when started through its existing NTFS short name, while a direct junction launch hit a .NET host error. This is why Sector prefers the NTFS name. The final self-contained build passed three launches from the original 240-character path on the development desktop.

The ZIP smoke checks the usual extracted launch and first render plus clean exit from an exact 240-character executable path. [Windows path limits](https://learn.microsoft.com/en-us/windows/win32/fileio/maximum-file-path-limitation)

### 0.6.1-dev.7 desktop acceptance queue

**Candidate.** Sector System 0.6.1-dev.7, Windows x64, clean application source `202a4a8a8331fe1cf72b026a2bff00c923963ff4` on `feature/fm-000-foundation`. Use `SectorSystem-v0.6.1-dev.7-win-x64.zip` with SHA-256 `92e1d9b8d125b7853b7b8a80960b37ffeab9ee23b82a11f5bf3ef33572134168`. A verified copy and its checksum are saved in the shared workspace under `Sector test builds/0.6.1-dev.7-202a4a8`. To recreate it, run `scripts/Pack-WindowsRelease.ps1 -OutputDirectory <folder> -Smoke` from a clean checkout of that application commit.

**Passed.**

- Windows foundation CI verified the exact candidate commit, all 209 core checks, native launch and the rendered suite, including 40 navigation and recycling cycles. [Windows CI](https://github.com/EtherealProject3D/Sector-System/actions/runs/48676361271)
- The clean local Release ZIP at `202a4a8` passed archive and payload validation, scripted extraction, normal launch and close, and first render and clean exit at an exact 240-character executable path. The earlier ZIP CI passed its 240-character smoke at `6bcbbe3` before the short-name preference. [Earlier ZIP CI](https://github.com/EtherealProject3D/Sector-System/actions/runs/48675364040)
- The development desktop passed rendered startup at 110, 190, 240 and 248 characters, the full rendered smoke through the fallback at 240 characters, and the 5,000-file List and Medium Icons benchmark. The restricted-token experiments verified direct launch through an existing NTFS short name. Automatic startup recovery from the exact ZIP as a regular user is still a desktop acceptance item.

#### Second Windows 11 x64 computer

- [ ] Use the verified ZIP and File Explorer **Extract All**. Open Sector as a regular user from a normal local folder. In **Settings → About Sector**, confirm `0.6.1-dev.7`, x64, and commit `202a4a8`. Close and reopen to confirm it starts cleanly and retains preferences.
- [ ] Extract a second copy so the full local path to `SectorSystem.exe` is 240 characters, including the filename. Launch and close it as the same regular user. Record whether it opens and exits normally. This covers automatic startup recovery on another machine.
- [ ] With disposable folders of roughly 20,000 and 5,000 entries, use **Medium Icons** for the larger folder and **List** for the smaller one. Switch back and forth several times. Verify List stays responsive, scrolls horizontally, and keeps a multi-selection when moving focus with the keyboard.

#### 32:9 ultrawide at 150% scaling

**SD-023 passed.** The user confirmed both display checks on December 24, 2026 during the 0.6.7-dev.8 cycle. This closes the display portion of the earlier acceptance queue. The separate second-computer checks above are unchanged.

- [x] 150% Windows display scaling
- [x] 32:9 ultrawide layout

For future display regressions, repeat these checks as applicable.

- Open Sector at 150% Windows display scaling. Check the title bar, tab strip, command bars, file labels, and focus and selection in both windowed and maximized mode for clipping or misalignment.
- Use both panes, move the divider to make each pane narrow in turn, and confirm command overflow remains reachable and List still scrolls horizontally. Switch between the populated tabs and verify focus and selection follow the active pane.
- Move Sector between monitors with different scaling if both are available. Reopen it and confirm its saved bounds and pane layout are usable. Drag near a List edge to check pointer alignment and edge scrolling at 150%.

For future runs, record the Windows build, scale, resolution, candidate commit and any failure or dialog text.

## Search filters and result location — 0.6.2-dev.1

Use Ctrl+F in a folder, enter a name, and use Filters to choose Files, Folders or both, an optional extension, and whether to include subfolders. Run Search or Apply filters. F5 repeats the applied search. Select a hit and use Open file location or Ctrl+Enter. The containing folder should open in a background tab with the item selected when that tab is activated. The search results should still be present in the original tab.

The core suite covers name, type, extension, current-folder scope, filter retention on refresh, visibility, and cancellation. The rendered checks exercise the filter controls and verify the result selection after activating its background tab.

The isolated local Windows x64 build of 0.6.2-dev.1 from the 1803185 working tree passed all 213 core checks, native launch, the rendered search and tab checks, the full preview suite, and clean close with window persistence.

## Search result views — 0.6.2-dev.2

Run a recursive search from a folder with a nested match, select it, and use View to switch among the eight layouts. The selected result, applied search, and Open file location action should remain available. Details should show the containing folder under Location. List should scroll horizontally. Close search and confirm that the pane still uses its original folder layout.

The rendered smoke switches between all eight layouts, checks that the result and query survive, checks the containing-folder text and Location heading, and confirms that List uses horizontal scrolling with viewport-only realization.

Local Windows x64 verification ran scripts/Verify.ps1 -Launch -CloseAfterSmokeTest on 0.6.2-dev.2 from the 07c9472 working tree. All 213 core checks, native startup, hidden-item appearance, and the independent SearchViews check passed. The full preview suite passed in an earlier run of the same application changes. The existing intermittent right-pane focus assertion interrupted the later run after the search checks passed.

GitHub CI passed the clean x64 build at commit 240c032, all 213 core checks, normal startup, the full rendered smoke including SearchViews and pane focus, and window persistence. The portable ZIP job validated the package and launched the extracted build at both normal and 240-character paths. [Windows foundation](https://github.com/EtherealProject3D/Sector-System/actions/runs/48687887660) [Windows release ZIP](https://github.com/EtherealProject3D/Sector-System/actions/runs/48687888208)

## Indexed filename search — 0.6.2-dev.3

Search a local folder with subfolders twice using different name queries and the same visibility and scope. Rename a nested match and run the search again. F5 should rediscover filesystem changes immediately while retaining the query, filters, and view. The core checks compare indexed results with scan results, check a nested rename and a scope change, and verify that exiting the search resets the index. The rendered test adds a file and confirms refresh finds it in the current layout.

Run the local performance fixture with the following command.

    dotnet run --project tests/SectorSystem.CoreChecks -- --measure-search

On the Windows x64 workstation, a temporary fixture with 12,000 files in 120 folders built its index in 22.10 ms after one warmup filesystem scan. Nine queries each returned the same 120 matches. Median query time was 6.84 ms for the direct scan and 0.72 ms when reusing the index. These timings cover discovery and result metadata with a warmed Windows disk cache.

Local Windows x64 verification used scripts/Verify.ps1 -Launch -CloseAfterSmokeTest on version 0.6.2-dev.3 from the c665f35 working tree. The build passed 218 core checks, native startup, the full rendered suite including SearchViews, and normal close with window persistence.

Clean application commit 096a3a0 passed Windows foundation with all 218 checks and the full rendered suite. The portable ZIP passed startup from both normal and 240-character paths. [Windows foundation](https://github.com/EtherealProject3D/Sector-System/actions/runs/48696793510) [Windows release ZIP](https://github.com/EtherealProject3D/Sector-System/actions/runs/48696793442)

## Date and size search filters — 0.6.2-dev.4

Open Search > Filters. Choose a From date, a Through date, or both. Each bound includes the whole local calendar day. Enter an optional minimum or maximum file size and choose Bytes, KB, MB, or GB. KB, MB and GB use powers of 1,024. A size filter returns files. Choose Folders for date-only folder matches. Apply the filters with a name and extension, then repeat with a blank name and a date or size filter alone.

Run the same search twice within one local scope to exercise the scan and index. Add a matching file, edit a filter without applying it, then press F5. The new file should appear, and the search should use the last applied filters. Inverted bounds or invalid sizes show an error and preserve the results. Clear dates resets both date bounds. See the [Windows calendar date picker documentation](https://learn.microsoft.com/en-us/windows/apps/develop/ui/controls/calendar-date-picker).

Local Windows x64 verification ran scripts/Verify.ps1 -Launch -CloseAfterSmokeTest on 0.6.2-dev.4 from the 2ddef81 working tree. The build, all 225 core checks, startup, and independent SearchViews smoke passed. The known intermittent right-pane focus assertion interrupted the later UI polish check.

Application commit 8e1ff34 passed all 225 core checks and the full Windows desktop smoke on local retry and in clean CI. The portable ZIP launched from normal and 240-character paths. [Windows foundation](https://github.com/EtherealProject3D/Sector-System/actions/runs/48699193215) [Windows release ZIP](https://github.com/EtherealProject3D/Sector-System/actions/runs/48699193174)

## Pass 3 checkpoint acceptance — 0.6.2-dev.4

On December 10, 2026, the clean Windows x64 checkout at 8e1ff3478b0a0fbd2fd0f643197f3ba57a48153e passed scripts/Verify.ps1 and all 225 core checks. The running app was exercised through its native controls using a disposable folder with controlled filenames, sizes and modification times.

- Search for report with the TXT extension, a 2 KB minimum and maximum, and a single calendar day. The search returned only the expected nested TXT file. Reapplying the same filters kept the same result. Details showed Location, and switching to Content kept the result and containing folder.
- Add a matching 2 KB file at 23:58 and an oversized 4 KB file, then draft a different size bound without applying it. F5 returned exactly the two matching files and kept Content view. The oversized file stayed out.
- Open file location created a background tab and kept the search selected. Activating the destination selected the exact matching file. Returning to the search preserved both results, the selected result, the filename query and Content view.
- An inverted size range displayed validation without clearing the two matches. Correcting it and disabling Include subfolders returned zero matches. The acceptance window closed normally and Windows logged no crash or hang for the test process.

The approved Pass 3 checkpoint v0.6.2-dev.4 is tagged at application commit 8e1ff34. Both Windows CI workflows passed for that commit. The second-computer and physical 150% DPI and 32:9 checks remain in the earlier desktop acceptance queue. [Windows foundation](https://github.com/EtherealProject3D/Sector-System/actions/runs/48699193215) [Windows release ZIP](https://github.com/EtherealProject3D/Sector-System/actions/runs/48699193174)

## Batch rename and native Properties — 0.6.3-dev.1

In a disposable folder, select a file and a folder, then use Rename or F2. Enter Find and replace text or select Sequential numbering and enter a base name. Confirm the preview preserves file extensions, shows the current and proposed names, and uses listing order for numbering. Try a duplicate or an existing hidden target. Apply stays disabled until the preview is clear. If the folder changes after preview, Apply rechecks the destinations. Refresh preview reads the folder again without renaming anything.

Apply a valid batch and confirm both source contents survive. If Windows blocks a rename after earlier moves have completed, Sector stops and reports the number completed. The core suite tests this with a locked file.

Select a file and then a folder. Use More > Properties and check that Windows displays a native Properties sheet with the corresponding name. Existing Shell context menus retain their native presentation. [Win32 MoveFileExW](https://learn.microsoft.com/en-us/windows/win32/api/winbase/nf-winbase-movefileexw)

Local Windows x64 verification of 0.6.3-dev.1 from the ced1b09 working tree passed all 235 core checks and application startup. The full local preview later hit the existing intermittent right-pane focus assertion. In the desktop test, F2 previewed a mixed selection, flagged an existing case-insensitive hidden target and disabled Apply. Changing the rule allowed both items to be renamed and preserved their contents. The numbered preview showed both new names and Cancel preserved the files. More > Properties displayed native sheets for a file, a folder, and a mixed selection.

Clean application commit 1ed20c7 passed all 235 core checks and the complete Windows desktop smoke in CI. The portable ZIP passed startup from normal and 240-character paths. [Windows foundation](https://github.com/EtherealProject3D/Sector-System/actions/runs/48710877519) [Windows release ZIP](https://github.com/EtherealProject3D/Sector-System/actions/runs/48710877440)

## Batch rename undo and redo — 0.6.3-dev.2

In a disposable folder, batch-rename a file and a folder. Use More > Undo batch rename (or Ctrl+Z in the file pane) to restore both names. Use More > Redo batch rename or Ctrl+Y to reapply both. Confirm file contents survive each step and the command availability follows the current folder.

Before undo, occupy one original name with a different file. Before redo, occupy one renamed destination with a different file. Each replay should report the occupied name, leave every entry in place, and remain available after the collision is cleared. The core suite also covers a replaced source, a case-only rename, history invalidation after a new batch, and undo of the completed portion of a partial batch.

History lives in memory for the window session. Sector compares Windows file IDs and replays through a verified handle with replacement disabled. If a filesystem cannot supply a stable identity for every successfully renamed item in a batch, undo is unavailable for that batch. [Windows file identity](https://learn.microsoft.com/en-us/windows/win32/api/winbase/ns-winbase-file_id_info) [Windows rename options](https://learn.microsoft.com/en-us/windows/win32/api/winbase/ns-winbase-file_rename_info)

The clean local Windows x64 build passed all 245 core checks and native startup. The automated desktop suite later hit the existing intermittent right-pane focus assertion. A separate interactive session on the same executable used F2 to rename a disposable file and folder, Ctrl+Z to restore both original names, and Ctrl+Y to reapply both. An occupied original name blocked Ctrl+Z, and an occupied hidden destination blocked More > Redo batch rename. Both batches remained retryable. The two source payloads and both collision payloads were verified byte-for-byte after the session.

Clean application commit 0895754 passed all 245 core checks and the full Windows desktop smoke in CI. The portable ZIP launched from both normal and 240-character paths. [Windows foundation](https://github.com/EtherealProject3D/Sector-System/actions/runs/48712459198) [Windows release ZIP](https://github.com/EtherealProject3D/Sector-System/actions/runs/48712459074)

## Pass 4 consolidated development build — 0.6.3-dev.3

- In disposable working folders, copy and move using paste, the other-pane command and drag and drop. Open More in the folder that owns the operation. Paste and drop are recorded at their destination. Other-pane commands and deletes are recorded at their initiating folder. Check both replay directions and verify file contents. Test an occupied original and an occupied redo target. The whole batch should stay in place if preflight finds a collision. In a separate round, recycle a file or folder, restore it with Undo, and recycle it again with Redo.
- In Settings > Command bar, hide some primary buttons, Apply, and resize or split the window. The surviving commands should still align and overflow. Restore defaults and check the original buttons. In Settings > Keyboard shortcuts, remap Refresh to F6, leave a binding blank to disable it, and try a duplicate to confirm Apply refuses it. Verify the actual shortcuts from the active pane and the updated tooltips. Reopen the application to check persistence.
- Use View > Preview pane and View > Details pane separately and together. Select a short text file, a photo, a folder, and several items in turn. Switch rapidly between files, change view and tab, and select a search result. Confirm the current selection owns the displayed content and resizing leaves the file list usable. The inspector stays optional in both panes.

Transfer history lives in memory per folder and window. Undo for deletions and copy redo use exact Windows Recycle Bin entries. Items that Windows permanently deletes or cannot verify have no recoverable history. Windows may keep both if another process creates the target after preflight. The resulting path is reported. Test network and removable-drive behavior separately from local files. [Windows file operation flags](https://learn.microsoft.com/en-us/windows/win32/api/shobjidl_core/nf-shobjidl_core-ifileoperation-setoperationflags)

The second-computer and physical 150% DPI and 32:9 checks remain deferred.

The local Windows x64 development build of 0.6.3-dev.3 from the 21a4cc8 working tree passed all 260 core checks and native startup. A separate Shell fixture moved a folder across C: and D:, undid the move, then redid it with its child contents intact. The rendered suite passed hidden-item, search-view, and Pass4Inspector checks. Pass4Inspector exercised command visibility, shortcut remapping and duplicate rejection, text and photo preview, metadata, and independent pane toggles at 330 logical pixels. The later UI polish check stopped at the existing intermittent right-pane focus assertion.

The intermediate clean commit ce21170 reached an older This PC test that expected exactly two View entries. The corrected check keeps the two drive layout and spacing submenus and checks the two new inspector switches separately. The final clean application commit b580c2523067b622d5508ced3c829c276a2d250e passed scripts/Verify.ps1 -Launch -CloseAfterSmokeTest, all 260 core checks, the complete rendered suite including Pass4Inspector, and window persistence. [Windows foundation run](https://github.com/EtherealProject3D/Sector-System/actions/runs/48715606928)

On the same clean commit, scripts/Pack-WindowsRelease.ps1 -Smoke verified the 522-file x64 ZIP and opened and closed the automatically extracted application at both a normal path and a 240-character executable path. The local ZIP SHA-256 is 98e77af069685500482c732eaeed7897375f69dae685b06bf649c5d402261751. Explorer Extract All and independent hardware acceptance stay in the release test queue.

## Windows installer — 0.6.4-dev.1

The clean Windows x64 application at c34f85d75e6f7dc801ed2536dc6c1c96bc6903bb was built with the existing portable packager. Both automated ZIP launches passed, including the 240-character path. Pack-WindowsInstaller.ps1 read that ZIP and its checksum and compared all 522 files in the administratively extracted MSI against the ZIP. [Windows foundation run](https://github.com/EtherealProject3D/Sector-System/actions/runs/48718559071) [Windows packaging run](https://github.com/EtherealProject3D/Sector-System/actions/runs/48718559178)

The native lifecycle used a disposable MSI family and the accepted 0.6.3-dev.3 portable payload as an older installer fixture. It installed the older package, rendered the installed application using seeded settings, verified the Start menu shortcut, upgraded to 0.6.4-dev.1, confirmed registration of the new product and removal of the old product, rejected the older MSI, and rendered the upgraded executable. A second round installed 0.6.4-dev.1 fresh. Both uninstall checks removed the installed files, registration and shortcut. Upgrade, fresh installation and uninstall preserved the seeded settings byte-for-byte between launches, and Compact/Standard/Comfortable preferences continue to use the same settings format. The existing profile settings hash was unchanged through the lifecycle.

The verified local MSI SHA-256 is 24474bd6d041cedeb3bcb88cae66f7cc2fbac196ede28ba7b60378150d397f96. The corresponding ZIP SHA-256 is df3fa725dfdfadf8a7fc2792b950aafbb4400a50e3a3d7665ee6652eb3321794. Interactive acceptance on a clean second Windows machine and fresh-download installer acceptance remain queued for SD-022. [Installer packaging procedure](RELEASE_PACKAGING.md#windows-installer-candidate)

## Update Manager — 0.6.4-dev.2

Clean Windows x64 application commit 1dbb64de2279d6fdae40e8cdb35f27edd86fc7b0 passed scripts/Verify.ps1 and all 267 core checks. The new checks cover GitHub asset selection, no automatic downgrade, tag resolution, the GitHub CDN redirect, SHA-256 mismatch, offsite redirects, and ZIP paths outside staging. A live run of the same client reported v0.5.8 as the current stable release and offered its ZIP when queried from v0.5.7. [Windows foundation run](https://github.com/EtherealProject3D/Sector-System/actions/runs/48720880827)

The matching x64 MSI and ZIP contained the same 523 files. Both normal and 240-character ZIP startup passed. Pack-WindowsInstaller.ps1 with the accepted 0.6.4-dev.1 ZIP as -PreviousZipPath exercised the installed upgrade and rollback transaction and the detached portable helper with actual application packages. Windows registered the newer MSI and restored the earlier MSI on rollback. The portable helper switched to the newer extracted copy and back with the original folder and a user fixture file intact. Both versions rendered after switching. Fixture preferences survived launch, upgrade and rollback, and the existing profile settings checksum was unchanged. Fresh install, downgrade rejection and uninstall also passed. [Windows packaging run](https://github.com/EtherealProject3D/Sector-System/actions/runs/48720880794)

Live application of a newer published release awaits an eligible paired ZIP and MSI release. Both local lifecycle tests used disposable package identities or directories. Second-machine clean-install acceptance and signing remain in the Pass 5 queue.

## Published Windows test prereleases — 0.6.4-dev.3 and 0.6.4-dev.4

The unsigned baseline v0.6.4-dev.3 points to 850dfd2 and the update target v0.6.4-dev.4 points to 7d72e1e. The stable feed still points to v0.5.8. Both prereleases have the Windows x64 MSI, portable ZIP, and SHA-256 sidecars. The published ZIP and MSI payloads match. [Baseline release](https://github.com/EtherealProject3D/Sector-System/releases/tag/v0.6.4-dev.3) [Target release](https://github.com/EtherealProject3D/Sector-System/releases/tag/v0.6.4-dev.4) [Hosted ZIP staging](https://github.com/EtherealProject3D/Sector-System/actions/runs/48723332881) [Fresh public download verification](https://github.com/EtherealProject3D/Sector-System/actions/runs/48723923010)

The exact dev.3 build passed 269 core checks. The local packages both launched from normal and 240-character paths. Fresh installation, dev.3 to dev.4 update, rollback to dev.3, seeded settings preservation, and uninstall passed with isolated MSI and portable fixtures. The actual public GitHub API returned dev.4's verified MSI and ZIP with the matching dev.3 recovery assets and exact tag commits. The default stable-channel check ignored both test prereleases. [Windows foundation run](https://github.com/EtherealProject3D/Sector-System/actions/runs/48722057104) [Windows packaging run](https://github.com/EtherealProject3D/Sector-System/actions/runs/48722057082)

On the other Windows 11 x64 computer, install the dev.3 MSI or use Explorer Extract All on the dev.3 ZIP. Set a recognizable preference. In Settings > About Sector, enable Include test prereleases and check for updates. Apply dev.4 and check the version and preference. Choose Roll back and restart and confirm dev.3 and the same preference. Repeat with the other package format.

On December 11, 2026, the user confirmed both the MSI and ZIP on the second computer updated to dev.4, rolled back to dev.3, and preserved settings. MSI uninstall passed in the local lifecycle fixture. Second-computer uninstall has no recorded result. Signing remains deferred.

## Update download progress — 0.6.4-dev.5

The clean x64 build at 9f5a261 passed scripts/Verify.ps1 and all 270 core checks, including the download byte count and transition to verification. The preceding progress commit 0d7bf28 also passed the rendered Windows smoke, including Settings and About Sector. [Windows CI](https://github.com/EtherealProject3D/Sector-System/actions/runs/48725995318)

In About Sector, a portable update shows bytes and percentage for its ZIP. An installed update shows a separate transfer for the recovery MSI when needed, followed by the update MSI. The bar switches to an indeterminate verification state when a transfer finishes. Dev.3 and dev.4 remain the published pair for second-machine acceptance.

On December 11, the clean dev.5 commit 9f5a261 passed a full local scripts/Verify.ps1 -Launch -CloseAfterSmokeTest retry and GitHub Actions attempt 2. Both ran all 270 core checks and passed the background-tab result highlight. One local attempt stopped earlier at the intermittent right-pane focus assertion. [Successful dev.5 rerun](https://github.com/EtherealProject3D/Sector-System/actions/runs/48725995318/attempts/2)

The clean dev.5 test commit 79fea09 passed all 270 core checks. In a targeted Windows run from that commit with only the unrelated UI polish block omitted in a temporary checkout, About Sector displayed determinate recovery progress at 42%, reset to 0% for the update, and showed indeterminate verification after transfer. The background-tab result highlight also passed. Unfiltered local retries of that test commit stopped at the right-pane focus assertion before the targeted checks. [Progress regression CI](https://github.com/EtherealProject3D/Sector-System/actions/runs/48898745614)

## Windows file-manager feasibility — 0.6.5-dev.1

Reviewed the documented Windows 11 defaults platform, association types, Shell shortcut menus, and Explorer folder-opening API. A read-only x64 Registry64 probe checked the Directory, Folder, and Drive Shell classes, whether Sector was registered in Default Apps, and whether the stock Explorer executable was present. All keys used read-only OpenSubKey access. The investigation performed no Shell registration, default selection or Explorer restore operation. [Decision and sources](DECISIONS.md#2026-12-11--windows-file-manager-defaults)

Clean x64 source at 8df47e1210013130144a4fb8acb746440317fea8 reported 0.6.5-dev.1. scripts/Verify.ps1 passed all 270 core checks. scripts/Measure-Performance.ps1 -StartupOnly -Trials 1 confirmed rendered startup with an isolated settings fixture. [Windows CI](https://github.com/EtherealProject3D/Sector-System/actions/runs/48901165702)

## Explorer folder commands — 0.6.5-dev.2

- Clean Windows x64 build at dfcb04d identified itself as 0.6.5-dev.2 and passed **280 core checks**. The app launched. The local full rendered smoke stopped at the previously observed right-pane focus assertion. Windows CI on the same commit passed all 280 core checks, native launch, full rendered smoke, and window persistence. [Windows CI](https://github.com/EtherealProject3D/Sector-System/actions/runs/48902487625)
- The Windows packaging run built and launched the portable x64 ZIP and built the MSI from the verified ZIP payload. Both are GitHub Actions artifacts. [Windows packaging run](https://github.com/EtherealProject3D/Sector-System/actions/runs/48902487704)
- A disposable registry fixture exercised opt-in, command quoting, rebind, removal, refusal of another owner's registration, and refusal to become an implicit or explicit folder default. The live Explorer command and Windows defaults were left untouched on the development profile.
- The built app accepted Explorer's quoted startup argument for a temporary folder with spaces and rendered that folder's saved Details view. The same native Shell implementation used by Sector's command opened a temporary folder, confirmed in the Windows desktop accessibility tree.
- Disposable Windows 11 acceptance passed for both the x64 portable ZIP and the x64 MSI from dfcb04d. Separate fresh GitHub-hosted Windows 11 ARM64 VMs (build 26200) ran the x64 app under emulation. Each run verified its package checksum and exercised the **Add Explorer command** and **Remove Explorer command** buttons through the Settings window.
- Each profile started with the command absent. The native Shell folder context-menu verb list exposed **Open in Sector** after adding it and stopped exposing it after removal. Invoking the verb from the Shell opened a folder with spaces, proven by a unique file rendered in the new Sector window. Invoking the same folder's default verb opened it in File Explorer. Effective Directory, Folder, and Drive defaults and their open/explore values matched before adding, while enabled, and after removal. [Portable ZIP run](https://github.com/EtherealProject3D/Sector-System/actions/runs/48904119632) · [MSI run](https://github.com/EtherealProject3D/Sector-System/actions/runs/48904421159)
- On the development PC, read-only snapshots of the effective folder defaults matched before and after the remote tests. The Sector opt-in verb was absent from the development user's profile at both checks.

## SD-012 native context-menu acceptance — 0.6.5-dev.2

On December 11, the local Windows 11 x64 desktop (build 26300) passed all four combinations of left or right Details pane and right-click or Shift+F10. For right-click, the full menu opened next to the pointer over one of two selected files. For Shift+F10, the pointer was parked in the opposite pane and the menu opened next to the focused row. In every combination, Escape dismissed the menu and kept both selected files selected. A second invocation used the menu's native Properties action. Windows showed two files and the unique combined sizes of the intended pairs, 12 bytes on the left and 96 bytes on the right. All four Properties checks passed.

The x64 build was based on 12296e2 with a temporary startup-only fixture hook in the isolated checkout to keep its test preferences separate from the user's settings. The native menu implementation was identical to dfcb04d. Local scripts/Verify.ps1 compiled the app and passed 280 core checks. The hosted Windows 11 jobs could not complete native input reliably, so the desktop measurements are the acceptance evidence. [Prior clean Windows CI](https://github.com/EtherealProject3D/Sector-System/actions/runs/48902487625)

## 0.6.5 Windows x64 candidate acceptance

PR #8 integrated Pass 6 into dev at cb3f001e91f5ba0277ddf8235395e993bbcdbe24. The clean 0.6.5 build passed 280 core checks, native launch, the rendered suite and window persistence. The packaging job built the matching x64 ZIP and MSI from that exact source. [Integration PR](https://github.com/EtherealProject3D/Sector-System/pull/8) · [Windows CI](https://github.com/EtherealProject3D/Sector-System/actions/runs/48910953375) · [Candidate artifacts](https://github.com/EtherealProject3D/Sector-System/actions/runs/48910953306#artifacts)

The local release packages below were built from the same clean source and tested on native Windows 11 x64 26H2 build 26300.10251. Their SHA-256 values refer to the local copies in the shared workspace under Sector test builds/0.6.5-cb3f001.

| Local package | SHA-256 |
| --- | --- |
| SectorSystem-v0.6.5-win-x64.zip | 03529a8586f4c4ba5614680bcd7ed81dde00040dcb2aac1288eeb0d1c0eb5c64 |
| SectorSystem-v0.6.5-win-x64.msi | 0d71440171aade5d66f6a8a16740e7c6d0c561b4a2e45a9ba1c1996151176d40 |

- Verified archive headers, CRCs and all 523 payload files. The ZIP launched and closed at normal and exactly 240-character executable paths. Windows File Explorer showed the expected contents and its **Extract All** wizard produced byte-identical files. The Explorer-extracted executable identified itself as 0.6.5 at the expected commit and passed the 5,000- and 20,000-item List and Medium Icons checks, including large-list interactions.
- The MSI administrative image matched the ZIP payload. With the verified 0.6.4-dev.4 ZIP as the baseline, the isolated tests passed installed startup, fresh install, upgrade, downgrade rejection, uninstall, installed and portable Update Manager upgrade and rollback, and settings preservation.
- The user subsequently reported both packages passed on the second Windows 11 computer and approved promotion. See the published release record below for the exact public hashes and post-release verification. Signing and the physical 150% DPI and 32:9 checks remain deferred.

## 0.6.5 published Windows x64 release

The user reported that the ZIP and MSI from the linked GitHub Actions candidate both passed on the second computer and approved publication. Main was promoted in PR #10 at 8d5947c. The v0.6.5 tag points to the application commit cb3f001e91f5ba0277ddf8235395e993bbcdbe24, which is in main history. The latest stable GitHub release is public and contains both accepted packages and their checksum files. [Promotion PR](https://github.com/EtherealProject3D/Sector-System/pull/10) · [Stable release](https://github.com/EtherealProject3D/Sector-System/releases/tag/v0.6.5) · [Accepted Actions source](https://github.com/EtherealProject3D/Sector-System/actions/runs/48910953306#artifacts)

| Published package | SHA-256 |
| --- | --- |
| SectorSystem-v0.6.5-win-x64.zip | d975806afa00a5add6198232c73c2df5fa19a6f7fbd1d0f654a966f82a63e960 |
| SectorSystem-v0.6.5-win-x64.msi | fc14a32173c145552d03703e1900e91631a764fa20eca9a1af066fb904e4bcf8 |

Fresh public downloads matched these hashes and both published checksum files. The portable app and installed MSI rendered on a disposable Windows 11 VM. The hosted Explorer wizard did not expose its destination control in time, so scripted extraction was used for that launch check. [Public download verification](https://github.com/EtherealProject3D/Sector-System/actions/runs/48913713854) The hashes in the preceding candidate section refer to the separately built local verification copies. Live checks using Sector's own UpdateFeed selected v0.6.5 from 0.6.4-dev.4 for both ZIP and MSI and resolved the stable release to the exact application commit. Signing and the physical 150% DPI and 32:9 ultrawide checks remain deferred.

## 0.6.6-dev.1 — Update timeout and Properties investigation

On December 11, the installed 0.6.4-dev.3 update staging folder was created at 18:18:33 Pacific and its partial data was removed about 300 seconds later. The five-minute cap included both the recovery installer and update. 0.6.6-dev.1 removes that cap and fails only when a body read is inactive for 90 seconds, while distinguishing a stalled transfer, a timed-out GitHub request, and cancellation when the Settings window closes. Local Windows x64 compilation and 283 core checks passed, including a progressing stream longer than one inactivity window, a stalled transfer, intentional cancellation, verified downloads, and partial-file cleanup.

The user reports right-click Properties crashes across file types on 0.6.4 development and 0.6.5 on two computers. Windows events from the installed development build report 0xC000027B in Microsoft.UI.Xaml.dll, with no recorded link to a particular file or command. A Windows 11 x64 run of the v0.6.5 source at cb3f001 passed single-file TXT, PNG, and ZIP Properties in both Details panes with preview and metadata enabled. The test-only startup hook separates desktop test settings from the user's settings. Twelve mixed-pair Properties opens in Details and Medium Icons also passed on this fixture. The two installed dev.3 dumps both show TrackPopupMenuEx entered from Items_ContextRequested, with stowed HRESULTs 0x8000FFFF and 0x80040111. The candidate opens the native popup on a later WinUI dispatcher turn, preserving targeting and coordinates captured in the input event. The local fixture did not reproduce the reported failure before the change. The candidate source at 222a7aa passed 283 core checks, all 18 single and mixed-selection Properties checks across both panes, and the four right-click or Shift+F10 placement, Escape and two-file targeting checks on native Windows 11 x64. The temporary build only redirected startup preferences. The release metadata request also has a separate short deadline for its JSON response. Confirmation on the affected computers is still pending. [WinUI guidance on deferring calls that can re-enter XAML](https://github.com/microsoft/microsoft-ui-xaml/issues/6754)

The exact clean x64 source f049c59 passed 283 core checks, full native launch and desktop smoke on Windows CI, including the Settings and About progress UI. Local full smoke reached native launch and the targeted validations, with separate intermittent pane-focus and background-tab highlight checks failing on two local runs. The clean GitHub packaging workflow built the matching ZIP and MSI from f049c59. Use the portable ZIP to retest right-click Properties without replacing the installed MSI. [Windows CI](https://github.com/EtherealProject3D/Sector-System/actions/runs/48921505086) · [Candidate artifacts](https://github.com/EtherealProject3D/Sector-System/actions/runs/48921537744#artifacts)

## 0.6.6 published Windows x64 release

Windows CI passed 283 core checks and the full desktop smoke suite on the clean stable package source c6edc89fe8a772dbc5e640420452b1e345fe0808. PR #14 promoted the same application and build inputs to main at 603d5d9. The v0.6.6 tag resolves to the exact packaged commit. Isolated Windows x64 testing passed native Explorer extraction and launch, normal and 240-character portable launch, installed and portable update and rollback from 0.6.5, and settings preservation. [Windows CI](https://github.com/EtherealProject3D/Sector-System/actions/runs/48923650292) · [Main promotion](https://github.com/EtherealProject3D/Sector-System/pull/14)

| Public package | SHA-256 |
| --- | --- |
| SectorSystem-v0.6.6-win-x64.zip | bbe48c9a3bff8a60ca8d1ca1d68687b8d34485c7686bd1fdc9a38aa67a9c5d32 |
| SectorSystem-v0.6.6-win-x64.msi | 6ccd5ad92ccb4161400b18516d55c61f99344a359e480b0634790f276c5aedcf |

The latest stable [v0.6.6 release](https://github.com/EtherealProject3D/Sector-System/releases/tag/v0.6.6) includes both checksum sidecars. Fresh public downloads matched the verified hashes and both versions rendered. Sector’s live update checks from 0.6.5 selected the correct ZIP or MSI and resolved both the new release and the previous recovery build. The user confirmed that the progress bar worked in the installed 0.6.5 app and that its five-minute total timeout still canceled the transfer. The installed copy was then upgraded manually with the checksum-verified local MSI built from the same stable commit. Windows Installer returned 0, the installed executable reported 0.6.6 at c6edc89, and the post-install launch check passed. The settings file, separate dev executable, and desktop shortcut had identical checksums before and after setup. Signing, 150% DPI, and 32:9 ultrawide testing remain deferred. [Publication and public smoke](https://github.com/EtherealProject3D/Sector-System/actions/runs/48924446819)

## v0.6.6 local download beyond five minutes

The clean v0.6.6 updater at c6edc89 prepared a 100,125,936-byte ZIP over a throttled local HTTP connection using a temporary portable copy. The server delivered a chunk every five seconds. At 300.6 seconds, the updater was still receiving data and reported 91,154,672 bytes received (91%). It completed the transfer, verified SHA-256, and staged the package in 326.2 seconds (5:26.2).

The test stopped after preparation, before starting the updater helper or installer. The installed executable, production settings file, separate portable dev executable, and desktop shortcut all matched their original checksums. This was a controlled local transfer using the clean release updater and a verified local v0.6.6 archive.

## 0.6.7-dev.2 search and native menu stabilization

On December 13, 2026, the clean Windows x64 build d495bdbe2047d0ca6b54652b81949466748e7f16 passed scripts/Verify.ps1 locally with all 283 core checks. GitHub ran the same checks plus launch, rendered UI tests and window persistence. The rendered checks include multi-selection across search layouts, storage item paths and left/right result reveals. ZIP and MSI CI passed. The local Pack-WindowsRelease.ps1 -Smoke run verified all 523 files, extracted startup and the 240-character executable path. [Windows CI](https://github.com/EtherealProject3D/Sector-System/actions/runs/49223567522) · [Windows packages](https://github.com/EtherealProject3D/Sector-System/actions/runs/49223567729)

- Windows desktop input automation selected two non-adjacent search results with Ctrl, then three with Shift, Ctrl+A and a selection rectangle. The selected totals were 10 and 14 bytes. The three files came from two folders.
- Ctrl-drag copied three matches from left to right, two from right to left and two to a separate File Explorer window. The first three copies and the two Explorer copies matched the original SHA-256 values. The reverse copy had the expected filenames and lengths.
- Open file location from either side opened the corresponding folder and selected the requested file in a new tab. The other pane retained its location. Two files with matching names on opposite sides confirmed the right highlight was on the intended side.
- Native 7-Zip 25.01 Add to archive created valid single-file, two-file and folder ZIPs in the development build, and canceling a two-file dialog left Sector responsive. The packaged executable also created a valid folder archive. Native Properties reported two files, Escape kept both rows selected, and Shift+F10 exposed the native menu.
- Stable 0.6.6 also completed single- and two-file archive creation and canceled a folder archive without a crash. Two earlier crash dumps had the 7-Zip module loaded. The three recent application errors reported Microsoft.UI.Windowing.dll with 0xE0464645. The cause is unconfirmed. The candidate removes the menu message hook before invoking a command. Retest the original Add to archive workload before closing the report.

## 0.6.7-dev.3 Windows context menus

On December 13, 2026 the clean Windows x64 application at c4241eee0e24c3adda54607840f7870264c3fe82 passed [Windows CI](https://github.com/EtherealProject3D/Sector-System/actions/runs/49228916824) including the rendered tests and window persistence. [Packaging CI](https://github.com/EtherealProject3D/Sector-System/actions/runs/49228916797) built and checked the ZIP and MSI. The new checks cover cross-folder and background Shell menu creation, pane layout and sort controls, and multi-selection targeting across search layouts.

- Local scripts/Verify.ps1 -Launch -CloseAfterSmokeTest built the clean x64 version and passed all 284 core checks. The linked worktree needed SourceRevisionId set from git rev-parse HEAD. The first trial build had been marked unversioned. In the clean build, the local UI run and an isolated repeat passed hidden items, search and inspector, then stopped at the previously observed right-sidebar focus assertion in VerifyPaneChromeAsync. Recheck keyboard routing locally before integration. CI passed the same test.
- Local scripts/Pack-WindowsRelease.ps1 -Smoke verified all 523 ZIP entries, extraction and startup at normal and 240-character paths. The local development ZIP SHA-256 is 3ce9ca3518c882d3b57da8a7f36958aaaab8036128a2a5a87f7ef7aa0d77a73f. No public release or installer change was requested.
- On Windows 11 build 26300 the extracted executable showed the dark native folder menu in the right pane. Escape kept its selection. Shift+F10 on the second left-pane search match opened the dark menu beside that row with Open file location. Escape preserved the query and selection. Right-click on a selected match kept all three results across two directories. Properties displayed three files, various folders and 22 bytes. Right-click on empty space in the other pane exposed View, Sort by, Refresh, Paste, New folder, Terminal, installed extensions, New and Properties. New > Text Document created a file in the correct folder and refreshed the listing. Restored the single-pane preference and closed the test windows.
- Before the merged Properties fix, the local trial showed a dark file menu and the pane New folder dialog. 7-Zip Add to archive from three search results created a ZIP containing all three filenames and 22 bytes. The archive passed 7z t. The original crash workload still needs user confirmation. The desktop's default cross-folder Properties command returned without a visible dialog. The final build uses a merged Windows property sheet for this selection.
- A standalone STA probe measured native command construction and cleanup, excluding visual animation. Initial dev.2 TXT creation took 485 ms with repeats around 56 ms. Binding took about 25 ms of a subsequent 413 ms first query. In an alternating comparison with and without asynchronous state evaluation, first TXT opens took 377–391 ms with the flag and 376–561 ms without it. Repeat medians were 57–60 ms and 58–70 ms respectively. Folder repeat times were about 50 ms in both cases. The popup animation was removed. No consistent reduction in Shell construction time was established. Profile slow installed handlers separately without modifying registrations.
- Still open are light and high-contrast transitions, other Windows builds, physical 150% DPI and 32:9 checks. Signing remains deferred.

## 0.6.7-dev.4 folder double-click

On December 19, 2026, the clean Windows x64 application e09c078e1ab6e8f3fcc1be52e9b138bf4b989bae passed scripts/Verify.ps1 -Launch -CloseAfterSmokeTest locally and in [Windows CI](https://github.com/EtherealProject3D/Sector-System/actions/runs/50547883116). The linked worktree supplied SourceRevisionId from git rev-parse HEAD. All 292 checks, launch, rendered tests and window persistence passed, including the previously intermittent pane focus check. Eight new checks in an isolated registry fixture cover read-only status, rollback, refusal of nonstandard defaults and foreign commands, distinguishing copies, separate context menu registration and preserving subsequent changes.

- scripts/Pack-WindowsRelease.ps1 -Smoke verified the local ZIP, all 523 files, and startup and clean exit at normal and 240-character executable paths. The local ZIP SHA-256 was ae0e6741acf2fa90e46657ab220f67204cad6b549e6777ac5258bc5b42221452. GitHub also [verified the portable build and compared the MSI](https://github.com/EtherealProject3D/Sector-System/actions/runs/50547883142/job/155970111204).
- Rechecked the ZIP payload against the separate versioned dev folder. Launched through the updated Sector System Dev shortcut, opened Settings > File operations, and confirmed the off status, enabled opt-in button and disabled restore button. Opening the page left the per-user and effective Directory, Folder and Drive defaults unchanged. No Sector folder override was present. The stable executable remained at 0.6.6. The earlier dev.3 build and a backup of its shortcut remain available.
- The [disposable Windows 11 acceptance job](https://github.com/EtherealProject3D/Sector-System/actions/runs/50547883142/job/155971410635) used the verified x64 CI archive. Opening File operations left defaults unchanged. After explicit opt-in, Explorer item activation opened a second Sector window with the file unique to the selected folder. Restore File Explorer recovered the original per-user and effective values. Shell default activation and a second Explorer item invocation opened the folder in File Explorer.
- The hosted check uses UI Automation to activate an Explorer folder. The user subsequently confirmed desktop folder double-click opened Sector and Restore File Explorer worked. No new personal test profile was created.

## 0.6.7-dev.5 first right-click

The Windows x64 build at 80dffda12ab46a64e15e4448dbe149ae5bb04997 passed scripts/Verify.ps1 -Launch -CloseAfterSmokeTest on December 19, 2026. SourceRevisionId came from git rev-parse HEAD in the clean linked checkout. All 292 checks passed, as did launch, rendered preview, 40 navigation/recycling cycles and window persistence. scripts/Pack-WindowsRelease.ps1 -Smoke verified all 523 files, the extracted launch and exit, and the 240-character launch. [Windows foundation](https://github.com/EtherealProject3D/Sector-System/actions/runs/50561800331) and [package, installer comparison and disposable folder activation and restoration](https://github.com/EtherealProject3D/Sector-System/actions/runs/50561800324) passed on GitHub. Local archive SHA-256 was 19148f2b88613e1a2122eb87dd8486256dd06ce5084af7ab46895da04c986ae5.

The menu benchmark used the same packaged binary with preparation disabled and enabled, alternating the order. Each sample starts a fresh process with isolated settings, renders one temporary item, waits 1.5 seconds and measures from item selection through native menu construction, stopping before TrackPopupMenuEx. It repeats after 200 ms. This excludes input delivery and popup painting. Each sample checks selection and a nonempty menu. Numbers are milliseconds.

| Target | Pairs | First disabled median (range) | First prepared median (range) | Median reduction | Repeat disabled / prepared medians |
|---|---:|---:|---:|---:|---:|
| TXT file | 15 | 309.5 (289.5–625.6) | 104.4 (92.8–442.8) | 66% | 54.3 / 54.9 |
| Folder | 5 | 297.2 (282.4–314.8) | 107.9 (98.7–186.5) | 64% | 142.9 / 46.7 |

The first five file pairs varied considerably (prepared median 267.5 ms). Ten further pairs are included in the combined result above. Twelve of 15 prepared file requests finished below 113 ms. All file samples had 29 top-level entries. The unprepared first folder menu had 32 and the prepared and repeat folder menus had 36. Counts include separators and vary with extensions. No command was invoked. Two additional immediate requests reached the normal menu while preparation was pending (file 519.3 ms, folder 311.3 ms). Very early clicks can still pay the full first-use cost.

To reproduce in PowerShell 7, supply the extracted executable path in $exe. Run each target in fresh processes and inspect Warmup, FirstMenuMs, RepeatMenuMs and both command counts. Use -ImmediateMenu with -FirstMenu to omit the wait.

```powershell
$saved = $env:SECTOR_DISABLE_MENU_WARMUP
try {
    foreach ($mode in '1','0') {
        $env:SECTOR_DISABLE_MENU_WARMUP = $mode
        ./scripts/Measure-Performance.ps1 -Executable $exe -FirstMenu File -Trials 5
        ./scripts/Measure-Performance.ps1 -Executable $exe -FirstMenu Folder -Trials 5
    }
} finally { $env:SECTOR_DISABLE_MENU_WARMUP = $saved }
```

Five alternating pairs using -StartupOnly measured median process start to first usable item at 583.7 ms on dev.4 and 561.4 ms on dev.5. Ranges overlap. The background work occurs after initial navigation. These measurements do not establish lower total CPU usage.

Revalidated the versioned folder against the ZIP, backed up the dev.4 shortcut, then launched dev.5 through Sector System Dev. In the visible Assets folder, right-clicking SectorFolder.png showed the dark native menu with 7-Zip and Properties. Escape left the same PNG selected. No archive action was attempted. The per-user folder command still points to dev.4 and the stable executable remains v0.6.6.

## Dev shortcut and folder activation

On December 19, 2026, scripts/Test-DevShortcut.ps1 passed eight checks using temporary shortcuts and isolated registry keys. Coverage includes paired updates with backup, catching up an existing link, repeat deployment, rollback on a stale effective command, respecting another owner or copy, a superseding default and a restored opt-out. The Windows foundation job now runs these checks.

Revalidated all 523 local dev.5 files against the previously tested 80dffda archive and SHA-256. The user authorized moving the active folder action from dev.4. Ran scripts/Update-DevShortcut.ps1 with the dev.5 executable and the exact previous dev.4 registered executable. The already correct shortcut stayed intact. Repeating with only the dev.5 executable reported a match with no further writes. Both the user and merged commands contained the quoted dev.5 executable and existing quoted folder argument.

Launched the benchmark folder through the Windows Shell default action without specifying an executable. The resulting process ran from 0.6.7-dev.5-80dffda. Its tab and breadcrumb displayed the intended folder and its seven items, including TestFolder and hello.txt. Closed the test window. This was a default action check. The earlier physical mouse test was on dev.4. The independent right-click command remained on dev.4 and stable remained v0.6.6.

Clean tooling commit 5d8b451 kept Version.props at 0.6.7-dev.5. Two runs of scripts/Verify.ps1 -Launch -CloseAfterSmokeTest built Windows x64, passed 292 core checks and launched successfully. Both stopped at the previously intermittent right-pane accent and keyboard focus assertion in VerifyPaneChromeAsync. A direct rendered preview on the unchanged deployed 80dffda binary also stopped there. No app source, core suite or preview harness changed between these commits. This remains a separate UI issue to investigate. The folder activation check itself passed. [Windows CI](https://github.com/EtherealProject3D/Sector-System/actions/runs/50562906223) passed both the full build and rendered checks and the separate eight deployment checks on the same commit.

## Open in Sector dev shortcut migration

On December 19, 2026, scripts/Test-DevShortcut.ps1 passed all 18 isolated checks at tooling revision 87f037a. These cover separate opt-ins, a context-only migration, both commands moving together, rollback of the shortcut and all three registry values, repeated deployment, and respecting disabled, foreign, delegated or inconsistent registrations.

Reverified all 523 files in the existing dev.5 folder against the 80dffda ZIP and SHA-256. Ran scripts/Update-DevShortcut.ps1 with the verified dev.5 executable and -PreviousContextExecutable set to the exact dev.4 executable. Only ContextCommandUpdated was true. Repeating with just -Executable reported both commands matched and neither was rewritten. The desktop shortcut and folder default remained on dev.5.

Invoked the registered EtherealProject3D.SectorSystem.OpenFolder verb explicitly via the Windows Shell on the benchmark folder. The dev.5 process displayed the intended tab and breadcrumb, seven items, and the expected files. This checked the actual verb without a physical mouse click. Settings > File operations reported “This copy is registered” and confirmed this copy opens folders. Canceled Settings and closed only the test window. Both user and merged launch commands and SectorSystem.Executable pointed to dev.5 afterward. Stable stayed v0.6.6.

Clean scripts/Verify.ps1 -Launch -CloseAfterSmokeTest at 87f037a built Windows x64 0.6.7-dev.5, passed all 292 core checks and launched. Local rendered smoke stopped at the known right-pane accent and keyboard focus assertion in VerifyPaneChromeAsync after the right sidebar focus request (MainWindow.xaml.cs line 445). The app source, core suite and smoke harness match 80dffda. Track this separately from the successful live context command check. [Windows CI](https://github.com/EtherealProject3D/Sector-System/actions/runs/50565523221) passed the full 292-check suite, rendered smoke, persistence and all 18 deployment checks on the same commit.

## 0.6.7-dev.6 dual-pane focus verification

On December 19, 2026, the standalone dev.5 packaged and Debug previews passed, including a run with a second Sector window. The clean bf68608 scripts/Verify.ps1 -Launch -CloseAfterSmokeTest run reproduced the right-pane failure at the first sidebar assertion after 292 passing checks.

Temporary event tracing showed keyboard focus already on the right sidebar's ListViewItem while the left pane still owned commands, accent and status. In one unforced run the old check executed 132 ms after the request and the routed GotFocus arrived at 137 ms. With 140 ms of work queued on the UI thread it checked at 146 ms and the event arrived at 284 ms. In both cases the right pane became active as the event reached its parent. The first trace attempt used unavailable WinUI event identifiers and was corrected to use routed event subscriptions.

Waiting at the target list still failed under load. The revised check observes the matching event at the window root, after pane handlers. It requires actual keyboard focus on the target or a descendant and retains the independent pane, marker, accent color, status and command checks. A rejected focus request, missing event after three seconds or lost focus fails the test. This change affects verification only.

- A temporary negative control disabled the right sidebar handler. The check correctly rejected the left command owner, collapsed right marker and wrong status.
- An early stress run passed focus and then stopped on the separate duplicate-tab state check. A subsequent full stress run passed four pane cycles with delays before both right-side requests per cycle. Temporary tracing, blocked UI work and negative controls were removed before commit.
- Clean Windows x64 application 35d8f6ef2dd11e8bd9433eef7b56ba64a7172ac2 passed scripts/Verify.ps1 -Launch -CloseAfterSmokeTest locally, including 292 core checks, both pane widths, the duplicate-tab check, rendered smoke and window persistence. Three fresh runs of the packaged development copy also passed all rendered checks, including duplicate-tab state.
- scripts/Pack-WindowsRelease.ps1 -Smoke verified all 523 files and normal and 240-character executable startup. Local ZIP SHA-256 was 84069e88f94e0b546362da56c6a16ac1f3c3407a352c5c436eb3411d6bd10741. [Windows foundation](https://github.com/EtherealProject3D/Sector-System/actions/runs/50587863134) passed the full suite and 18 deployment checks. [Windows packaging](https://github.com/EtherealProject3D/Sector-System/actions/runs/50587863129) passed ZIP validation, installer comparison and disposable folder activation and restoration.
- Revalidated the local dev.6 payload, backed up the dev.5 shortcut and ran scripts/Update-DevShortcut.ps1. Both previously enabled Explorer commands followed the shortcut. A second run reported both matches and zero changes. Windows Shell default activation and the explicit Open in Sector verb opened two different requested test folders in dev.6. Confirmed the rendered tabs, files and Settings > File operations statuses, then canceled Settings and closed only the test windows.

## 0.6.7-dev.7 visible first menu

December 23, 2026. Clean x64 application e07f15880abd53093135d4b5ec66dbdbcf149a6a on feature/sector-067-stabilization. The user confirmed the 7-Zip crash was fixed on dev.6 but still noticed the first right-click delay.

### Desktop comparison

Each cell lists the first visible menu time in milliseconds across three fresh processes, followed by the median. Each process received one first right-click, either on the same 26-byte local TXT file or on the same empty local folder. We allowed several seconds for navigation and background preparation. Explorer already used the full classic menu on this PC. Both Sector builds came from the versioned x64 packages. No reboot or cache purge between samples.

| First target | Windows File Explorer | dev.6 (35d8f6e) | dev.7 (e07f158) |
| --- | --- | --- | --- |
| TXT | 719, 719, 657 → **719** | 500, 500, 515 → **500** | 172, 157, 172 → **172** |
| Folder | 344, 297, 266 → **297** | 437, 437, 468 → **437** | 312, 281, 297 → **297** |

Timing started at the Windows last-input timestamp for a desktop right-click. A temporary local observer checked for a same-process #32768 popup near the pointer every 4 ms. Starting when it appeared, it sampled a 168 × 154 area at offset (17, 27) inside the popup in memory every ~6 ms plus capture time. It reported the first frame matching at least 65% of the settled menu's strong edges. This includes rendering. Allow roughly one or two frames of uncertainty. The sample is small and specific to the machine, extensions and targets. One repeat TXT click took 125 ms on dev.6 and 109 ms on dev.7.

Temporary tracing put about 460 ms of a slow TXT open in QueryContextMenu. The folder-only preparation left file handlers cold. Dev.7 queries the bundled SectorFolder.png after Assets on the existing delayed worker. Two traces saw about 670–710 ms of extra background work. Real requests proceed independently and build fresh menus. No menu cache or changes to Shell registrations are required for the speedup.

- Five alternating Measure-Performance.ps1 -StartupOnly trials per package gave median startup readiness of 700 ms on dev.6 and 691 ms on dev.7. This small sample does not establish a startup speedup.
- Measure-Performance.ps1 -FirstMenu File -ImmediateMenu -Trials 3 reported Pending with 712, 333 and 333 ms to prepare the menu. These are internal preparation times. Very early clicks, theme changes and other extensions can still incur a delay.
- The packaged window showed “Settings · Sector System”. Previewing Light made the actual TXT popup light. Cancel restored a dark popup on the same file. The first popup after each change took 484 and 500 ms respectively, then a repeat took 140 ms. No system theme changes on the local PC.

### Build and regression checks

- scripts/Verify.ps1 -Launch -CloseAfterSmokeTest passed all 292 core checks, rendered navigation, search, both panes, title bar, Settings and window persistence. A separate run of the packaged preview suite also passed. The duplicate-tab check awaits all five opens before validating state. The Settings test checks title, light/dark/light transitions and simulated high-contrast fallback.
- scripts/Pack-WindowsRelease.ps1 -Smoke verified all 523 payload files plus normal and 240-character executable startup. Local ZIP SHA-256 was 25ff69a20b949b6ee6c372b0173fc99ea818b50b46fc61c6e4bf9e5cfc94a2b3. This is a development package. Explorer Extract All and fresh public download acceptance remain release steps.
- [Windows foundation](https://github.com/EtherealProject3D/Sector-System/actions/runs/51493795856) passed on e07f158. The [first packaging run](https://github.com/EtherealProject3D/Sector-System/actions/runs/51493795898) passed packaging and folder activation. The disposable Windows 11 runner saw ForceLight then Default under high contrast, but the PowerShell test host exited during restoration. Test-only commit 8c993e6 removes scheme pointer reuse and release from the runner. The local guard rejected execution outside the disposable job.
- [Windows foundation](https://github.com/EtherealProject3D/Sector-System/actions/runs/51494922060) and [packaging and Windows 11 acceptance](https://github.com/EtherealProject3D/Sector-System/actions/runs/51494922172) passed at 8c993e6 with unchanged application sources. The runner verified the ZIP, MSI payload comparison, folder activation and restoration. The three fresh app probes reported ForceLight → Default under high contrast → ForceLight after restoration.
- Rechecked the package hash and versioned dev directory against all 523 files. scripts/Update-DevShortcut.ps1 backed up the dev.6 shortcut and updated both previously enabled commands. A second run reported both commands matched and neither changed. Shell default activation and the explicit Open in Sector verb opened different requested test folders in dev.7. Verified tab names, files and both enabled statuses in Settings, canceled Settings and closed the two test windows. Launching Sector System Dev through the shortcut itself rendered This PC in dev.7. The separate MSI reported 0.6.7006 and its executable 0.6.7-dev.6. That installation was untouched.

## 0.6.7-dev.8 first right-click after startup

December 24, 2026. Application 342dcc34a11b0c140d2efc256fe57045281084c0 on feature/sector-067-stabilization. The user reported dev.7 improved the delay, with remaining lag after launch and on the first click for different file types.

### Approach

Dev.7 began after navigation plus 250 ms. Its first query was a folder. In 12 exploratory immediate requests that worker was still pending every time. The first dev.8 prototype started a dedicated Shell STA after runtime setup, queried the installed executable, the bundled image and then the Assets folder. The second tried the image then folder alone. Both improved early requests. The first prototype reached the shared file handlers earlier in the typical trace and produced lower immediate PNG and EXE times here, so dev.8 uses that order. Prototype timings were exploratory, on different launches under varying load. Timing instrumentation was removed. There is no scan of personal files and no retained menu. A click or shutdown cancels subsequent probes. An extension already running can finish independently.

### How to repeat

Run scripts/Measure-Performance.ps1 with -Executable pointing to a verified local SectorSystem.exe, -FirstMenu File -MenuFileType txt -ImmediateMenu -Trials 3. Repeat with pdf, zip, png and exe. For a directory use -FirstMenu Folder and omit -MenuFileType. Omitting -ImmediateMenu adds 1.5 seconds after rendering the test target. Each process gets temporary settings and a single disposable target. The executable fixture is only queried, never run. RequestMs reports time from process start to the request. Warmup gives the worker stage at that instant. FirstMenuMs and RepeatMenuMs stop at the native popup boundary, before Windows paints it. For a negative control set SECTOR_DISABLE_MENU_WARMUP=1 only in the test process environment.

### Immediate menu preparation in milliseconds

Three rounds per target per packaged build. Start dev.7 then dev.8 for each pair in rounds one and three, reverse the order in round two. Each cell gives all three first times and the median.

| Target | dev.7 e07f158 | dev.8 342dcc3 |
| --- | --- | --- |
| TXT | 354, 359, 356 → 356 | 121, 117, 106 → 117 |
| PDF | 346, 358, 342 → 346 | 112, 105, 121 → 112 |
| ZIP | 353, 348, 346 → 348 | 96, 100, 96 → 96 |
| PNG | 346, 359, 373 → 359 | 141, 147, 142 → 142 |
| EXE | 367, 378, 358 → 367 | 120, 136, 119 → 120 |
| Folder | 304, 306, 302 → 304 | 98, 99, 97 → 98 |

Across 18 launches per build, median first preparation fell from 353.5 ms to 114.5 ms (68%). Median repeat was 65.5 vs 64.5 ms. Median startup readiness was 611 vs 624 ms, a 13 ms increase in this sample. Dev.8 requests arrived 690–806 ms after process creation. The worker was ready in 17 trials and on Assets once. Dev.7 reported Pending in all 18. With preparation disabled, a dev.8 immediate PNG request took 370 ms and returned the same 41 entries. All paired dev.8 trials returned the same initial and repeat counts. Dev.7 returned 32 then 36 on folders, dev.8 returned 36 both times. Counts do not establish command identity.

### Time to visible menu on the desktop

For each sequence, open a fresh process at the same disposable folder. Right-click one TXT, PDF, ZIP, PNG, EXE and empty subfolder in that order, pressing Escape between menus. Each target gets its first click in that process. The TXT click is also the first menu in that process. Let the window settle before this comparison. Explorer already presents the native full menu here. All three used #32768 popups.

Use the [same local observer as dev.7](#067-dev7-visible-first-menu) to measure from Windows input to the first frame with readable menu edges. No commands invoked and no changes to file associations or Explorer menu mode. Allow one or two frames of timing uncertainty. The desktop figures include drawing and are separate from the immediate startup measurements. These are local samples with Windows and extension caches shared between runs. There were no cold boots.

Each cell gives three fresh-process timings in milliseconds and their median. Exclude the preliminary Explorer trial because two observers may have shared the pilot log. The comparison used a single observer, nine processes and 54 popups.

| Target | File Explorer | dev.7 | dev.8 |
| --- | --- | --- | --- |
| TXT first | 297, 313, 297 → 297 | 157, 141, 157 → 157 | 156, 156, 140 → 156 |
| PDF | 109, 78, 93 → 93 | 125, 109, 110 → 110 | 109, 109, 93 → 109 |
| ZIP | 110, 94, 109 → 109 | 109, 93, 109 → 109 | 94, 94, 109 → 94 |
| PNG | 203, 156, 172 → 172 | 172, 141, 156 → 156 | 156, 157, 156 → 156 |
| EXE | 94, 78, 78 → 78 | 125, 93, 109 → 109 | 93, 109, 109 → 109 |
| Folder | 187, 172, 188 → 187 | 188, 218, 219 → 218 | 188, 172, 172 → 172 |

The clearest gains over dev.7 were in early preparation and the folder result. Most settled file differences are within measurement uncertainty. TXT, PNG and folders missed the 150 ms visible target. Explorer was quicker on PDF and EXE in this sample. Other extensions, theme changes and startup load can still affect results.

### Regression and deployment evidence

- Local scripts/Verify.ps1 -Launch -CloseAfterSmokeTest reported clean x64 dev.8 at 342dcc3 and 292 passing core checks. The first desktop run stopped at the rounded-selection assertion in VerifyItemAppearanceAsync. The saved option was enabled. That assertion samples the row after 120 ms, while ItemChrome applies the radius in a deferred callback. Timing is a possibility. The root cause was not established. A full unchanged rerun passed the desktop and persistence tests. The packaged preview suite also passed including UI polish, Settings, title bar, search and navigation stress. No assertion was weakened.
- scripts/Pack-WindowsRelease.ps1 -Smoke matched all 523 files and passed normal and 240-character launch checks. Local x64 ZIP SHA-256 was 958820947b7284772bec48fed5d62f0651df0b4c0dc201bc50c8a5692f1c7234. [Windows foundation](https://github.com/EtherealProject3D/Sector-System/actions/runs/51670528513) passed core and rendered checks. [Windows packaging](https://github.com/EtherealProject3D/Sector-System/actions/runs/51670528503) passed ZIP and MSI payload comparison, disposable folder activation and restoration, and the high contrast transition ForceLight → Default → ForceLight.
- After rechecking the ZIP hash and all 523 files against the versioned dev copy, scripts/Update-DevShortcut.ps1 backed up dev.7 and updated both opted-in commands. A repeat run made zero changes with both targets matched. The shortcut rendered This PC. Default folder activation opened the package directory and Open in Sector opened its extracted Assets folder. Verified contents and both statuses in Settings, canceled and closed the three test windows. The separate MSI still reports dev.6. No public download or manual Extract All test was part of this dev deployment.

## 0.6.7-dev.9 view filters and Quick access

### Desktop checks during development

- Used an isolated 11-item folder and temporary settings. Include Images showed 2, adding Videos showed 3, switching Images to Exclude left 1 video, and clearing restored all 11. Remembered Images survived restart. Clearing removed the saved preference. Filter remained accessible in the narrow pane overflow.
- Pinned a folder by dragging to the Quick access heading, repeated it without duplication, then pinned two folders together. Dragged a pin ahead of another, restarted and confirmed the order. Unpinned a shortcut and confirmed the source remained. Used the native folder menu to pin and dragged from the left pane to the right heading. Both sidebars agreed.
- Early quick drags could complete without a routed Drop. Sector now also checks for a local mouse release on its own visible target when Windows reports no operation. This recovery only pins or reorders. An early icon test counted one retained selection twice. The fix clears stale indices and restores matching visible paths once. No diagnostic startup mode ships.
- The rendered suite checks filtered selection in Details, icons and search, removal of a hidden selection, and Windows storage data for folders and mixed files/folders. A live drag from a separate File Explorer window remains unverified. To check it, drop two disposable folders onto the heading, repeat, then try a mixed file and folder. Expect two unique pins, no additional mixed pin and unchanged source contents.

### Clean build and deployment

- scripts/Verify.ps1 -Launch -CloseAfterSmokeTest verified clean Windows x64 0.6.7-dev.9 at c1e231a744fb809c249a0d035365198fe791645d. All 313 core checks, launch, rendered previews, navigation stress and window persistence passed. The core harness still reports CA1416 warnings on Windows APIs.
- scripts/Pack-WindowsRelease.ps1 -Smoke verified 523 files and normal and 240-character launches. Local ZIP SHA-256 was 8bc8b7683dae1e419bef0250eb33acb33f97d088b232c65ec6c5163484b9e1d2. [Windows foundation](https://github.com/EtherealProject3D/Sector-System/actions/runs/51675987906) and [Windows packaging](https://github.com/EtherealProject3D/Sector-System/actions/runs/51675987910) passed, including the MSI comparison, disposable folder activation and restoration and high contrast transition.
- Verified the ZIP hash, dev extraction and product metadata. Repeated the rendered suite on the extracted copy before running scripts/Update-DevShortcut.ps1. The dev.8 shortcut was backed up. Both enabled commands matched dev.9 and a second run changed neither. Launched This PC from the shortcut, the package directory by default activation, and Assets via Open in Sector. Confirmed both registrations in Settings and canceled. Closed only the verification windows.
- In the packaged copy, an initial automated typing attempt did not populate the extension field. Selecting Include for Extensions and typing zip showed the single archive. Setting .zip via the editor also worked. Exclude showed the folder and checksum, and Clear filters restored all three. No folder preference was saved. No public download or manual Extract All test was part of this pass.

## 0.6.7-dev.10 selection and Quick access

[Architecture and performance review](PERFORMANCE.md) · [Windows CI](https://github.com/EtherealProject3D/Sector-System/actions/runs/51682227126)

### Comparison

The user saw slow highlighting and roughly one second for repeated folder menus on dev.9, even in a fresh window. The full slowdown did not reproduce here. Timing layers are distinct. Do not subtract one test's result from another.

- Use scripts/Measure-Performance.ps1 -Executable <exe> -Interactions -Trials 2. An isolated 1,000-folder listing uses the last two visible rows in Details. Each of 24 samples selects the penultimate folder by index, waits for the next composition callback, then prepares the menu on the last folder. Next-frame includes the selection work and ends before display presentation. No menu commands run.
- For dev.8 and dev.9, extracted the original sources with git archive and added the same benchmark entry point and timing method. The original item membership test was wrapped unchanged. Timings are local x64 Release runs. Baselines for the other tests used the existing clean versioned binaries. A first attempt to scroll before layout failed to realize the target rows. All reported runs waited for layout and validated both rows.
- Run -FirstMenu Folder -Trials 6 separately. Each process warms up for 1.5 seconds and prepares the same menu twice without displaying it. Dev.8 and dev.9 alternated in blocks of three in ABBA order. Dev.10 followed separately. Visible menus used a fresh normal process with four sibling folders, one right-click per folder and Escape between them. See the [desktop timing method](#067-dev7-visible-first-menu). These are local samples and shared Windows caches may affect the first menu.

| Measurement in ms | dev.8 342dcc3 | dev.9 c1e231a | dev.10 4437f25 |
| --- | ---: | ---: | ---: |
| Selection median / p95 | 2.04 / 3.41 | 1.98 / 3.16 | 0.48 / 1.70 |
| Next composition callback median / p95 | 3.64 / 7.98 | 3.44 / 8.43 | 1.80 / 6.22 |
| Changed-folder menu readiness median / p95 | 46.42 / 86.74 | 45.94 / 123.73 | 47.98 / 135.24 |
| Same-folder repeat readiness median | 56.42 | 58.65 | 60.23 |
| First visible menu | 422 | 391 | 140 |
| Next three visible menus | 109, 94, 94 | 110, 94, 94 | 94, 94, 94 |

Median selection work fell by 76% versus dev.9. Changed-target menu preparation was slightly slower in this sample, with a higher p95. None of these runs reproduced the reported one-second repeat delay. The difference in first-visible samples cannot be attributed to the code from one launch each.

The default benchmark (-Trials 1) also passed List and Medium icons interaction at 325 and 5,000 files. At 5,000 items the listing / first item frame took 56 / 255 ms in List and 57 / 187 ms in Medium icons. The 48-thumbnail pass took 1,267 ms with an empty process cache and 30 ms on repeat.

### Dragging

- In the dev.9 implementation the sidebar borders could change layout and both targets lit up. The old fallback could also confuse a canceled drag with a release. With that fallback removed, a fast drag sometimes arrived at the destination before WinUI started its drag loop. The isolated trace showed no routed Drop. Capturing that case and confirming release on the same target restored pinning and reordering. No prototype trace or temporary manual mode is in the committed app.
- In temporary settings, tested pinning, reordering and persistence, dropping two selected folders from the left Details view onto the right heading, duplicate rejection and a mixed file/folder drop. Source contents and the two selected rows survived. Checked both headings and the target dimensions at all three densities in the rendered suite. The automated gesture is a fast mouse drag. A slow physical hover and a drag from a separate File Explorer window remain manual checks.

### Build and deployment

- Initial 3ab0c80 failed local and CI core compilation because the shared Shell code referred directly to the desktop diagnostic logger. The follow-up c27fac3 passed after routing timings through an optional callback. The temporary manual benchmark session initially exited via automatic cleanup. Moving the temporary marker check before cleanup allowed isolated drag tests. An initial sizing change also left the standard heading at its old height. Final 4437f25 centers the label and tests a minimum 46-unit target with unchanged width and height during hover. An unpin and a left-to-right drag to the lower edge of the new target passed on an isolated copy of this revision.
- scripts/Verify.ps1 -Launch -CloseAfterSmokeTest reported clean Windows x64 0.6.7-dev.10 at 4437f254165e0732e57412c6bb8fee5fd2dadc65, all 313 core checks, launch, preview, navigation stress and normal window persistence passed. The linked core harness still emits Windows-only API warnings. scripts/Pack-WindowsRelease.ps1 -Smoke matched all 523 files, tested launch and close and rendered at a 240-character executable path. Local SHA-256 9f2420f016785c670b509e4547d43bcb29f93996410faa56c7011d974719962a.
- The [CI packaging run](https://github.com/EtherealProject3D/Sector-System/actions/runs/51681134550) was for the earlier version bump 3ab0c80. It passed separately from the failed core compilation. The workflow path filter did not trigger for the subsequent source-only fixes. The 4437f25 ZIP was built and verified locally. No public release or Explorer Extract All acceptance was requested.
- Windows foundation CI passed at 4437f25. Reverified the SHA-256, extracted payload and product version and repeated the desktop suite on the versioned dev copy. scripts/Update-DevShortcut.ps1 backed up the dev.9 shortcut and updated both enabled Explorer registrations. On repeat both matched and neither changed. Desktop shortcut opened This PC, default folder activation opened the verified folder, and Open in Sector opened Assets. Selected the ZIP, included Compressed, and cleared the filter. The count changed from three to one and back with one selection throughout. The flyout still appeared in the accessibility tree after automated Escape in this check. Physical dismissal should be checked if it persists. Closed the test windows. No changes to the separate installed copy or Win+E.

## 0.6.7-dev.11 Quick access and intermittent delays

The user saw no pin cue or result in dev.10. A fresh process sometimes stayed sluggish for minutes and right-click was intermittent. Closing and reopening helped. Dev.11 uses a single drop surface over the heading and listens for handled mouse movements before a Windows drag starts.

### Quick access

- In an isolated development profile, dragged Trial Cedar from Details onto Quick access. Reopened the window and verified the pin. Selected two adjacent folders with Shift+Down, dragged from the Date modified column and confirmed two new pins. The source listing kept both folders.
- In a separate diagnostic build, deliberately disabled CanDragItems for Details. Dragging Trial Dune onto the heading still pinned it once. The temporary override and manual test mode were removed before the clean build. The clean rendered tests check target dimensions, inside and outside hits, cue text and stable row geometry in each density. An initial Compact failure led to a taller heading and a measurement after layout.
- Automated mouse input makes a single move. On the packaged build in Compact Details with tree controls visible, dragged a disposable folder onto the heading. Confirmed the pin and both source rows, unpinned it and checked that the original settings file hash was restored. An instant folder-to-folder drag did not transfer the source in either packaged dev.10 or dev.11. Do a sustained drag for that separate case. Still check continuous feedback while moving slowly, Escape, a physical Explorer-to-Sector drop and pinning in the user's normal folder. Release on the **Quick access heading**. Existing folder rows remain file transfer targets.

### Responsiveness

With scripts/Measure-Performance.ps1, alternated the installed development copies in order 10, 11, 11, 10. Each block used two -StartupOnly launches, two -FirstMenu Folder -ImmediateMenu launches and one 12-sample -Interactions run on 1,000 folders. Windows was already running, with a second benchmark window sampling periodically. Timings are milliseconds. Menus stop at popup readiness, before presentation.

| Measurement (median unless marked) | dev.10 | dev.11 |
| --- | ---: | ---: |
| First usable drive view | 635 | 633 |
| Immediate folder menu | 107 | 81 |
| Repeat on same selection | 62 | 63 |
| Selection handler | 0.54 | 0.48 |
| Selection through next frame | 2.07 | 2.04 |
| Changed folder menu | 48.44 | 48.98 |
| Changed folder menu p95 | 135 | 138 |

The small sample does not establish a general speedup. A separate experiment moving folder warm-up before PNG failed to improve the timing consistently and was reverted. No live menu caching or extension changes. The several-minute stall and the first launch after a Windows reboot are still unverified.

Two extended runs measured 62 actions with five seconds between actions. Other local verification was running during parts of these trials. The initial diagnostic build with default settings took 319 s. Menu readiness reached 351 ms, of which QueryContextMenu accounted for 345 ms. Repeated with the clean packaged build and a disposable copy of local preferences in the same 1,000-folder fixture. The first drive view took 761 ms. Over 317 s, selection took 0.68 ms median and 1.73 ms maximum. Menu preparation took 222 ms median, 244 ms p95 and 251 ms maximum. Median binding was 4 ms and the native query alone took 217 ms median. The original settings digest matched after the run. No specific extension was isolated.

The default benchmark also passed List and Medium icons at 325 and 5,000 files. At 5,000, first item frames took 250 ms in List and 130 ms in Medium icons. The 48-thumbnail run took 1,002 ms initially and 43 ms on repeat.

### Windows verification and deployment

- Clean Windows x64 0.6.7-dev.11+a183b14b0329e8cb25e804ee14725d5734ea008d. `./scripts/Verify.ps1 -Launch -CloseAfterSmokeTest` passed 313 core checks, the rendered Windows suite, 40 navigation cycles and window persistence. [Windows foundation](https://github.com/EtherealProject3D/Sector-System/actions/runs/51690800959) and [Windows release ZIP with folder activation](https://github.com/EtherealProject3D/Sector-System/actions/runs/51690801030) passed.
- `./scripts/Pack-WindowsRelease.ps1 -Smoke` passed ZIP integrity, extracted launch and the 240-character executable path. All 523 files matched the staged desktop build and its rendered suite passed. Local SHA-256 9e1a5ff532fd904dcaeaa9403923cf3bc6566caf7ec35f0b48e16ab5628ae5ac.
- `./scripts/Update-DevShortcut.ps1` backed up the previous shortcut, updated both enabled Explorer commands and confirmed both matches without further writes on a repeat invocation. Verified the correct executable and tab through the desktop shortcut (This PC), default folder verb (pack) and Open in Sector (Assets). Closed all test windows.

## 0.6.7-dev.12 Quick access insertion

The user dragged from a Sector folder view to the gap between existing pins. Earlier checks targeted the heading, leaving that specific gesture uncovered.

- Drag one or more folders from Sector. The upper and lower edges of visible top-level pins show an accent line. The edge depth is 22% of the row height, capped at seven device-independent pixels. The heading still appends. The center targets the folder for transfer. Tree children, files, mixed selections and external storage do not opt into edge insertion. For expanded parents, use the next top-level pin's upper edge to insert after the tree.
- In temporary settings, pinned two test folders at the heading. Dropped Blue on the lower edge of Amber and Cedar on the upper edge of Dune. Confirmed Amber, Blue, Cedar, Dune in order with all four source folders still present. The temporary profile bypass was removed before commit.
- The first desktop suite attempt failed a dialog focus brush check. The next caught a misplaced line in Comfortable density. Fixed the marker position at viewport edges and resolved the current sidebar row by coordinates for both pin and transfer routing. The rendered suite passed all densities on rerun. It checks upper and lower anchors, marker alignment, stable geometry, center destination, mixed selection exclusion and marker cleanup.
- The native copy, move, conflict and history checks exercise real Windows transfers. As in dev.11, a single-motion automated drag onto a folder center did not complete a transfer during development. The automation emits just one movement. A sustained physical center drop with disposable folders, Ctrl-copy, Escape and the continuous line while moving through several gaps remain manual checks. A release outside the pin area during a captured pin gesture cancels that edit.

### Clean build and deployment

- Repeated with the clean packaged executable in Compact Details. Pinned two disposable folders via the heading, inserted a third between them and observed all five source entries and the expected three shortcuts. A single-step center drag of the fourth folder neither pinned nor transferred it. Unpinned the three test entries and verified that the original preferences file hash and pin count matched.
- Clean Windows x64 0.6.7-dev.12+9dde25a6e2d0cce1ac2e55eaa5c66ece02b32d62. `./scripts/Verify.ps1 -Launch -CloseAfterSmokeTest` passed 317 core checks, the rendered suite, 40 navigation cycles and window persistence. `./scripts/Pack-WindowsRelease.ps1 -Smoke` passed archive and payload checks, launch, close and the 240-character path. Local ZIP SHA-256 4d1ca5ffd094e3f09a4bdabfdc3f213d4e7d775b2c2f3f8699479061b9e4d684. All 523 files matched the versioned desktop copy.
- Rechecked the extracted executable with the rendered suite. `./scripts/Update-DevShortcut.ps1` backed up dev.11 and updated the dev shortcut and both enabled commands. A second run reported both commands matched, with no changes. Verified each target process and tab in Windows. The shortcut opened This PC, the default folder verb opened pack and Open in Sector opened Assets. Closed the test windows and left the existing dev.11 process alone.
- [Windows foundation](https://github.com/EtherealProject3D/Sector-System/actions/runs/51696687654) and [Windows release ZIP](https://github.com/EtherealProject3D/Sector-System/actions/runs/51696687650) passed, including the installer comparison and disposable Windows profile checks.

## 0.6.7-dev.13 responsiveness recovery

### Desktop comparison

On 2026-12-24, used the same 120 disposable folders on local storage in Details, with the existing Windows profile and extensions. Each version opened a fresh window. With the desktop inspector active, click three different entries, right-click the fourth, Escape, right-click the fifth, Escape and Alt+F4. The menu values use the first and second menus in that window, after startup. Explorer retained its default configuration and Sector used its native full menu. Cold boot and screen reader behavior remain separate checks.

Approximate milliseconds from last input to a matching highlight color, a popup with readable contrast, or a hidden window. The local passive test probe sampled the display without saving frames. Allow roughly 16–30 ms for input clock and sampling. A zero means the first sample already matched. Exit is measured from the same input. Explorer shares its process. These are small samples. The inspector itself created substantial UI Automation load, so use the results for relative comparison under that load.

| Version | Three highlights | First menu | Next menu | Window hidden | Process exit |
| --- | --- | ---: | ---: | ---: | ---: |
| File Explorer | 31, 15, 0 | 219 | 187 | 0 | shared |
| dev.8 | 63, 344, 328 | 1344 | 391 | 78 | 375 |
| dev.12 | 78, 344, 359 | 1344 | 422 | 171 | 390 |
| dev.13 | 63, 47, 63 | 531 | 125 | 47 | 203 |

The initial comparisons targeted visible filenames and dev.13 targets the selectable row. A whole-row repeat on dev.12 yielded 172, 344 and 328 ms, a first query of 1326 ms that exceeded the popup sampling window and a second visible menu of 438 ms. The initial dev.12 Shell queries took 964 and 78 ms. Dev.13 queries took 453 and 54 ms. Selection and dispatch together took at most 3 ms in these menu traces. The first visible menu still exceeds the 150 ms goal. See [profiling and limitations](PERFORMANCE.md#067-dev13-responsiveness-recovery).

### Without continuous desktop inspection

Run `./scripts/Measure-Performance.ps1 -Executable $exe -Interactions -Trials 3` on the versioned builds. With 1,000 folders, dev.12 and dev.13 had respective selection medians of 0.50 and 0.56 ms. Next-frame medians were 2.07 and 3.33 ms, with p95 of 7.79 and 5.14 ms. Native menu preparation medians were 48.87 and 64.64 ms, with p95 of 137.98 and 102.35 ms. This test stops before the popup is shown. It did not reproduce the long desktop pauses and shows no uniform speedup. Dev.8 predates the interaction fixture and was compared on the desktop only.

### Windows verification and local deployment

- Clean Windows x64 0.6.7-dev.13+6be1baa1f44c6db9c9201a09bc3124cd4791325b. `./scripts/Verify.ps1 -Launch -CloseAfterSmokeTest` passed 318 core checks, all rendered checks, navigation stress and placement persistence on rerun. The first clean Debug launch reported BlueFolder false alone. Direct generic icon comparisons matched 10/10 each for Debug and Release. The Release prototype, unchanged clean rerun and extracted build passed. The cause of that one result remains unknown.
- `./scripts/Pack-WindowsRelease.ps1 -Smoke` passed including launch at a 240-character path. Local ZIP SHA-256 d29f8dc7e25b6cf43d6f570588fdf22c7301b964f2c1429d0e423b935847a529. All 523 files matched the extracted versioned desktop copy. The packaged suite passed hidden status, metadata, search location, drag data, view templates and navigation. With two files selected via Shift+Down, Shift+F10 then Escape retained both and their total.
- `./scripts/Update-DevShortcut.ps1` backed up the dev.12 shortcut and updated both opted-in commands. A second run made no changes and reported both matches. Checked dev.13 process paths and visible tabs for the desktop shortcut (This PC), default folder action (pack) and Open in Sector (Assets). Closed the test windows.
- [Windows foundation](https://github.com/EtherealProject3D/Sector-System/actions/runs/51701182597) and [Windows release ZIP](https://github.com/EtherealProject3D/Sector-System/actions/runs/51701182620) passed including installer comparison and disposable profile activation. The user confirmed Quick access insertion on dev.12. Check responsiveness during ordinary physical use after a fresh startup, first menus after pauses and screen reader presentation. Retain earlier center-transfer checks.

## 0.6.7-dev.14 and 0.6.7 release candidate

### Builds and acceptance

2026-12-24, Windows 11 x64 build 26300. The user confirmed dev.13 feels much better and previously confirmed Quick access insertion. Clean dev.14 c5af8bd05128b3feea6cdfa94d46a263f2c20cd5 and candidate a3569db5b2e81ec34d62d605f835813d99b8614d differ only in Version.props, STATUS and CHANGELOG. Both passed `./scripts/Verify.ps1 -Launch -CloseAfterSmokeTest` with 340 core checks, rendered views, search, drag data, UI polish, 40 navigation cycles, settings and window persistence. Both passed `./scripts/Pack-WindowsRelease.ps1 -Smoke` including the 240-character path.

- Initial dev.14 Debug verification at 6626001 reproduced the intermittent BlueFolder failure. At 00e3451 an empty ordinary folder got the native software bitmap in both modes. This isolated the issue from the populated Assets directory. An early 559fb12 package predates the fix and is superseded. Use only a3569db for release.
- Replaced comparison of rendered pixel buffers with the Windows Shell system image list and icon index. The new tests cover 24 concurrent ordinary and explicit icon reads, the empty folder in both modes, populated Assets and native resource artwork. The final clean builds and versioned dev copy passed. The exact reason the earlier raster data differed is unconfirmed.
- In dev.14 the live filter flyout showed 2 of 9 for Images, 3 with Compressed added, 1 when excluding Images with Compressed included, 7 when only excluding Images and all 9 after clearing. A directory named Folder.jpg remained a folder. No test rule was saved. Tests covered all categories, same-folder pane independence, custom exclusion, refresh, selection cleanup and folder/search indicators.

### Performance

- Same 120-folder Details desktop fixture as dev.13. With UI inspection active, highlights took 47, 63 and 62 ms. The first visible native folder menu took 156 ms and another after roughly ten seconds took 141 ms. Native queries accounted for 84 and 70 ms. Alt+F4 hid the window in 78 ms and the process exited by 218 ms. Allow 16–30 ms sampling uncertainty. The first menu remains near the 150 ms goal. These samples make no guarantee about cold boots or third-party extensions.
- `./scripts/Measure-Performance.ps1 -Executable $exe -Interactions -Extended -Trials 1` on packaged dev.14 ran 62 interactions over 310 seconds on 1,000 folders. Median / p95 / max in ms were 0.66 / 1.02 / 1.90 for selection, 2.04 / 2.68 / 3.66 to the next frame and 66.40 / 84.06 / 95.25 for native menu preparation. Other isolated checks ran on the same computer. This measures preparation before presentation.
- On the Explorer-extracted candidate, three fresh processes per target with `-FirstMenu Folder` or `-FirstMenu File -MenuFileType txt` and `-ImmediateMenu` gave 122–143 ms for folder and 103–115 ms for TXT preparation. Two standard trials passed 325- and 5,000-entry Medium icons and List layouts, large listing interaction and 48-photo loading. All 47 outdated thumbnail requests canceled each time. First frame with an item in 5,000-entry List took 338–355 ms.

### Release files and deployment

The intended release files were built locally. Verify these exact digests before publication. The CI jobs independently built and checked the source.

| Artifact | SHA-256 |
| --- | --- |
| SectorSystem-v0.6.7-win-x64.zip | 03063ad5fee4e45d0554b806c7b98b4728aee54c1407ac3f16cbec4069d04711 |
| SectorSystem-v0.6.7-win-x64.msi | 04f8b76c2f48eba538c2666be38cdcadcde24db8a35bca55baeebaed3e9a9c62 |

- File Explorer displayed Assets, Views and SectorSystem.exe inside the ZIP. Used the Windows Extract All wizard, then `python scripts/release_zip.py` with the archive, sidecar hash and Explorer output. All 523 files matched. Launched from that directory and inspected About Sector. Version 0.6.7, x64, clean, full a3569db commit confirmed. The user's settings SHA-256 was unchanged after launch and close.
- `./scripts/Pack-WindowsInstaller.ps1` with the candidate ZIP and `-PreviousZipPath` pointing to the fresh checksummed v0.6.6 release download validated MSI payload equality. Isolated fresh install, startup, upgrade, downgrade guard, rollback, uninstall and settings preservation passed. The detached portable update and rollback also passed. Both new checksum sidecars were checked against the staged release files.
- Packaged dev.14 ZIP SHA-256 2b5ed8a44ae8d6230d72b22feeb34fe1573508ec917bb8d888b2030d6cf4f104. All 523 extracted files matched before deployment. Repeated the rendered suite there. `./scripts/Update-DevShortcut.ps1` backed up dev.13, updated both enabled Explorer commands and was idempotent. Verified the dev.14 process and visible This PC, pack and Assets tabs from the shortcut, default folder verb and Open in Sector. Settings remained byte-identical.
- GitHub [dev.14 foundation](https://github.com/EtherealProject3D/Sector-System/actions/runs/51704445586), [candidate foundation](https://github.com/EtherealProject3D/Sector-System/actions/runs/51704485263) and [candidate packaging](https://github.com/EtherealProject3D/Sector-System/actions/runs/51704485169) passed, including installer comparison and disposable profile integration and menu checks.
- Signing is deferred. A cold reboot, dedicated screen reader session and a second computer on this exact build were outside the local pass.

## 0.6.7 public release

On 2026-12-24 Pacific time, [v0.6.7](https://github.com/EtherealProject3D/Sector-System/releases/tag/v0.6.7) was published as the latest regular release. [Integration #18](https://github.com/EtherealProject3D/Sector-System/pull/18) and [promotion #19](https://github.com/EtherealProject3D/Sector-System/pull/19) preserved the tested tree. Tag v0.6.7 resolves to a3569db5b2e81ec34d62d605f835813d99b8614d. The release uses the four previously checked local files. Both binaries remain unsigned.

- Verified the public latest endpoint, asset URLs, byte counts and GitHub SHA-256 digests. Independently downloaded the [ZIP](https://github.com/EtherealProject3D/Sector-System/releases/download/v0.6.7/SectorSystem-v0.6.7-win-x64.zip), [MSI](https://github.com/EtherealProject3D/Sector-System/releases/download/v0.6.7/SectorSystem-v0.6.7-win-x64.msi), [ZIP checksum](https://github.com/EtherealProject3D/Sector-System/releases/download/v0.6.7/SectorSystem-v0.6.7-win-x64.zip.sha256) and [MSI checksum](https://github.com/EtherealProject3D/Sector-System/releases/download/v0.6.7/SectorSystem-v0.6.7-win-x64.msi.sha256). All four hashes matched the local release files. See the [package hashes](#release-files-and-deployment).
- Windows 11 x64 build 26300. Confirmed Assets, Views and SectorSystem.exe in File Explorer, used Extract All and ran scripts/release_zip.py against all 523 files. Launched the extracted executable and verified About Sector reported version 0.6.7, x64, clean source and the exact tag commit. The settings file hash matched before and after closing.
- Administratively extracted the downloaded MSI into a fresh directory. All 523 application files matched the public ZIP. The isolated startup check rendered the correct release. The existing installation was left in place.
- Ran the CoreChecks --check-github-update 0.6.6 --verify-pair probe with and without --msi. Each selected its expected public asset and resolved rollback c6edc89 and update a3569db. The 0.6.7 probe reported no newer stable release. Actual install, upgrade and rollback were verified in isolation before publication.
- The [integration PR check](https://github.com/EtherealProject3D/Sector-System/actions/runs/51709821048) first measured the Compact Quick access target at 28 px against a 46 px minimum. Its rerun and the repeated local rendered suite passed without changes. Watch for recurrence. [Stable PR](https://github.com/EtherealProject3D/Sector-System/actions/runs/51709920524), [main foundation](https://github.com/EtherealProject3D/Sector-System/actions/runs/51710481344), [main packaging](https://github.com/EtherealProject3D/Sector-System/actions/runs/51710481311) and [tag packaging](https://github.com/EtherealProject3D/Sector-System/actions/runs/51710501605) passed.

## 0.6.8-dev.1 icons and thumbnails

Windows 11 x64, 2026-12-26. Clean product version `0.6.8-dev.1+f12495c4b5ac19789bb22e7905fb9385f45fac51`, Windows file version 0.6.8.0, branch feature/sector-068-icons.

- `./scripts/Verify.ps1 -Launch -CloseAfterSmokeTest` passed 343 core checks, a visible WinUI window, all rendered checks, 40 navigation cycles, close and saved bounds/DPI. On the initial commit 00c6adf, local and [CI checks](https://github.com/EtherealProject3D/Sector-System/actions/runs/52056870196) looked at the user's normal settings after the rendered tests had switched to a temporary profile. The corrected runner validates the same disposable file after exit and removes it.
- The checks deliberately stale a shared extension label. Both panes observe the corrected description with stable selection identity and no new listing reads. Search Details verifies the actual Type cell changes back on the same selected row. The shared thumbnail preference persists, and the inspector remains independent.
- `./scripts/Pack-WindowsRelease.ps1 -OutputDirectory <scratch> -Smoke` passed ZIP validation, all 523 extracted files, visible launch and close, and startup at a 240-character Unicode executable path. Local ZIP SHA-256 is `4d8f5e2710168bc86cf1f091dbf92e0ed52404e0a05c315b995cee66e5d74450`. Verified the versioned copy with `scripts/release_zip.py --extracted` and the expected hash.
- Repeated the packaged preview smoke with a temporary silent H.264 test pattern alongside the report at `$env:SECTOR_VERIFY_PREVIEWS + '.mp4'`. Observed PNG preview, icon-only PNG and MP4 with zero new thumbnail requests, and an MP4 preview after enabling thumbnails. Sent a real `SHCNE_ASSOCCHANGED` notification after the smoke report. The opt-in diagnostic log recorded one additional completed refresh. No file default changed during the test.
- [Performance results](PERFORMANCE.md#068-dev1-icons-and-thumbnails) compare three trials per build against the outgoing dev.14. `./scripts/Update-DevShortcut.ps1 -Executable <verified-exe>` backed up the outgoing link. Both enabled commands matched. Windows launched the exact f12495c executable via the desktop shortcut, the default folder verb and Open in Sector. All three windows responded and closed cleanly. The user's settings file hash was unchanged.
- [Windows foundation](https://github.com/EtherealProject3D/Sector-System/actions/runs/52057616638) passed on f12495c. GitHub also built and verified the [portable ZIP and installer](https://github.com/EtherealProject3D/Sector-System/actions/runs/52057715687) on that exact commit.
- Provider-dependent PDF and album artwork remain field checks.

## 0.6.8-dev.1 disposable association test

On 2026-12-26 the [Windows 11 test](https://github.com/EtherealProject3D/Sector-System/actions/runs/52060854410/job/160973295622) passed on a disposable GitHub-hosted desktop. The [one-time launcher](https://github.com/EtherealProject3D/Sector-System/blob/3faac059410b6e59b7bb1fb0e3e73a1c2724f598/.github/workflows/association-probe.yml) checked the SHA-256 sidecar and full product version of the [archived x64 ZIP](https://github.com/EtherealProject3D/Sector-System/actions/runs/52057715687). The application remained at 0.6.8-dev.1+f12495c4b5ac19789bb22e7905fb9385f45fac51.

- Ran `./scripts/Test-AssociationRefresh.ps1 -Executable $exe` in the guarded association-refresh job. It created a unique extension and two per-user ProgIDs with distinct open commands and opaque icons. It changed the extension mapping, issued the standard Shell association notification and checked the resolved Windows type and icon independently. No direct Sector refresh call, F5, navigation or restart was used.
- The [first attempt](https://github.com/EtherealProject3D/Sector-System/actions/runs/52060611346) could not establish the initial color. The rerun used direct window capture with screen fallback, DPI-aware bounds, Shell pixel diagnostics and a plain icon path. The selected 48 × 48 icon showed 2,304 green pixels, then 2,304 magenta, then 2,304 green, with zero pixels of the previous color. The new colors were observed after 561 ms and 507 ms of polling following the Shell checks. The window handle, process, selected item and automation identity stayed fixed.
- The runner removed the temporary extension and both classes and verified their absence. Only the disposable profile received association changes. Before and after, 990 entries in the local Windows defaults snapshot produced the same digest and the Sector settings file hash matched.
- This covers an actual per-user extension mapping and reversal on one visible tile. It did not use Windows Settings to replace an existing protected UserChoice. Dual-pane labels and search selection were tested separately above. For another archived run use the linked launcher with the intended workflow run ID, ZIP name and build identity. Keep the profile guard in place.
