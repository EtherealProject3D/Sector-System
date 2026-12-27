# Roadmap

Recovered approvals from File Explorer planning and the explicit Work handoff are recorded below. The full original planning transcript is not available in this environment; unverified visual mockup details are not treated as approvals.

| ID | Scope | Status |
|---|---|---|
| FM-000 | Project initialization, branding, architecture, shared coordination, build/launch foundation | Branding integrated; prior local build/launch and basic browsing confirmed; updated UI/settings acceptance pending |
| FM-001 | Navigation: address bar, browsing, navigation controls and error behavior | Back/Forward/Up/Refresh and per-pane history implemented; CI build/31 checks/launch smoke passed; interactive verification pending |
| FM-002 | This PC dashboard and drives | Drives-only adaptive cards implemented; Known Folder duplication removed by user request; updated interactive acceptance pending |
| FM-003 | Configurable startup behavior | This PC/custom startup and unavailable-folder fallback implemented; CI build/59 checks/launch/save smoke passed; interactive verification pending |
| FM-004 | Independent tabs and up to two panes | Independent history/focus, live folder titles, keyboard tab controls and preserved pane views implemented; CI build/31 checks/launch smoke passed; interactive verification pending |
| FM-005 | Configurable Known Folders | Custom shortcut editor, independent labels/order/visibility and Follow Windows resets implemented; CI build/87 checks/launch/save smoke passed; interactive verification pending |
| FM-006 | Configurable sidebar | Draft-based add/rename/reorder/hide/remove folder shortcuts and offline error handling implemented; CI build/87 checks/launch/save smoke passed; interactive verification pending |
| FM-007 | Window size, position and state persistence | DPI/monitor-safe normal bounds, maximized state and opt-out implemented; CI build/59 checks/launch/save smoke passed; interactive verification pending |

