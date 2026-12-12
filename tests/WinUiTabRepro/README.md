# WinUI large-item tab repro

This standalone fixture uses the same Windows App SDK as Sector 0.6.1-dev.4. It generates 5,000 ListView labels and 20,000 GridView labels in memory. The Stock mode uses the standard WinUI controls without any Sector code or Shell artwork. The probe runs in a separate process and reads the visible controls through Windows UI Automation.

## Build on Windows x64

From the repository root, use Developer PowerShell for Visual Studio 2022 with the repository's .NET SDK.

```powershell
dotnet restore tests/WinUiTabRepro/App/WinUiTabRepro.csproj --configfile NuGet.Config -p:Platform=x64
msbuild tests/WinUiTabRepro/App/WinUiTabRepro.csproj /p:Configuration=Debug /p:Platform=x64
dotnet restore tests/WinUiTabRepro/Probe/AutomationProbe.csproj --configfile NuGet.Config
dotnet build tests/WinUiTabRepro/Probe/AutomationProbe.csproj --no-restore
```

## Run the comparisons

```powershell
.\tests\WinUiTabRepro\Run.ps1 -Mode Stock
.\tests\WinUiTabRepro\Run.ps1 -Mode Stock -FirstProbe List
.\tests\WinUiTabRepro\Run.ps1 -Mode Stock -SkipAutomation
.\tests\WinUiTabRepro\Run.ps1 -Mode Stock -SingleGrid
.\tests\WinUiTabRepro\Run.ps1 -Mode Stock -SingleGrid -IconCount 20
```

The runner starts a fresh foreground window, waits for item containers and tests the Icons tab first. Use the List-first run to verify the first switch before any probe reads the Icons tab. Use the single-grid control to remove the tab host. The standalone app also supports manual tab switching when launched directly.

The runner records the UI thread's heartbeat, the realized item count, physical window size, scale, and the accessibility probe's elapsed time and sample item names. A query timeout is distinguished from a stalled heartbeat. The default per-step limit is ten seconds. Result files stay under the unique temporary directory listed in the output. Optionally pass a local ProcDump executable with `-ProcDumpPath` to capture a minidump on failure.

The exploratory modes successively add a horizontally scrolling GridView for List, an orientation change after layout, bound records, a lookalike List tile, explicit tab focus, and a custom title bar. They reduce individual Sector behaviors to small controls. See [testing evidence](../../TESTING.md#standalone-winui-tab-repro--061-dev4) for the verified combinations and their limits.

## Compare SDK versions

Build the probe once. Rebuild only the fixture between trials, and run it on the same desktop with the same display settings. The default project settings retain the Windows App SDK 1.6.250205002 and Windows SDK Build Tools 10.0.26100.1742 baseline from Sector 0.6.1-dev.5. Sector 0.6.1-dev.6 uses the 2.7.2 command below.

```powershell
msbuild tests/WinUiTabRepro/App/WinUiTabRepro.csproj /restore /p:Platform=x64 /p:ReproWindowsAppSdkVersion=1.6.250602001 /p:RestoreConfigFile="$PWD\NuGet.Config"
msbuild tests/WinUiTabRepro/App/WinUiTabRepro.csproj /restore /p:Platform=x64 /p:ReproWindowsAppSdkVersion=2.7.2 /p:ReproWindowsBuildToolsVersion=10.0.26100.4654 /p:RestoreConfigFile="$PWD\NuGet.Config"
```

Run these controls after each individual build. Repeat the final command in fresh processes and retain its JSON reports.

```powershell
.\tests\WinUiTabRepro\Run.ps1 -Mode Stock -SingleGrid -IconCount 20 -Cycles 1 -TimeoutSeconds 12
.\tests\WinUiTabRepro\Run.ps1 -Mode Wrap -IconCount 20 -FirstProbe List -Cycles 1 -TimeoutSeconds 12 -SkipAutomation
.\tests\WinUiTabRepro\Run.ps1 -Mode Wrap -IconCount 20 -FirstProbe List -Cycles 1 -TimeoutSeconds 12
```

Record the OS build, native or emulated architecture, window geometry, and UI Automation result. A startup exit and a query timeout with a moving UI heartbeat are distinct from a UI-thread stall. See [SDK comparison results](../../TESTING.md#winui-sdk-comparison--061-dev4).

## Check the viewport-only List

Run the same reduced List query with and without the native offscreen cache. Use a fresh process per trial.

```powershell
.\tests\WinUiTabRepro\Run.ps1 -Mode Wrap -IconCount 20 -FirstProbe List -Cycles 1 -TimeoutSeconds 12
.\tests\WinUiTabRepro\Run.ps1 -Mode Wrap -IconCount 20 -FirstProbe List -Cycles 1 -TimeoutSeconds 12 -CacheLength 0
.\tests\WinUiTabRepro\Run.ps1 -Mode Wrap -IconCount 20 -FirstProbe List -Cycles 1 -TimeoutSeconds 12 -CacheLength 0 -KeyboardCheck -SkipAutomation
```

Keep the fixture in the foreground for the keyboard check. It selects the first two items, moves focus to the right with Ctrl+Right, and checks horizontal offset and selection. The keyboard check can also run with automation enabled to query the List at its new offset. `-WrapListView` uses the native ListView control with the same horizontal panel for comparison.
