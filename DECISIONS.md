# Decisions

| ID | Decision | Source/status |
|---|---|---|
| D-001 | Sector System is standalone and does not replace or modify Windows Explorer | User-approved |
| D-002 | C#, WinUI 3, Windows App SDK, XAML, MVVM; Windows 11 x64; Shell/Win32/COM where needed | User-approved |
| D-003 | main stable; dev integration; feature branches for changes | User-approved |
| D-004 | Tabs own independent pane state, with single-pane or dual-pane browsing; at most two panes | User-approved |
| D-005 | Each Known Folder has independent visibility, ordering and display name; list extensible to Screenshots and AppData | User-approved |
| D-006 | Default Known Folder paths follow Windows resolution; optional Original Local or Custom path affects Sector only | User-approved |
| D-007 | No registry redirection, forced OneDrive changes, administrator requirement, telemetry or browsing-history persistence | Recovered planning constraint |
| D-008 | Preserve original Logo directory assets | User-approved |
| D-009 | Initial app is unpackaged and uses native Windows 11 controls/themes | Recovered planning approval |
| D-010 | Pin SDK/package versions for reproducibility; Windows App SDK 1.6.250205002 is an initial implementation pin, not a claim of latest support | Implementation choice; validate/update before release |
| D-012 | Back/Forward browsing history lives only in each pane's memory and is discarded on close; never persist visited folders | Approved navigation scope, preserving D-007 |
| D-013 | Workspace source changes and Windows CI may proceed during migration; local app build/launch and D: setup wait for maintenance | Explicit user authorization |
| D-011 | Startup defaults to This PC; choose This PC or an explicit custom folder, also used for new tabs. Unavailable custom folders fall back to This PC with a warning | Supersedes initial profile-folder scaffold; approved FM-003 implementation |
| D-014 | Persist normal screen bounds, monitor work area, DPI and maximized choice; clamp and scale restoration to an available monitor; never reopen minimized | Approved FM-007 scope |
| D-015 | Window memory can be disabled; startup config does not restore visited folders, history or workspace tabs | Preserves D-007 |

| D-016 | Sidebar editing uses detached drafts; Cancel discards all edits and failed persistence restores the live folder list | Approved customization scope |
| D-017 | Custom shortcut removal changes configuration only; Windows Known Folders stay in the catalog and can be hidden. Follow Windows resets only location mode/path, preserving name/order/visibility | Approved customization scope and independent settings constraint |
| D-018 | Syntactically valid absolute paths can remain saved while unavailable; resolve Windows folder metadata without directory verification and report access failures when opening | Missing/disconnected-location support |

No original paths are moved or rewritten by the application. Original Local is a computed profile-relative path and does not assert that the directory exists. Missing or inaccessible folders produce navigation errors. No file mutation operations were included in the initial foundation. The later explicit Explorer-interaction request adds user-selected native Shell commands and guarded rename; see D-031.


## 2026-12-07 — screenshot-driven UI direction
- D-019: This PC shows drives only. Known Folders and custom folder shortcuts live in the left quick-access sidebar; do not duplicate them in the main This PC view. Explicit user correction supersedes the earlier dashboard design.
- D-020: Use the installed Windows Shell's actual folder/drive/file-association icons for familiarity with Explorer. Keep Sector's approved logo for its application identity. Fall back gracefully when a provider supplies no icon; do not redistribute Explorer asset files or change system associations.
- D-021: Reduce duplicate chrome: one navigation/address row per pane; new-tab, dual-pane and settings controls in the tab strip; settings dialogs accessed through a menu. Preserve independent pane state and visible error behavior.


