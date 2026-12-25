# Sector System coordination

## Commands
- **sector it**: implement approved scope, build, test, document, commit and push to a feature branch. Record failures honestly. Never promote unverified code to stable.
- **sync**: fetch branches, inspect working-tree changes, issues/PRs and shared documents; reconcile concurrent work before editing. Never discard another environment's changes.
- **handoff**: update STATUS and HANDOFFS with branch, commit, files, validation, blockers and exact next actions.
- **hold**: stop implementation. Preserve work and record the suspension; read-only sync and handoff remain allowed.

## Branch and ownership rules
Keep main stable. Use dev as the integration line and feature/FM-specific branches for implementation. No force pushes or main changes without explicit promotion authorization and passing checks. Use PRs into dev, then a separately reviewed stable promotion. Before edits read these documents and any nested AGENTS.md. Reconcile remote heads immediately before push. Use non-overlapping ownership if multiple environments are active; record owner/scope in STATUS. Do not assume a previous chat's uncommitted files exist here.

## Application versioning

Before implementation on each `sector it`, choose the version change and update `src/SectorSystem/Version.props`. Use MAJOR.MINOR.PATCH. Major is for major releases or significant architectural changes. Minor is for substantial feature groups, including pre-1.0 work. Patch is for accepted fixes and smaller refinements. Use `-dev.N`, `-preview.N`, or `-rc.N` for intermediate builds and advance the counter within the same prerelease stage. Documentation-only changes keep the application version.

Keep application metadata and future package versions derived from Version.props. Record application changes under their version in CHANGELOG.md. Run Verify.ps1 and record its application version, Git commit, and source state. Use clean, verified builds for release acceptance. Preserve rollback commits and create milestone tags only after explicit approval. Never move or overwrite a tag or promote changes to main without separate approval.

## Local development shortcut

When asked to update an existing Sector System Dev desktop shortcut, keep versioned copies under %LOCALAPPDATA%\Programs\SectorSystemDev\<version>-<short-commit>. Verify the extracted payload and version, then run `./scripts/Update-DevShortcut.ps1 -Executable $verifiedDevExe` in PowerShell 7. Use this script for each shortcut update. The folder double-click and Open in Sector context commands independently follow the outgoing dev copy when enabled. Check FolderCommandMatches and ContextCommandMatches for the enabled commands. Respect Restore File Explorer, disabled commands, another copy or a different default. Preserve prior builds, stable installation and Win+E.

## Product constraints
Windows 11 x64; C#, WinUI 3, XAML, MVVM and Windows Shell/Win32/COM services. Standalone application: never modify or replace stock Explorer, change Known Folder registry paths, force OneDrive changes, require admin, collect telemetry or persist browsing history. Settings belong only to Sector System.

Each tab owns independent left/right pane state; hiding a pane must preserve its state. Known Folders support Follow Windows, Original Local and Custom paths without changing Windows. Visibility, label and order are independent settings. Preserve original Logo assets byte for byte. Derived assets must use separate names and documented provenance.

## Completion evidence
Per-folder item-view preferences are explicitly user-approved persistent settings: store only paths where the user chooses a view, never automatic visits, navigation history or tab sessions. New unconfigured folders default to Medium icons unless the user changes the default in Settings > Folder views. Preserve these preferences when saving unrelated settings.

For release downloads, follow [RELEASE_PACKAGING.md](RELEASE_PACKAGING.md). Validate archive structure, payload and SHA-256, then exercise actual Windows Explorer Extract All and launch from the extracted output. Repeat the desktop check on the fresh GitHub download. Apply the corresponding downloaded-artifact and launch checks when introducing installers or Update Manager payloads.

Record commands, actual results and remaining manual checks in TESTING and STATUS. A source review, process spawn or successful restore alone is not a successful application build/launch. Keep FM-000 open until WinUI compilation and visible interactive launch pass. Exclude bin/obj, package caches, local settings and logs from commits.
