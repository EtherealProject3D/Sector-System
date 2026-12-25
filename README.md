# Sector System

A standalone Windows 11 x64 file manager using C#, WinUI 3, Windows App SDK, XAML and MVVM.

Sector uses semantic versioning, introduced with the 0.4.0 desktop acceptance build. Open **Settings → About Sector** for the running version, Git revision, channel, architecture, or a copyable build report.

Browse with independent tabs and single/dual panes, Back/Forward/Up/Refresh, and This PC drive capacity/Known Folder listings. Use **Startup and window** to choose This PC or a custom startup folder and enable window memory. Unavailable startup folders fall back to This PC. Preferences and window geometry persist; browsing history and workspace tabs do not.

Use **Sidebar folders** to add custom folder shortcuts, rename/reorder/hide entries, remove custom shortcuts and reset individual Known Folders to Follow Windows. Edits apply on Save; Cancel discards the draft. Missing/disconnected targets can stay configured. Removing a shortcut keeps its files.

Keyboard shortcuts: Ctrl+T/W for tabs, Ctrl+L for the active address bar, Alt+Left/Right/Up for navigation and F5 to refresh.

Open `SectorSystem.sln` in Visual Studio 2022, select Debug/x64, or run:
```powershell
./scripts/Verify.ps1 -Launch
```

Requires .NET SDK 9.0.319, Windows SDK 10.0.26100.0 and Windows App SDK C# tooling. NuGet restore needs network access. Initial deployment is unpackaged and carries Windows App SDK runtime files.

## Opening folders in Sector (0.6.7-dev.4)

In **Settings → File operations → Folder double-click**, select **Use Sector to open folders**. This experimental option starts off. It takes effect immediately for your Windows account. Double-click a regular folder on your desktop to open that folder in a new Sector window. Windows Open and Save As dialogs, drives, Win+E and the separate **Open in Sector** context menu are independent.

Select **Restore File Explorer** on the same page before moving or removing the registered copy of Sector. If you switch between portable builds, restore first, then enable the new copy. If another app has taken over, restoring removes only Sector's registration and leaves the later choice in place.

## Download

Sector System v0.5.8 is the portable release for Windows 11 x64. In File Explorer, use **Extract All**, then open SectorSystem.exe from the extracted folder. [GitHub release](https://github.com/EtherealProject3D/Sector-System/releases/tag/v0.5.8) · [Download the Windows x64 ZIP](https://github.com/EtherealProject3D/Sector-System/releases/download/v0.5.8/SectorSystem-v0.5.8-win-x64.zip)

## Versioning

`src/SectorSystem/Version.props` is the application version source. The .NET SDK derives the numeric assembly and Windows file versions. Product Version combines the semantic version and Git commit. A dirty checkout adds `.dirty.<build ID>`. A source archive without Git metadata gets an explicit unversioned identity. Clean versions without a prerelease suffix use the Release channel label. Desktop approval and tagging remain separate.

Future distribution projects should import Version.props, using `Version` for SemVer packages and the derived four-part numeric version for Windows packages that require one. Git is required to verify a checkout build. The acceptance procedure and tag rules are in [AGENTS.md](AGENTS.md) and [TESTING.md](TESTING.md).

See [STATUS.md](STATUS.md), [ROADMAP.md](ROADMAP.md), [TESTING.md](TESTING.md) and [HANDOFFS.md](HANDOFFS.md). No stock Explorer replacement, registry redirection, administrator requirement, telemetry or browsing-history persistence.