## 2026-12-07 — customization approval
- D-022: Add distinct sidebar groups and visible pane/navigation boundaries. Folder visibility applies only to the sidebar, never the drives-only This PC view.
- D-023: Each Known Folder/custom shortcut may use a Sector-only PNG/JPEG/BMP/ICO icon override. Reset restores the app/default Shell policy; the original folder, desktop.ini, registry and Explorer icons are unchanged.
- D-024: Offer the approved Sector blue artwork for ordinary generic folders, retaining special Windows/provider icons and explicit custom overrides. Keep a native-folder option.
- D-025: Crop transparent padding only in derived brand assets, preserving source aspect ratio and original Logo bytes.
- D-026: Offer persistent System/Light/Dark and accent/window/sidebar/text colors, with reset, detached drafts, validation and save-failure rollback. Do not modify Windows colors.
- D-027: Add an optional photo icon-grid view with asynchronous local previews, bounded transient caching, stale-result guards and icon fallback. Do not hydrate offline/recall-only cloud placeholders. File-content opening/editing remains a later milestone.


## 2026-12-07 — Explorer familiarity direction
- D-028: Replace raw color-entry rows/separate role picker with one color swatch per role and an attached picker; retain draft isolation, reset and save validation.
- D-029: Request Windows/provider icon artwork at view/DPI size. Do not enlarge a 32px icon when a higher-resolution Shell image is available; retain fallback and acknowledge source-resolution limits.
- D-030: Support the familiar eight Windows view names/layouts independently per pane; persist only the default view for new panes. Photo-preview preference is independent of layout.
- D-031: Provide actual classic Windows Shell item menus, safe same-parent/no-overwrite rename, and Explorer-style single-click selection/double-click or Enter opening. Native commands execute only on explicit user selection; automated menu tests must not invoke commands. This expands the original browse-only foundation scope.
- D-032: Use Windows' native Change Icon dialog for resource-library choices and keep a custom-image option. Windows icon libraries are referenced locally, not copied into the repository; system associations and Explorer icons remain unchanged.


## 2026-12-07 — sidebar options and transfers
- D-033: Use named navigation symbols instead of fragile private-use character literals; make drive track/indicator resources 10px tall.
- D-034: Sidebar context menus edit the selected Sector shortcut, including icons, label/location/visibility/order via its options dialog. Hide/remove-custom never deletes files. Keep fixed anchors and Windows mappings unchanged.
- D-035: Implement filesystem drag/drop using Windows StorageItems and IFileOperation. Ctrl copies, Shift moves; default follows volume boundaries. Existing destinations are preserved through keep-both incoming naming. Record native undo for user operations; quiet tests must not modify the user's undo history.
- D-036: Preflight the full transfer selection before changes, reject recursive/overlapping/root transfers and decline reparse/offline/recall trees rather than blindly traversing or hydrating them. Native cancellation may be partial; do not advertise atomic rollback.


## 2026-12-07 - UI feedback follow-up
- D-037: Apply Sector accent to native checked/hover/pressed toggle and checkbox resources at application scope so popup dialogs share the palette. Keep disabled states native and choose contrasting on-accent text/glyphs.
- D-038: Dual panes each expose a sidebar. Configuration remains shared; selections and navigation targets are independent. Hiding the right side preserves its controls/history.
- D-039: Pointer-triggered XAML context menus use event coordinates relative to their target; keyboard requests retain anchored placement. Hide accelerator tooltips on the root while preserving keyboard commands.


- D-040: Use a per-tab draggable divider with a 12-DIP center snap, double-click/Home reset and keyboard resize. Center includes the outer left sidebar so complete browsing panes balance visually. Keep ratio in memory across toggles/resizes; do not introduce saved workspace/history. Stretch content to full height and match sidebar widths.


- D-041: Explicitly chosen per-folder item layouts persist by normalized full path and override a separately configurable default. Default starts at Medium icons; the prior implicit last-used global view is superseded. Only chosen view preferences add folder paths to settings; ordinary navigation/history/tabs remain unpersisted. Apply preferences only on successful destination changes and preserve them across unrelated saves.
- D-042: Override the pinned native TabView's top alignment at the control itself. Layout checks must compare pane/sidebar height to the actual window viewport, rather than only to nested parents.

