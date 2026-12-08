# Sector System coordination

## Commands
- **sector it**: implement approved scope, build, test, document, commit and push to a feature branch. Record failures honestly. Never promote unverified code to stable.
- **sync**: fetch branches, inspect working-tree changes, issues/PRs and shared documents; reconcile concurrent work before editing. Never discard another environment's changes.
- **handoff**: update STATUS and HANDOFFS with branch, commit, files, validation, blockers and exact next actions.
- **hold**: stop implementation. Preserve work and record the suspension; read-only sync and handoff remain allowed.

## Branch and ownership rules
Keep main stable. Use dev as the integration line and feature/FM-specific branches for implementation. No force pushes or main changes without explicit promotion authorization and passing checks. Use PRs into dev, then a separately reviewed stable promotion. Before edits read these documents and any nested AGENTS.md. Reconcile remote heads immediately before push. Use non-overlapping ownership if multiple environments are active; record owner/scope in STATUS. Do not assume a previous chat's uncommitted files exist here.

## Product constraints
Windows 11 x64; C#, WinUI 3, XAML, MVVM and Windows Shell/Win32/COM services. Standalone application: never modify or replace stock Explorer, change Known Folder registry paths, force OneDrive changes, require admin, collect telemetry or persist browsing history. Settings belong only to Sector System.

Each tab owns independent left/right pane state; hiding a pane must preserve its state. Known Folders support Follow Windows, Original Local and Custom paths without changing Windows. Visibility, label and order are independent settings. Preserve original Logo assets byte for byte. Derived assets must use separate names and documented provenance.

## Completion evidence
Per-folder item-view preferences are explicitly user-approved persistent settings: store only paths where the user chooses a view, never automatic visits, navigation history or tab sessions. New unconfigured folders default to Medium icons unless the user changes the default in Settings > Folder views. Preserve these preferences when saving unrelated settings.

Record commands, actual results and remaining manual checks in TESTING and STATUS. A source review, process spawn or successful restore alone is not a successful application build/launch. Keep FM-000 open until WinUI compilation and visible interactive launch pass. Exclude bin/obj, package caches, local settings and logs from commits.
