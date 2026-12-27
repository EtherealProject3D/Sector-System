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

## 2026-12-07 — Windows migration recovery checkpoint
Initial local migration stopped on a changed Slate DLL before the registry switch. Checkpoint: C:\Users\ionre\OneDrive-Migration-Backups\20261206-233044-3230d8. Verified-Files.csv contains 109,890 verified files: 106,808 copied, 3,075 identical existing, seven incoming versions archived. Original source remains. No registry switch marker exists at the checkpoint.

Prepared OneDrive-Resume-Verify-Restore.ps1 for local execution, defaulting to that checkpoint. Do not blindly rerun the first script: its repository guard is intentionally incompatible with partial destination trees. Recovery validates manifest-proven project ownership, refuses foreign/changed destination data and source-deletion ambiguity, rehashes current data, copies missing files without overwrites, preserves conflicts and stops before mappings if project conflicts need review. Metadata checks use native read-only attributes to avoid missing-path error spam. Fixture tests passed under Windows PowerShell 5.1. Actual recovery execution is pending. Pause Slate and source-build activity first. Keep OneDrive leftovers until final verification and explicit cleanup approval.

## 2026-12-07 — hardlink metadata false-positive correction
Latest checkpoint is 20261207-141431-c35a51 under the profile's OneDrive-Migration-Backups directory; 109,892 rows verified; mapping switch never started. Do not blame user/build activity based solely on the earlier metadata mismatch. Both affected Slate files are NTFS hardlinks with stale per-directory metadata documented by Microsoft. Use OneDrive-Resume-ContentVerified.ps1, defaulting to this checkpoint, rather than the prior timestamp-only scripts. It compares actual content hashes and reads metadata from file handles. Fixture tests prove metadata-only updates do not fail and genuine changed bytes do fail. Original sources, existing destinations and all conflict versions remain preserved. Actual recovery execution and final Windows folder validation remain pending.

## Successful copy and mapping switch reported
Checkpoint: C:\Users\ionre\OneDrive-Migration-Backups\20261207-145731-4cd16f. User output confirms 178,211 files verified, 68,319 copied, 109,885 identical existing, seven incoming conflicts archived, and targeted mappings written. No source deletion. Await sign-out/sign-in and Verify-After-SignIn.ps1 results before declaring maintenance complete. Old-path references and application/project checks remain outstanding. Preserve all OneDrive originals and rollback backups; cleanup still needs explicit approval.


## 2026-12-07 — Sector resumed after folder restoration
User supplied fresh-session verification: nine Known Folder resolutions passed, zero remaining OneDrive mapping/cache entries; user subsequently confirmed migrated projects open and work. Retain original OneDrive directory and backups pending separate reference review and explicit cleanup approval.

Resume the existing feature/fm-000-foundation; no new foundation is needed. D:\\Chat-GPT\\Sector System currently contains only Logo (two originals). Added scripts/Resume-Local.ps1 to safely fetch/check out this branch and build/launch from the requested directory in a normal local PowerShell session. PS5.1 syntax/read-only preflight passed; no D: changes were made. Full setup and interactive testing remain pending. Current core sources compile locally, zero warnings/errors; all 87 checks pass. Local WinUI restore is blocked by sandbox access to AppData/Roaming/NuGet/NuGet.Config; the attempted launch therefore never occurred. Main remains unchanged.


## 2026-12-07 — local browsing confirmed; branding/polish increment
User's D: checkout at 8871feca484c4c8996505263baf0808c09f05756 restored/compiled the full WinUI app, passed 87 checks and launch smoke (process 8784 / window 460744). Screenshot confirms a visible native application and correct local Known Folder paths. User explicitly confirmed browsing, independent tabs and dual panes work; do not infer the full settings/window/manual matrix passed.

Branding/polish source: 4f6f2ac83546fb5fbc5588525d9d498366f1bbcf. Integrates original-PNG-derived multi-resolution ICO in executable/AppWindow plus a header PNG, Fluent folder/file/drive glyphs, compact list rows and sidebar selection synchronized with successful active-pane location, tab switches and pane focus. Both Logo originals remain unchanged; ASSETS.md records exact hashes and generation. No OS/OneDrive changes or stable promotion.

Core build passed locally, zero warnings/errors and all 87 checks. Nine ICO frames decode, and generator ran under PowerShell 5.1. Full WinUI CI evidence is recorded in TESTING.md. This session cannot Git/write the D: checkout or automate desktop UI (CODEX_CLI_PATH unavailable). Next: close Sector, run the existing Resume-Local.ps1 from the session workspace to fast-forward the local feature branch, build and visibly launch. Confirm title-bar/taskbar/header icons, sidebar selection on tab/pane changes and failed navigation, and settings/window restart behavior. Keep FM-000/v0.1.0 open until acceptance completes.

