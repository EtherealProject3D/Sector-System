# Current status

Updated: 2026-12-26 (America/Los_Angeles).
Owner: Sector desktop development.
Stable: [v0.6.7](https://github.com/EtherealProject3D/Sector-System/releases/tag/v0.6.7) on main. Integration: dev. Separate desktop build: 0.6.8-dev.1.
Scope: Sector desktop development on feature/sector-068-icons. [Association change and reversal](TESTING.md#068-dev1-disposable-association-test) passed on disposable Windows 11 with the archived f12495c package. Signing remains deferred.

## 0.6.8-dev.1 desktop verification

Clean Windows x64 build f12495c is on Sector System Dev, folder double-click and Open in Sector. The old dev.14 executable and shortcut backup remain available. Stable v0.6.7 and Win+E are unchanged.

**View → Show thumbnails** and **Settings → Appearance → Show thumbnails** share the existing saved preference. Windows association changes invalidate Sector's caches without a folder reload. [Tests and pending field checks](TESTING.md#068-dev1-icons-and-thumbnails) cover rendered media, stale search labels, selection and the real Shell notification. [Performance comparison](PERFORMANCE.md#068-dev1-icons-and-thumbnails) covers startup, listings, media, selection and menu preparation.

## 0.6.7 published

[Windows x64 installer](https://github.com/EtherealProject3D/Sector-System/releases/download/v0.6.7/SectorSystem-v0.6.7-win-x64.msi) · [Portable ZIP](https://github.com/EtherealProject3D/Sector-System/releases/download/v0.6.7/SectorSystem-v0.6.7-win-x64.zip) · [SHA-256 files](https://github.com/EtherealProject3D/Sector-System/releases/tag/v0.6.7)

The regular release is live. Tag v0.6.7 points to the packaged application commit a3569db. Approved source was merged through [dev #18](https://github.com/EtherealProject3D/Sector-System/pull/18) and [main #19](https://github.com/EtherealProject3D/Sector-System/pull/19). [Public download and updater checks](TESTING.md#067-public-release) passed. At publication the installed copy, dev.14 shortcut, Win+E and user preferences were unchanged.

## 0.6.7-dev.14 and 0.6.7 release candidate

Dev.14 c5af8bd was verified on the desktop shortcut and both enabled Explorer commands. The user accepted dev.13 responsiveness. The live filter and sustained interaction checks passed. Ordinary folder artwork now uses Windows icon identity. The first menu measured 156 ms in this desktop check and can vary.

The unsigned candidate a3569db on feature/v0.6.7-release-candidate passed 340 core checks, rendered checks, both Windows workflows, ZIP, MSI, Explorer Extract All, About, isolated upgrade and rollback from v0.6.6. [Evidence and release hashes](TESTING.md#067-dev14-and-067-release-candidate). The separate installed copy and Win+E are unchanged. The user approved this candidate for the regular release.

## 0.6.7-dev.13 responsiveness recovery

Clean Windows x64 build 6be1baa is on Sector System Dev and both enabled Explorer commands. Dev.12 is retained for rollback. All 318 core checks, rendered rerun, extracted application, ZIP and both Windows workflows passed. [Verification and the transient icon result](TESTING.md#067-dev13-responsiveness-recovery)

Under active desktop inspection, highlights took 47–63 ms and the second menu took 125 ms. The first menu took 531 ms, including a 453 ms native Shell query. Confirm ordinary use after fresh startup, long pauses and screen reader behavior. The inspector contributed to the reproduced delay. See [performance review](PERFORMANCE.md). No stable changes or release.

## 0.6.7-dev.12 Quick access insertion

Clean Windows x64 9dde25a runs from Sector System Dev and both previously enabled Explorer commands. Drag folders from Sector to an accent line between pins. Use the heading to append or a folder center for transfers. Retain dev.11 for rollback. No promotion, release or tag.

The packaged build passed insertion in Compact Details and restored the original settings hash after unpinning. [Tests and limitations](TESTING.md#067-dev12-quick-access-insertion) cover the 317 checks, Windows suite and the remaining physical transfer check. Keep the earlier startup and native menu investigations open.

## 0.6.7-dev.11 Quick access and intermittent delays

Clean Windows x64 build a183b14 is on Sector System Dev and both enabled Explorer commands. The packaged Compact view passed pin and unpin with the original settings hash restored. All 313 core checks, rendered checks, ZIP and both Windows workflows passed. Retain dev.10 for rollback. [Tests and timings](TESTING.md#067-dev11-quick-access-and-intermittent-delays)

Check sustained dragging on the user's desktop. The reported multi-minute startup stall remains open. Menus took about 49 ms in rapid tests and 222 ms after five-second pauses, mostly in the native Windows query. [Performance investigation](PERFORMANCE.md)

## 0.6.7-dev.10 selection and Quick access

Clean Windows x64 build 4437f25 is on Sector System Dev and both previously enabled Explorer commands. Retain dev.9 for rollback. All 313 core checks, rendered suite, packaged launch and Windows foundation CI passed. [Review](PERFORMANCE.md) · [Timings, test results and open checks](TESTING.md#067-dev10-selection-and-quick-access)

Median selection work fell from 1.98 to 0.48 ms. Repeated visible folder menus took 94 ms here. The user's roughly one-second repeat delay in fresh windows remains unconfirmed. Fast pinning, reordering and two-pane drops passed. Check sustained pointer feedback and dragging from a separate Explorer window. No stable changes, release or tag.

## 0.6.7-dev.9 view filters and Quick access

Clean x64 application c1e231a adds Include and Exclude for ten categories and custom extensions in folders and search. Filters are independent in each pane and can be remembered per folder. Drop folders on the Quick access heading to pin them. Pins can be reordered or removed without changing the folders.

[Verification](TESTING.md#067-dev9-view-filters-and-quick-access) passed 313 core checks, rendered Windows and packaged checks, both GitHub workflows and local launch through the dev shortcut and both enabled Explorer commands. Retain dev.8 for rollback. Live drag from a separate File Explorer window remains to be checked. The installed copy, Win+E, dev and main were left alone.

## 0.6.7-dev.8 first right-click after startup

Clean Windows x64 build 342dcc3 begins Shell preparation during startup using only the app executable and assets. In 36 paired launches, median immediate menu preparation fell from 353.5 ms to 114.5 ms. Median startup readiness rose from 611 to 624 ms on this PC. In a separate 54-popup desktop comparison after startup, the first TXT menu appeared in 156 ms versus 157 ms on dev.7 and 297 ms in File Explorer. The folder median improved from 218 to 172 ms. Most settled file times were comparable to dev.7. TXT, PNG and folder menus still exceeded 150 ms. [Measurements and checks](TESTING.md#067-dev8-first-right-click-after-startup)

All 292 local checks, desktop rerun, packaged preview, x64 ZIP smoke and both GitHub Windows workflows passed. The first local desktop run stopped on rounded selection. It passed unchanged on repeat, in the package and on CI. Watch for recurrence.

Sector System Dev and both previously enabled Explorer commands were verified on dev.8. The separate MSI and Win+E were untouched. Keep the dev.7 backup. The user confirmed improved right-click responsiveness in daily use. Obtain checkpoint approval before tagging.

## 0.6.7-dev.7 visible first menu

Clean x64 app e07f158 prepares a bundled file after the folder query. Across three fresh processes per target on this desktop, median click-to-visible time fell from 500 to 172 ms for TXT and from 437 to 297 ms for folders. File Explorer measured 719 and 297 ms respectively. Immediate clicks, changes of theme and different extensions can still be slower. The user confirmed the 7-Zip fix on dev.6.

All 292 local checks, rendered desktop checks, packaged preview, ZIP and long-path smoke passed. Verified light preview, dark restoration, the Settings title and duplicate-tab checks. Both Windows workflows passed at 8c993e6, including real high-contrast fallback and restoration on the disposable runner. [Timings and validation](TESTING.md#067-dev7-visible-first-menu)

The user confirmed dev.7 improved responsiveness and reported residual delay after launch and when changing file types. See dev.8 above.

## 0.6.7-dev.6 dual-pane focus verification

Clean build 35d8f6e fixes the intermittent right-pane test. WinUI could deliver GotFocus after the old 80 ms check. The test now waits for the actual routed event and checks where keyboard focus landed. Runtime keyboard behavior is unchanged. All 292 core checks and full desktop verification passed locally and in Windows CI. The packaged copy passed three additional desktop runs. [Evidence](TESTING.md#067-dev6-dual-pane-focus-verification)

## 0.6.7-dev.5 first right-click

Clean application 80dffda prepares the Windows Shell on a separate thread after initial navigation. Median first menu preparation fell from 310 to 104 ms for TXT files and from 297 to 108 ms for folders in the same build. Immediate clicks and individual extensions can still be slow. All 292 checks, rendered desktop smoke, x64 packaging, both Windows CI workflows and the live shortcut/menu check passed. [Method and results](TESTING.md#067-dev5-first-right-click)

Use scripts/Update-DevShortcut.ps1 for every future verified dev shortcut update. An existing opt-in for the previous dev target follows the shortcut. Restore File Explorer stays in effect if selected. The right-click command follows independently, including its registered path in Settings. Windows CI passed at tooling commit 87f037a, including all 18 deployment checks. [Deployment checks](TESTING.md#open-in-sector-dev-shortcut-migration)

## 0.6.7-dev.4 folder double-click

Clean application e09c078 integrates the dev.1 prototype on top of the dev.3 search and menu changes. The option is visible in Settings > File operations and starts off. Local Windows and CI verification passed, including 292 checks, the rendered UI, packaging and disposable Windows 11 activation and restoration. The user confirmed desktop folder double-click and Restore File Explorer both work. [Results](TESTING.md#067-dev4-folder-double-click)

## 0.6.7-dev.3 Windows context menus

Clean application c4241ee passed 284 core checks, Windows CI, ZIP and MSI CI, and direct dual-pane menu tests. Search selections across folders now support native actions and combined Properties. Empty folder space hosts Shell extensions and pane actions. Dark popups worked on the test PC. The optional theme functions are undocumented. See dev.6 for focus and dev.7 for first-menu timings. [Verification](TESTING.md#067-dev3-windows-context-menus)

## 0.6.7-dev.2 search and native menu stabilization

Clean Windows x64 application commit d495bdb passed local core checks, Windows CI and packaging. Desktop tests covered both drag directions, copying to Explorer, both search-tab directions, native Properties, Escape and 7-Zip. The reported Add to archive crash did not reproduce on either build. The user later confirmed the 7-Zip fix. The folder experiment was integrated in dev.4. [Verification](TESTING.md#067-dev2-search-and-native-menu-stabilization)

## 0.6.6 stable release

The clean v0.6.6 updater passed a throttled local download beyond five minutes and verified and staged the package in 5:26.2. The existing installation, settings, portable dev build, and desktop shortcut were verified unchanged. [Slow-download verification](TESTING.md#v066-local-download-beyond-five-minutes)

The user confirmed the hotfix works and approved the stable [v0.6.6](https://github.com/EtherealProject3D/Sector-System/releases/tag/v0.6.6) release. PR #14 promoted the tested application to main. The x64 ZIP, MSI, and SHA-256 files are available as regular release assets. The progress bar worked from the installed 0.6.5 copy. The old updater canceled the transfer after five minutes. The installed copy was then upgraded manually to stable v0.6.6 and launched successfully. Settings and the separate portable dev build and shortcut were verified unchanged. [Published verification](TESTING.md#066-published-windows-x64-release)

## 0.6.6-dev.1 — Update download reliability

The updater allows transfers to continue while data keeps arriving and reports a stalled transfer or timed-out GitHub request separately from cancellation. The existing About Sector progress bar shows bytes and percentage for downloads. Two crash dumps from the reported native-menu failure point to the synchronous menu loop inside WinUI input dispatch. The candidate defers the menu until the event returns. Windows CI and local targeted tests passed. The exact f049c59 ZIP and MSI are available for testing. User confirmation is pending. [Verification](TESTING.md#066-dev1--update-timeout-and-properties-investigation)

## 0.6.5 Windows x64 stable release

The user accepted both packages on a second Windows 11 computer. PR #10 promoted the application to main, and the regular [v0.6.5](https://github.com/EtherealProject3D/Sector-System/releases/tag/v0.6.5) release uses the exact ZIP and MSI from the accepted Actions run. The stable tag identifies their source at cb3f001. The live Update Manager feed resolves both package types to that build. Signing, 150% DPI, and 32:9 ultrawide checks remain deferred. [Published package verification](TESTING.md#065-published-windows-x64-release)

## 0.6.5 Windows x64 candidate on dev

PR #8 integrated Pass 6 into dev. The clean candidate at cb3f001 passed Windows CI, Explorer ZIP extraction and normal and deep launches, large-folder checks, and the MSI and portable update and rollback lifecycle with settings preserved. The user accepted both packages on the second computer, and PR #10 promoted the build to main. Signing and physical 150% DPI and ultrawide checks are deferred. [Candidate verification](TESTING.md#065-windows-x64-candidate-acceptance) · [Windows artifacts](https://github.com/EtherealProject3D/Sector-System/actions/runs/48910953306#artifacts)

## Pass 6 checkpoint — 0.6.5-dev.2

The approved [v0.6.5-dev.2](https://github.com/EtherealProject3D/Sector-System/tree/v0.6.5-dev.2) tag points to verified application commit dfcb04d. Main stays at v0.5.8 and signing remains deferred.

SD-012 passed on Windows 11 x64. Right-click and Shift+F10 opened the native full menu at the pointer or focused row respectively in both Details panes. Escape preserved the selection and native Properties targeted both selected files. Sector keeps the full menu through the documented Windows Shell APIs. [Verification](TESTING.md#sd-012-native-context-menu-acceptance--065-dev2) · [Menu decision](DECISIONS.md#2026-12-11--sd-012-native-context-menu)

## Explorer folder commands — 0.6.5-dev.2

Settings > File operations can add, remove, or rebind the optional **Open in Sector** folder command for the current Windows user. It appears under **Show more options** in File Explorer. Sector's folder command bar offers **Open in File Explorer** under More. The Windows x64 build at dfcb04d passed 280 core checks, the full Windows CI desktop smoke, and both focused folder handoffs. Disposable Windows 11 profiles verified add, invoke, and remove for the ZIP and MSI. The operations preserved the original folder defaults. [Verification](TESTING.md#explorer-folder-commands--065-dev2)

## Windows integration — Pass 6 kickoff

PR #7 integrated v0.6.4-dev.5 into dev. Pass 6 starts with research into supported Windows Shell behavior for optional file-manager integration, restoration of Explorer, and native context menus. The 0.6.5-dev.1 baseline records the default-manager feasibility result. Windows offers explicit folder actions, and the documented defaults platform covers file and link types. Sector and installer behavior are unchanged apart from version metadata. [Pass 5 integration](https://github.com/EtherealProject3D/Sector-System/pull/7) [Pass 6 roadmap](ROADMAP.md#phase-4-pass-6--windows-integration)

## Update download progress — 0.6.4-dev.5

About Sector shows a bar, transferred size, and percent for downloads, with separate verification status. The clean development build passed 270 checks and the full Windows UI rerun. A focused Windows run also verified the bar states. The user confirmed update, rollback, and settings preservation for the published MSI and ZIP on a second computer. [Verification](TESTING.md#update-download-progress--064-dev5)

## Windows clean-machine test pair — 0.6.4-dev.3 and 0.6.4-dev.4

Start with the dev.3 MSI or portable ZIP. In Settings > About Sector, select Include test prereleases and check for updates. dev.4 is the target and dev.3 is the recovery release. Both are unsigned prereleases. Signing remains deferred and v0.5.8 remains the latest stable release. [Install baseline](https://github.com/EtherealProject3D/Sector-System/releases/tag/v0.6.4-dev.3) [Update target](https://github.com/EtherealProject3D/Sector-System/releases/tag/v0.6.4-dev.4)

## Update Manager — 0.6.4-dev.2

About Sector checks GitHub for newer stable releases and verifies the x64 asset type and published digest. Installed updates stage a matching recovery MSI before changing the registered product. Portable updates open a new sibling copy and keep the old copy available. Clean Windows testing at 1dbb64d passed all 267 core checks and both local update and rollback paths. The profile settings checksum stayed the same. [Update Manager verification](TESTING.md#update-manager--064-dev2)

## Windows installer — 0.6.4-dev.1

The per-user x64 MSI is built from the verified portable ZIP. Clean application commit c34f85d passed installed startup, upgrade from the Pass 4 payload, fresh candidate installation, downgrade rejection and uninstall. The existing profile settings checksum stayed the same. [Installer verification](TESTING.md#windows-installer--064-dev1) [Windows packaging run](https://github.com/EtherealProject3D/Sector-System/actions/runs/48718559178)

## Distribution and Updates — Pass 5 kickoff

PR #6 merged the v0.6.3-dev.3 checkpoint and its verification notes into dev after the Windows check passed. Pass 5 starts with the Windows installer and the shared verified x64 payload. The scope includes the About page Update Manager, code signing, and clean Windows installation testing. [Integration PR](https://github.com/EtherealProject3D/Sector-System/pull/6) [Pass 5 roadmap](ROADMAP.md#phase-4-pass-5--distribution-and-updates)

## Pass 4 consolidated development build — 0.6.3-dev.3

More offers session undo and redo for Sector copies, moves and recycled deletes. Settings provides command visibility and configurable browser shortcuts. View toggles optional Preview and Details panes for selected folder items and search results. The existing batch rename history remains available under its own commands. [Verification and acceptance](TESTING.md#pass-4-consolidated-development-build--063-dev3)

The clean Windows x64 application commit b580c25 passed all 260 core checks, the full rendered desktop suite, and window persistence locally. The portable ZIP passed payload integrity and extracted startup at normal and 240-character paths. [Windows foundation run](https://github.com/EtherealProject3D/Sector-System/actions/runs/48715606928) [Local verification](TESTING.md#pass-4-consolidated-development-build--063-dev3)

## Batch rename baseline — 0.6.3-dev.2

Multi-item Rename previews each proposed name and blocks invalid, duplicate or occupied destinations. Properties opens the Windows Shell sheet from More. Batch rename history is scoped to the folder and window session, and replay checks names and item identity before applying.

Hands-on Windows acceptance confirmed both replay directions and verified that occupied destinations abort the batch. Clean application commit 0895754 passed all 245 core checks and the full Windows desktop smoke in CI. The portable ZIP launched from both normal and 240-character paths. [Windows foundation](https://github.com/EtherealProject3D/Sector-System/actions/runs/48712459198) [Windows release ZIP](https://github.com/EtherealProject3D/Sector-System/actions/runs/48712459074)

Clean application commit 1ed20c7 passed all 235 core checks and the complete Windows desktop smoke in CI. The portable ZIP passed startup from normal and 240-character paths. [Windows foundation](https://github.com/EtherealProject3D/Sector-System/actions/runs/48710877519) [Windows release ZIP](https://github.com/EtherealProject3D/Sector-System/actions/runs/48710877440)

## Search 2.0 — 0.6.2-dev.4

Pass 3 acceptance passed on a clean Windows x64 build of 8e1ff34. The approved v0.6.2-dev.4 tag points to that application commit. [Pass 3 acceptance](TESTING.md#pass-3-checkpoint-acceptance--062-dev4) [Pass 3 checkpoint](https://github.com/EtherealProject3D/Sector-System/tree/v0.6.2-dev.4)

Search supports file type, extension, and folder scope. The result location action opens the containing folder in a background tab and selects the result. Search offers all eight layouts independently of the folder view, with a Location column in Details. Repeat queries within one local folder and scope can reuse a temporary index. F5 rescans with the same query and filters. Date modified and File size combine with the existing query and scope. F5 uses the last applied filters, including when the Filters menu holds unsubmitted edits.

Application commit 8e1ff34 passed all 225 core checks and the full Windows desktop smoke on local retry and in clean CI. The portable ZIP launched from normal and 240-character paths. [Windows foundation](https://github.com/EtherealProject3D/Sector-System/actions/runs/48699193215) [Windows release ZIP](https://github.com/EtherealProject3D/Sector-System/actions/runs/48699193174)

Clean application commit 096a3a0 passed Windows foundation with all 218 checks and the full rendered suite. The portable ZIP passed startup from both normal and 240-character paths. [Windows foundation](https://github.com/EtherealProject3D/Sector-System/actions/runs/48696793510) [Windows release ZIP](https://github.com/EtherealProject3D/Sector-System/actions/runs/48696793442)

Both Windows CI workflows passed for the 0.6.2-dev.2 application commit 240c032, including the full rendered suite and portable ZIP startup. [Windows foundation](https://github.com/EtherealProject3D/Sector-System/actions/runs/48687887660) [Windows release ZIP](https://github.com/EtherealProject3D/Sector-System/actions/runs/48687888208)

The user confirmed the hidden-item appearance fix in 0.6.1-dev.7. It shipped in [v0.6.5](https://github.com/EtherealProject3D/Sector-System/releases/tag/v0.6.5), and [issue #3](https://github.com/EtherealProject3D/Sector-System/issues/3) was closed as completed with a [release confirmation](https://github.com/EtherealProject3D/Sector-System/issues/3#issuecomment-7642224993).

## Long executable path startup — 0.6.1-dev.7

Both Windows CI jobs passed for 0.6.1-dev.6. Sector now retries a local path-too-long startup failure through an existing short name, or a temporary junction when needed. The candidate passed startup at 240 and 248 characters, the full rendered smoke at 240 characters, and the 5,000-file benchmark. The release ZIP smoke now exercises an exact 240-character path. [Testing](TESTING.md#long-executable-path-startup--061-dev7)

## Startup heap-corruption investigation — 0.6.1-dev.6

The Windows build and portable ZIP CI for 0.6.1-dev.5 passed. Sector now uses Windows App SDK 2.7.2 to address the reproduced 0xC0000374 startup exit. The SDK candidate rendered and closed on all 20 local trials at the tested 115–215-character paths, and the real large-folder List accessibility repro passed three times after the upgrade. The 240-character loader case was addressed in the 0.6.1-dev.7 candidate above. [Testing](TESTING.md#startup-heap-corruption-investigation--061-dev6)

## Viewport-only horizontal List — 0.6.1-dev.5

List view uses the native GridView with no offscreen buffer. In three paired repros, the List realized 258 items instead of 1,204, and all three independent tree queries completed. Two completed Sector prototype trials passed the original 20,000-to-5,000 tab switch and accessibility query. The separate startup exits are still open. [Test results](TESTING.md#viewport-only-horizontal-list--061-dev5)

## Windows App SDK comparison — 0.6.1-dev.4

The standalone horizontal List stall reproduced locally with both Windows App SDK 1.6.9 and 2.7.2. A 2.7.2 native capture shows the same WinUI and UI Automation path as Sector's captures. Windows 11 25H2 Arm64 reproduced the stall with all three x64 fixtures under emulation. The production SDK stays pinned for this testing pass. [SDK comparison](TESTING.md#winui-sdk-comparison--061-dev4)

## Large-folder List hang investigation — 0.6.1-dev.4

At the original window size, one switch from the 20,000-item Medium Icons tab into the 5,000-item List tab rendered the files, then the external UI Automation tree query timed out repeatedly. The disposable variants did not establish a fix. Windows logged native 0xC000027B exits in three experimental sessions on two Windows App SDK servicing builds. Existing application source and the public release keep their current versions. [Investigation](TESTING.md#large-folder-list-hang-investigation--061-dev4)

A standalone WinUI fixture reproduced a post-switch UI thread stall after replacing a plain ListView with a horizontally scrolling GridView. It ran without Sector code. A single 20,000-item stock grid also stalled without a tab host. The post-switch dump showed the same WinUI and UI Automation path seen in Sector. Reproduce the horizontal List case on a second Windows build before attributing the entire Sector failure to the framework. [Repro evidence](TESTING.md#standalone-winui-tab-repro--061-dev4)

## Reliability stress — 0.6.1-dev.4

The clean Windows x64 build passed 24 isolated startups, six large-folder benchmark runs and 12 interactive tab open/close cycles. Switching between populated 5,000- and 20,000-item tabs left the test window unresponsive in three desktop sessions. Native stacks from the local captures show the UI thread in WinUI and Windows UI Automation. The earlier intermittent List crash did not recur. The hang needs a focused accessibility and virtualization investigation. [Testing](TESTING.md#reliability-stress--061-dev4)

## Startup layout — 0.6.1-dev.4

This PC starts without preparing the folder view templates or attaching a hidden right pane to the visual tree. The first tab supplies both sidebars, and same-monitor placement skips the intermediate move. The isolated Windows x64 benchmark measured a 6 ms improvement in repeated-launch median and a 3 ms improvement on fresh copies with alternating launch order. Local launch checks covered the saved dual-pane layout and custom-folder fallback. Windows CI passed all 209 core checks and the rendered regressions. [Testing](TESTING.md#startup-layout--061-dev4)

## Large-folder and thumbnail performance — 0.6.1-dev.3

The 20,000-item profile measured roughly 210 ms publishing the listing to WinUI. The app now publishes the whole listing in one update. Recycled thumbnail controls cancel queued requests, and the recent-preview cache is bounded by both entry count and encoded bytes. For 20,000 items, the median first frame improved from 388 to 176 ms in Medium Icons and 429 to 178 ms in List. The 96-photo second pass improved from 527 to 41 ms. The clean Windows CI suite passed all 208 core checks, launch and rendered regressions. See the other benchmark results and remaining desktop checks in [TESTING.md](TESTING.md#large-folder-and-thumbnail-performance--061-dev3).

## Hidden item appearance — 0.6.1-dev.2

Hidden files and folders use dimmed icons and thumbnails in all eight folder views and search when their visibility setting allows them to appear. Filenames stay at full opacity, and selected and unselected hidden entries expose the Hidden accessibility status. The clean Windows x64 build passed all 205 core checks, launch, both themes, the 40 navigation and recycling cycles and window persistence on GitHub. The candidate ZIP passed scripted extraction and launch. A separate local verification of the same commit passed the hidden-item test and reproduced the workspace's pane-focus smoke discrepancy. [Issue #3](https://github.com/EtherealProject3D/Sector-System/issues/3) · [Test details](TESTING.md#hidden-item-appearance--061-dev2)

## Phase 4 Pass 2 — 0.6.1-dev.1

The user confirmed marquee responsiveness improved in 0.6.0-dev.2. Pass 2 now has a repeatable desktop benchmark for startup, listing and first item rendering, and thumbnail time and memory. A local capture session recorded a List view switch, a three-row marquee and clean exit with no filenames or folder paths in the context trace. The intermittent List crash remains open. The capture launcher can use ProcDump for a full dump on the next recurrence. See [testing and capture instructions](TESTING.md#phase-4-pass-2-baseline--061-dev1).

## Marquee responsiveness — 0.6.0-dev.2

Marquee batches pointer input by rendered frame, reuses realized item bounds, and updates selection UI without rereading the clipboard. On the 5,000-item List benchmark, 128 pointer samples produced 17 updates instead of 135, with 64 ms of measured update time instead of 1,033 ms. Ctrl, Shift and both scroll directions passed in the rendered diagnostic. Medium Icons still took longer to reach a new row on the large fixture. The intermittent WinUI List crash recurred on the desktop and remains open. [Testing results](TESTING.md#marquee-responsiveness--060-dev2)

## Phase 4 Pass 1 — 0.6.0-dev.1

SD-024 adds per-pane drag selection to all eight folder views. SD-026 normalizes ordinary Windows folder icons while preserving custom and special artwork. SD-027 gives icon tiles a fixed icon area and a two-line filename area with the full name on hover.

The clean Windows x64 build from 58e94308b8e0852020f298b7e40d49d0eae45372 passed 205 core checks. Windows CI passed launch, rendered UI and window persistence. A separate local desktop launch of the same build verified selection from blank space in Details and in the right pane in Icons view. See TESTING.md for the local scripted launch results and the remaining physical checks. [Windows CI](https://github.com/EtherealProject3D/Sector-System/actions/runs/48461580440)

The follow-up desktop test passed plain marquee selection in List, Tiles and Content, independent pane selection at 150% scaling, and the four icon presets with Windows and Sector blue artwork. Windows logged one WinUI crash after a List drag. The same drag and opening View worked on retry. Held-key gestures, sustained edge scrolling, a physical Shell drop and 32:9 acceptance remain open. See the desktop acceptance notes in [TESTING.md](TESTING.md#desktop-acceptance-follow-up--2026-12-09).

The crash investigation could not reproduce the original List failure in seven repeats on the exact development build. The dump lacked the stowed exception data needed to isolate the cause. A temporary diagnostic using the normal WinUI browser pane passed Ctrl, Shift, horizontal edge scrolling in List, and vertical edge scrolling in Details and Medium icons twice. The app version is still 0.6.0-dev.1. [Investigation and remaining checks](TESTING.md#list-crash-investigation-and-marquee-retest--2026-12-09)

## Local foundation verified
The user established the existing repository at D:\Chat-GPT\Sector System, commit 8871feca484c4c8996505263baf0808c09f05756. Their local transcript confirms full WinUI compilation, all 87 core checks and launch smoke (process 8784, window handle 460744). Their screenshot confirms a visible Windows 11 application with restored local Known Folder paths. The user confirmed folder browsing, independent tabs and dual-pane browsing work. This evidence applies to the prior foundation build, not the new branding increment.

## Current increment
User reports improving navigation but missing Back/Forward/Up icons, overly thin capacity bars, absent sidebar options menus and no drag-and-drop. The navigation XAML contained damaged private-use glyph characters from an earlier rewrite; controls now use named SymbolIcon values. Capacity bars request 10px track/indicator resources, with a runtime visual-height check.

Sidebar right-click/keyboard context menus expose Open, options for the selected shortcut, Windows-icon/reset choices, ordering, hide/remove-custom and Follow Windows. The options dialog preselects the clicked entry. Drive anchors can be added as configurable Quick access shortcuts; fixed anchors remain fixed.

Filesystem lists support extended selection and native StorageItems drag payloads. Drops target folder/drive items, pane backgrounds and sidebar destinations. Ctrl copies, Shift moves; unmodified same-volume drops move and cross-volume drops copy. Windows IFileOperation supplies progress/cancel and records undo for real user transfers. Name collisions retain existing items and rename incoming items. Preflight runs off the UI thread, validates the full selection before transfer, rejects self/overlap/root moves and refuses reparse/unavailable-cloud trees rather than following them blindly. Cancellation can leave a partially completed native operation; no atomic rollback claim is made.

Local core build passed with zero warnings/errors and 132 checks, including actual Windows file/folder copy, conflict retention, move and Git-metadata preservation on owned fixtures. CI additionally verifies native drag payload round-trip, navigation symbols, selected shortcut dialog and rendered bar height, alongside prior navigation/image stress. Pointer gestures and external Explorer interoperability remain manual acceptance checks. No original Logo or main changes.

## Implemented
- Native WinUI 3 x64 unpackaged application with system theme resources.
- Independent tab/pane navigation, in-memory history, Back/Forward/Up/Refresh and keyboard controls.
- Drives-only This PC with adaptive capacity cards and error handling; folder shortcuts remain in the sidebar.
- Follow Windows, Original Local and Custom Known Folder modes that affect only Sector.
- Grouped sidebar and draft editing: custom shortcuts, per-shortcut icon, label/order/visibility, removal and Follow Windows reset; transactional save and refresh.
- Sector-only swatch-based theme palette and folder-icon options, cropped branding and asynchronous photo previews.
- Eight per-pane item views, high-resolution Windows icons, native classic item menus, Windows icon picker and double-click/Enter opening.
- This PC/custom startup, fallback and DPI/monitor-aware normal/maximized window persistence.
- Shared coordination documents, guarded local setup script and Windows build/launch CI.

## Remaining acceptance
Review the Explorer-style interaction build locally. Verify sidebar Cancel/Save/restart, startup preferences and resize/maximize/restart behavior. Confirm icon appearance at taskbar/title-bar sizes and light/dark themes. Complete the TESTING.md matrix before integration into dev or any stable release approval. FM-000 stays open until those checks pass.

## Environment
D: exists and contains the user's working repository; this session still cannot perform Git/write operations there. Changes are developed in the session workspace and pushed through GitHub. Direct workspace WinUI restore is blocked by access to the user's roaming NuGet configuration. Desktop automation returned "Managed execution requires a usable CODEX_CLI_PATH"; no automated interactive UI result is claimed. Current-source core compilation remains available locally; Windows CI supplies full WinUI build/launch evidence. Server-enforced main protection still requires repository administrator configuration.

## Separate Windows maintenance
All nine post-sign-in Known Folder checks passed with zero remaining OneDrive Known Folder/cache mappings; the user confirmed migrated projects open and work. Original OneDrive contents and migration backups are retained. Targeted legacy shortcut/application/environment reference review and explicit deletion approval remain outstanding. Sector development has resumed; OneDrive deletion is not authorized.


Windows CI passed for source 82b0bdf9d89730ecd04829e509c028552c8f018f: full WinUI compilation, all 107 core checks, launch smoke, actual custom PNG/photo preview/Sector blue-folder rendering, clean close and fresh window-placement/DPI settings save. [Evidence](https://github.com/EtherealProject3D/Sector-System/actions/runs/47992325154). These checks do not establish visual, picker or physical monitor acceptance.


Windows CI passed for source 123485a5e951f579e67d615b6a121f2666758a55: full WinUI compilation, all 119 core checks, launch smoke, custom PNG/photo/blue-folder rendering, all eight view templates and swatch-dialog construction, clean close and fresh window placement/DPI save. [Evidence](https://github.com/EtherealProject3D/Sector-System/actions/runs/47996771976). Native menu/picker interaction and visual parity remain pending; no native command was invoked by automated tests.


Windows CI passed for source 512caa5b10cee2cfae8b11724fdc680e7e30e2fe: full WinUI compilation, 123 checks, launch, PNG/photo/blue-folder rendering, eight view templates, NavigationStress=true for 40 real directory/view recycling cycles, clean close and fresh placement/DPI save. [Evidence](https://github.com/EtherealProject3D/Sector-System/actions/runs/47998323234). User-local crash revalidation remains pending.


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


The incoming UI polish handoff is reconciled in HANDOFFS.md and ROADMAP.md. Only SP-017 has explicit design approval. The reviewed build remains the 151-check baseline. Desktop acceptance and local checkout status still need verification before the next implementation increment.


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

Windows CI built and launched `e42e1ddecd75500892e8a2bf7bdaa008f5dd20dd`, passed all 156 core checks, and passed the rendered address bar check at 260 logical pixels. It verified the click target beside the breadcrumbs, full-path selection and draft re-selection, cancel and submit behavior, and ancestor navigation through pane history. [Windows verification](https://github.com/EtherealProject3D/Sector-System/actions/runs/48193492525)

### SP-021 address editor accent

The user confirmed address editing works and reported the Windows accent still appearing on the focus underline and selected path text.

The address editor uses Sector’s shared accent brush for focus and text selection. The rendered smoke check verifies the focused TextBox border and selection brush after a custom accent is applied to an existing pane.

Windows CI built and launched `34554ebfc6827751467969e2440ba08d0eeac06b`, passed 156 core checks, and verified that the address editor’s focused border and text selection brush matched the configured accent. [Windows verification](https://github.com/EtherealProject3D/Sector-System/actions/runs/48203147976)

## SP-003 — Active pane and toolbar alignment

The user confirmed the SP-021 accent correction improved the address editor.

Dual-pane mode marks the pane that receives shortcuts with a short line in the selected accent color beneath its navigation toolbar. Keyboard focus and pointer presses in a pane or its sidebar update command ownership. The status bar follows the same state. Both panes use matching toolbar sizing, including when one shows This PC and the other shows a folder. Closing the right pane returns command ownership to the left and hides the dual-pane markers.

Windows CI built and launched `c11cf0891cc9d76e0e4cda5e56ba5ffe85d628c5` and passed all 156 core checks. The rendered smoke verified matching navigation and command rows across This PC and a folder, including while editing a narrow pane. It also verified real keyboard focus transitions, the active accent and status, the Ctrl+L handler, and the return to single-pane mode. [Windows verification](https://github.com/EtherealProject3D/Sector-System/actions/runs/48204617936)

## SP-004 — Details columns

The user confirmed the SP-003 active-pane change looks good.

Details headers use thin dividers and wider resize targets. A selected-accent arrow indicates sort direction, and file sizes align on the right. Drag a column header to reorder it or right-click a header to move columns and show or hide Date modified, Type and Size. Name stays available. Widths follow each column when it moves or is hidden. Layout settings apply across Details panes and survive restart.

Windows CI built and launched `a123ce93717796e22b7d338922a5733d71396474` and passed all 160 core checks. The rendered smoke checked the wider resize targets, fit calculation, row/header alignment after reorder and hide, right-aligned sizes, and the updated sort indicator. [Windows verification](https://github.com/EtherealProject3D/Sector-System/actions/runs/48206766948)

Local Visual Studio 2022 MSBuild Debug x64 compilation and all 160 core checks passed. The Work sandbox launch smoke exited before its report with 0xC0000374 on both the new build and a rebuild of the preceding feature branch source. Windows CI completed the launch and UI checks. Physical drag, double-click and narrow horizontal scrolling remain desktop checks.

## SP-022 — Hidden and protected system items

The user confirmed SP-004 looked good in local use.

Settings → Folder views offers Show hidden items and Show protected system items, both off by default. Items with the System attribute follow the protected setting, including items also marked Hidden. Items marked only Hidden follow the ordinary hidden setting. Legacy junctions follow their own attributes. Sector updates open folder listings when the preferences are applied and saves the preferences locally. Addresses, history, and configured shortcuts to hidden folders such as AppData work as before.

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

Windows CI built and launched `eb26e8b`, passed all 195 core checks, and passed the rendered UI, Settings, title bar, and window persistence checks. [Windows verification](https://github.com/EtherealProject3D/Sector-System/actions/runs/48250797610)

This PC uses a separate left-aligned command bar for View. Folder panes keep native group overflow. On the Windows desktop at 125% scaling, two disposable files stayed selected through right-click, Escape, and F5. Shift+F10 followed keyboard focus. Both folder panes aligned on first open. The rebuilt preview kept View visible when switching a narrow pane to This PC, and Back restored More for the folder.

Desktop acceptance at 150% and on a 32:9 display is pending, along with approval to tag `v0.1.0-preview.1`.

### Continuation checkpoint

The stabilization pass is complete on `feature/fm-000-foundation`. Windows CI verified `eb26e8b` and `bfeb867` recorded the evidence. The D: checkout carries the handoff on top of those commits. When this handoff was written, the local Debug executable still reported `0.1.0-preview.1+4c1abbc`, the build used for the live toolbar check. Rebuild the feature branch before desktop acceptance.

The next work is preview acceptance at 150% and 32:9 using TESTING.md, followed by the preview tag after explicit user approval. Pass 3 feature work requires a new approved scope and `sector it`. The native full Shell menu remains in use, and Explorer's modern menu and preference inheritance remain open.

## 0.4.0 version management

The feature branch moves from 0.1.0-preview.1 to 0.4.0. Version.props is authoritative for the application and future distribution projects. About Sector shows the embedded identity and copies it for troubleshooting. The local Windows build passed all 195 existing core checks and the executable identity checks. The versioning build launched locally and its About fields matched the copied report. Clean Windows CI evidence and desktop acceptance are tracked in TESTING.md. The user approved the build, and [v0.4.0](https://github.com/EtherealProject3D/Sector-System/tree/v0.4.0) points to commit `42a5389`. Pass 3 remains pending.

`42a5389` is the acceptance source commit. Windows CI passed the clean build identity check, all 195 core checks, launch, rendered UI, and window persistence. A clean local build of the same commit opened on the desktop and its About and clipboard reports matched the EXE. [Windows CI](https://github.com/EtherealProject3D/Sector-System/actions/runs/48253449244)

## Pass 3 — Tab workflows

Tabs support drag reordering, location icons, and actions for New, Duplicate, Rename, Use folder name, Move left or right, Close, Close other tabs, and Close to the right. A duplicate owns separate panes and starts at the source tab's locations with its layout, views, active pane, and optional name. Tab names and order remain session-only. The Windows Debug x64 build and all 195 core checks passed locally. Windows CI verified the clean 0.5.0-dev.3 build at `348fe5e`. All 195 core checks passed, along with launch, the rendered tab and title-bar checks, and window persistence. [Windows CI](https://github.com/EtherealProject3D/Sector-System/actions/runs/48257290930)

## 0.5.0-dev.4 — Middle-click folder tabs

Middle-click opens a folder in a background tab from either pane or sidebar. The new tab opens the folder on the left and keeps the usual tab defaults. Files and blank space retain their existing behavior. The user removed pane layouts (SP-015) from the active roadmap. Windows verification is tracked in TESTING.md.

Windows CI passed for the clean 0.5.0-dev.4 build at `8f08971`, including all 195 core checks, launch, the rendered tab tests, and window persistence. [Windows CI](https://github.com/EtherealProject3D/Sector-System/actions/runs/48258847181)

## 0.5.0-dev.5 — Recursive pane search

SP-023 is implemented. Ctrl+F and the pane search button open cancellable, case-insensitive name search for the current folder and subfolders. The results show full paths and follow hidden and protected item settings. Back clears the search and restores the ordinary listing without adding history. The Windows Debug x64 build and all 202 core checks passed locally. Windows CI passed for the clean 0.5.0-dev.6 build at `f845a42`, including all 202 core checks, launch, rendered search and window checks, and placement persistence. [Windows CI](https://github.com/EtherealProject3D/Sector-System/actions/runs/48261799071)

## Pause checkpoint — 2026-12-09

Development is paused at the user's request while they return to 01C for brainstorming. The current development build is `0.5.0-dev.6` at `f845a428b84d35d11b1fbc39be10d8b1c026c2f3`, with documentation commits after it. Windows CI passed the clean build and identity checks, all 202 core checks, launch, rendered search and window checks, and placement persistence. The approved rollback milestone is `v0.4.0` at `42a5389`. [Windows verification](https://github.com/EtherealProject3D/Sector-System/actions/runs/48261799071)

Pass 3 has shipped the tab actions, middle-click folder opening, and recursive pane search on the feature branch. Classic drive layout and copy or move to the other pane remain on the roadmap. Explorer menu preference inheritance is still blocked on a supported Shell API. Pane layouts (SP-015) were removed from active scope by the user. The 150% DPI and 32:9 desktop checks and integration review remain open.

Resume with `sync`, review any decisions from 01C, then wait for an approved scope and `sector it`.

## 0.5.0-dev.7 — Pane transfers and This PC layouts

SP-024 adds Copy to other pane and Move to other pane under Other pane in the dual-pane command bar. Transfers use the existing Windows operation, with collision handling, progress, and refresh of the open listings. SP-013 adds a persistent choice of Cards or Classic list under This PC > View > Drive layout. Both show the same drives and capacity information.

The Windows smoke suite covers copy and move in both directions across the pair, a collision, an unavailable destination, the hidden pane, and the rendered drive layouts. Verification results are tracked in TESTING.md. Explorer menu preference inheritance, the 150% DPI and 32:9 desktop checks, and integration review remain open.

The verified application source is f2d67f815af30c475358000020d0c66a8ad0b909. Local Windows build and desktop checks passed. CI verified the clean executable identity, all 204 core checks, rendered smoke, and window persistence. [Windows CI](https://github.com/EtherealProject3D/Sector-System/actions/runs/48428478055)

## 0.5.7 — Stable checkpoint

The approved [v0.5.7](https://github.com/EtherealProject3D/Sector-System/tree/v0.5.7) checkpoint points to db5a6fe82e39270e8624e633f9fa3adae965c9da on main. Pull request #1 integrated the feature branch into dev, and pull request #2 promoted the same content to main. Windows CI verified the exact tagged source. The earlier v0.4.0 tag remains available for rollback. [Windows CI](https://github.com/EtherealProject3D/Sector-System/actions/runs/48431378553)

## v0.5.7 Windows x64 release

The portable Windows 11 x64 ZIP is available on the regular GitHub release. [GitHub release](https://github.com/EtherealProject3D/Sector-System/releases/tag/v0.5.7) · [Download the Windows x64 ZIP](https://github.com/EtherealProject3D/Sector-System/releases/download/v0.5.7/SectorSystem-v0.5.7-win-x64.zip)

The archive was built from the existing tag at db5a6fe82e39270e8624e633f9fa3adae965c9da and bundles .NET and Windows App SDK. The extracted app launched on the Windows development desktop and displayed the clean tagged identity in About Sector. All 204 tagged-source core checks passed. The download matches the tested archive byte for byte.

Pending desktop checks are a launch on a clean Windows 11 x64 machine or VM, UI acceptance at 150% DPI, and full-width dual-pane use on a 32:9 display.

## SD-028 — Portable ZIP packaging

SD-028 corrects the ZIP layout for native Windows Explorer. Candidate verification and final promotion are tracked in TESTING.md.

The candidate at a714feb3d14a9ae5c2bffa89c4e4c1c2c495f810 passed Windows Explorer Extract All and launch from the freshly downloaded GitHub artifact. All 204 core checks passed. The user confirmed the extraction fix and authorized publishing the exact tested ZIP. The stable baseline, v0.5.7 asset, and v0.4.0 rollback checkpoint are preserved. [Windows x64 candidate artifact](https://github.com/EtherealProject3D/Sector-System/actions/runs/48446671718/artifacts/16353234708)

SD-028 is complete. Stable main is 76eae929dc62f2e33ee8f175b8fda0520f1c0849. The release tag points to the exact accepted ZIP source at a714feb3d14a9ae5c2bffa89c4e4c1c2c495f810, which is in main. The public ZIP matched the accepted checksum, passed native Windows Explorer Extract All and application launch, and preserved existing preferences. [GitHub release](https://github.com/EtherealProject3D/Sector-System/releases/tag/v0.5.8) · [Download the Windows x64 ZIP](https://github.com/EtherealProject3D/Sector-System/releases/download/v0.5.8/SectorSystem-v0.5.8-win-x64.zip)