- File actions apply to the pane that owns the command bar. Paste uses the existing transfer engine and preserves both files on a name collision. Delete uses Windows recycling and explicit confirmation. Breadcrumbs reuse normal navigation history. Sidebar narrowing and command overflow preserve browsing space.

- D-043: The user approved one separate, resizable, non-modal Settings window with independent placement, category navigation, Apply/OK/Cancel, appearance preview rollback, and a two-column shortcut editor. Implementation starts on “sector it.” The remaining SP items are roadmap proposals.

- D-044: Integrate the browser's existing TabView into the native title bar. Let Windows own dragging in the dedicated blank area and retain native caption buttons and window management. Keep one Sector brand and a distinct selected-tab accent.

## SP-022 — Hidden and protected system items

Sector uses separate listing preferences for Hidden and System attributes. System takes precedence when both attributes are present. Reparse points follow the attributes returned for the entry itself. Filtering applies to folder contents and preserves direct navigation.

## Version management

- D-045 — The user approved 0.4.0 as the current version and MAJOR.MINOR.PATCH for future development, with numbered prerelease builds when needed. The earlier milestones are retrospective classifications. No historical release records or tags are created for them.
- D-046 — Version.props is authoritative. Windows file and assembly versions use the numeric core. Product Version adds the source commit and a unique marker for each dirty or unversioned build. About Sector reads the compiled assembly metadata. Approval is required before tagging a milestone or promoting to main.

## 2026-12-10 — Local filename index

