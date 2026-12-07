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
| D-011 | Initial scaffold opens user profile; persist presentation/Known Folder configuration only | Temporary implementation default; FM-003 startup choices pending |

No original paths are moved or rewritten by the application. Original Local is a computed profile-relative path and does not assert that the directory exists. Missing or inaccessible folders produce navigation errors. No file mutation operations are included in this foundation.
