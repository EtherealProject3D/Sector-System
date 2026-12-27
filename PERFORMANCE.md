# Sector architecture and performance review

Windows 11 x64 · 2026-12-26 · [0.6.8-dev.1 verification](TESTING.md#068-dev1-icons-and-thumbnails)

## 0.6.8-dev.1 icons and thumbnails

Compared the outgoing desktop build c5af8bd with f12495c using `scripts/Measure-Performance.ps1 -Trials 3` and the same command with `-Interactions`. Each used its own extracted x64 executable, disposable folders and isolated settings on this PC. Values are medians in milliseconds. Selection and native menu preparation cover 36 samples per build in the 1,000-folder fixture.

| Operation | 0.6.7-dev.14 | 0.6.8-dev.1 |
|---|---:|---:|
| Startup ready | 619.53 | 574.14 |
| 325 items, Medium icons first item frame | 156.21 | 144.86 |
| 325 items, List first item frame | 119.92 | 127.59 |
| 5,000 items, Medium icons first item frame | 135.03 | 121.76 |
| 5,000 items, List first item frame | 137.35 | 133.48 |
| Selection handler | 0.76 | 0.71 |
| Next frame | 2.78 | 2.64 |
| Prepare native menu after changing selection | 43.74 | 41.30 |
| 48 photos, empty process cache | 460.81 | 409.21 |
| Same photos, second pass | 36.39 | 35.45 |
| Latest preview after cancellation | 10.32 | 9.78 |

All large listing interactions passed and each cancellation trial dropped 47 earlier requests. List at 325 items rose by 7.67 ms. The 95th percentile for next frame rose from 4.77 to 5.23 ms. Startup and image timings depend on machine load and Windows caches. The first batch of 48 photos took 832 and 905 ms respectively. Three trials give a regression check, not a guaranteed speedup. The menu timer stops at command preparation. Separate rendered checks observed zero thumbnail requests for icon-only media.

Windows reports association changes to the main window. Sector waits for 200 ms of quiet, clears cached pixels and previews, and rechecks type text once per known extension on a worker. Open views retain their entries. The thumbnail switch only refreshes eligible tiles and leaves the independent Preview pane available.

## 0.6.7-dev.14 follow-up

The user accepted dev.13 responsiveness. Dev.14 retained 47–63 ms desktop selection highlights with UI inspection active. Native menus appeared in 156 and 141 ms in this run. Warm Shell state and the desktop inspector affect the comparison. Continue to monitor the first menu after startup. Over 62 requests spaced about five seconds apart, the maximum measured handler time was 1.9 ms and the maximum native preparation time was 95.25 ms.

The [Windows Shell icon lookup](https://learn.microsoft.com/en-us/windows/win32/api/shellapi/nf-shellapi-shgetfileinfow) now supplies the image list and icon index for matching ordinary folders. A single generic reference replaces repeated raster comparisons. Explicit resources retain their own artwork.

## 0.6.7-dev.13 responsiveness recovery

The user confirmed Quick access insertion in dev.12 and reported serious delays in selection, menus and closing. A local Windows 11 test reproduced the delays in both dev.8 and dev.12 with a client inspecting the UI Automation tree. The same folder was substantially faster in stock File Explorer. This comparison cannot assign the original field report to a particular client.

### What the profiler showed

In a five-second Visual Studio trace, an untouched prototype spent about four CPU seconds on a busy UI thread. Sampled stacks repeatedly entered UIAutomationCore through COM and WinUI. A separate short Windows UI Automation trace identified the desktop testing client as the peer in that run. Before inspection the test process used no measurable CPU during a one-second interval. This is a stress condition, not a general idle estimate. No external client, Shell extension or accessibility service was disabled.

The old Details tree presented a selectable item named with the record dump, an unlabeled image and four text controls per folder. Returning the filename alone still produced 281–360 ms selections. Removing tooltips also failed to resolve the stalls. The dev.13 list now exposes a single item with a short name, a description for type, modified time, size and search location, and a separate hidden status. The raw tree retains the individual cells. The row cache for Details and Content is bounded. List retains its existing horizontal layout.

### How to retest

Use the [desktop comparison](TESTING.md#067-dev13-responsiveness-recovery) alongside the isolated interaction test. Fully exit each test instance between runs. With the same screen and folder, observe three different selections, two native menus on different folders separated by Escape, then Alt+F4. Record the first visible response as well as internal timings. Repeat with a UI Automation client reading the visible tree and document that load. Use a matched user profile and the same extensions. The native Shell query can still dominate the first menu. Avoid treating a single short run as an upper bound.

## Follow-up on dev.11

Dev.10 failed user acceptance. A drag could give no cue and create no pin. Startup sometimes remained sluggish for minutes, with an immediate recovery after a restart. The desktop automation performs a single move between points, which favored the earlier fast path.

A five-second gap between requests exposed a repeatable cost that a tight loop missed. Run `./scripts/Measure-Performance.ps1 -Executable $exe -Interactions -Extended -Trials 1` for 62 samples. The fixture selects adjacent folders, verifies a changed target and counts native commands without invoking one. Compare BindMs and QueryMs with ChangedMenuMs. All timings end before the popup is displayed. The next useful trace for a slow real folder is the opt-in capture below. Avoid attributing Shell time to any one extension without evidence.

## Earlier findings

The user reports delayed highlighting and roughly one second per folder menu throughout dev.9, including fresh windows. Repeated local menus were much quicker here, so the source of the full delay remains open. A separate fast-drop failure was reproduced and fixed. Selection also had measurable avoidable costs. These results support keeping WinUI 3, C# and the native Windows menu.

### Where time goes

| Area | Execution and ownership | Finding and decision |
| --- | --- | --- |
| Startup and tabs | App, MainWindow, TabViewModel, BrowserPane | Each tab retains two pane models and views. The UI thread owns XAML. Limit selection changes to the affected list and status text. Avoid icon sizing for a hidden grid. Retain independent locations and filters. |
| Listing and search | FileSystemBrowser, PaneViewModel, FolderSearchIndex | Directory reads and searches run on workers, with cancellation and stale-request guards. A temporary search snapshot has a 50,000-entry cap and a 30-second age limit. The UI projects visible rows when the listing, filter or sort changes. An ordinary selection does not rescan the folder. |
| Selection | BrowserPane.FileControls, Appearance, Marquee, MainWindow.StatusBar | A regular selection invoked the full command refresh, including a synchronous Windows clipboard lookup and updating unrelated controls. Now clipboard changes and full pane updates handle Paste. Selection updates only selection commands, active inspectors and text. Small changes to striped Details rows repaint affected containers. Background detection precedes marquee viewport discovery. |
| Native menus | BrowserPane, ShellContextMenu, ShellMenuWarmup | The folder pin command in dev.9 only adds a menu entry until invoked. Startup warms bundled examples on a dedicated STA. Real requests still build a fresh menu on the owner thread. Replacing the selection skips an intermediate clear, and validation after yielding checks the selected target. Keep context objects, identifiers and actions tied to the actual selection. |
| Dragging | DragDropSupport, MainWindow.QuickAccess, SidebarPanel | Local drags carry paths and type information in a UI-thread session. A process-specific marker distinguishes them from external storage packages. Hover reuses local metadata or a weakly keyed request for an external data view. The final transfer still validates the actual payload and destination. |
| Pinning | SidebarEditor and SettingsService | The Quick access heading has a fixed minimum hit area. An independent drop surface covers the heading during a local folder drag. A pin glyph remains visible on the icon rail. Pointer tracking can take over when a press reaches the heading or an insertion edge without a Windows drag. The non-interactive line moves with a transform over the existing rows. Normal local pin and reorder operations wait for drag completion before rebuilding the sidebar. A fast pin drag takes pointer capture and requires release on a valid target in that sidebar. Escape or lost capture discards the pending action. Pinning never asks the source to move files. |
| Icons and previews | ShellIconService, PreviewService | Rows consolidate property and size updates at low dispatcher priority. Unloaded rows skip the queued lookup. Four workers extract icons. At 128 entries the cache evicts the oldest task on insertion. Thumbnails use two workers, cancellation and a 128-entry / 16 MiB encoded cache. Keep WinRT image sources per realized control. Check queue wait and repeated Shell requests if scrolling degrades. |
| Settings and file operations | SettingsService, TransferService, rename and transfer histories | Explicit settings writes replace a temporary file. Transfer preparation validates paths before the Shell action. Keep file transfers separate from shortcut edits. Row centers accept normal transfers, the heading appends and local folder drops at pin edges insert by shortcut identity. |
| Delivery | Version.props, Verify, packaging, Update Manager | Verify the build identity and ZIP contents before switching the local shortcut. Keep opt-in registrations, the stable release and the previous versioned directory independent. Update download and rollback are outside the selection and menu path. |

## Diagnosing a remaining slow click

1. Compare fresh launches and several different ordinary folders in one window. Record selection and the menu separately. Repeat in the same view with the same clipboard state, extensions, theme, pane count and location. Avoid clearing the user's clipboard or changing Shell settings.
2. Run the interaction benchmark and a separate first-menu trial. The single-folder repeat measures a preselected target. The interaction trial selects a different row for each menu. Both stop at menu readiness. Keep input-to-readable measurements separate.
3. If a slow case recurs, use the existing local opt-in capture via scripts/Start-CrashCapture.ps1 with the dev executable. The menu-request record reports selection and dispatch. The menu-ready record reports binding and QueryContextMenu time. The new fields contain counts and timings only. Capture is off by default and writing the log can affect timing.
4. A delay before the request reaches Sector or after native preparation needs desktop input/presentation timing. A long query points to the Shell callback path. Preserve the user's extension set when reproducing it. Do not cache live menus or cut off an in-flight extension call.

Regression signals for this machine are a selection handler consistently taking a frame, a persistent return of second-long menus, a moving drop target, a duplicate pin, or any source change on pin. The existing 150 ms visible-menu goal remains open for first clicks. Keep measurements machine-specific.
