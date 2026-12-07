# Sector System

A standalone Windows 11 x64 file manager using C#, WinUI 3, Windows App SDK, XAML and MVVM.

Version target: **0.1.0**. Current implementation is a **compiled and smoke-launched WinUI foundation**, not a released application.

Browse with independent tabs and single/dual panes, Back/Forward/Up/Refresh, and This PC drive capacity/Known Folder listings. Use **Startup and window** to choose This PC or a custom startup folder and enable window memory. Unavailable startup folders fall back to This PC. Preferences and window geometry persist; browsing history and workspace tabs do not.

Use **Sidebar folders** to add custom folder shortcuts, rename/reorder/hide entries, remove custom shortcuts and reset individual Known Folders to Follow Windows. Edits apply on Save; Cancel discards the draft. Missing/disconnected targets can stay configured. Removing a shortcut keeps its files.

Keyboard shortcuts: Ctrl+T/W for tabs, Ctrl+L for the active address bar, Alt+Left/Right/Up for navigation and F5 to refresh.

Open `SectorSystem.sln` in Visual Studio 2022, select Debug/x64, or run:
```powershell
./scripts/Verify.ps1 -Launch
```

Requires .NET SDK 9.0.319, Windows SDK 10.0.26100.0 and Windows App SDK C# tooling. NuGet restore needs network access. Initial deployment is unpackaged and carries Windows App SDK runtime files.

See [STATUS.md](STATUS.md), [ROADMAP.md](ROADMAP.md), [TESTING.md](TESTING.md) and [HANDOFFS.md](HANDOFFS.md). No stock Explorer replacement, registry redirection, administrator requirement, telemetry or browsing-history persistence.