Keep one temporary in-memory index per open pane search. The index captures filename and listing metadata within the current scope on fixed local drives. Watch changes to invalidate it, bound reuse to 30 seconds and cap it at 50,000 entries per pane. F5 always scans the disk. Use the regular scan for unwatchable, oversized, or partially inaccessible locations. Search scope and history stay in memory. [FileSystemWatcher documentation](https://learn.microsoft.com/dotnet/api/System.IO.FileSystemWatcher)

## 2026-12-11 — Windows file-manager defaults

SD-010 and SD-011 stay opt-in. Windows 11's documented defaults platform registers handlers for file extensions and URI schemes and directs users to Windows Settings for supported associations. The association API has no system-wide file-manager type. The Files project also documents its default file manager feature as an optional registry workaround. Sector leaves Windows folder and drive defaults with their existing handlers. [Windows app defaults platform](https://learn.microsoft.com/en-us/windows/apps/develop/windows-integration/default-apps-platform) [Windows association types](https://learn.microsoft.com/en-us/windows/win32/api/shobjidl_core/ne-shobjidl_core-associationtype) [Files advanced settings](https://files.community/docs/customize-settings/advanced)

Windows documents explicit shortcut-menu verbs for Shell objects. A future opt-in Open in Sector command could own its registration and remove its own entry when disabled. Windows also documents SHOpenFolderAndSelectItems for explicitly opening a folder or selection in Explorer. Restoring defaults altered by an unrelated application depends on that application's ownership and rollback behavior. Keep that separate from a Sector-owned opt-in entry. [Shell shortcut menus](https://learn.microsoft.com/en-us/windows/win32/shell/context-menu-handlers) [Open an Explorer window](https://learn.microsoft.com/en-us/windows/win32/api/shlobj_core/nf-shlobj_core-shopenfolderandselectitems)

## 2026-12-11 — SD-012 native context menu

Sector continues to host the native full Windows Shell item menu through IContextMenu and TrackPopupMenuEx. Microsoft's Windows 11 extension guidance documents adding commands to the modern menu inside File Explorer through IExplorerCommand and app identity. The reviewed public APIs expose no supported way for Sector to host Explorer's modern menu or inherit Explorer's menu style. Leave Windows menu preferences alone. [Hosting IContextMenu](https://devblogs.microsoft.com/oldnewthing/20040922-00/?p=37793) [Adding an Explorer menu command](https://learn.microsoft.com/en-us/windows/apps/desktop/modernize/integrate-packaged-app-with-file-explorer)

## 2026-12-13 — Native menus in folders and search

Use the current folder's [CreateViewObject](https://learn.microsoft.com/en-us/windows/win32/api/shobjidl_core/nf-shobjidl_core-ishellfolder-createviewobject) for empty folder space. Add pane actions in a separate command range. This PC and search backgrounds offer View and Refresh because they have no single writable destination. Sector does not implement grouped folder views. Mixed results use the desktop Shell folder and absolute identifiers for every selection, plus [SHMultiFileProperties](https://learn.microsoft.com/en-us/windows/win32/api/shlobj/nf-shlobj-shmultifileproperties) for the merged property sheet. Never narrow an operation to the first directory.

Keep the full native popup and user-installed extensions. Request [asynchronous verb state](https://learn.microsoft.com/en-us/windows/win32/api/shobjidl_core/nf-shobjidl_core-icontextmenu-querycontextmenu) and skip popup animation. Build a fresh menu per request to avoid stale commands. The development build uses optional, undocumented UXTheme exports 135 and 136 for the process menu preference on Windows 11. These can change. Missing exports fall back to Windows styling, high contrast requests the system default and no Windows preferences are written. Recheck this compatibility choice before stable promotion.

## 2026-12-19 — Folder double-click

The user approved bringing the dev.1 prototype into dev.4 as a visible opt-in. Settings reads the current state. Only an explicit button press changes it, immediately and independently of Apply or Cancel. Keep the ordinary right-click command separate. Launch the registered executable with a quoted folder argument. Moving the desktop shortcut alone never redirects an existing registration.

Register a dedicated, owned verb in the per-user Directory class only when there is no per-user default and the effective default is the stock “none” with Explorer's open command available. Verify the merged default and command after writing. On failure, roll back. Restore removes the override if it still names Sector and cleans up only Sector's registration and empty parent keys it created. Respect other applications' defaults and existing Explorer commands. This is a workaround for opening filesystem folders, with no change to Windows file pickers, virtual folders, drives or Win+E.

## 2026-12-19 — First native menu

After initial navigation, give rendering a 250 ms head start, then build and discard one menu for the application's own Assets folder on a dedicated Windows STA dispatcher. Lightweight default-command queries left most of the first request cost in the UI path. Skip UNC paths, non-fixed drives and a reparse point at Assets. A real request or window close cancels pending preparation. Once a query starts it can finish independently. Never wait for it on the UI thread or reuse commands, selection or COM objects across requests.

This moves some Shell extension work earlier in each process, including sessions with no right-click. Extension performance varies. Launch with SECTOR_DISABLE_MENU_WARMUP=1 for comparison or to bypass preparation when troubleshooting an extension. No persistent setting or registration is involved.

## 2026-12-19 — Keep folder activation with the dev shortcut

The user requested that the active dev folder double-click registration follow each verified dev shortcut deployment. Keep the direct executable command used by Settings and Restore File Explorer. Update it during deployment under the same mutex as Settings. Only change the existing per-user command when Sector owns it, both the user and effective defaults still select it, and the command matches the outgoing dev copy. Preserve registration metadata, stock Explorer, stable, Win+E and the separate **Open in Sector** context command.

The deployment script backs up the outgoing shortcut, validates the new shortcut and merged registration and rolls back on failure. No resident watcher, automatic re-enrollment, app version change or stable update is needed. Manual shortcut edits outside the script do not change Windows registrations.

## 2026-12-19 — Include Open in Sector in dev deployments

The user extended the dev shortcut workflow to the independent right-click command. Move its launch command and SectorSystem.Executable together only if the per-user and merged registrations identify the same outgoing copy and are owned by Sector. Keep the verb and its removal metadata intact. Verify both registrations and roll back changed values and the shortcut on failure.

Evaluate each opt-in independently. Restoring File Explorer leaves the right-click command available if selected. Removing the right-click command leaves the folder default alone. A deployment must never enable an absent command. Manual shortcut edits outside the deployment script do not update Windows.
