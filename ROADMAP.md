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
| FM-009 | Local photo thumbnails and icon-grid view | Implemented; asynchronous previews and fallback, optional compact list; local image/provider acceptance pending |

| FM-010 | Explorer-style item views, native item menus and opening | Eight views, Details metadata/sort, classic Shell menus, guarded rename and double-click/Enter opening implemented; native/visual acceptance pending |

| FM-011 | Filesystem drag/drop and sidebar item options | Native copy/move engine, deferred payloads, preflight, keep-both collisions and selected shortcut context options implemented; pointer/external app acceptance pending |

## v0.1.0 target
Native window/icon/system themes, drives, sidebar, address bar, basic browsing, independent tabs, single/dual panes and settings persistence. Initial distribution unpackaged. Version number in the project is a development target, not release evidence.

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