| FM-008 | Appearance, custom shortcut icons and blue generic folders | Implemented; persistent palette/mode/icon options and cropped derivatives; visual acceptance pending |
| FM-009 | File icons and media thumbnails | [0.6.8-dev.1](TESTING.md#068-dev1-icons-and-thumbnails) refreshes Shell associations and shares Show thumbnails across views. Local PNG, MP4 and [live icon changes in both directions](TESTING.md#068-dev1-disposable-association-test) passed. Other preview providers remain field checks. |

| FM-010 | Explorer-style item views, native item menus and opening | Eight views, Details metadata/sort, classic Shell menus, guarded rename and double-click/Enter opening implemented; native/visual acceptance pending |

| FM-011 | Filesystem drag/drop and sidebar item options | Native copy/move engine, deferred payloads, preflight, keep-both collisions and selected shortcut context options implemented; pointer/external app acceptance pending |

## Version milestones

The first three entries classify historical development. The approved 0.4.0 milestone is tagged. Pass 3 starts with 0.5.0-dev.1. Initial distribution is unpackaged.

| Version | Milestone |
|---|---|
| 0.1.0 | Initial application foundation |
| 0.2.0 | Core browsing, tabs, dual panes, and customization |
| 0.3.0 | Native icons, thumbnails, file operations, and Explorer-style interactions |
| 0.4.0 | UI polish Passes 1 and 2, dedicated Settings, desktop stabilization, and version management |
| 0.5.0 | Planned Pass 3 advanced usability features |
| 1.0.0 | First fully accepted stable release |

## FM-000 exit gates
- Shared docs and feature/dev branch workflow established.
- WinUI project compiles on Windows with actual logged evidence.
- Application visibly launches; UI smoke checks pass.
- Tabs and pane architecture demonstrate independent state.
- Known Folder architecture honors Windows redirection and Sector-only overrides.
- Original logo assets preserved and application icon derivative integrated.
- All blockers and unfinished milestones documented; no unverified stable promotion.

## Local acceptance checkpoint — 2026-12-07
User confirmed basic folder browsing, independent tabs and single/dual-pane behavior in the locally built foundation. Original-logo icon integration and browser polish are now implemented on the feature branch. Full acceptance for advanced navigation errors/keyboard commands, settings restart/cancel, window restoration and updated branding remains tracked in TESTING.md. No stable release is approved.

## Explorer-familiar revision — 2026-12-07
FM-002 now means drives-only This PC with responsive capacity cards; Known Folder/custom shortcuts are sidebar-only by explicit user correction. Native Windows Shell icons and compact tab/navigation chrome are implemented on the feature branch. Updated interactive review remains pending; historical dashboard-folder acceptance statements are superseded.

## Explorer parity boundaries
The user wants Explorer familiarity with Sector's optional theme/blue-folder differences. Current work adds familiar view choices and actual classic Shell item menus; it does not establish Windows 11 compact-menu, multi-selection command, column manipulation or full undo parity. Track remaining interactions explicitly instead of describing the app as an exact Explorer clone.


UI acceptance follow-up: custom control accents, compact-row clipping, independent right sidebar and pointer-position menus implemented; Windows full build/launch, 132 checks and rendered UI smoke passed; local user acceptance remains required.


Pane layout follow-up: full-height sidebars and draggable per-tab split with center snap/keyboard reset implemented; compile/render and physical drag acceptance tracked in TESTING.

Windows compilation, launch, 132 core checks and expanded full-height/sidebar/snap resize smoke passed; physical pointer acceptance remains pending.


Folder-view follow-up: persist explicit folder layouts across restart, apply on successful visits in any pane/tab, Medium default, Settings > Folder views default chooser; viewport-height fix now targets outer TabView alignment. Core 144 passed; full Windows and local acceptance tracked in TESTING.

Windows full compilation, launch, 144 core checks and expanded viewport/layout/navigation smoke passed; user visual and settings-dialog acceptance remain pending.


Next interface candidates from screenshot review include clipboard and file commands, breadcrumbs, a shared status bar and sidebar separator alignment.

## Interface polish priorities

1. Carry Sector’s accent through dialogs and verify the actual popup controls.
2. Add a compact command bar with context-aware Cut, Copy, Paste, Rename, Delete and Sort. Keep New folder available.
3. Show navigable breadcrumbs with a click-to-edit full path and Ctrl+L.
4. Consolidate item counts, selection details and brief operation feedback in one status area.
5. Align sidebar group separators and review padding, keyboard focus and narrow dual-pane layouts at 150% scale.

The command bar, clickable breadcrumbs, combined status area and responsive sidebar pass are implemented on the foundation branch. Desktop acceptance remains open for clipboard interoperability, file confirmations and narrow layouts at 150% scale.


## Sector polish roadmap

Planning checkpoint: 2026-12-08. SP items extend the FM foundation milestones. The dedicated Settings window is an approved design decision. Other SP items are proposals. Implement incrementally after the user says “sector it.”

Preserve the native Windows 11 feel, Sector branding and blue folder art, native special-folder/drive/file icons, drives-only This PC, independently navigable sidebars and panes, customizable accents, and saved per-folder views with Medium icons as the default. Keep the interface compact and check both laptop and 32:9 layouts at 150%.

### Pass 1 — Interface foundation

| ID | Scope | Starting point |
|---|---|---|
| SP-017 | Separate resizable, non-modal Settings window, Ctrl+comma, category navigation, Apply/OK/Cancel, live appearance preview with rollback, per-category defaults, separate placement, two-column shortcut editor with drag and keyboard reorder | **Implemented on the feature branch.** Reuses the existing draft editor, icon pickers, location modes and settings migration. See TESTING.md for verification. |
| SP-001 | Integrate tabs into the title bar, reduce duplicate branding, distinguish active tabs and preserve dragging, Snap and caption buttons | **Implemented on the feature branch.** Existing TabView uses a designated Windows drag area and reserves the native caption insets. Desktop acceptance is tracked in TESTING.md. |
| SP-007 | Left-align New, Cut/Copy/Paste, Rename/Delete, Sort/View and overflow with separators | **Implemented on the feature branch.** Commands are grouped on the left. View is in the command bar and folder background menu. Selection-aware enablement and group overflow remain per pane. The user confirmed the command bar looks and feels good in local use. |
| SP-021 | Define the address field boundary, click blank space to edit, handle long paths, preserve ancestor crumbs and Ctrl+L/Enter/Escape | **Implemented on the feature branch.** The bordered field replaces the pencil with a clickable edit area. Long labels trim and earlier folders stay available through breadcrumb overflow. See TESTING.md. |
| SP-003 | Add a subtle active-pane accent and align pane toolbar heights | **Implemented on the feature branch.** The accent follows shortcut ownership and the browser toolbars share sizing. See TESTING.md for desktop checks. |
| SP-004 | Subtle column separators with wider hit targets, aligned readable rows, numeric size alignment, clear sort indicators, reordering and header visibility menu | **Implemented on the feature branch.** Widths follow stable column IDs. Column order and visibility persist, and older width preferences carry forward. See TESTING.md. |
| SP-022 | Separate visibility for hidden and protected operating system files, both off by default, with a warning for protected files | **Implemented on the feature branch.** Folder views settings apply across open listings. The System attribute takes precedence over Hidden, and explicit folder shortcuts still open. See TESTING.md. |

### Pass 2 — Customization and visual refinement

- **SP-002 — Implemented on the feature branch.** The sidebars save independent widths, icon-only and tree modes, and group choices. Optional folder trees are loaded on demand. Drive labels include the available volume name and drive letter. See TESTING.md.
- **SP-008 — Implemented on the feature branch.** Compact, Standard and Comfortable spacing applies across lists, Details, sidebars and browser toolbars. The saved compact flag migrates on load. See TESTING.md for verification.
- **SP-014 — Implemented on the feature branch.** Accent presets and custom swatches, optional rounded selection and alternating Details rows, and focus and disabled contrast. Includes SP-019.
- **SP-006 — Implemented on the feature branch.** Readable filenames with full names on hover, proportionate thumbnails, and Ctrl+wheel sizing in icon views.
- **SP-018 — Implemented on the feature branch.** Shared status bar view shortcuts and sizing follow the active pane and wrap alongside counts, selected size and feedback.

### Pass 3 — Advanced usability

- **SP-005** Keep native Windows item context menus and follow the user's Windows style preference where the Shell supports it. Items currently open the native full menu through `IContextMenu`. Hosting File Explorer's modern menu and inheriting its style choice are blocked on a supported Windows API.
- **SP-009 / SP-010 / SP-020** Implemented in 0.5.0-dev.3. Tab drag reorder, tab context actions, location icons, optional names, and middle-click to open folders in a background tab. See TESTING.md for verification.
- **SP-013** Implemented in 0.5.0-dev.7. Classic list and cards for This PC, with shared drive labels, capacity and wrapping.
- **SP-023** Implemented in 0.5.0-dev.6. Cancellable file and folder name search across the active folder and its subfolders, with results in the same pane.
- **SP-024** Implemented in 0.5.0-dev.7. Copy or move selection to the other pane using the Windows transfer engine and existing collision behavior.

Future candidates: SP-011 file operation progress, SP-012 optional preview pane and SP-016 subtle animations.

## SD-028 — Windows ZIP packaging hotfix

The user accepted the v0.5.8 distribution hotfix after Windows Explorer verification. The release uses the accepted archive. This is separate from the six approved Phase 4 development passes. See [RELEASE_PACKAGING.md](RELEASE_PACKAGING.md).

## Phase 4 Pass 1 — Core usability and visual fixes

The v0.6.0 milestone groups SD-024 marquee selection, SD-026 folder icon sizing, and SD-027 icon-grid and filename alignment. The first candidate is 0.6.0-dev.1. Acceptance covers desktop pointer operation, eight views, three densities, and display scaling.

## Phase 4 Pass 2 — Performance and reliability

The v0.6.1 milestone covers SD-001 large-folder loading and virtualization, SD-002 thumbnail caching and memory, SD-003 startup, SD-020 crash diagnostics, SD-021 stress and regressions, and SD-023 high-DPI and ultrawide acceptance. The 0.6.1-dev.1 increment established measurements and opt-in crash capture. The 0.6.1-dev.3 increment reduces large-folder publication and thumbnail queue delays. The 0.6.1-dev.4 increment removes redundant startup layout and measures first-frame and startup readiness. SD-021 stress exercised startup, large folders and tab operations. The large-folder List workaround passed the targeted repro and awaits second-computer acceptance. The follow-up reproduced it after one switch and documented which changes failed to resolve it. A standalone test with a horizontally scrolling GridView reproduced the post-switch stall without Sector code. The reduced standalone case also stalled under Windows App SDK 1.6.9 and 2.7.2, including on Windows 11 25H2 under x64 emulation. The 0.6.1-dev.5 candidate uses viewport-only List realization and passed the reduced hang repro and two completed Sector comparison runs. The 0.6.1-dev.6 candidate moves to Windows App SDK 2.7.2 after local reproduction of the native startup heap crash. In local testing it passed all 20 launches at the tested path lengths below the separate loader limit. The 0.6.1-dev.7 candidate addresses the separate 240-character startup case with a local short-path retry and adds it to portable ZIP verification. Continue broader reliability acceptance. [SD-023 passed](TESTING.md#329-ultrawide-at-150-scaling) for 150% DPI and 32:9 ultrawide, confirmed by the user on December 24, 2026. Capture a full dump if the intermittent List crash returns. [Testing](TESTING.md#phase-4-pass-2-baseline--061-dev1)

## Phase 4 Pass 3 — Search 2.0

The first development slice, 0.6.2-dev.1, adds scope, file and folder type, and extension filters to recursive name search (SD-007 and SD-008). The Open file location action opens a background tab and highlights the result while keeping the source search open (SD-025). 0.6.2-dev.2 adds the Search View menu with all eight layouts and a Location column in Details. 0.6.2-dev.3 adds a temporary local filename index and a repeat-query benchmark (SD-009). 0.6.2-dev.4 adds inclusive Date modified and File size filters to direct and indexed search.

## Phase 4 Pass 4 — Advanced file management

0.6.3-dev.1 starts SD-004 batch rename and SD-005 native file and folder Properties. Batch rename previews literal text replacements or numbered names before applying. It preserves file extensions and checks collisions against the whole folder.

0.6.3-dev.2 adds SD-006 undo and redo for batch renames. 0.6.3-dev.3 adds history for native copies, moves and recycled deletes, finishes SD-013 and SD-014 with command visibility and shortcut assignment in Settings, and adds the optional inspector panes for SD-015 and SD-016. See [Pass 4 verification](TESTING.md#pass-4-consolidated-development-build--063-dev3).

## Phase 4 Pass 5 — Distribution and Updates

The 0.6.4 milestone covers four related tasks.

| ID | Task |
| --- | --- |
| SD-017 | Native Windows installer |
| SD-018 | Update Manager in About Sector |
| SD-019 | Executable and installer code signing |
| SD-022 | Clean Windows installation compatibility |

0.6.4-dev.1 starts SD-017 with a per-user MSI generated from the verified portable ZIP. The installer and portable build share the same x64 payload and application identity.

0.6.4-dev.2 starts SD-018 with manual GitHub release checks, verified downloads and rollback in About Sector for installed and portable copies.

Start from the x64 payload and version metadata used by the verified portable ZIP. Build the installer and updater around the same application payload, with settings preservation and rollback for both installer and portable users. Cover install, upgrade, removal, restore, and fresh-download launch using the Windows release acceptance procedures. Track signing provider access and publisher verification alongside the packaging work. [Windows release acceptance](RELEASE_PACKAGING.md)

## Phase 4 Pass 6 — Windows integration

The 0.6.5 milestone covers the Windows Shell integration work.

| ID | Task |
| --- | --- |
| SD-010 | Evaluate optional Windows file-manager integration |
| SD-011 | Verify a supported way to restore File Explorer for any supported opt-in integration |
| SD-012 | Complete. Verified the native full menu in both panes. Documented the supported Windows API boundary for the modern menu. |

0.6.5-dev.1 records the SD-010 and SD-011 feasibility result. The documented Windows default-app platform covers file and link types. Its supported interfaces offer no system-wide file-manager selection or restore operation. [Decision and sources](DECISIONS.md#2026-12-11--windows-file-manager-defaults)

0.6.5-dev.2 adds explicit folder commands in both directions. **Open in Sector** is opt-in from Settings > File operations. **Open in File Explorer** is in the folder command bar's More menu. Disposable Windows 11 profiles verified add, invoke, and remove for the ZIP and MSI and confirmed the default folder action still opened File Explorer. SD-012 verified native full-menu placement, multi-selection and Escape in both panes. The documented Explorer extension API adds commands to Explorer's modern menu. Sector retains the native full menu. [Explorer acceptance](TESTING.md#explorer-folder-commands--065-dev2) · [SD-012 verification](TESTING.md#sd-012-native-context-menu-acceptance--065-dev2)

0.6.7-dev.4 brings the experimental per-account filesystem folder action and **Restore File Explorer** into Settings > File operations. The user verified a desktop folder double-click and restoration. Verified dev shortcut updates carry forward each enabled Explorer command independently. Restore before uninstalling a registered copy. [Deployment checks](TESTING.md#open-in-sector-dev-shortcut-migration) [Design](DECISIONS.md#2026-12-19--folder-double-click) · [Tests](TESTING.md#067-dev4-folder-double-click)

0.6.7-dev.7 extends the [dev.5 Shell preparation](TESTING.md#067-dev5-first-right-click) to files. The user confirmed the 7-Zip fix. [First comparison](TESTING.md#067-dev7-visible-first-menu)

0.6.7-dev.8 prepares common commands while opening the first window. Immediate menu preparation improved in all six cases. The 150 ms visible goal remains open for TXT, PNG and folders. The user confirmed faster right-clicks in daily use. [Desktop comparison](TESTING.md#067-dev8-first-right-click-after-startup)

0.6.7-dev.9 adds per-pane view filters with optional folder persistence and drop-to-pin on the Quick access heading. Sector drag, reordering, restart, unpin and cross-pane checks passed. Check a physical drop from File Explorer next. [Verification](TESTING.md#067-dev9-view-filters-and-quick-access)

0.6.7-dev.10 reduces selection work, stabilizes Quick access feedback and confirms fast releases. The [review](PERFORMANCE.md) and [measurements](TESTING.md#067-dev10-selection-and-quick-access) cover the comparison with dev.8 and dev.9. Follow up on real-world repeat menu latency and physical drag feedback.

0.6.7-dev.11 adds a dedicated Quick access target and tracking for folder presses that never start a normal drag. Verify sustained pointer feedback, a physical drag from Explorer and startup after reboot. Investigate the [Shell query delay after pauses](TESTING.md#067-dev11-quick-access-and-intermittent-delays).

0.6.7-dev.12 supports dropping Sector folders between Quick access pins, with a line showing the insertion position. [Verification and remaining physical checks](TESTING.md#067-dev12-quick-access-insertion) cover the distinction between pinning near a boundary and transferring to a folder center.

0.6.7-dev.13 reduces repeated accessibility work on file rows. Quick access insertion is user-confirmed. Check [desktop responsiveness](TESTING.md#067-dev13-responsiveness-recovery) in ordinary use and keep first native menu latency open.

0.6.7-dev.14 and the [0.6.7 candidate](TESTING.md#067-dev14-and-067-release-candidate) passed filter, desktop performance and packaging checks. The user accepted dev.13 responsiveness. Monitor first native menu variation. [v0.6.7](https://github.com/EtherealProject3D/Sector-System/releases/tag/v0.6.7) shipped. [Public download and updater checks](TESTING.md#067-public-release) passed. Signing stays deferred.

## Windows release signing

- **Deferred.** Evaluate Azure Artifact Signing when signing resumes for future GitHub downloads. Verify publisher eligibility, sign and timestamp SectorSystem.exe before creating the ZIP, then verify the signature on a clean Windows 11 x64 machine. Check SmartScreen behavior separately from any Defender Antivirus detection.
