# Changelog

## 0.6.8-dev.1

- Refresh Sector's cached file icons and type descriptions when Windows reports changed associations. Open folders and searches keep their selection and scroll position.
- Switch **Show thumbnails** in View or Settings → Appearance. The existing photo preference now covers images, video, audio artwork and PDFs when Windows provides previews. Turn it off for associated file icons in both panes and search.

## [0.6.7](https://github.com/EtherealProject3D/Sector-System/releases/tag/v0.6.7) — Windows x64 release

- Filter a folder or search by type or extension. Include only selected types, exclude unwanted ones and optionally remember a folder's rules.
- Drag folders to Quick access. Drop between pins to choose the position, or on the heading to append.
- Select and drag multiple search results, open their Windows context menu and retain the other pane when opening a result's location.
- Use the full Windows menu on folder backgrounds. Fix the 7-Zip Add to archive crash and improve selection and menu responsiveness.
- Optionally open ordinary folders in Sector from Settings > File operations. Restore File Explorer there at any time. Existing Windows defaults stay in place unless you opt in.

## 0.6.7-dev.14 — Release stabilization

- Identify ordinary folders using Windows Shell icon identifiers so the blue folder option works consistently at startup. Preserve special and custom artwork.
- Retain the accepted dev.13 interaction behavior. Extend regression checks to every file category, exclusion ordering, custom filters, refresh, selection and filter indicators in folders and search.

## 0.6.7-dev.13 — Folder responsiveness

- Reduce delays when selecting items, opening context menus and closing windows while a client inspects the file list through Windows UI Automation.
- Give each selectable item a concise accessible name. Keep file details, search locations and hidden status on the row and retain individual cells in the raw accessibility tree.
- Limit offscreen row creation in folder and search lists. Preserve native menus, selection, filtering and Quick access drop targets.

## 0.6.7-dev.12 — Insert folders between Quick access pins

- Drag folders from Sector onto a pin's top or bottom edge. An accent line shows where the shortcuts will go. Dropping on the heading still appends.
- Keep the middle of each pin available for file transfers. Use the same sidebar row for hover feedback and drop handling.
- Preserve the order of new shortcuts in a batch, skip visible duplicates and keep saved labels when restoring hidden pins.

## 0.6.7-dev.11 — Quick access drop target and startup responsiveness

- Show a dedicated pin target over Quick access during folder drags. Track mouse movement even when the list never starts a Windows drag. Keep folder transfers and pin reordering separate.
- Consolidate icon requests as rows are loaded and recycled. Evict one cached icon at a time instead of clearing the entire cache.
- Add an optional five-minute interaction test with separate Shell binding and menu query timings.

## 0.6.7-dev.10 — Selection speed and Quick access dragging

- Update the selection without checking the clipboard, history and view layout on every click. Keep multi-selection intact when opening the native menu.
- Highlight only the hovered Quick access target without moving rows. Pin or reorder on a confirmed drop or matching fast mouse release. Avoid repeated storage lookups on local drags.
- Measure changed selections and folder menus in a 1,000-folder listing. Existing opt-in diagnostic captures can distinguish dispatch, Shell binding and menu query times.

## 0.6.7-dev.9 — View filters and Quick access

- Include or exclude folders, common file types and custom extensions in each pane. Combine with search, see the visible count and optionally remember a filter for a folder.
- Drop one or more folders on the Quick access heading to pin them. Drag a pin above or below another to reorder. Right-click to pin in Sector or unpin a custom shortcut. Pinning leaves the original files in place.

## 0.6.7-dev.8 — First right-click after startup

- Prepare common file, image and folder commands while the first window opens. Only the local Sector executable and bundled assets are queried. Each real menu still uses the current selection and Windows Shell extensions.
- Extend first-menu benchmarks to TXT, PDF, ZIP, PNG and EXE files and report when the request arrived during startup.

## 0.6.7-dev.7 — First file menu and desktop polish

- Prepare file-specific Shell commands using a bundled image after the existing background folder query. Right-click still builds a new native menu for the current selection.
- Correct the Settings title separator. Check native menu theme transitions and high-contrast fallback.
- Wait for all five test tabs to finish opening before checking duplicate-tab state.

## 0.6.7-dev.6 — Dual-pane focus verification

- The rendered keyboard test now waits for WinUI to deliver focus through the intended pane and checks the focused control, command owner, accent and status before and after resizing. This fixes intermittent failures when the UI thread is busy.

## Development tooling

- Updating the dev shortcut through scripts/Update-DevShortcut.ps1 also moves the active folder double-click and Open in Sector right-click commands. Each follows the development copy only while enabled for that copy. Other defaults and restored Explorer settings are preserved. The application remains 0.6.7-dev.5.

## 0.6.7-dev.5 — First right-click

- Prepare the Windows Shell in the background after opening the first tab. Each right-click still builds a fresh native menu for the actual selection.

