# Sector architecture and performance review

Windows 11 x64 · 2026-12-24 · 0.6.7-dev.10 · [measurements](TESTING.md#067-dev10-selection-and-quick-access)

## Findings

The user reports delayed highlighting and roughly one second per folder menu throughout dev.9, including fresh windows. Repeated local menus were much quicker here, so the source of the full delay remains open. A separate fast-drop failure was reproduced and fixed. Selection also had measurable avoidable costs. These results support keeping WinUI 3, C# and the native Windows menu.

### Where time goes

| Area | Execution and ownership | Finding and decision |
| --- | --- | --- |
| Startup and tabs | App, MainWindow, TabViewModel, BrowserPane | Each tab retains two pane models and views. The UI thread owns XAML. Limit selection changes to the affected list and status text. Avoid icon sizing for a hidden grid. Retain independent locations and filters. |
| Listing and search | FileSystemBrowser, PaneViewModel, FolderSearchIndex | Directory reads and searches run on workers, with cancellation and stale-request guards. A temporary search snapshot has a 50,000-entry cap and a 30-second age limit. The UI projects visible rows when the listing, filter or sort changes. An ordinary selection does not rescan the folder. |
| Selection | BrowserPane.FileControls, Appearance, Marquee, MainWindow.StatusBar | A regular selection invoked the full command refresh, including a synchronous Windows clipboard lookup and updating unrelated controls. Now clipboard changes and full pane updates handle Paste. Selection updates only selection commands, active inspectors and text. Small changes to striped Details rows repaint affected containers. Background detection precedes marquee viewport discovery. |
| Native menus | BrowserPane, ShellContextMenu, ShellMenuWarmup | The folder pin command in dev.9 only adds a menu entry until invoked. Startup warms bundled examples on a dedicated STA. Real requests still build a fresh menu on the owner thread. Replacing the selection skips an intermediate clear, and validation after yielding checks the selected target. Keep context objects, identifiers and actions tied to the actual selection. |
| Dragging | DragDropSupport, MainWindow.QuickAccess, SidebarPanel | Local drags carry paths and type information in a UI-thread session. A process-specific marker distinguishes them from external storage packages. Hover reuses local metadata or a weakly keyed request for an external data view. The final transfer still validates the actual payload and destination. |
| Pinning | SidebarEditor and SettingsService | The Quick access heading has a fixed minimum hit area. Its label changes in place during a local folder drag. Only the hovered row gets a tint. Normal local pin and reorder operations wait for drag completion before rebuilding the sidebar. A fast drag already on a valid target takes pointer capture and requires a matching release. Escape or lost capture discards the pending action. Pinning never asks the source to move files. |
| Icons and previews | ShellIconService, PreviewService | Icon extraction uses four workers and clears its task cache at 128 entries. Thumbnails use two workers, cancellation and a 128-entry / 16 MiB encoded cache. Keep WinRT image sources per realized control. Profile eviction and queue wait before changing these caches if scrolling degrades. |
| Settings and file operations | SettingsService, TransferService, rename and transfer histories | Explicit settings writes replace a temporary file. Transfer preparation validates paths before the Shell action. Keep file transfers separate from shortcut edits. Folder-row drops remain transfers, the heading pins, and pin reordering uses identities. |
| Delivery | Version.props, Verify, packaging, Update Manager | Verify the build identity and ZIP contents before switching the local shortcut. Keep opt-in registrations, the stable release and the previous versioned directory independent. Update download and rollback are outside the selection and menu path. |

## Diagnosing a remaining slow click

1. Compare fresh launches and several different ordinary folders in one window. Record selection and the menu separately. Repeat in the same view with the same clipboard state, extensions, theme, pane count and location. Avoid clearing the user's clipboard or changing Shell settings.
2. Run the interaction benchmark and a separate first-menu trial. The single-folder repeat measures a preselected target. The interaction trial selects a different row for each menu. Both stop at menu readiness. Keep input-to-readable measurements separate.
3. If a slow case recurs, use the existing local opt-in capture via scripts/Start-CrashCapture.ps1 with the dev executable. The menu-request record reports selection and dispatch. The menu-ready record reports binding and QueryContextMenu time. The new fields contain counts and timings only. Capture is off by default and writing the log can affect timing.
4. A delay before the request reaches Sector or after native preparation needs desktop input/presentation timing. A long query points to the Shell callback path. Preserve the user's extension set when reproducing it. Do not cache live menus or cut off an in-flight extension call.

Regression signals for this machine are a selection handler consistently taking a frame, a persistent return of second-long menus, a moving drop target, a duplicate pin, or any source change on pin. The existing 150 ms visible-menu goal remains open for first clicks. Keep measurements machine-specific.