Windows CI passed for source 4f6f2ac83546fb5fbc5588525d9d498366f1bbcf: full WinUI compilation, all 87 core checks, top-level-window launch smoke (process 7756, handle 131702), clean close and fresh normal-bounds/DPI settings save. [Build/launch evidence](https://github.com/EtherealProject3D/Sector-System/actions/runs/47986225922). This is automated startup/persistence evidence; updated interactive review remains pending.


## 2026-12-07 — Explorer comparison feedback implemented
User rejected Known Folder duplication in This PC and requested Explorer-familiar icons. Source 2bb52d027432838523ffd2245da2b670e9bf09f6 makes This PC drives-only with wrapping capacity cards, retains shortcuts in the sidebar, replaces generic glyphs with asynchronous Windows Shell icons, compacts navigation into one row, moves plus/dual-pane/settings to tab-strip controls and synchronizes native title-bar theme. This intentionally supersedes folder-plus-drive dashboard semantics and tests. No stock Explorer/system association changes. Original Logo files remain unchanged.

Local source build passed, zero warnings/errors; all 92 checks passed, including actual native icon extraction. Full application build/launch evidence is in TESTING.md. D: remains outside session write/Git scope; close Sector and rerun the workspace scripts/Resume-Local.ps1 in normal PowerShell to fast-forward the local feature branch and build/launch. Confirm updated appearance and remaining preference/window checks locally before considering v0.1.0 acceptance or dev integration. Main stays unchanged.

Windows CI passed for source 2bb52d027432838523ffd2245da2b670e9bf09f6: full WinUI compilation, all 92 checks (including actual Shell icon extraction), launch smoke (process 2112, handle 131566), clean close and fresh window-placement/DPI settings save. [Evidence](https://github.com/EtherealProject3D/Sector-System/actions/runs/47989423205). Updated visual approval remains pending.


## 2026-12-07 — customization and thumbnails
User requested separation, corrected sidebar wording, custom per-folder icons, blue ordinary folders, removal of logo padding, theme colors and photo thumbnails. Final source 82b0bdf9d89730ecd04829e509c028552c8f018f. Grouped sidebar and pane borders implemented. Settings > Appearance offers mode/colors, blue-folder option and photo icon-grid view. Settings > Sidebar folders offers an image/ICO path, chooser and default reset; label now says "Show in sidebar".

Appearance and icon settings persist with validation, isolated drafts, transactional save and damaged-preference recovery. Thumbnails and custom image decode are asynchronous/bounded; stale results are ignored and unavailable placeholders are not hydrated. File icon fallback remains. Generic Windows folder pixels are compared to the native generic icon before substitution, preserving special Shell artwork. Only derived brand assets are cropped; original Logo files remain unchanged.

Local 107 checks pass, zero warnings/errors. Actual WinUI build/launch, PNG/photo/blue-folder service probes and placement save evidence are in TESTING.md. Local D: Git/write access and desktop automation are still restricted. Close Sector, then run the workspace Resume-Local.ps1 in normal PowerShell to update/build/launch. Complete visual/picker/theme/thumbnail/restart acceptance before any release or main promotion. OneDrive cleanup remains separately unapproved.


Windows CI passed for source 82b0bdf9d89730ecd04829e509c028552c8f018f: full WinUI compilation, all 107 core checks, launch smoke, actual custom PNG/photo preview/Sector blue-folder rendering, clean close and fresh window-placement/DPI settings save. [Evidence](https://github.com/EtherealProject3D/Sector-System/actions/runs/47992325154). These checks do not establish visual, picker or physical monitor acceptance.


## 2026-12-07 — Explorer-style interactions
User requested swatch-only color editing, high-resolution shortcut icons, eight Windows view choices, right-click item menus and a Windows icon catalog plus custom source. Source 123485a5e951f579e67d615b6a121f2666758a55 implements these on feature/fm-000-foundation. Windows icon selection uses the standard Change Icon dialog with imageres.dll and native Browse for other libraries; custom image selection remains separate. Resources persist as a validated path/index reference.

Shell icons are requested at view/DPI size through IShellItemImageFactory, with fallback; blue-folder artwork is 512px. Views are per-pane; the preference stores only the default mode, never browsing history. Details provides metadata/sort headers. Single-click selects; double-click/Enter opens through Windows/default apps. Native classic Shell item menus forward owner-draw/submenu messages; rename is a no-overwrite, same-parent prompt. Application tab commands are suppressed around menus/dialogs.

Local 119 checks pass, zero warnings/errors, including native icon/menu-creation and rename safety checks. TESTING.md records final CI and template-probe results. Interactive menu invocation, swatch/picker behavior and layout still need user review. Native menus are classic Show more options, not the Windows 11 compact UI; full multi-selection/column manipulation/undo parity is unfinished. Keep main unchanged, original Logo preserved and OneDrive cleanup unapproved. Update the local D: checkout with the existing Resume-Local.ps1 helper after closing Sector.


Windows CI passed for source 123485a5e951f579e67d615b6a121f2666758a55: full WinUI compilation, all 119 core checks, launch smoke, custom PNG/photo/blue-folder rendering, all eight view templates and swatch-dialog construction, clean close and fresh window placement/DPI save. [Evidence](https://github.com/EtherealProject3D/Sector-System/actions/runs/47996771976). Native menu/picker interaction and visual parity remain pending; no native command was invoked by automated tests.


## 2026-12-07 — RO_E_CLOSED navigation crash
User reports crashing after navigating several folders. WER confirms combase.dll / exception 0x80000013 at the reported crash and two earlier occurrences. Event-log queries were denied, but WER report content was readable. Local dumps exist; no suitable dump analyzer was found, and raw dumps were not uploaded. Exact managed stack/root cause is unconfirmed.

Repair source 512caa5b10cee2cfae8b11724fdc680e7e30e2fe: stop caching live WinUI image objects; cache raw pixels or bounded encoded previews and construct per-consumer sources. Invalidate recycled controls before accessing their WinRT state, contain expected image disposal/cancellation errors, retain fatal-error propagation and add local unexpected-error logs. Core build passes with zero warnings/errors and 123 checks. Extended actual WinUI smoke performs 40 folder/view recycling cycles using generated text and copied app PNGs; test fixtures are retained in Temp rather than deleted while decoders may hold files. TESTING.md records final runtime evidence.

Next: close Sector, update/build/launch through the existing workspace Resume-Local.ps1 helper, and have the user repeat the folders that previously crashed. If it recurs, read LocalAppData/SectorSystem/Diagnostics/crash.log alongside the latest WER report. Do not call the exact root cause proven or the user-local crash resolved until retested. Keep main stable, Logo preserved and OneDrive cleanup unapproved.


Windows CI passed for source 512caa5b10cee2cfae8b11724fdc680e7e30e2fe: full WinUI compilation, 123 checks, launch, PNG/photo/blue-folder rendering, eight view templates, NavigationStress=true for 40 real directory/view recycling cycles, clean close and fresh placement/DPI save. [Evidence](https://github.com/EtherealProject3D/Sector-System/actions/runs/47998323234). User-local crash revalidation remains pending.


## 2026-12-07 — sidebar menus and native drag transfers
Source 5355907c391b0ee6ac1b2dc8272760d8a824dd05. Repair navigation using named SymbolIcon values; prior XAML glyph literals were damaged. Set drive indicator/track height to 10px. Add sidebar context options and preselection of the clicked Known Folder/custom shortcut. Drive anchors can create configurable Quick access shortcuts without mutating fixed anchors.

Drag payloads use deferred native StorageItems. Targets include pane backgrounds, child folders/drives and sidebar paths. Extended selection supports multiple source items. Ctrl=copy, Shift=move, same volume defaults to move and cross volume to copy. IFileOperation handles progress/cancel, keep-both collision naming and native undo recording. Preflight rejects self/overlapping/root selections and links or unavailable placeholders, before any changes. It scans folder trees on a worker; transfer execution runs on the owner STA thread. Cancellation may be partial, so review affected folders after cancellation; do not promise transaction rollback.

Local 132 core checks pass with zero warnings/errors, including native copy/move, collision version retention and Git metadata preservation. Quiet fixture operations do not add to the user's native undo history. CI result is in TESTING.md, including StorageItems provider round-trip and actual rendered indicator height. Native pointer drag across Explorer/panes/sidebar, cancel/progress behavior and sidebar actions still need local review. Close Sector and use existing workspace Resume-Local.ps1 to update/build/launch D:. Main, original Logo and separate OneDrive cleanup remain unchanged/unapproved. The preceding navigation-crash mitigation still needs explicit user-local stability confirmation.


Windows CI passed for source 5355907c391b0ee6ac1b2dc8272760d8a824dd05: full WinUI compilation, 132 checks including native copy/move/conflict/Git-metadata fixtures, launch, image/templates, 40 navigation cycles, navigation symbols, selected sidebar dialog, StorageItems drag round-trip and actual indicator heights of 10px. Clean close and fresh placement/DPI save passed. [Evidence](https://github.com/EtherealProject3D/Sector-System/actions/runs/48002450855). Physical pointer and external Explorer drag gestures remain manual acceptance.


## 2026-12-07 - UI feedback follow-up
Source: d54cdf63e5a0396c78e07d6fcb4acb4098735b14 on feature/fm-000-foundation. Custom accent brushes now supply checked/hover/pressed checkbox and pane-toggle states, including popup dialogs, with contrasting glyph/text colors. Disabled states retain native semantics. Compact Small icons/List containers use explicit zero minimum height, padding and centered content within 40px rows to avoid clipping. Dual-pane browsing has a separate right Quick access sidebar sharing configured entries but owning its own selection/navigation target; edits refresh both sides and hiding the right pane preserves its state. Pointer context menus in blank areas and sidebars pass their local event position to the flyout, while keyboard requests retain anchored placement. Root accelerator tooltips are hidden to prevent the spurious Ctrl+T badge; shortcuts remain active.

Local 132 core checks and Windows full build/launch passed. Rendered custom checkbox/toggle accent, compact-row sizing and right-sidebar target checks passed (UiPolish=true); physical pointer positioning, both sidebars, 150% scaling and live color changes require user acceptance. Main and original Logo unchanged.


Windows CI passed for source d54cdf63e5a0396c78e07d6fcb4acb4098735b14: full WinUI compilation, 132 core checks, launch, rendered custom checkbox/toggle accent and compact Small icons/List layout (UiPolish=true), right-sidebar structure/target checks, 40 directory/view recycling cycles, navigation symbols, 10px drive indicators, StorageItems payload round-trip, clean close and placement/DPI persistence. [Evidence](https://github.com/EtherealProject3D/Sector-System/actions/runs/48005696320). Pointer placement, both sidebar gestures and 150% scale visual acceptance remain local checks.


## 2026-12-07 - second-pane crash follow-up
The user reports a crash when opening the second pane after the sidebar increment. Latest readable WER reports a native 0x8000FFFF / E_UNEXPECTED failure (StackHash), rather than the prior 0x80000013 image failure. No app crash.log was present at the normal LocalAppData location. WER does not identify an exact managed source frame; do not claim a proven root cause.

Source a9475ceb8fa299bd7ede151342785dcf4a274894: retain an explicit right-layout reference and toggle that wrapper alone, keeping the BrowserPane's own visibility stable. Reuse unchanged item templates across Loaded events instead of replacing live templates twice on reveal. Skip drive-card sizing for zero/narrow viewports and avoid redundant layout writes. The WinUI smoke now invokes the actual dual-pane toggle handler 24 times with layout/dispatcher yields, asserting a measurable right browser and sidebar when open, and restores the original mode. Prior structure-only verification missed this interaction.

Local core checks and Windows CI results are recorded below. User-local reopening and repeated dual-pane toggles remain required; main and original Logo unchanged.

Windows CI passed full compilation, 132 core checks, actual launch, UiPolish=true including 24 real dual-pane toggle handler calls with nonzero browser/sidebar layout assertions, 40 navigation/recycling cycles and all existing image/icon/drag/bar checks, then clean close and placement/DPI persistence. Source a9475ceb8fa299bd7ede151342785dcf4a274894. [Evidence](https://github.com/EtherealProject3D/Sector-System/actions/runs/48006709082). This is a tested lifecycle mitigation; exact native source stack and user-local crash resolution remain unconfirmed.


## 2026-12-07 - resizable panes and sidebar height
Source 5712cdd57870b1bec9ef762df187d9c7f14e5b42: stretch the TabView content presenter and BrowserPane content in both directions so the right sidebar and browser use the full content height. Right sidebar width matches the left (196 logical pixels). Each tab owns a draggable 8px divider; dragging within 12 logical pixels of the complete-window midpoint snaps to center, including the outer left sidebar in the calculation. Double-click/Home centers, arrow keys resize. Width limits keep both sides usable and relax proportionally on narrow windows. Split ratio is retained per tab in memory across window resize, tab switching and single/dual toggles; new tabs/relaunch start centered. No browsing-history/workspace persistence added.

Expanded UiPolish smoke checks full-height right sidebar plus center snapping, off-center resize and both extreme bounds during the existing 24 dual-pane toggles. Local/CI results recorded below; physical drag/double-click and 150% scale remain user acceptance.

Windows CI passed for 5712cdd57870b1bec9ef762df187d9c7f14e5b42: full WinUI compilation/launch, all 132 core checks, UiPolish=true including full-height right sidebar, center snap/off-center/extreme-bound resize assertions during 24 pane toggles, plus existing 40 navigation cycles/image/icon/drag/bar checks and clean close/placement persistence. [Evidence](https://github.com/EtherealProject3D/Sector-System/actions/runs/48008708503). Actual pointer dragging, double-click and 150% scale visual acceptance remain local checks. Main and original Logo unchanged.


## 2026-12-07 - viewport height and persistent folder views
Source e0de70b221202981bc15079c13e3f7553cae459e. User still reports a short right sidebar. Inspection of the pinned WinUI generic.xaml confirms DefaultTabViewStyle sets VerticalAlignment=Top. Earlier content-only stretch and nested-grid height assertions did not catch the short outer TabView. Explicitly stretch Tabs itself; expanded smoke requires sidebar height to track the window's usable root row (within header allowance), not merely its equally short parent. Keep prior content stretch/divider lifecycle guards.

Add explicitly selected per-folder item-view preferences in Sector settings, keyed by normalized absolute path with case-insensitive lookup. Save a view only on the user's view selection, never on ordinary navigation; no visited-folder history, sessions or file contents are stored. Successful navigation/Back/Forward applies the destination preference; failed/obsolete navigation retains the prior view/location. Views are shared across panes/tabs for the same folder and survive restart. Choosing a view no longer changes the global default. Legacy Appearance.View remains readable for compatibility but is no longer used as an implicit default.

DefaultFolderView starts at Medium icons for new/legacy settings without the new property. Settings > Folder views offers all eight layouts with isolated Cancel, validated Save and rollback on failure. Changing the default updates open folders lacking an override; explicit preferences remain intact. Settings saves preserve folder choices and unrelated configuration. Invalid entries are repaired with the existing warning/original-backup mechanism.

Local core compilation/execution passed 144 checks, including 12 new preference/navigation/persistence/failure-recovery cases. Windows build/render evidence below. Original Logo and main unchanged; local visual acceptance remains required.

Windows CI passed for e0de70b221202981bc15079c13e3f7553cae459e: full WinUI compilation/launch, 144 core checks including per-folder persistence/default/migration/navigation/rollback coverage, UiPolish=true including outer TabView height within 2 logical pixels of the root viewport allowance, full-height sidebar plus divider checks during 24 toggles, 40 actual navigation/view cycles, and all existing image/icon/drag/bar and clean-close placement checks. [Evidence](https://github.com/EtherealProject3D/Sector-System/actions/runs/48010694803). Manual acceptance: verify full height at the user's 150% scale and choose/revisit folders through the UI across restart; CI does not establish that visual acceptance.


## Folder creation and Details layout

Use New folder on the pane toolbar, in the background menu, or with Ctrl+Shift+N. Enter the child name and select Create. The pane selects the new folder. Duplicate or invalid names keep the dialog open. In Details, drag a header edge or double-click it to fit that column. Sector saves the four column widths across panes and restarts. View > Compact spacing adjusts the sidebar, Details rows and small-icon/list layouts.

Windows build and launch passed for 3ef67590d1beb8edc07ce091075b6ab644b5decc. All 151 core checks passed. The rendered Details check changed the Name column width and confirmed both the visible first row and header measured the requested width after layout. Physical drag and double-click at 150% remain for desktop acceptance. [Windows verification](https://github.com/EtherealProject3D/Sector-System/actions/runs/48014648637)


## 2026-12-08 dialog accents

Apply Sector’s palette inside native dialogs for checked boxes, default actions and text focus/selection. Windows CI built and launched the application and passed 151 core checks. The rendered Dark dialog verified the checkbox, default Create button, textbox focus border and text selection brush. [Windows verification](https://github.com/EtherealProject3D/Sector-System/actions/runs/48016517854)


## File commands and navigation polish

The pane command bar offers New folder, Cut, Copy, Paste, Rename, Delete and Sort. Selection and clipboard contents determine which commands are available. Commands that do not fit move into overflow. Paste uses the existing Windows transfer validation and preserves both names on collisions. Delete asks first and uses Windows recycling and permanent-delete warnings. Validate destructive command handling with disposable test fixtures only.

Breadcrumbs open ancestors in the same pane. Select the current breadcrumb, the pencil, or Ctrl+L to edit the address. Enter navigates and Escape returns to breadcrumbs. The window status combines item and selection counts with operation feedback. The right sidebar narrows when necessary, with shortcut labels available as tooltips. Both sidebars use consistent group spacing.

Windows CI built and launched c486e936d7131c7e5a25a3aabf39a7559e22966b and passed all 151 core checks and UI smoke checks, including the clipboard payload intent and the command bar’s response to selection. Live Explorer clipboard interoperability, native Delete prompts and visual review at 150% remain desktop checks. [Windows CI run](https://github.com/EtherealProject3D/Sector-System/actions/runs/48019328951)


## 2026-12-08 stopping point and brainstorming handoff

Implementation is on hold while the next chat brainstorms UI changes. Start with this handoff and ROADMAP.md on feature/fm-000-foundation. Treat new ideas as proposals until the user approves an implementation pass with “sector it.”

- Latest application source is c486e936d7131c7e5a25a3aabf39a7559e22966b. Local Windows checkout is `D:\Chat-GPT\Sector System`. The preceding documentation checkpoint is bc35e536972fd6d735f2aa30b70c72b645712ee2.
- The user confirmed the corrected dialog accents look good. The latest pass added a pane-specific file command bar, clickable breadcrumbs with Ctrl+L address editing, an active-pane status bar, consistent sidebar spacing, and a narrower right sidebar at tight widths. Changes are in MainWindow, BrowserPane, PaneViewModel, and TransferService.
- Windows CI built and launched the latest source and passed 151 core checks and UI smoke checks. Desktop acceptance remains open for clipboard interoperability with Explorer, Delete prompts and recycling, and the layout at 150% scale on the 32:9 display. See [Windows CI](https://github.com/EtherealProject3D/Sector-System/actions/runs/48019328951) and TESTING.md.
- For brainstorming, review the current interface before proposing changes. Useful areas to discuss are command visibility, narrow dual-pane navigation, keyboard workflows, Details column readability, and status feedback. Keep Sector’s visual identity and branch protection rules. Resume implementation only when the user requests it.


## 2026-12-08 incoming UI polish handoff

The planning chat’s three passes are consolidated in ROADMAP.md. Development is paused pending “sector it.” The reviewed application source is `c486e936d7131c7e5a25a3aabf39a7559e22966b` on `feature/fm-000-foundation`. Windows CI built and launched it with 151 passing core checks and UI smoke checks. The branch was checked remotely. Access to the local `D:\Chat-GPT\Sector System` checkout was denied in this workspace, so verify its status before starting local work. [Windows verification](https://github.com/EtherealProject3D/Sector-System/actions/runs/48019328951)

### First increment — SP-017 Settings window

1. Inventory the current settings and entry points in MainWindow, SettingsService, AppearanceDialog and SidebarFoldersDialog. Open one resizable native window from the gear or Ctrl+comma. Activate the existing instance on repeat and allow the browser to remain usable. Reuse the DPI-aware placement logic with a separate settings placement field. Check window ownership and close order, native caption buttons, Snap and FancyZones on Windows.
2. Use a draft initialized from committed settings. Apply commits and establishes the next rollback baseline. OK commits and closes. Cancel, Escape where appropriate and title-bar close discard unapplied edits and restore the last applied palette. Save failure keeps the draft open. Give each category its own restore-defaults action where settings exist. Keep appearance swatches and apply preview brushes across both windows.
3. Organize General, Appearance, Sidebar folders, Folder views, Pane layouts, File operations, Keyboard shortcuts, Privacy and About Sector. Reuse working preferences. Where a category has no editable option, show useful information or defer its controls. Keyboard shortcuts can show the actual bindings and Privacy can describe actual persistence. The category list does not approve shortcut remapping, saved layouts, new deletion policies or history storage.
4. Build the sidebar editor as a complete ordered list with icons, visibility checkboxes and keyboard move actions beside the selected shortcut’s name, icon preview, location mode and resolved path. Preserve Windows icon and custom image pickers, default icon reset and Follow Windows / Original Local / Custom. Route sidebar context actions to the selected shortcut and keep drag and keyboard reorder in the same draft.
5. Keep one settings writer. Apply merges the settings the window owns into the latest committed state so leaving Settings open cannot revert folder-view selections, window placement or unrelated browser edits. Reconcile shortcut edits made through both surfaces or route them through the same draft. Avoid opening old settings dialogs over the new window. Finish SP-017 verification before changing title-bar or pane layout.

### Remaining Pass 1 sequence

After SP-017, handle title-bar integration (SP-001) as its own window-behavior increment, then group command bar, address field and active-pane changes (SP-007/021/003). Follow with Details columns (SP-004) and hidden/system visibility (SP-022). SP-022 can add real controls to the new Settings window when its filtering lands. Distinguish a hidden item from a protected operating system item and cover their flag combinations. Keep direct navigation to explicit hidden shortcuts. Reuse current column/pane state, history and Shell paths while refactoring.

Keep the no-history rule: per-folder view preferences and explicitly selected settings are allowed. Named layouts are a later proposal and need a decision about saved locations before implementation. Leave Windows Explorer, system folder mappings and OneDrive maintenance outside this work.


## SP-017 — Dedicated Settings

The gear and Ctrl+comma open one native resizable Settings window. The browser stays available. Settings has independent DPI-aware placement and keeps the native caption and resize controls. General, Appearance, Sidebar folders, Folder views and Pane layouts expose existing preferences and category defaults. File operations, Keyboard shortcuts, Privacy and About are reference pages.

Apply saves the draft and starts a new rollback baseline. OK saves and closes. Cancel or closing the window discards unapplied edits and restores the last applied appearance. Browser view choices, sizing and other unrelated changes made while Settings is open survive Apply. Sidebar context edits made while Settings is open join its draft. The two-column editor keeps visibility, icons, location modes, resolved paths, native drag reordering and keyboard-accessible Move up/Move down buttons.

Windows CI built and launched fe0b431ae109a7ef003af577dab273fea538522a. All 156 core checks passed. The Settings launch test verified reuse of one window, the selected shortcut, browser refresh while Settings is open, valid separate placement, and preview rollback on close. Core checks cover draft isolation, save failure, commit, preservation of concurrent browser preferences, and the last-applied baseline. Physical input, native Snap/FancyZones, restart placement and the 150% layout remain desktop checks. [Windows verification](https://github.com/EtherealProject3D/Sector-System/actions/runs/48126821992)


### SP-017 local feedback — 2026-12-08

The user confirmed the dedicated Settings window worked in local use after the SP-017 build. This records general acceptance. Individual Snap, FancyZones and DPI scenarios were not separately reported.


## SP-001 — Tabs in the title bar

Tabs, New tab, Dual pane and Settings occupy the browser title strip. Sector branding appears once on the left. The selected tab uses a small accent mark and semibold text, and full tab names remain available in tooltips. The existing TabView retains tab selection and close behavior.

The blank strip next to the controls is the Windows drag target. The caption buttons stay native, with space reserved from Windows' caption insets at the current DPI. Updated layout also stretches the browser content to the status bar. Settings keeps its own separate native window.

Windows CI built and launched 636e5b0a470f5c77ae3fb8e2c3e096372978c39f and passed all 156 core checks. The rendered title-bar check verified the drag area and caption clearance at normal and narrow widths, with six tabs and selection changes. The Settings and dual-pane regressions also passed. Physical interaction with native caption buttons, Snap Layouts and the 150% desktop layout remains for local review. [Windows verification](https://github.com/EtherealProject3D/Sector-System/actions/runs/48129615982)


## SP-007 — Grouped pane commands

The pane command bar now starts on the left and groups New folder, Cut/Copy/Paste, Rename/Delete, and Sort/View. WinUI moves groups into the More menu when the pane narrows, starting with Sort/View. Sort and View use the owning pane’s current state when opened. The folder background context menu offers View as a submenu, including when the toolbar button is in overflow. This PC keeps its drive cards and offers Compact spacing from View. File actions and folder view choices appear only in folder listings.

The user reported SP-001 working in local use. SP-021 address bar, SP-003 active-pane indication, SP-004 Details columns, and SP-022 hidden/system visibility are the remaining Pass 1 proposals.

Windows CI built and launched `b1bce1394706ad3cd3a6e9ed339047e92d3025f4` and passed all 156 core checks. The rendered command bar check verified left alignment and group separators, Sort/View in overflow with New folder still visible at 220 logical pixels, and Compact spacing on This PC. Pointer and keyboard use from the More menu at 150% remain desktop checks. [Windows verification](https://github.com/EtherealProject3D/Sector-System/actions/runs/48172670614)

## SP-021 — Editable breadcrumb address field

SP-007 local feedback: the user confirmed the grouped command bar looks and feels good and shared the Documents view. Individual narrow-width and 150% overflow gestures were not reported.

The address field has a visible border. Click its open space or the current breadcrumb, or press Ctrl+L, to select and edit the full path. Enter opens the address and Escape returns to breadcrumbs. Long labels trim with full-name tooltips, and WinUI's breadcrumb overflow keeps earlier folders available. The separate pencil button is replaced by the field's edit area.

Next Pass 1 item is SP-003, active-pane indication and aligned pane toolbar heights.

Desktop acceptance at 150%: click blank space and the current breadcrumb to edit, then use Ctrl+L, Enter, Escape, and click outside. In a narrow dual-pane layout, open the breadcrumb overflow, choose a hidden ancestor, and confirm that only the owning pane navigates. Try entering an unavailable path and confirm the existing error and current listing.

Windows CI built and launched `e42e1ddecd75500892e8a2bf7bdaa008f5dd20dd`, passed all 156 core checks, and passed the rendered address bar check at 260 logical pixels. It verified the click target beside the breadcrumbs, full-path selection and draft re-selection, cancel and submit behavior, and ancestor navigation through pane history. [Windows verification](https://github.com/EtherealProject3D/Sector-System/actions/runs/48193492525)

### SP-021 address editor accent

The user confirmed address editing works and reported the Windows accent still appearing on the focus underline and selected path text.

The address editor uses Sector’s shared accent brush for focus and text selection. The rendered smoke check verifies the focused TextBox border and selection brush after a custom accent is applied to an existing pane.

SP-003 remains the next planned item.

Windows CI built and launched `34554ebfc6827751467969e2440ba08d0eeac06b`, passed 156 core checks, and verified that the address editor’s focused border and text selection brush matched the configured accent. [Windows verification](https://github.com/EtherealProject3D/Sector-System/actions/runs/48203147976)

## SP-003 — Active pane and toolbar alignment

The user confirmed the SP-021 accent correction improved the address editor.

Dual-pane mode marks the pane that receives shortcuts with a short line in the selected accent color beneath its navigation toolbar. Keyboard focus and pointer presses in a pane or its sidebar update command ownership. The status bar follows the same state. Both panes use matching toolbar sizing, including when one shows This PC and the other shows a folder. Closing the right pane returns command ownership to the left and hides the dual-pane markers.

Next planned Pass 1 item is SP-004, Details column interaction and layout.

Windows CI built and launched `c11cf0891cc9d76e0e4cda5e56ba5ffe85d628c5` and passed all 156 core checks. The rendered smoke verified matching navigation and command rows across This PC and a folder, including while editing a narrow pane. It also verified real keyboard focus transitions, the active accent and status, the Ctrl+L handler, and the return to single-pane mode. [Windows verification](https://github.com/EtherealProject3D/Sector-System/actions/runs/48204617936)

## SP-004 — Details columns

The user confirmed the SP-003 active-pane change looks good.

Details headers use thin dividers and wider resize targets. A selected-accent arrow indicates sort direction, and file sizes align on the right. Drag a column header to reorder it or right-click a header to move columns and show or hide Date modified, Type and Size. Name stays available. Widths follow each column when it moves or is hidden. Layout settings apply across Details panes and survive restart.

Next planned Pass 1 item is SP-022, separate hidden and protected system file visibility.

Windows CI built and launched `a123ce93717796e22b7d338922a5733d71396474` and passed all 160 core checks. The rendered smoke checked the wider resize targets, fit calculation, row/header alignment after reorder and hide, right-aligned sizes, and the updated sort indicator. [Windows verification](https://github.com/EtherealProject3D/Sector-System/actions/runs/48206766948)

## SP-022 — Hidden and protected system items

The user confirmed SP-004 looked good in local use.

Settings → Folder views offers Show hidden items and Show protected system items, both off by default. Items with the System attribute follow the protected setting, including items also marked Hidden. Items marked only Hidden follow the ordinary hidden setting. Legacy junctions follow their own attributes. Sector updates open folder listings when the preferences are applied and saves the preferences locally. Addresses, history, and configured shortcuts to hidden folders such as AppData work as before.

SP-022 is the final planned Pass 1 item. Desktop acceptance is tracked in TESTING.md.

Windows CI built and launched `94cc468dbb03585656ac95adc7bad127baa00b11`, passed all 174 core checks, and verified the separate checkboxes and protected-item warning in the Settings window. Tests cover the four attribute combinations, two panes, hidden shortcuts, pending navigation, and saved preferences. [Windows verification](https://github.com/EtherealProject3D/Sector-System/actions/runs/48228344413)

## SP-002 — Sidebar sizing and folder trees

The user confirmed SP-022 worked in local use.

The left and right sidebars have independent saved widths, icon-only mode, folder-tree mode, and collapsed Browse, Quick access, and Drives groups. Drag the divider on the sidebar’s right edge or focus it and use arrow keys. Home restores the default width. The top menu button switches between labels and an icon rail, and the folder button enables optional tree expansion. Narrow layouts use the icon rail temporarily and restore the requested width as room returns. Volume labels appear beside drive letters when available.

Trees load child directories only when expanded. They follow Sector’s hidden and protected item settings. Listed reparse-point children remain selectable as paths, with tree expansion stopped at those entries. Tree branches are transient and sidebar layout preferences persist by side across restarts.

Windows CI built and launched `5b4e85ae411f2d23146aaa40c31758e8b2c54bff`, passed all 179 core checks, and verified independent sidebar widths, icon mode restoring the expanded width, lazy folder loading, group collapse and selection restoration. The existing dual-pane, divider and title-bar smoke checks also passed. [Windows verification](https://github.com/EtherealProject3D/Sector-System/actions/runs/48231216151)

### SP-002 sidebar icon recycling fix

The user reported generic, missing, or mismatched icons after reopening sidebar groups. When a sidebar row is recycled or loaded again, Sector now creates the icon control with the current row’s path, custom icon, and fallback glyph together. The sidebar keeps native drive and This PC icons and the user’s custom shortcut icons when rows are reused.

Windows CI built and launched `ddd05cccbc0b8c96d32f7fe95e6ba358e8898a48` and passed all 179 core checks. The render check verified matching icon inputs and a visible image source for This PC, a PNG shortcut and a drive before and after repeated Quick access and Drives collapse and reopen cycles. [Windows verification](https://github.com/EtherealProject3D/Sector-System/actions/runs/48234668175)

## SP-008 — Spacing presets

The user confirmed the sidebar icons were restored after reopening groups.

Choose Compact, Standard, or Comfortable under Settings → Folder views → Spacing, or from View → Spacing in a pane. The setting applies across tabs and both panes. It adjusts Small icons and List rows, Details rows, Content padding, sidebar rows and controls, and the navigation and command toolbars. The old enabled Compact setting becomes Compact. A disabled or missing flag becomes Standard, and an explicitly saved preset takes precedence.

Windows CI built and launched `134299f37bc73cdeec5930f52584608e1beb4261` and passed all 186 core checks. The rendered checks verified the three presets in a 400-DIP pane, including Small icons, List, Details, the navigation and command toolbars, the sidebar and the Settings selector. [Windows verification](https://github.com/EtherealProject3D/Sector-System/actions/runs/48238996588)

## Pass 2 — Accent, icon views and status bar

The user accepted the spacing presets and requested one batch for SP-014 (including SP-019), SP-006 and SP-018.

- **Appearance.** Settings → Appearance offers four accent presets alongside the custom picker. Selected items and the status slider use the chosen accent. Keyboard focus and disabled commands use contrast-aware brushes. Rounded selection is enabled by default and alternating Details rows are optional. Appearance changes preview and follow the existing Apply and Cancel behavior.
- **Folder views.** Hover a filename for the full name. Icon views preserve thumbnail proportions and support Ctrl+wheel to switch between Small, Medium, Large and Extra large icons. A folder keeps the view explicitly chosen for it.
- **Status bar.** Details, List and Icons shortcuts act on the active pane. The size slider is available in icon views. The active pane, item and selection totals, selected file size and operation feedback stay in the status area as it wraps. This PC keeps its drives view.

Windows CI built and launched `be13589326a1ef574a0bea24f635034fffd8b0eb`, passed all 193 core checks and completed rendered UI and window persistence checks. The render checks exercised icon sizing, full filename tooltips, rounded selection, alternating Details rows, and status view controls for active panes and narrow layouts. [Windows verification](https://github.com/EtherealProject3D/Sector-System/actions/runs/48241471364)

Desktop acceptance at 150% remains pending.

Use the current `feature/fm-000-foundation` head. `BrowserPane.FileControls.cs` shares view changes between the View menu, Ctrl+wheel and `MainWindow.StatusBar.cs`. `ItemChrome.cs` applies the saved appearance to realized and recycled rows. `TESTING.md` records the desktop checks for the batch. Pass 3 remains on the roadmap.

## Sidebar toolbar and native item menus

The user confirmed the Pass 2 batch works and looks good on their desktop. Dual pane and Settings now sit beside Show folder tree in the main sidebar, with the same width, corners and height at the chosen spacing. In the icon rail, the window buttons stack vertically. The right sidebar keeps its own tree control. Settings still opens with Ctrl+comma.

File and folder items keep the native full Windows Shell menu. The user wants Sector to inherit Explorer's modern or full menu preference. Microsoft's supported interfaces document hosting the full menu and extending Explorer's modern menu. Modern menu hosting and preference inheritance remain open. [Windows Shell API](https://learn.microsoft.com/en-us/windows/win32/api/shobjidl_core/nn-shobjidl_core-icontextmenu) · [Explorer extensions](https://learn.microsoft.com/en-us/windows/apps/desktop/modernize/integrate-packaged-app-with-file-explorer)

Windows CI built and launched `ae288228935a534090e5fe39515175eb541b2f72`, passed all 193 core checks, and verified window controls fit the expanded sidebar and icon rail. The dual-pane, Settings window and title bar smoke checks also passed. The local Debug x64 build compiled. Desktop acceptance is pending. [Windows verification](https://github.com/EtherealProject3D/Sector-System/actions/runs/48243758324)

## Desktop stabilization

The live review found that the native item menu reduced selections to one, Escape and F5 cleared selections, keyboard context menus used the mouse location, the right command bar could start at the trailing edge, and About Sector omitted the version.

- The native full Shell menu receives every selected item in the same folder. Keyboard invocation anchors to the focused row. Dismissing the menu keeps the selection and skips refresh.
- Refresh restores selection for entries that remain in the folder, using the refreshed file metadata.
- The command bar aligns its primary items when WinUI applies its template. The bar still measures at pane width for overflow.
- About Sector shows the version from assembly metadata. This build identifies as `0.1.0-preview.1`. The tag follows desktop acceptance.

The smoke test uses disposable files. The current menu is the full Windows Shell menu.

Windows CI built and launched `eb26e8b`, passed all 195 core checks, and passed the rendered UI, Settings, title bar, and window persistence checks. [Windows verification](https://github.com/EtherealProject3D/Sector-System/actions/runs/48250797610)

The narrow regression sets the whole browser pane to the viewport that gives the toolbar 220 DIPs. It checks the folder's More button, inline View on This PC, and restored group overflow on Back. The locally built preview was opened at 125% scaling and verified with the split centered afterward. See TESTING.md for the 150% and 32:9 acceptance checks. Tag the verified preview after desktop approval.

## Continuation checkpoint

- **Source and branch** — `D:\Chat-GPT\Sector System` on `feature/fm-000-foundation`. The tested source commit is `eb26e8b87ef4a5ace57f5385d4562900b5f41ce3`, followed by documentation. Use `dev` for integration and keep `main` as the stable baseline. The checkout had no tracked edits before this handoff. Preserve the two untracked original assets under `Logo\`.
- **Build and evidence** — `0.1.0-preview.1`. Windows CI passed compilation, 195 core checks, launch, rendered UI checks, and window persistence. The local executable reports `0.1.0-preview.1+4c1abbc232216c1a1c3b63b9a44a35f20fa2bd1b`. The later source commit changes the smoke fixture to narrow the pane itself. See TESTING.md for the live 125% checks and the earlier scripted local WinUI exit. [Verified Windows run](https://github.com/EtherealProject3D/Sector-System/actions/runs/48250797610)
- **Files to start from** — `ShellContextMenu.cs` builds the native menu for the selected siblings. `BrowserPane.xaml.cs` owns right-click and keyboard anchoring, and `BrowserPane.FileControls.cs` owns refresh selection and the 220-DIP toolbar check. `BrowserPane.xaml` keeps the drive View bar independent of folder overflow. `SettingsWindow.cs` displays the assembly version.
- **Resume** — Run `sync` first. For desktop acceptance, run `./scripts/Verify.ps1 -Launch` from the current feature checkout, then use the Desktop stabilization checks in TESTING.md with disposable files at 150% and on a 32:9 display. Include native Copy for both selected files, Escape and F5 retention, Shift+F10 placement, first-open alignment, narrow overflow, and the About version. After explicit approval, tag the accepted build as `v0.1.0-preview.1`. Wait for `sector it` before implementing the next approved Pass 3 scope.

## VER-001–VER-006 — 0.4.0 version management

Resume from the current feature branch head. Start with Version.props, Version.targets, BuildInformation.cs, SettingsWindow.cs, and Verify.ps1. The version is centralized, the Windows executable embeds the numeric file version and the full Product Version identity, and About Sector reads the same compiled values. The build marks a checkout dirty when Git reports tracked edits or untracked files, including the two preserved original logo assets if present locally.

Run `./scripts/Verify.ps1 -Launch` and use the version acceptance checks in TESTING.md. For a clean acceptance build, use CI or a clean checkout of the verified commit. The 0.4.0 milestone tag requires explicit approval after desktop review. The earlier preview checkpoint remains available in Git history. Pass 3 implementation requires its own approved scope and `sector it`.

Use `42a5389a42b603baef5da7cc7ddafc0564c5c751` for the 0.4.0 acceptance build. The approved milestone [v0.4.0](https://github.com/EtherealProject3D/Sector-System/tree/v0.4.0) points to this exact commit. [Windows CI](https://github.com/EtherealProject3D/Sector-System/actions/runs/48253449244)

## 0.5.0-dev.1 — Pass 3 tab workflows

The first Pass 3 batch covers SP-009, SP-010, and SP-020. The tab menu is in MainWindow.Tabs.cs, tab creation and pane ownership are in MainWindow.xaml.cs, and the icon binding and rendered checks are in MainWindow.TitleBar.cs and MainWindow.Tabs.cs. Duplicate opens independent panes without copying navigation history. Names and order are session-only. See TESTING.md for Windows and desktop evidence. The other Pass 3 items remain on ROADMAP.md.

Windows CI verified the clean 0.5.0-dev.3 build at `348fe5e`. All 195 core checks passed, along with launch, the rendered tab and title-bar checks, and window persistence. [Windows CI](https://github.com/EtherealProject3D/Sector-System/actions/runs/48257290930) The tab batch is ready for desktop review. Classic drives, other-pane transfers, pane layouts, and search remain in Pass 3. The native modern Shell menu preference remains open.

## 0.5.0-dev.4 — Background folder opening

The middle-button route uses BrowserPane for folder entries and the existing sidebar row resolver for shortcuts. MainWindow creates a background tab without changing selection and closes that tab on a failed open. The active Pass 3 roadmap no longer includes pane layouts. Continue from the current feature branch and see TESTING.md for the folder gestures.

Windows CI passed for the clean 0.5.0-dev.4 build at `8f08971`, including all 195 core checks, launch, the rendered tab tests, and window persistence. [Windows CI](https://github.com/EtherealProject3D/Sector-System/actions/runs/48258847181)

## 0.5.0-dev.5 — Recursive pane search

The search worker is in FileSystemBrowser.cs, per-pane state is in PaneViewModel.Search.cs, and the controls are in BrowserPane.Search.cs and BrowserPane.xaml. Search queries, results, and cancellation stay in the pane and are never persisted. Descend through visible, available directories. Link targets and offline directories are skipped. Classic drive layout and other-pane transfers remain in Pass 3.

Windows CI passed for the clean 0.5.0-dev.6 build at `f845a42`, including all 202 core checks, launch, rendered search and window checks, and placement persistence. [Windows CI](https://github.com/EtherealProject3D/Sector-System/actions/runs/48261799071) Stop clears the running state immediately, and canceled directory reads cannot replace the listing.

## Pause checkpoint — 2026-12-09

- **Resume point** — `D:\Chat-GPT\Sector System` on `feature/fm-000-foundation`. Verified application source `f845a428b84d35d11b1fbc39be10d8b1c026c2f3` builds as `0.5.0-dev.6`. `4182b14` recorded verification and this handoff follows it. The checkout had no tracked edits before this handoff. Keep the two untracked original files under `Logo/`. The approved rollback tag is `v0.4.0` at `42a5389`. `dev` and `main` still point to `1edc457`.
- **Verified work** — Tab reordering and actions, per-tab Shell icons and session-only names, middle-click folder opening in background tabs, and case-insensitive recursive file and folder name search. Ctrl+F opens search in the active pane, which shows result paths and applies the hidden and protected item settings. Stop discards late results and Back restores the original listing. Windows CI passed all 202 core checks, launch, rendered UI and window persistence. [Windows verification](https://github.com/EtherealProject3D/Sector-System/actions/runs/48261799071)
- **Still open** — SP-024 Copy or Move to the other pane and SP-013 classic drive layout. Explorer's modern or full context-menu preference remains open pending a supported Windows API. The user removed SP-015 pane layouts from active scope. The 150% DPI and 32:9 desktop checks and integration review are still open.
- **Start the next session** — The user is switching to 01C for brainstorming. Start the resumed development chat with `sync`, read the decisions from 01C, and wait for approved scope and `sector it` before implementing.

## 2026-12-09 — Pass 3 pane transfers and This PC layouts

The user resumed development and approved SP-024 and SP-013 together. The verified 0.5.0-dev.7 application source is f2d67f815af30c475358000020d0c66a8ad0b909. The desktop and Windows CI checks passed. This documentation checkpoint follows that source commit. See TESTING.md for the open 150% DPI and 32:9 checks. Explorer menu preference inheritance and integration review remain open. Keep the two original untracked Logo files. The approved rollback checkpoint is v0.4.0 at 42a5389.

Windows CI passed the clean build, all 204 core checks, launch, rendered pane transfer and drive layout checks, and window persistence. [Windows CI](https://github.com/EtherealProject3D/Sector-System/actions/runs/48428478055)

## 2026-12-09 — v0.5.7 stable checkpoint

Stable main and the annotated [v0.5.7](https://github.com/EtherealProject3D/Sector-System/tree/v0.5.7) tag point to db5a6fe82e39270e8624e633f9fa3adae965c9da. Integration dev was merged at 4b098b9710e2fd9e0073499833acf16322db3f26. The final Windows x64 build, 204 core checks, launch, rendered UI, and window persistence passed on the exact tagged commit. Resume feature development from the existing checkout after sync. The 150% DPI and 32:9 desktop checks and supported Explorer context-menu preference remain open. [Windows CI](https://github.com/EtherealProject3D/Sector-System/actions/runs/48431378553)

## v0.5.7 Windows x64 release handoff

GitHub lists v0.5.7 as a regular release. Testers should extract the complete Windows 11 x64 ZIP and run SectorSystem.exe. The executable is unsigned. [GitHub release](https://github.com/EtherealProject3D/Sector-System/releases/tag/v0.5.7) · [Download the Windows x64 ZIP](https://github.com/EtherealProject3D/Sector-System/releases/download/v0.5.7/SectorSystem-v0.5.7-win-x64.zip)

Resume from the feature checkout after sync. Main and the release tag point to db5a6fe82e39270e8624e633f9fa3adae965c9da. The build passed all 204 core checks, and the extracted ZIP opened on the development desktop. Its SHA-256 matched the anonymous GitHub download.

Next, launch the downloaded ZIP on a clean Windows 11 x64 machine or VM, then complete the 150% DPI and 32:9 display checks in TESTING.md. Matching Explorer's context-menu preference remains open pending a supported Windows Shell API.

## SD-028 — Portable ZIP packaging

The portable v0.5.7 download has a Windows Explorer ZIP path compatibility defect. See RELEASE_PACKAGING.md and TESTING.md for candidate checks and the acceptance gate. Preserve v0.5.7 and v0.4.0, and keep Phase 4 queued.

The GitHub artifact contains the exact v0.5.8 acceptance ZIP and SHA-256 sidecar. Signed-in GitHub users can download the outer artifact and use Windows Explorer Extract All on the inner SectorSystem-v0.5.8-win-x64.zip. Run SectorSystem.exe and confirm About shows 0.5.8. The candidate source is a714feb3d14a9ae5c2bffa89c4e4c1c2c495f810. The ZIP SHA-256 is 561010d31806481674dd7958b12ff096feda07a22d35ce462b5657ee8ed0600c. [Windows x64 candidate artifact](https://github.com/EtherealProject3D/Sector-System/actions/runs/48446671718/artifacts/16353234708)

The author verified the same GitHub download with native Explorer extraction, About, and a settings comparison. The user confirmed the extraction fix and authorized publishing the tested ZIP. Preserve that ZIP and tag its exact build source after promotion. The public asset passed the post-upload checks in RELEASE_PACKAGING.md.

The regular v0.5.8 release is public and marked latest. Its tag points to a714feb3d14a9ae5c2bffa89c4e4c1c2c495f810. Main includes the same application and packaging files plus release documentation at 76eae929dc62f2e33ee8f175b8fda0520f1c0849. The public download matched SHA-256 561010d31806481674dd7958b12ff096feda07a22d35ce462b5657ee8ed0600c. File Explorer Extract All, launch, About, and saved preferences passed on the downloaded ZIP. Resume Phase 4 only under its existing approval workflow. [GitHub release](https://github.com/EtherealProject3D/Sector-System/releases/tag/v0.5.8) · [Download the Windows x64 ZIP](https://github.com/EtherealProject3D/Sector-System/releases/download/v0.5.8/SectorSystem-v0.5.8-win-x64.zip)


## 2026-12-09 — Phase 4 Pass 1 development build

The 0.6.0-dev.1 application source is 58e94308b8e0852020f298b7e40d49d0eae45372 on feature/fm-000-foundation. SD-024, SD-026 and SD-027 are implemented. The clean Windows x64 build passed 205 core checks. Windows CI passed launch, rendered UI smoke and window persistence. The desktop test verified Details and right-pane marquee gestures. TESTING.md records the local scripted launch discrepancy and remaining pointer and display checks. [Windows CI](https://github.com/EtherealProject3D/Sector-System/actions/runs/48461580440)

Resume with hands-on acceptance of Pass 1. The next Phase 4 implementation pass requires a new sector it command. The stable public checkpoint is v0.5.8.


## 2026-12-09 — Marquee performance follow-up

Resume from 0.6.0-dev.2 on feature/fm-000-foundation. The application source with the updated smoke check is 9349aab24d5824ad9df514bfcefd99fd0e9efc8d. The Windows Debug x64 build passed 205 core checks. The 325- and 5,000-item comparison and the modifier and edge tests are recorded in TESTING.md. The prior WinUI List crash recurred. Capture a full dump if it recurs again. User confirmation of drag feel and the remaining physical desktop checks are open. The public baseline is v0.5.8.


## 2026-12-09 — Phase 4 Pass 2 baseline

Resume on feature/fm-000-foundation from 0.6.1-dev.1. Application source b1056fa2b4c9a3edd240572fcacd189b92525a23 passed the clean Windows x64 build and 205 core checks. The benchmark runner, measured values and opt-in List crash capture are in TESTING.md. The real settings file matched before and after three trials. Start-CrashCapture.ps1 was exercised on a normal List session. Use the optional ProcDump path to retain a full dump if the native crash recurs. Continue with large-directory and thumbnail performance, startup, stress and physical display checks. The stable public checkpoint is v0.5.8.

## 2026-12-09 — Hidden item appearance

Resume on feature/fm-000-foundation from 0.6.1-dev.2. Issue #3 is addressed in the folder views and search. Application source 3f57ccd7da5e2fae97d76da40d07c0ba11f85fbc passed the full Windows CI suite and candidate ZIP verification. Continue Phase 4 Pass 2 performance, crash diagnosis and physical display checks. See TESTING.md for the pane-focus smoke discrepancy and accessibility verification scope. The public baseline remains v0.5.8.

## 2026-12-09 — Large-folder and thumbnail performance

Resume on feature/fm-000-foundation at 0.6.1-dev.3. Application source 3e92a7a5a489f17f9293cd0730e6adc4923bd970 publishes folder listings in one update, cancels obsolete thumbnail requests before decode, and keeps a bounded preview cache. The 5,000- and 20,000-item benchmark and interaction results are in TESTING.md. The public baseline is v0.5.8.

Continue with startup profiling, capture a full dump if the intermittent List crash returns, and finish the physical 150% DPI and 32:9 checks.

## 2026-12-10 — Startup layout

Resume on feature/fm-000-foundation at 0.6.1-dev.4. Application source f0891aa305b90ff500f8f37c6513349cceb3d848 removes redundant startup layout and records the first frame and rendered startup contents. The local Windows measurements showed small changes in first-frame and This PC readiness. TESTING.md records the startup configurations, settings isolation, passing Windows CI and candidate ZIP. The public baseline is v0.5.8.

Continue with the Pass 2 reliability stress run. Capture a full dump if the intermittent List crash returns. Resume the physical 150% DPI and 32:9 checks when the ultrawide display is available.

## 2026-12-10 — Reliability stress

Continue from 0.6.1-dev.4 on feature/fm-000-foundation. Application source f0891aa305b90ff500f8f37c6513349cceb3d848 passed the repeat-launch, large-folder benchmark, tab open/close and small List marquee checks. Interactive switches between large folder tabs hung in three sessions, with the same WinUI and Windows UI Automation path in the native stacks. Two full dumps and one minidump are in the local Sector diagnostics directories. See TESTING.md for the scenario and scope of each capture.

Investigate the native UI Automation path and determine whether a regular desktop accessibility client can reproduce it. The earlier List crash remains open. Resume physical 150% DPI and 32:9 checks when the ultrawide display is available.

## 2026-12-10 — Large-folder List hang investigation

Continue from 0.6.1-dev.4 on feature/fm-000-foundation. The application source stays at f0891aa305b90ff500f8f37c6513349cceb3d848. At the original window size, one switch from the 20,000-item Medium Icons tab into the 5,000-item List tab rendered the listing and then repeatedly timed out during an external accessibility-tree read. Tested application and runtime alternatives did not establish a fix. TESTING.md records the controls, native crash observations, matching-symbol blocker and next isolation step. The private captures remain on the development machine.

## 2026-12-10 — Standalone WinUI List repro

Continue from 0.6.1-dev.4 on feature/fm-000-foundation. The standalone x64 fixture and independent UI Automation client are under tests/WinUiTabRepro. The plain ListView control returned items after switching. Replacing it with a horizontally scrolling GridView reproduced the post-switch stall with 5,000 List entries and 20 entries in the other tab. Its dump showed the same native path observed in Sector. A 20,000-item GridView alone also stalled and has a local minidump showing the shared WinUI and UI Automation path. See TESTING.md for the exact controls and their limits.

Repeat the reduced Wrap case on a second Windows 11 build and a newer servicing build of Windows App SDK before choosing a framework update or a Sector workaround. Keep the application version at 0.6.1-dev.4 for this testing-only pass. The public baseline is v0.5.8. Physical 150% DPI and 32:9 checks remain deferred.

## 2026-12-10 — Windows App SDK comparison

Continue from 0.6.1-dev.4 on feature/fm-000-foundation. The standalone Wrap fixture reproduced the post-switch stall with Windows App SDK 1.6.9 and 2.7.2 on the development desktop, in addition to the original 1.6 package. The current SDK's local minidump has the same WinUI and UI Automation path as the earlier Sector capture. The same reduced case stalled with all three SDKs on Windows 11 25H2 under x64 emulation. See TESTING.md for controls, startup exits and the remaining native x64 coverage.

Keep the fixture's 20-item, no-probe and plain ListView controls when testing a workaround. The next application pass should preserve horizontal List scrolling, keyboard traversal, multiselection, and native accessibility. The public baseline stays v0.5.8. Physical 150% DPI and 32:9 checks remain deferred.

## 2026-12-10 — Viewport-only horizontal List

Continue from 0.6.1-dev.5 on feature/fm-000-foundation. The List sets the native ItemsWrapGrid cache to zero and clears that override when the shared grid changes to another view. The standalone GridView passed all three paired post-switch queries, native horizontal scrolling, keyboard range selection, and focus movement. The disposable Sector A/B run passed two real 20,000-to-5,000 post-switch tree queries with the prototype and timed out in the completed baseline control.

Use TESTING.md and the fixture README to repeat the checks. Continue wider desktop coverage and separate startup-crash diagnosis. Physical 150% DPI and 32:9 acceptance remain deferred. The public baseline is v0.5.8.

## 2026-12-10 — Startup heap-corruption investigation

Resume from 0.6.1-dev.6 on feature/fm-000-foundation. Windows App SDK 2.7.2 and its required Windows SDK Build Tools version replace the previous runtime for this candidate. TESTING.md records the passing 0.6.1-dev.5 CI, the native startup comparison, the separate long-path loader limit and the retained List behavior. Private native dumps remain on the development machine.

The next reliability acceptance should cover ordinary launch and installation paths on a second native Windows 11 desktop. Physical 150% DPI and ultrawide coverage remain deferred. The public baseline stays v0.5.8.

## 2026-12-10 — Long executable path startup

Resume from 0.6.1-dev.7 on feature/fm-000-foundation. Sector uses the 2.7.2 runtime and retries a local path-too-long error through an existing short name or a temporary junction when startup reaches managed code. The retry preserves arguments and the original working directory, and removes the junction on normal exit. TESTING.md records the 0.6.1-dev.6 CI, deep-path reproduction, rendered regression, and limits of the restricted-token test.

Use Pack-WindowsRelease.ps1 with Smoke to exercise both the ordinary extracted launch and the 240-character startup. Explorer Extract All and wider native desktop acceptance remain release steps. The public baseline stays v0.5.8, and physical 150% DPI and 32:9 coverage remain deferred.

## 2026-12-10 — 0.6.1-dev.7 desktop acceptance handoff

Resume on `feature/fm-000-foundation` with the tested application at clean commit `202a4a8a8331fe1cf72b026a2bff00c923963ff4`. Windows foundation CI passed the clean x64 build, all 209 core checks, launch and the full rendered suite. The exact local ZIP passed validation and normal and 240-character extraction launch tests. The verified ZIP and checksum are saved in the shared workspace under `Sector test builds/0.6.1-dev.7-202a4a8`. [Windows CI](https://github.com/EtherealProject3D/Sector-System/actions/runs/48676361271)

Development is paused pending desktop acceptance. When the second PC is available, test Explorer Extract All, standard-user launch from normal and deep paths, and the large-folder List tab switch. When the ultrawide is available, test 150% scaling at 32:9 with both panes, narrow-pane controls, and window placement. The public baseline is v0.5.8. [Desktop acceptance queue](TESTING.md#061-dev7-desktop-acceptance-queue)

## 2026-12-10 — Search 2.0 begins

Continue on `feature/fm-000-foundation` at 0.6.2-dev.1. This slice adds type, extension, and current-folder versus subtree filters. Opening a result's location preserves the source search and selects the item in a background tab. Continue with the indexed-search design and richer filters.

## 2026-12-10 — Search result views

0.6.2-dev.2 adds a View menu to search. Details is the default and shows the containing folder in a Location column. The layout choice stays with the pane in the current session and leaves saved folder preferences intact. See the rendered checks in TESTING.md before promoting the build.

The clean application commit 240c032 passed both Windows CI workflows. The full desktop smoke and exact 240-character ZIP startup passed. [Windows foundation](https://github.com/EtherealProject3D/Sector-System/actions/runs/48687887660) [Windows release ZIP](https://github.com/EtherealProject3D/Sector-System/actions/runs/48687888208)

The user confirmed issue #3 in 0.6.1-dev.7, and the fix is queued for the next main release. The earlier candidate's second-computer and ultrawide acceptance remains deferred in TESTING.md. The public baseline is v0.5.8.

## 2026-12-10 — Indexed filename search

0.6.2-dev.3 completes the first indexed-search pass on the feature branch. Repeated searches in the same local scope can reuse a temporary in-memory index. F5 forces a scan using the current criteria and layout. See TESTING.md for the 12,000-file benchmark and Windows validation. Broader filters remain on the roadmap.

Clean application commit 096a3a0 passed Windows foundation with all 218 checks and the full rendered suite. The portable ZIP passed startup from both normal and 240-character paths. [Windows foundation](https://github.com/EtherealProject3D/Sector-System/actions/runs/48696793510) [Windows release ZIP](https://github.com/EtherealProject3D/Sector-System/actions/runs/48696793442)

## 2026-12-10 — Date and size search filters

0.6.2-dev.4 adds Date modified and File size in the existing search Filters menu. FolderSearchOptions carries inclusive local dates and exact byte bounds into the shared direct and indexed matcher. F5 uses the applied values. TESTING.md covers same-day boundaries, combined filters, validation, and refresh with unsubmitted edits.

Application commit 8e1ff34 passed all 225 core checks and the full Windows desktop smoke on local retry and in clean CI. The portable ZIP launched from normal and 240-character paths. [Windows foundation](https://github.com/EtherealProject3D/Sector-System/actions/runs/48699193215) [Windows release ZIP](https://github.com/EtherealProject3D/Sector-System/actions/runs/48699193174)

## 2026-12-10 — Pass 3 checkpoint acceptance

The clean 0.6.2-dev.4 build at 8e1ff34 passed hands-on Search 2.0 acceptance and 225 core checks. The user approved the checkpoint and the v0.6.2-dev.4 tag points to the tested application commit. The test covered combined filters, F5 with an unapplied edit, background result location and selection, returning to search, invalid bounds and current-folder scope. The second-computer and ultrawide checks remain deferred. [Pass 3 acceptance](TESTING.md#pass-3-checkpoint-acceptance--062-dev4)

## Phase 4 Pass 4 begins — 0.6.3-dev.1

The first slice adds batch rename with a preview and collision checks, and native Windows Properties. Batch rename blocks names occupied by another entry, including another selected item. Sequential numbering uses the current listing order. The tested checkpoint from Pass 3 remains v0.6.2-dev.4.

Clean application commit 1ed20c7 passed all 235 core checks and the complete Windows desktop smoke in CI. The portable ZIP passed startup from normal and 240-character paths. [Windows foundation](https://github.com/EtherealProject3D/Sector-System/actions/runs/48710877519) [Windows release ZIP](https://github.com/EtherealProject3D/Sector-System/actions/runs/48710877440)

## Batch rename undo and redo — 0.6.3-dev.2

Continue Phase 4 Pass 4 on the feature branch. Undo and redo cover batch rename in the current folder and window session. Windows file identity protects against a same-name replacement, and preflight blocks occupied destinations before replay. The initial batch keeps its existing stop-on-error behavior and records the completed portion for undo.

The clean candidate passed the interactive undo, redo and collision checks. Clean application commit 0895754 passed all 245 core checks and the full Windows desktop smoke in CI. The portable ZIP launched from both normal and 240-character paths. [Windows foundation](https://github.com/EtherealProject3D/Sector-System/actions/runs/48712459198) [Windows release ZIP](https://github.com/EtherealProject3D/Sector-System/actions/runs/48712459074)

## Pass 4 consolidated development build — 0.6.3-dev.3

The feature branch consolidates the rest of Pass 4. TransferService records the actual Shell results for clipboard paste, pane transfers, drag and drop, and recycle. More offers copy, move and delete undo and redo for the current window session. Open the destination folder for clipboard or drop history. Open the initiating folder for direct other-pane transfers and deletes. Batch rename keeps its existing commands and bindings.

Settings > Command bar controls primary command visibility. Settings > Keyboard shortcuts controls browser bindings, including optional transfer history bindings. View toggles the side inspector's Preview and Details sections. Photos use the existing preview pipeline. Text uses a bounded read and the option skips unavailable items.

Use the current application commit and the tests below for the eventual Pass 4 checkpoint review. The approved rollback tag is v0.6.2-dev.4. [Pass 4 verification](TESTING.md#pass-4-consolidated-development-build--063-dev3)

Clean application commit b580c25 passed all 260 core checks and the full rendered Windows suite locally, including title bar, Settings and clean window-state persistence. The local portable ZIP opened from normal and 240-character extracted paths. [Windows foundation run](https://github.com/EtherealProject3D/Sector-System/actions/runs/48715606928)

## Pass 4 integration and Pass 5 kickoff

PR #6 merged the approved v0.6.3-dev.3 checkpoint at b580c25 into dev at 27ed837. The PR Windows check passed. The new feature branch, feature/pass-5-distribution-updates, starts at that dev merge. The public main branch points to 76eae92 and reports 0.5.8. [Integration PR](https://github.com/EtherealProject3D/Sector-System/pull/6) [Windows PR check](https://github.com/EtherealProject3D/Sector-System/actions/runs/48716781850)

The first Pass 5 work is to reuse the verified x64 payload for the Windows installer, with About page updates, signing, and clean Windows testing in the same milestone. Start application changes at 0.6.4-dev.1. The branch kickoff retains 0.6.3-dev.3 as its application baseline. [Pass 5 scope](ROADMAP.md#phase-4-pass-5--distribution-and-updates)

## 0.6.4-dev.1 — Per-user Windows installer

The MSI installs the x64 portable payload into the current user's Programs folder, adds a Start menu shortcut and registers with Windows Installed apps. The installer and ZIP use identical app files. The installer leaves the shared profile settings folder in place. The trusted test baseline was the earlier 0.6.3-dev.3 portable payload packaged under a disposable MSI upgrade family.

Clean application commit c34f85d passed local payload comparison, fresh install, upgrade, downgrade rejection, installed startup and uninstall checks. The native lifecycle preserved the existing settings checksum. The Windows packaging workflow builds and uploads both formats separately. [Installer verification](TESTING.md#windows-installer--064-dev1)

## 0.6.4-dev.2 — About Sector Update Manager

Use Settings > About Sector to check GitHub and explicitly apply a verified stable update. Package the Windows helper into the portable ZIP and build the MSI from that ZIP. Keep the verified previous MSI for installed rollback. The portable update launches a new sibling copy and preserves the old folder. Both use the existing profile settings.

Commit 1dbb64d passed the native Windows installed and portable update and rollback tests and all 267 core checks. The live feed still reports v0.5.8 as stable. The tested upgrade pair was 0.6.4-dev.1 to 0.6.4-dev.2 with the same settings checksum across the test. [Update Manager verification](TESTING.md#update-manager--064-dev2)

## Pass 5 published Windows acceptance pair

GitHub prereleases v0.6.4-dev.3 and v0.6.4-dev.4 contain verified MSI and ZIP pairs and checksum sidecars. Use dev.3 as the starting build and opt in to test prereleases in About Sector. The live feed returns dev.4, with dev.3 available for rollback. Local tests passed both formats and preserved fixture preferences. SD-022 clean second-machine acceptance and SD-019 signing remain open. [Published acceptance steps](TESTING.md#published-windows-test-prereleases--064-dev3-and-064-dev4)

## Pass 5 integration and Pass 6 kickoff

PR #7 merged v0.6.4-dev.5 at 79fea09 into dev at 27d2d0a. The merge tree matched the Windows-tested feature branch and includes second-computer acceptance notes. The new active branch is feature/pass-6-windows-integration. Main remains at v0.5.8 and signing remains deferred. [Integration PR](https://github.com/EtherealProject3D/Sector-System/pull/7)

Pass 6 is scoped for 0.6.5. Investigate supported Windows file-manager integration, reversal to File Explorer, and modern and full context menu compatibility. The kickoff retains 0.6.4-dev.5 as its application baseline. [Pass 6 scope](ROADMAP.md#phase-4-pass-6--windows-integration)

## 0.6.5-dev.1 — File-manager default feasibility

The documented Windows defaults platform offers file and link associations. A system-wide file-manager selection and restore interface was outside the documented API surface reviewed for SD-010 and SD-011. The investigation used read-only Windows Shell metadata. Keep any future integration explicitly opt-in and scoped to Sector-owned entry points. An explicit Explorer handoff is supported by the Shell. [Decision and sources](DECISIONS.md#2026-12-11--windows-file-manager-defaults)

## 0.6.5-dev.2 — Explorer folder commands

Use Settings > File operations to explicitly add or remove **Open in Sector** from File Explorer's **Show more options** folder menu. Use the More menu in Sector's folder command bar to open the current folder in File Explorer. The Windows x64 build at dfcb04d passed 280 core checks, Windows CI rendered smoke and window persistence, and both focused handoffs. Fresh Windows 11 profiles passed add, invoke, and remove for the ZIP and MSI, including exact-folder targeting and unchanged folder defaults. SD-012 context menu compatibility and deferred signing remain outstanding. [Evidence](TESTING.md#explorer-folder-commands--065-dev2)

## Pass 6 verification complete — 0.6.5-dev.2

SD-012 passed on the Windows 11 x64 desktop for right-click, Shift+F10, two-item targeting and Escape in both Details panes. Sector keeps the native full menu through IContextMenu. The supported Windows 11 extension mechanism adds verbs inside Explorer's modern menu, and the public API review found no way to host that menu inside Sector. The application version remains 0.6.5-dev.2. The approved [v0.6.5-dev.2](https://github.com/EtherealProject3D/Sector-System/tree/v0.6.5-dev.2) checkpoint is at dfcb04d. Main stays at v0.5.8 and signing remains deferred. [Verification](TESTING.md#sd-012-native-context-menu-acceptance--065-dev2) · [Decision](DECISIONS.md#2026-12-11--sd-012-native-context-menu)

## 0.6.5 Windows x64 release candidate

PR #8 merged Pass 6 and the 0.6.5 candidate into dev at cb3f001. The clean ZIP and MSI passed Windows CI, local File Explorer extraction, normal and 240-character launches, large-folder checks, and installed and portable upgrade and rollback against 0.6.4-dev.4. Use the listed hashes for the exact locally tested packages. The user later reported that both candidate packages passed on a second computer and approved stable promotion. Signing and physical DPI and ultrawide checks remain deferred. [Verification and checksums](TESTING.md#065-windows-x64-candidate-acceptance)

## 0.6.5 stable release published

PR #10 promoted v0.6.5 to main at 8d5947c. The public [v0.6.5](https://github.com/EtherealProject3D/Sector-System/releases/tag/v0.6.5) release tag identifies the accepted application commit cb3f001. The published ZIP and MSI plus their SHA-256 files are the exact Actions packages accepted on the second computer. Stable Update Manager discovery works for both package types. Preserve v0.5.8 and all earlier checkpoints. [Published hashes and evidence](TESTING.md#065-published-windows-x64-release)

- **Download**. [Windows x64 MSI](https://github.com/EtherealProject3D/Sector-System/releases/download/v0.6.5/SectorSystem-v0.6.5-win-x64.msi) · [MSI checksum](https://github.com/EtherealProject3D/Sector-System/releases/download/v0.6.5/SectorSystem-v0.6.5-win-x64.msi.sha256) · [Portable ZIP](https://github.com/EtherealProject3D/Sector-System/releases/download/v0.6.5/SectorSystem-v0.6.5-win-x64.zip) · [ZIP checksum](https://github.com/EtherealProject3D/Sector-System/releases/download/v0.6.5/SectorSystem-v0.6.5-win-x64.zip.sha256)
- **Second computer**. The user reported **ZIP pass** and **MSI pass** for the exact Actions candidate later published and approved the release. [Accepted candidate run](https://github.com/EtherealProject3D/Sector-System/actions/runs/48910953306#artifacts)
- **Issue #3**. The fix dimming hidden-item icons and thumbnails while keeping names readable shipped in v0.6.5. [Issue #3 is closed as completed](https://github.com/EtherealProject3D/Sector-System/issues/3). [Release confirmation](https://github.com/EtherealProject3D/Sector-System/issues/3#issuecomment-7642224993)

### Deferred work

- Evaluate release signing and verify the signed MSI and ZIP delivery path when signing resumes. [Signing roadmap](ROADMAP.md#windows-release-signing)
- Run the physical Windows desktop acceptance at 150% DPI and on the 32:9 ultrawide when the hardware is available. [Display checklist](TESTING.md#329-ultrawide-at-150-scaling)

## 0.6.6 stable release and live progress test

[v0.6.6](https://github.com/EtherealProject3D/Sector-System/releases/tag/v0.6.6) is public and latest stable. PR #14 promoted the tested source to main at 603d5d9. The tag identifies package commit c6edc89. The public ZIP, MSI, and checksum files passed fresh-download and startup tests. The installed copy initially stayed at 0.6.5 for the live progress test. See the local installation handoff below for the outcome. Signing, physical 150% DPI, and 32:9 ultrawide checks remain deferred. [Published verification](TESTING.md#066-published-windows-x64-release)

## v0.6.6 installed locally after the progress-bar test

The progress bar worked during the attempted update from the installed v0.6.5 copy. That updater canceled the transfer at its five-minute limit. The installed copy was upgraded manually using the verified MSI from the stable v0.6.6 release commit c6edc89. Windows Installer succeeded and Sector launched from the main installation. The settings file, separate v0.6.6-dev.1 portable executable, and its desktop shortcut all matched their original checksums. Open **Sector System** from Start for stable v0.6.6. The desktop dev shortcut still opens the separate portable build.

The v0.6.6 updater allows a transfer to continue while data arrives. Signing, 150% DPI, and 32:9 ultrawide testing remain deferred. [Stable release](https://github.com/EtherealProject3D/Sector-System/releases/tag/v0.6.6) · [Verification](TESTING.md#066-published-windows-x64-release)

## v0.6.6 slow-download check passed

The clean v0.6.6 updater kept receiving bytes past five minutes on a throttled local connection. It reached 91% at 5:00.6, verified the download, and staged the complete package in 5:26.2. The installed copy, settings, portable dev build, and desktop shortcut were verified unchanged by checksum. The test stopped before launching the installer. [Test details](TESTING.md#v066-local-download-beyond-five-minutes)

## 0.6.7-dev.2 on feature/sector-067-stabilization

Resume at application commit d495bdb or the later documentation commit on this branch. The branch starts from dev at 1efb662. The separate folder-default prototype remains on feature/folder-double-click-prototype. The single-pane preference was restored after testing. The regular release is still v0.6.6. Confirm the reported 7-Zip Add to archive failure with the original workload before integration. [Desktop and CI results](TESTING.md#067-dev2-search-and-native-menu-stabilization)

## 0.6.7-dev.3 on feature/sector-067-stabilization

Resume from application commit c4241ee and its documentation follow-up. The Windows build supports folder-background menus, selection-aware result menus across directories, merged Properties and dark popups. Both GitHub workflows passed. Direct dual-pane checks passed locally while the automated right-sidebar focus assertion failed twice here. Follow up on the first-open delay, keyboard focus and the theme compatibility decision. Check the original 7-Zip workload. Leave the folder-default experiment isolated and stable v0.6.6 unchanged. [Test details](TESTING.md#067-dev3-windows-context-menus)

## 0.6.7-dev.4 on feature/sector-067-stabilization

Resume at e09c078 and the documentation follow-up. ExplorerFolderIntegration and SettingsWindow now support user-initiated folder activation and restoration. See ExplorerIntegrationChecks, Test-FolderDoubleClick.ps1, the Windows release ZIP workflow and [verification](TESTING.md#067-dev4-folder-double-click). No test flag is needed. The user will enable the option personally. Never opt in for them during development checks.

For this PC, deploy future verified builds into separate versioned folders under %LOCALAPPDATA%\Programs\SectorSystemDev and update the existing Sector System Dev desktop shortcut after checking the payload. Leave the stable installation, Win+E and older registered copies intact. A folder override refers to its executable directly and stays with that build until restored. The user can choose Restore File Explorer before enabling the next build.

Pending checks include a physical desktop double-click, the original 7-Zip workload, first-open menu latency and the optional theme functions. The Settings title has a pre-existing stray character before the separator. Signing, 150% DPI and 32:9 checks remain deferred. Keep main on v0.6.6 until explicit promotion approval.

## 0.6.7-dev.5 on feature/sector-067-stabilization

Resume from application 80dffda and its docs follow-up. The user confirmed dev.4 desktop double-click and Restore File Explorer. MainWindow starts ShellMenuWarmup after initial navigation. BrowserPane and ShellContextMenu share the production request path with PerformanceBaseline through the popup boundary. See [the benchmark and rollback switch](TESTING.md#067-dev5-first-right-click) and [design](DECISIONS.md#2026-12-19--first-native-menu).

Sector System Dev launches the verified 0.6.7-dev.5-80dffda folder. The previous shortcut is backed up under %LOCALAPPDATA%\Programs\SectorSystemDev as 0.6.7-dev.4-e09c078-desktop-link.backup. Keep dev.4, which still owns the user's folder activation. Changing copies is an explicit user choice via Restore File Explorer followed by Use Sector to open folders in the desired copy. Leave stable v0.6.6 and Win+E alone.

Next collect the user's first right-click experience through the dev shortcut and retest the original 7-Zip archive workload. For a slow case, record type and time since launch. Immediate right-click can preempt preparation. Signing, physical 150% DPI and 32:9 remain deferred.

## 0.6.7-dev.5 — Dev shortcut and folder activation

Deployment tooling 5d8b451 supersedes the earlier instruction to leave folder activation on dev.4. Both the desktop shortcut and active folder default now point to the verified dev.5 executable from 80dffda. Keep dev.4 available for rollback and for the separate right-click Open in Sector command, which still points there.

Windows CI passed. The local rendered check again stopped at right-pane keyboard focus, including on the existing dev.5 executable. Track separately.

On every requested shortcut update verify the versioned payload first, then run `./scripts/Update-DevShortcut.ps1 -Executable $verifiedDevExe` from PowerShell 7. Check FolderCommandMatches for the active opt-in and verify a test folder opens in the new copy. A false result after restoration or another user choice means leave their default alone. Never change the shortcut first. The optional PreviousRegisteredExecutable parameter was only needed to reconcile the pre-existing dev.4 to dev.5 mismatch. [Checks](TESTING.md#dev-shortcut-and-folder-activation)

## 0.6.7-dev.5 — Both Explorer commands follow verified dev deployments

Tooling 87f037a supersedes the previous instruction to leave Open in Sector on dev.4. The desktop shortcut, double-click and Open in Sector now use the verified 80dffda build. Keep the older copy for rollback. The application code and version are unchanged.

For the next verified build use PowerShell 7 and run `./scripts/Update-DevShortcut.ps1 -Executable $verifiedDevExe` before any manual shortcut edit. Check FolderCommandMatches and ContextCommandMatches for the respective enabled commands. Respect either opt-out and any different registered copy. The one-time PreviousContextExecutable argument was only for the pre-existing mismatch. Verify the registered verbs and Settings after deployment. [Test evidence](TESTING.md#open-in-sector-dev-shortcut-migration)

## 0.6.7-dev.6 on feature/sector-067-stabilization

Resume at 35d8f6e and the documentation follow-up. VerifyPaneChromeAsync in MainWindow.xaml.cs now synchronizes the four keyboard focus transitions with the routed event before checking ownership. The dev.5 failure was reproduced and traced to assertion timing. Retain the three-second failure bound, descendant check, pre/post-resize checks and command routing assertions. [Verification](TESTING.md#067-dev6-dual-pane-focus-verification)

Sector System Dev and both enabled Explorer commands now use 0.6.7-dev.6-35d8f6e. Keep earlier copies for rollback. For subsequent verified dev updates use scripts/Update-DevShortcut.ps1 with the new executable. Respect both independent opt-ins. Stable remains v0.6.6. Signing, physical 150% DPI and 32:9 checks remain deferred.

## 0.6.7-dev.7 on feature/sector-067-stabilization

Resume from the feature branch head. Application e07f158 adds one bundled-file query to ShellMenuWarmup after the existing folder preparation. Leave the 250 ms head start, cancellation, local-path guards and per-request menu creation intact. SECTOR_DISABLE_MENU_WARMUP=1 disables both queries in a diagnostic process. NativeMenuTheme and PerformanceBaseline expose applied mode for tests. SettingsWindow fixes the separator. The title-bar test waits for all five tab opens and includes more duplicate-state diagnostics. Commit 8c993e6 only changes the hosted contrast test and workflow.

[Desktop comparison and checks](TESTING.md#067-dev7-visible-first-menu) include visible first menus in Explorer, dev.6 and dev.7. The user confirmed 7-Zip on dev.6. Check everyday first clicks next. If a lag persists, identify the target extension, time since launch and whether the theme changed. Distinguish a ready worker from an immediate request before adjusting startup work. Keep real menu commands and selection fresh.

The verified versioned dev.7 copy, desktop shortcut and both previously enabled Explorer commands agree. Keep the dev.6 copy and shortcut backup for rollback. Use scripts/Update-DevShortcut.ps1 for future verified deployments. The separate MSI already reported dev.6 during this pass. Do not assume the local installed copy matches public v0.6.6. No changes to that installation, Win+E, dev or main. No checkpoint tag or release. Signing, physical 150% DPI and 32:9 checks remain deferred.

## 0.6.7-dev.8 on feature/sector-067-stabilization

Resume from the feature branch head. Clean application 342dcc3 supersedes the dev.7 post-navigation delay. Program starts ShellMenuWarmup once after runtime initialization. It queries the executable, bundled PNG and Assets in sequence on one dedicated STA. Preserve cancellation, local-path guards, the process-only opt-out and fresh menu construction for real selections. PerformanceBaseline and scripts/Measure-Performance.ps1 now support reproducible startup tests for five file types plus folders.

[Results and validation](TESTING.md#067-dev8-first-right-click-after-startup) separate immediate preparation from visible clicks after startup. The clearest gain is the immediate request. The user confirmed improved responsiveness in daily use. If the rounded-selection assertion returns, trace the row presenter and phase-one callback before changing application behavior. No confirmed persistent selection issue.

The dev shortcut, default folder action and Open in Sector were verified with 0.6.7-dev.8-342dcc3. Keep dev.7 and the shortcut backup for rollback. Use scripts/Update-DevShortcut.ps1 for future verified builds and honor independent opt-outs. No release, tag, integration, stable or Win+E changes. The user confirmed [150% DPI and 32:9 ultrawide passed](TESTING.md#329-ultrawide-at-150-scaling) on December 24, 2026. Signing remains deferred.

## 0.6.7-dev.9 on feature/sector-067-stabilization

Resume at the feature branch head. Application commit c1e231a adds ViewFilter, PaneViewModel and BrowserPane changes for live filtering in folders and search. A pane keeps its own working filter through F5. Only an explicit Remember choice saves a path via SettingsService. Exclusions win over includes. Clear filters also removes a remembered rule. Opening a search result's location can reveal that item without erasing a saved filter.

SidebarPanel.QuickAccess and SidebarEditor handle folder-only pinning, deduplication, restoring hidden entries and ordering. Drop on the Quick access heading in either sidebar. Folder rows remain file transfer targets. Use Pin to Quick access in Sector in the native menu to distinguish it from the Shell's own pin command.

[Verification and open check](TESTING.md#067-dev9-view-filters-and-quick-access) cover 313 checks, Windows UI and ZIP, both CI workflows and desktop deployment. Sector System Dev and both enabled Explorer commands point to 0.6.7-dev.9-c1e231a. Retain the dev.8 directory and backup shortcut. The separate installed copy still reports dev.6. Leave Win+E unchanged. Next check a physical drag from File Explorer onto the heading. Signing remains deferred. No tag, integration merge or release was requested.

## 0.6.7-dev.10 on feature/sector-067-stabilization

Continue at the feature head. Clean application 4437f25 supersedes both intermediate dev.10 revisions. Review [performance notes](PERFORMANCE.md) and [timings and tests](TESTING.md#067-dev10-selection-and-quick-access). Selection no longer runs full clipboard, view and history updates. BrowserPane keeps the existing item menu, and exposes a new changed-target benchmark. Shell diagnostics are optional via a callback. Keep the shared Shell code independent of the desktop logger.

DragDropSupport identifies the current local drag. SidebarPanel applies ordinary pins and reorder requests after completion. MainWindow.QuickAccess handles very fast mouse movement across a pane with an explicit release over the same target. Do not restore the old cursor-on-cancel heuristic. Drop files on actual folder rows for transfers and folders on the Quick access heading to pin.

Keep the dev.9 copy and shortcut backup. Ask for everyday feedback on selection and repeated folder menus, including a fresh launch, and the ease of hitting the heading. A physical hover and an external Explorer drag are still unconfirmed. If a long delay returns, compare request and Shell timings using local opt-in diagnostics. No release or checkpoint was requested. Keep signing deferred and leave dev, main, the separate installation and Win+E alone.

## 0.6.7-dev.11 on feature/sector-067-stabilization

Continue at the feature head with app commit a183b14. [Verification](TESTING.md#067-dev11-quick-access-and-intermittent-delays) covers Compact pinning, the mouse fallback, packaging and both Explorer commands. The local shortcut points to 0.6.7-dev.11-a183b14. Keep the dev.10 folder and shortcut backup. The separate installed copy still reports dev.6. Win+E is unchanged. No release or promotion.

Next confirm physical drag feedback and test the first launch after a reboot when convenient. Investigate intermittent delays with the [opt-in timing procedure](PERFORMANCE.md) if they recur. The executable and settings used in the field matter. Rapid automated clicks underestimate the native menu cost after pauses. Signing remains deferred.

## 0.6.7-dev.12 on feature/sector-067-stabilization

Continue from the feature head with application commit 9dde25a. The original report concerned dropping between existing pins. SidebarPanel now resolves pin edges and transfer centers from the current row. MainWindow routes a confirmed pin to SidebarEditor by anchor ID. The line never receives input. [Verification](TESTING.md#067-dev12-quick-access-insertion) covers positioning and the remaining manual checks.

Sector System Dev and both enabled Explorer commands use 0.6.7-dev.12-9dde25a. Preserve the dev.11 backup, the separate installed app, Win+E and stable v0.6.6. Confirm sustained physical line tracking, Escape and a center transfer with disposable folders. Signing remains deferred.

## 0.6.7-dev.13 on feature/sector-067-stabilization

Continue at the feature head with clean application commit 6be1baa. The user accepted Quick access insertion and reported serious interaction delays. [Desktop timings](TESTING.md#067-dev13-responsiveness-recovery) and the [profile](PERFORMANCE.md) document the UI Automation load. The test client contributed to the measured stalls. The original user's precise trigger remains unknown. Keep folder and search row metadata accessible. Preserve the actual native menu. Its first query is the main remaining delay in this scenario.

The shortcut and both opted-in Explorer actions use 0.6.7-dev.13-6be1baa. Retain the dev.12 directory and backup link. Leave the separate installed dev.6, Win+E and stable main v0.6.6 alone. No release or tag. Signing stays deferred. Next verify ordinary physical use, first right-click after startup and after pauses, and screen reader output.

## 0.6.7-dev.14 and unsigned 0.6.7 candidate

Development is on feature/sector-067-stabilization at app commit c5af8bd. The desktop shortcut and both previously enabled Explorer commands point to 0.6.7-dev.14-c5af8bd. Keep dev.13 and its backup link. The separate installed dev.6 and Win+E remain unchanged.

The intended release build is a3569db on feature/v0.6.7-release-candidate. [Validation and exact hashes](TESTING.md#067-dev14-and-067-release-candidate) cover the folder icon fix, filter and performance checks, both Windows packages, Explorer extraction and isolated v0.6.6 updates. Use the local four-file Release folder under SectorSystem-v0.6.7-a3569db. Do not use the earlier build or retag a documentation commit.

## 0.6.7 published

The user approved the [regular release](https://github.com/EtherealProject3D/Sector-System/releases/tag/v0.6.7). The stable merge is fcfc918, the integration merge is c787146 and the annotated tag resolves to the clean application commit a3569db. Both public Windows x64 downloads and both SHA-256 files match the approved local files. [Release evidence](TESTING.md#067-public-release) covers launch and the live updater.

Resume from current dev for new work. Keep the separate dev.14 shortcut, installed copy and opted-in Explorer actions independent. Preserve the tag and public assets. Keep signing deferred. Monitor Compact Quick access layout and first native menu timing if new reports come in.

## 0.6.8-dev.1 automatic icons and Show thumbnails

Resume on feature/sector-068-icons from dev f02bb76. Application commit f12495c supersedes 00c6adf. The new local worktree is the Sector-068 subfolder of the File Explorer workspace. Existing artwork in the original checkout is untouched. No integration merge, stable change, release or tag.

AssociationWatcher, ShellIconPixels and ShellIcon refresh open views after Windows association notifications. BrowserPane and Settings share PhotoThumbnails for backward compatibility. PreviewService handles media and PDF previews with file icon fallback. The independent Preview pane retains its own behavior.

[Verification](TESTING.md#068-dev1-icons-and-thumbnails) and [benchmarks](PERFORMANCE.md#068-dev1-icons-and-thumbnails) cover the Windows build, shortcut, both enabled Explorer actions and previous dev.14 comparison. The previous build and shortcut backup remain available. The [association test](TESTING.md#068-dev1-disposable-association-test) passed in both directions on a disposable Windows 11 desktop. The app and local defaults were unchanged. Provider-dependent PDF and audio artwork remain field checks. Leave signing deferred.