## 0.6.7-dev.4 — Opt-in folder double-click

- In Settings > File operations, choose **Use Sector to open folders** to open ordinary desktop and File Explorer folders in a new Sector window. This experimental, per-account option starts off.
- **Restore File Explorer** removes the Sector folder override. A later default selected by another application is preserved. The separate right-click command and Win+E are independent.

## 0.6.7-dev.3 — Windows context menus

- Right-click a search result or press Shift+F10 for Windows commands on the selected items, even across folders. A single result also offers Open file location.
- Right-click empty folder space for native background commands and extensions alongside Sector's View, Sort by, Refresh, Paste and New folder actions.
- Request asynchronous command state and show popups without animation. Match native popups to Sector's theme where Windows supports the optional theme functions.

## 0.6.7-dev.2 — Search and native menu stabilization

- Select multiple search matches using Ctrl, Shift, Ctrl+A or a selection rectangle. Drag selected results to a folder or another application. View changes retain the selection.
- Open a result's containing folder in the corresponding side of a background tab and preserve the companion pane's folder and view.
- Stop forwarding native menu messages before dispatching a Shell command such as 7-Zip's Add to archive.

## 0.6.6 — Update and native context-menu reliability

Released December 11, 2026 (Pacific). [v0.6.6](https://github.com/EtherealProject3D/Sector-System/releases/tag/v0.6.6)

- Allow downloads to continue while data is arriving, even when preparing an update takes more than five minutes. Report an inactive download or timed-out GitHub request separately from cancellation.
- Open the native item menu after WinUI finishes the context-request event to avoid the nested message loop seen in crash dumps.

## 0.6.5 — Stable release

Released December 11, 2026 (Pacific). [v0.6.5](https://github.com/EtherealProject3D/Sector-System/releases/tag/v0.6.5)

- Improve folder browsing with drag selection, finer icon sizing, and performance and startup fixes for large folders and deep portable paths.
- Search subfolders with scope, type, extension, date, and size filters. Choose a results view and open a result's location in a background tab.
- Preview batch renames and catch naming collisions. Undo and redo batch renames and supported file operations. Open native Properties and use the optional file preview and metadata panes.
- Install per user with the Windows x64 MSI or run from the portable ZIP. About Sector checks for updates, shows download progress, and supports rollback with settings preserved.
- Open folders from File Explorer with the opt-in **Open in Sector** command. Open the current folder from Sector using **Open in File Explorer**. Sector keeps the native full item menu and preserves Windows folder defaults.

- Fix folder appearance for hidden items. Dim their icons and thumbnails and keep filenames readable. The user confirmed the behavior in 0.6.1-dev.7. [Issue #3](https://github.com/EtherealProject3D/Sector-System/issues/3)

## 0.6.5-dev.2 — Explicit Explorer folder commands

- Add an opt-in Open in Sector command for filesystem folders in File Explorer and an Open in File Explorer action in the Sector folder command bar. The Explorer menu entry is off by default and can be removed in Sector settings.

## 0.6.5-dev.1 — Windows file-manager integration research

- Document the current Windows default-app support boundary for SD-010 and SD-011 and the opt-in Shell entry points available for future work.

## 0.6.4-dev.5 — Update download progress

- About Sector shows download bytes and percentage for the update and any recovery MSI it needs to fetch. A separate verification state follows the transfer.

## 0.6.4-dev.4 — Windows update test target

- Build a second Windows x64 MSI and ZIP from the same test-channel implementation to validate GitHub update and rollback.

## 0.6.4-dev.3 — Test prerelease updates

- About Sector can opt in to verified GitHub test prereleases for an end-to-end update and rollback check. The default check still uses the stable release feed.

## 0.6.4-dev.2 — About Sector Update Manager

- Check GitHub Releases for a newer stable Sector System build. Select the MSI for installed copies or the ZIP for portable copies and verify the published SHA-256 digest before applying.
- Restart into the new build after an explicit selection in About Sector. Store a recovery point for the previous executable or MSI. Use Roll back and restart to return to it.
- Preserve the existing settings location throughout both update paths. The portable path keeps the original copy and its files in place.

## 0.6.4-dev.1 — Windows installer

- Build a per-user Windows x64 MSI from the same verified application files as the portable ZIP.
- Install Sector System into the current user's Programs folder and add a Start menu shortcut. Use Windows Installed apps to remove it.
- Preserve settings across installation, upgrade and uninstall. Windows Installer replaces the previous registered version during upgrade and rejects downgrades.

## 0.6.3-dev.3 — Pass 4 file management and customization

- Undo and redo Sector copies, moves, and recycled deletes from the folder command bar's More menu. History tracks the exact result, including keep-both names, for the current window session.
- Show or hide primary folder commands in Settings > Command bar. Dynamic overflow continues to handle narrow panes.
- Reassign, disable, or reset browser shortcuts in Settings > Keyboard shortcuts. Apply checks for duplicate and invalid bindings. Copy, move, and delete history commands can be assigned shortcuts there.
- Toggle Preview pane and Details pane from View. Preview shows images and the first 8 KB of supported text files. Details shows the selected item's type, size, modified time, attributes, and path when available.

## 0.6.3-dev.2 — Batch rename undo and redo

- Undo or redo a batch rename in the current folder from More, or use Ctrl+Z and Ctrl+Y with the file pane focused.
- Check all recorded names and items before replay. An occupied destination blocks the batch and preserves both names. History stays in the current window session.

## 0.6.3-dev.1 — Batch rename and native Properties

- Select multiple files or folders and choose Rename or F2. Use literal Find and replace or sequential numbering, with an original-name, proposed-name and status preview.
- Block occupied names and duplicate proposals before applying. Recheck the folder on Apply and stop on the first filesystem failure.
- Open native Windows Properties from the folder command bar's More menu. The Windows Shell context menu also offers Properties where supported.

## 0.6.2-dev.4 — Date and size search filters

- Filter by an inclusive Date modified range and a minimum or maximum file size. Date bounds can apply to files and folders. Size bounds use exact bytes and return files.
- Combine the new filters with name, extension, and subfolder scope. F5 rescans with the applied filters.

## 0.6.2-dev.3 — Indexed filename search

- Reuse a temporary in-memory filename index for repeated searches of the same local folder and scope.
- Rebuild after watched file changes or when the user presses F5. Preserve the same filters and search layouts.

## 0.6.2-dev.2 — Search result views

- Choose from all eight folder layouts using the View menu in search. Changing the layout keeps the search and selected result in place.
- Search opens in Details by default and shows the containing folder in the Location column. Content also shows the containing folder.

## 0.6.2-dev.1 — Search filters and result location

- Filter search by files, folders, extension, and whether to include subfolders. Refresh reapplies the active criteria.
- Open a result's containing folder in a background tab and select the item while keeping the original search open.

## 0.6.1-dev.7 — Long executable path startup

- Retry a local path-too-long startup error through an existing Windows short name or a temporary junction. Remove a created junction on normal exit.
- Exercise a 240-character executable path in the Windows portable ZIP smoke test.

## 0.6.1-dev.6 — Startup reliability

- Update the bundled Windows App SDK to 2.7.2 after reproducing intermittent startup heap corruption with the previous runtime. Preserve the viewport-only List behavior and the portable x64 package.

## 0.6.1-dev.5 — Horizontal List realization

- Keep the native horizontal List layout and selection while removing its offscreen realization buffer. Restore the default buffer when switching to another grid view.
- Add a reproducible List cache and keyboard check to the standalone WinUI fixture.

## 0.6.1-dev.4 — Startup layout

- Prepare folder layouts when a pane first browses a folder, and attach the right pane's controls when dual-pane mode first shows them.
- Build the initial sidebar once and restore same-monitor window bounds directly. Preserve the target monitor's DPI when restoring a window on another display.
- Add a startup-only benchmark that reports the first frame and the first frame with rendered startup contents.

## 0.6.1-dev.3 — Large-folder and thumbnail performance

- Publish complete folder listings in one update when opening, refreshing, filtering or sorting. Large folders reach the first visible row sooner.
- Let recycled photo tiles cancel queued preview work. Keep recently used encoded images in a bounded cache for faster revisits and continued scrolling.

## 0.6.1-dev.2 — Hidden item appearance

- When hidden items are shown, fade their icons and thumbnails in all eight folder views and search results. Filenames stay at full opacity, and hidden entries expose a Hidden status to assistive technology. [Issue #3](https://github.com/EtherealProject3D/Sector-System/issues/3)

## 0.6.1-dev.1 — Performance baseline and crash capture

- Add a repeatable Windows desktop benchmark for startup, folder loading and first-item rendering in List and Medium Icons, and thumbnail time and sampled memory with an empty or warmed process cache.
- Add an opt-in local context trace and a capture launcher that can use Sysinternals ProcDump to save a full dump when the process crashes.

## 0.6.0-dev.2 — Marquee responsiveness

- Apply marquee changes once per rendered frame and reuse item bounds between scroll and layout changes.
- Run edge scrolling only while the pointer can advance the viewport. Update selection commands and Details shading once per selection change without rereading the clipboard.

## 0.6.0-dev.1 — Folder selection and icon layout

- Drag from empty space in any folder view to select multiple items. Ctrl toggles the items under the rectangle, Shift adds them, and dragging near the edges scrolls the pane.
- Align icon frames and filename baselines. Reserve two lines for icon-grid and tile names, with word-boundary wrapping, ellipses, and the full name on hover.
- Fit the native ordinary folder artwork to the same frame as the blue folder icon while retaining native special and custom artwork.

## 0.5.8 — Windows ZIP packaging hotfix

- Use a conventional Deflate ZIP with normalized paths so Windows File Explorer can open and extract the portable download.
- Add repeatable packaging, integrity and checksum verification, and a Windows desktop acceptance gate.

## 0.5.7 — Stable checkpoint

- Checkpoints the Pass 3 tab actions and reordering, background folder tabs via middle click, recursive pane search, and copy or move to the other pane.
- Adds the persistent Cards and Classic list options for This PC. Includes the native command bar and drive layout fixes verified in the Pass 3 Windows build.

## 0.5.0-dev.7 — Pane transfers and drive layouts

- Copy or move selected files and folders to the other pane from Other pane in the source pane's command bar. Windows handles the operation, progress, and collisions. Both listings refresh afterward.
- Switch This PC between Cards and Classic list from View > Drive layout. The choice applies across panes and persists across launches. Both layouts show drives only, with capacity text and wrapping for longer labels.

## 0.5.0-dev.6 — Search cancellation

- Stop clears the running state immediately and prevents late results from canceled directory reads.

## 0.5.0-dev.5 — Recursive pane search

- Search file and folder names in the active folder and its subfolders. Open search with Ctrl+F or the search button.
- Show paths in the result list, apply existing hidden and protected item settings, and report skipped folders.
- Stop a running search or use Back to return to the original listing. Search state stays with its pane during the session.

## 0.5.0-dev.4 — Middle-click folder tabs

- Middle-click a folder in either pane or sidebar to open it in a background tab.
- Keep the current pane active and report inaccessible locations without leaving a failed tab open.
- Remove pane layouts from the active Pass 3 roadmap.

## 0.5.0-dev.3 — Tab icon rendering during moves

- Keep the selected pane mounted when a tab changes position. Recreate Shell icon controls for headers that are reattached.

## 0.5.0-dev.2 — Tab drag verification

- Move a tab when its captured header is dropped over another tab. Keep existing pane controls and selection.
- Load fresh blue folder image sources when tab views are reattached.

## 0.5.0-dev.1 — Pass 3 tab workflows

- Reorder tabs by dragging their headers or using the tab menu. Keep the selected tab and its pane controls when moving it.
- Right-click a tab to open, duplicate, rename, reset its name, move, or close tabs. Duplicates reopen both pane locations with the source layout, views, and active pane.
- Show the active location's Shell icon in each tab. Custom names are optional and last for the tab's lifetime.

## 0.4.0 — Accepted milestone

The approved build is commit `42a5389`. [v0.4.0](https://github.com/EtherealProject3D/Sector-System/tree/v0.4.0)

### Version management

- Centralize the application version and derive assembly, executable, and future distribution versions from it.
- Embed the Git commit in Product Version. Give each dirty build a distinct identity.
- Show the logo, version, build commit, channel, architecture, publisher, and tagline in About Sector. Add Copy build information.
- Report the version and commit during Windows verification and check them against the compiled files and source.

### SP-017 — Dedicated Settings

The gear and Ctrl+comma open one native resizable Settings window. The browser stays available. Settings has independent DPI-aware placement and keeps the native caption and resize controls. General, Appearance, Sidebar folders, Folder views and Pane layouts expose existing preferences and category defaults. File operations, Keyboard shortcuts, Privacy and About are reference pages.

Apply saves the draft and starts a new rollback baseline. OK saves and closes. Cancel or closing the window discards unapplied edits and restores the last applied appearance. Browser view choices, sizing and other unrelated changes made while Settings is open survive Apply. Sidebar context edits made while Settings is open join its draft. The two-column editor keeps visibility, icons, location modes, resolved paths, native drag reordering and keyboard-accessible Move up/Move down buttons.


### SP-001 — Tabs in the title bar

Tabs, New tab, Dual pane and Settings occupy the browser title strip. Sector branding appears once on the left. The selected tab uses a small accent mark and semibold text, and full tab names remain available in tooltips. The existing TabView retains tab selection and close behavior.

The blank strip next to the controls is the Windows drag target. The caption buttons stay native, with space reserved from Windows' caption insets at the current DPI. Updated layout also stretches the browser content to the status bar. Settings keeps its own separate native window.


### SP-007 — Grouped pane commands

The pane command bar now starts on the left and groups New folder, Cut/Copy/Paste, Rename/Delete, and Sort/View. WinUI moves groups into the More menu when the pane narrows, starting with Sort/View. Sort and View use the owning pane’s current state when opened. The folder background context menu offers View as a submenu, including when the toolbar button is in overflow. This PC keeps its drive cards and offers Compact spacing from View. File actions and folder view choices appear only in folder listings.

The user reported SP-001 working in local use. SP-021 address bar, SP-003 active-pane indication, SP-004 Details columns, and SP-022 hidden/system visibility are the remaining Pass 1 proposals.

Windows CI built and launched `b1bce1394706ad3cd3a6e9ed339047e92d3025f4` and passed all 156 core checks. The rendered command bar check verified left alignment and group separators, Sort/View in overflow with New folder still visible at 220 logical pixels, and Compact spacing on This PC. Pointer and keyboard use from the More menu at 150% remain desktop checks. [Windows verification](https://github.com/EtherealProject3D/Sector-System/actions/runs/48172670614)

### SP-021 — Editable breadcrumb address field

The address field has a visible border. Click its open space or the current breadcrumb, or press Ctrl+L, to select and edit the full path. Enter opens the address and Escape returns to breadcrumbs. Long labels trim with full-name tooltips, and WinUI's breadcrumb overflow keeps earlier folders available. The separate pencil button is replaced by the field's edit area.

Windows compilation, launch and the 156 core checks passed. [Windows verification](https://github.com/EtherealProject3D/Sector-System/actions/runs/48193492525)

### SP-021 address editor accent

The focused address field and selected path text use the accent chosen in Sector.

Windows CI built and launched `34554ebfc6827751467969e2440ba08d0eeac06b`, passed 156 core checks, and verified that the address editor’s focused border and text selection brush matched the configured accent. [Windows verification](https://github.com/EtherealProject3D/Sector-System/actions/runs/48203147976)

### SP-003 — Active pane and toolbar alignment

Dual-pane mode marks the pane that receives shortcuts with a short line in the selected accent color beneath its navigation toolbar. Keyboard focus and pointer presses in a pane or its sidebar update command ownership. The status bar follows the same state. Both panes use matching toolbar sizing, including when one shows This PC and the other shows a folder. Closing the right pane returns command ownership to the left and hides the dual-pane markers.

Windows compilation, launch and all 156 core checks passed. [Windows verification](https://github.com/EtherealProject3D/Sector-System/actions/runs/48204617936)

### SP-004 — Details columns

Details headers use thin dividers and wider resize targets. A selected-accent arrow indicates sort direction, and file sizes align on the right. Drag a column header to reorder it or right-click a header to move columns and show or hide Date modified, Type and Size. Name stays available. Widths follow each column when it moves or is hidden. Layout settings apply across Details panes and survive restart.

Windows compilation, launch and all 160 core checks passed. [Windows verification](https://github.com/EtherealProject3D/Sector-System/actions/runs/48206766948)

### SP-022 — Hidden and protected system items

Settings → Folder views offers Show hidden items and Show protected system items, both off by default. Items with the System attribute follow the protected setting, including items also marked Hidden. Items marked only Hidden follow the ordinary hidden setting. Legacy junctions follow their own attributes. Sector updates open folder listings when the preferences are applied and saves the preferences locally. Addresses, history, and configured shortcuts to hidden folders such as AppData work as before.

Windows compilation, launch and all 174 core checks passed. [Windows verification](https://github.com/EtherealProject3D/Sector-System/actions/runs/48228344413)

### SP-002 — Sidebar sizing and folder trees

The left and right sidebars have independent saved widths, icon-only mode, folder-tree mode, and collapsed Browse, Quick access, and Drives groups. Drag the divider on the sidebar’s right edge or focus it and use arrow keys. Home restores the default width. The top menu button switches between labels and an icon rail, and the folder button enables optional tree expansion. Narrow layouts use the icon rail temporarily and restore the requested width as room returns. Volume labels appear beside drive letters when available.

Windows compilation, launch and all 179 core checks passed. [Windows verification](https://github.com/EtherealProject3D/Sector-System/actions/runs/48231216151)

### SP-002 sidebar icon recycling fix

Fixed missing and mismatched sidebar icons after collapsing and reopening a group.

Windows CI built and launched `ddd05cccbc0b8c96d32f7fe95e6ba358e8898a48` and passed all 179 core checks. The render check verified matching icon inputs and a visible image source for This PC, a PNG shortcut and a drive before and after repeated Quick access and Drives collapse and reopen cycles. [Windows verification](https://github.com/EtherealProject3D/Sector-System/actions/runs/48234668175)

### SP-008 — Spacing presets

Choose Compact, Standard, or Comfortable under Settings → Folder views → Spacing, or from View → Spacing in a pane. The setting applies across tabs and both panes. It adjusts Small icons and List rows, Details rows, Content padding, sidebar rows and controls, and the navigation and command toolbars. The old enabled Compact setting becomes Compact. A disabled or missing flag becomes Standard, and an explicitly saved preset takes precedence.

Windows compilation, launch and all 186 core checks passed. [Windows verification](https://github.com/EtherealProject3D/Sector-System/actions/runs/48238996588)

### Pass 2 — Accent, icon views and status bar

- Add four accent presets, contrast-aware focus and disabled states, rounded selection and optional alternating Details rows.
- Show full names on hover, preserve thumbnail proportions and add Ctrl+wheel icon sizing.
- Add Details, List, Icons and icon sizing to the shared status bar. The controls follow the active pane and save explicit folder view changes.

Windows compilation, launch and all 193 core checks passed. [Windows verification](https://github.com/EtherealProject3D/Sector-System/actions/runs/48241471364)

### Sidebar toolbar

Move Dual pane and Settings next to Show folder tree. Match their dimensions and corners at each spacing preset, and stack the window buttons in the icon rail.

Windows compilation, launch and all 193 core checks passed. [Windows verification](https://github.com/EtherealProject3D/Sector-System/actions/runs/48243758324)

### Desktop stabilization

Preserve multi-selection in the native item menu and across refresh, anchor keyboard context menus to the focused item, align the right command bar from its first template application, and show the running build version in About Sector.

Keep View visible in This PC while folder commands retain grouped overflow in narrow panes.

Windows CI built and launched `eb26e8b`, passed all 195 core checks, and passed the rendered UI, Settings, title bar, and window persistence checks. [Windows verification](https://github.com/EtherealProject3D/Sector-System/actions/runs/48250797610)

## 0.3.0 — Retrospective milestone

### Explorer-familiar browsing revision
- Make This PC drives-only; retain Known Folders and custom shortcuts in the quick-access sidebar.
- Use Windows Shell folder, drive, This PC and registered-file-type icons with bounded asynchronous loading and fallback.
- Add adaptive drive cards, a compact one-row navigation/address bar, tab-strip plus/dual-pane/settings controls and a settings menu.
- Tighten sidebar rows and follow the active Windows theme in the native title bar.
- Update regression coverage for the revised dashboard and actual Windows icon extraction; 92 checks pass locally.
- Windows CI passed full WinUI build, 92 checks and launch/clean-close/window-placement save.


### Appearance, icons and photo previews
- Add grouped sidebar sections and visible sidebar/navigation/dual-pane boundaries; correct visibility label to "Show in sidebar".
- Add per-shortcut image/ICO chooser, manual path and default reset.
- Add System/Light/Dark and custom accent/background/sidebar/text colors, visual color picker and reset.
- Offer blue ordinary-folder icons while retaining special Shell icons; crop padding from brand derivatives without touching originals.
- Add photo-preview grid with local Shell thumbnail generation, decode fallback, bounded loading/cache and stale-result guards; retain compact list option and fallback icons.
- Expand core checks to 107 and add real PNG/photo/blue-folder runtime smoke checks.
- Windows CI passed full WinUI compilation, 107 checks, launch/persistence and actual PNG/photo/blue-folder rendering probes.


### Explorer-style views and interactions
- Replace color text fields with clickable swatches and attached color-picker/default controls.
- Add native Windows Change Icon selection alongside custom images, retaining library/index settings.
- Request high-resolution Windows/provider icons at view/DPI size; increase the blue-folder derivative to 512px.
- Add Extra large/Large/Medium/Small icons, List, Details, Tiles and Content; keep per-pane state and persist the default view.
- Add Windows file-type/date/size metadata, Details sort headers and background view menu.
- Add classic Windows Shell item menus, double-click/Enter default-app opening and guarded no-overwrite rename.
- Expand to 119 core checks and runtime validation of all eight templates; no automated native menu command invocation.
- Windows CI passed full WinUI compilation, 119 checks, all view templates, image/launch and persistence smoke.


### Navigation crash hardening
- Investigate confirmed Windows RO_E_CLOSED failure reports after folder navigation.
- Replace shared WinUI image-source caches with managed pixels/encoded preview caches and per-consumer image sources.
- Guard recycled/unloaded image controls and expected cancellation/disposal failures without swallowing fatal corruption errors.
- Add bounded local unexpected-error diagnostics and 40 actual folder/view recycling cycles to Windows smoke checks.
- Expand core checks to 123; reported user-local crash still requires retesting.
- Windows CI passed compilation, 123 checks and the extended 40-cycle real-navigation smoke.


### Navigation, sidebar options and drag/drop
- Restore navigation arrows using named Windows symbols and increase drive track/indicator thickness.
- Add sidebar context options, selected-shortcut editing, quick icon/order/visibility actions and drive-to-Quick-access shortcuts.
- Add extended-selection drag export and folder/pane/sidebar drop targets with Windows copy/move defaults and Ctrl/Shift modifiers.
- Use native IFileOperation progress/cancel/undo and keep-both collision naming; preflight self/overlap/links/placeholders before changes.
- Expand to 132 checks with actual fixture copy/move/conflict/Git preservation; add runtime drag-data, navigation-symbol and indicator-height probes.
- Windows CI passed 132 checks, native transfer fixtures and UI probes including actual 10px drive indicators and drag payloads.


### UI feedback follow-up - 2026-12-07
- Fixed inconsistent checkbox/pane-toggle accents and compact-view row clipping.
- Added an independently targeted right-pane Quick access sidebar with shared configuration/options/drop support.
- Positioned blank-area/sidebar menus beside the pointer; suppressed stray root Ctrl+T accelerator tooltips while keeping shortcuts.
- Added rendered accent, compact-row and right-sidebar smoke verification. Windows full build/launch, all 132 checks and UiPolish=true smoke passed; local gesture/scale acceptance remains pending.


### 2026-12-07 - second-pane crash follow-up
The user reports a crash when opening the second pane after the sidebar increment. Latest readable WER reports a native 0x8000FFFF / E_UNEXPECTED failure (StackHash), rather than the prior 0x80000013 image failure. No app crash.log was present at the normal LocalAppData location. WER does not identify an exact managed source frame; do not claim a proven root cause.

Source a9475ceb8fa299bd7ede151342785dcf4a274894: retain an explicit right-layout reference and toggle that wrapper alone, keeping the BrowserPane's own visibility stable. Reuse unchanged item templates across Loaded events instead of replacing live templates twice on reveal. Skip drive-card sizing for zero/narrow viewports and avoid redundant layout writes. The WinUI smoke now invokes the actual dual-pane toggle handler 24 times with layout/dispatcher yields, asserting a measurable right browser and sidebar when open, and restores the original mode. Prior structure-only verification missed this interaction.

Local core checks and Windows CI results are recorded below. User-local reopening and repeated dual-pane toggles remain required; main and original Logo unchanged.

Windows CI passed full compilation, 132 core checks, actual launch, UiPolish=true including 24 real dual-pane toggle handler calls with nonzero browser/sidebar layout assertions, 40 navigation/recycling cycles and all existing image/icon/drag/bar checks, then clean close and placement/DPI persistence. Source a9475ceb8fa299bd7ede151342785dcf4a274894. [Evidence](https://github.com/EtherealProject3D/Sector-System/actions/runs/48006709082). This is a tested lifecycle mitigation; exact native source stack and user-local crash resolution remain unconfirmed.


### 2026-12-07 - resizable panes and sidebar height
Source 5712cdd57870b1bec9ef762df187d9c7f14e5b42: stretch the TabView content presenter and BrowserPane content in both directions so the right sidebar and browser use the full content height. Right sidebar width matches the left (196 logical pixels). Each tab owns a draggable 8px divider; dragging within 12 logical pixels of the complete-window midpoint snaps to center, including the outer left sidebar in the calculation. Double-click/Home centers, arrow keys resize. Width limits keep both sides usable and relax proportionally on narrow windows. Split ratio is retained per tab in memory across window resize, tab switching and single/dual toggles; new tabs/relaunch start centered. No browsing-history/workspace persistence added.

Expanded UiPolish smoke checks full-height right sidebar plus center snapping, off-center resize and both extreme bounds during the existing 24 dual-pane toggles. Local/CI results recorded below; physical drag/double-click and 150% scale remain user acceptance.

Windows CI passed for 5712cdd57870b1bec9ef762df187d9c7f14e5b42: full WinUI compilation/launch, all 132 core checks, UiPolish=true including full-height right sidebar, center snap/off-center/extreme-bound resize assertions during 24 pane toggles, plus existing 40 navigation cycles/image/icon/drag/bar checks and clean close/placement persistence. [Evidence](https://github.com/EtherealProject3D/Sector-System/actions/runs/48008708503). Actual pointer dragging, double-click and 150% scale visual acceptance remain local checks. Main and original Logo unchanged.


### 2026-12-07 - viewport height and persistent folder views
Source e0de70b221202981bc15079c13e3f7553cae459e. User still reports a short right sidebar. Inspection of the pinned WinUI generic.xaml confirms DefaultTabViewStyle sets VerticalAlignment=Top. Earlier content-only stretch and nested-grid height assertions did not catch the short outer TabView. Explicitly stretch Tabs itself; expanded smoke requires sidebar height to track the window's usable root row (within header allowance), not merely its equally short parent. Keep prior content stretch/divider lifecycle guards.

Add explicitly selected per-folder item-view preferences in Sector settings, keyed by normalized absolute path with case-insensitive lookup. Save a view only on the user's view selection, never on ordinary navigation; no visited-folder history, sessions or file contents are stored. Successful navigation/Back/Forward applies the destination preference; failed/obsolete navigation retains the prior view/location. Views are shared across panes/tabs for the same folder and survive restart. Choosing a view no longer changes the global default. Legacy Appearance.View remains readable for compatibility but is no longer used as an implicit default.

DefaultFolderView starts at Medium icons for new/legacy settings without the new property. Settings > Folder views offers all eight layouts with isolated Cancel, validated Save and rollback on failure. Changing the default updates open folders lacking an override; explicit preferences remain intact. Settings saves preserve folder choices and unrelated configuration. Invalid entries are repaired with the existing warning/original-backup mechanism.

Local core compilation/execution passed 144 checks, including 12 new preference/navigation/persistence/failure-recovery cases. Windows build/render evidence below. Original Logo and main unchanged; local visual acceptance remains required.

Windows CI passed for e0de70b221202981bc15079c13e3f7553cae459e: full WinUI compilation/launch, 144 core checks including per-folder persistence/default/migration/navigation/rollback coverage, UiPolish=true including outer TabView height within 2 logical pixels of the root viewport allowance, full-height sidebar plus divider checks during 24 toggles, 40 actual navigation/view cycles, and all existing image/icon/drag/bar and clean-close placement checks. [Evidence](https://github.com/EtherealProject3D/Sector-System/actions/runs/48010694803). Manual acceptance: verify full height at the user's 150% scale and choose/revisit folders through the UI across restart; CI does not establish that visual acceptance.


### Folder creation and Details layout

Use New folder on the pane toolbar, in the background menu, or with Ctrl+Shift+N. Enter the child name and select Create. The pane selects the new folder. Duplicate or invalid names keep the dialog open. In Details, drag a header edge or double-click it to fit that column. Sector saves the four column widths across panes and restarts. View > Compact spacing adjusts the sidebar, Details rows and small-icon/list layouts.


### 2026-12-08 dialog accents

Apply Sector’s palette inside native dialogs for checked boxes, default actions and text focus/selection. Windows CI built and launched the application and passed 151 core checks. The rendered Dark dialog verified the checkbox, default Create button, textbox focus border and text selection brush. [Windows verification](https://github.com/EtherealProject3D/Sector-System/actions/runs/48016517854)


### File commands and navigation polish

The pane command bar offers New folder, Cut, Copy, Paste, Rename, Delete and Sort. Selection and clipboard contents determine which commands are available. Commands that do not fit move into overflow. Paste uses the existing Windows transfer validation and preserves both names on collisions. Delete asks first and uses Windows recycling and permanent-delete warnings. Validate destructive command handling with disposable test fixtures only.

Breadcrumbs open ancestors in the same pane. Select the current breadcrumb, the pencil, or Ctrl+L to edit the address. Enter navigates and Escape returns to breadcrumbs. The window status combines item and selection counts with operation feedback. The right sidebar narrows when necessary, with shortcut labels available as tooltips. Both sidebars use consistent group spacing.

## 0.2.0 — Retrospective milestone

### Navigation and tab increment
- Add Back, Forward, Up, Refresh and per-pane in-memory history with latest-request/cancellation guards.
- Preserve pane controls and active pane across layout/tab switches; update tab titles from folder names.
- Add Ctrl+T/Ctrl+W, Ctrl+L, Alt+Left/Right/Up and F5 commands.
- Add This PC with drive capacity bars and configured Known Folder shortcuts.
- Clarify Known Folder location-mode labels and preview paths.
- Windows CI passed: full WinUI compilation, all 31 core checks and top-level-window launch smoke.

### Startup and window increment
- Add This PC/custom-folder startup settings for launches and new tabs, with asynchronous fallback for unavailable locations.
- Remember normal window size/position and maximized state, with DPI scaling, monitor work-area clamping and opt-out.
- Preserve legacy preferences; back up damaged originals before replacement.
- Windows CI passed: full WinUI compilation, 59 regression checks, application launch/clean close and fresh window-placement settings save.

### Sidebar customization increment
- Add custom folder shortcuts and draft-based multi-entry editing with Save/Cancel semantics.
- Support rename, reorder, hide and custom-shortcut removal, plus per-Known-Folder Follow Windows reset.
- Refresh sidebar/This PC after save and retain previous live preferences when persistence fails.
- Preserve custom shortcut identities and handle missing/disconnected locations without discarding the current listing.
- Windows CI passed: full WinUI compilation, all 87 checks, launch/clean-close and window-placement save smoke.


### Branding and browser polish
- Integrate approved original-logo derivatives into executable, native window/taskbar and command-bar branding; preserve both Logo originals.
- Add native folder/file/drive glyphs and compact list spacing with hidden empty detail rows.
- Synchronize sidebar selection with the active tab/pane and recover the correct highlight after failed navigation.
- Record successful user-local WinUI build, 87 checks, visible launch and confirmed browsing/tabs/dual-pane behavior for the prior foundation.
- Retain feature-branch status; v0.1.0 is unreleased pending updated interactive acceptance.
- Windows CI passed full WinUI build, 87 checks and launch/clean-close/window-placement save for the branding increment.

## 0.1.0 — Retrospective milestone

- Begin FM-000 with unpackaged WinUI 3 x64 foundation.
- Add independent tab/pane state and initial single/dual-pane browsing.
- Add drive/Known Folder sidebar and Sector-only folder preferences.
- Establish development coordination and validation workflow.
- Full application compilation, nine core checks and top-level-window launch smoke pass in Windows CI. Local restore is blocked by DNS; interactive UI review and logo integration remain pending.
