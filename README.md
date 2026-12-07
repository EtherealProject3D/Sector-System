# Sector System

A standalone Windows 11 x64 file manager using C#, WinUI 3, Windows App SDK, XAML and MVVM.

Version target: **0.1.0**. Current implementation is an **compiled and smoke-launched WinUI foundation**, not a released application.

Open `SectorSystem.sln` in Visual Studio 2022, select Debug/x64, or run:
```powershell
./scripts/Verify.ps1 -Launch
```

Requires .NET SDK 9.0.319, Windows SDK 10.0.26100.0 and Windows App SDK C# tooling. NuGet restore needs network access. Initial deployment is unpackaged and carries Windows App SDK runtime files.

See [STATUS.md](STATUS.md), [ROADMAP.md](ROADMAP.md), [TESTING.md](TESTING.md) and [HANDOFFS.md](HANDOFFS.md). No stock Explorer replacement, registry redirection, administrator requirement, telemetry or browsing-history persistence.
