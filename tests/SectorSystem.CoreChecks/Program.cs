using System.Collections.Specialized;
using System.Diagnostics;
using SectorSystem.Models;
using SectorSystem.Services;
using SectorSystem.ViewModels;
if (args.Length >= 2 && args[0] == "--check-github-update")
{
    var feed = new UpdateFeed();
    bool installed = args.Contains("--msi");
    var result = await feed.CheckAsync(args[1], installed, default, args.Contains("--prereleases"));
    Console.WriteLine(result.Message);
    if (args.Contains("--verify-pair"))
    {
        var next = result.Asset ?? throw new IOException("The newer test release is missing.");
        var before = await feed.FindVersionAsync(args[1], installed, default)
            ?? throw new IOException("The rollback release is missing.");
        Console.WriteLine($"{before.Tag}: {await feed.ResolveCommitAsync(before, default)}");
        Console.WriteLine($"{next.Tag}: {await feed.ResolveCommitAsync(next, default)}");
        Console.WriteLine(next.Url);
    }
    return;
}
if (args.Length > 0 && args[0] == "--update-transaction")
{
    UpdateManagerChecks.RunInstalled(args[1..]);
    return;
}
if (args.Length > 0 && args[0] == "--portable-update")
{
    UpdateManagerChecks.RunPortable(args[1..]);
    return;
}
if (args is ["--measure-search"])
{
    await MeasureSearchAsync();
    return;
}

var root = Path.Combine(Path.GetTempPath(), "SectorSystem-check-" + Guid.NewGuid());
Directory.CreateDirectory(Path.Combine(root, "one"));
Directory.CreateDirectory(Path.Combine(root, "two"));
File.WriteAllText(Path.Combine(root, "one", "sample.txt"), "test");
var checks = 0;
try
{
    await FilterPinChecks.RunAsync(root, Check);
    using var tabA = new TabViewModel();
    using var tabB = new TabViewModel();
    await tabA.Left.NavigateAsync(Path.Combine(root, "one"));
    await tabA.Right.NavigateAsync(Path.Combine(root, "two"));
    await tabB.Left.NavigateAsync(root);
    Check(tabA.Left.Entries.Single().Name == "sample.txt", "left pane listing");
    Check(tabA.Right.Entries.Count == 0, "right pane independence");
    Check(tabB.Left.Entries.Count == 2, "tab independence");
    await tabA.Left.NavigateAsync(Path.Combine(root, "missing"));
    Check(tabA.Left.Location == Path.Combine(root, "one"), "failed navigation preserves current location");
    Check(tabA.Left.Entries.Single().Name == "sample.txt", "failed navigation preserves listing");
    await tabA.Left.UpAsync();
    Check(tabA.Left.Location == root, "parent navigation");
    var resolver = new KnownFolderService();
    var custom = new KnownFolder { Mode = FolderLocationMode.Custom, CustomPath = root };
    Check(resolver.Resolve(custom) == root, "custom location resolves without OS change");
    custom.Mode = FolderLocationMode.OriginalLocal; custom.LocalRelativePath = "Documents";
    Check(resolver.Resolve(custom) == Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Documents"), "original local location");
    Check(KnownFolderService.Defaults().Select(f => f.Id).Distinct().Count() == 8, "distinct Known Folder identities");

    var a = Path.Combine(root, "a");
    var b = Path.Combine(root, "b");
    var c = Path.Combine(root, "c");
    var d = Path.Combine(root, "d");
    var failC = false;
    Task<IReadOnlyList<FileEntry>> Read(string path, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (failC && path == c) throw new DirectoryNotFoundException("Unavailable history target");
        return Task.FromResult<IReadOnlyList<FileEntry>>([new(Path.GetFileName(path), path, true, "Folder")]);
    }
    using var pane = new PaneViewModel(Read);
    Check(!pane.CanGoBack && !pane.CanGoForward && !pane.CanGoUp && !pane.CanRefresh, "empty pane commands disabled");
    Check(!pane.IsPhotoView && !pane.IsDetailsView, "an uninitialized pane does not expose a folder view");
    await pane.NavigateAsync(a); await pane.NavigateAsync(b); await pane.NavigateAsync(c);
    Check(pane.CanGoBack && !pane.CanGoForward, "successful visits build back history");
    await pane.BackAsync();
    Check(pane.Location == b && pane.CanGoForward, "back visits previous location");
    failC = true;
    await pane.ForwardAsync();
    Check(pane.Location == b && pane.CanGoForward && pane.Entries.Single().FullPath == b, "failed forward preserves cursor and listing");
    failC = false;
    await pane.ForwardAsync();
    Check(pane.Location == c, "forward target remains retryable");
    await pane.BackAsync(); await pane.NavigateAsync(d);
    Check(pane.Location == d && !pane.CanGoForward, "new branch clears forward history");
    await pane.BackAsync(); await pane.BackAsync();
    Check(pane.Location == a && !pane.CanGoBack, "back follows retained branch");
    await pane.RefreshAsync();
    Check(pane.Location == a && !pane.CanGoBack && pane.CanGoForward, "refresh preserves both history directions");
    await pane.NavigateAsync(a + Path.DirectorySeparatorChar);
    Check(!pane.CanGoBack && pane.CanGoForward, "same folder spelling does not add history or discard forward visits");
    await pane.NavigateAsync("");
    Check(pane.Location == a && !pane.IsBusy && pane.CanGoForward, "empty address is recoverable without corrupting history");

    using var independent = new TabViewModel(Read) { DualPane = true };
    await independent.Left.NavigateAsync(a); await independent.Left.NavigateAsync(b);
    await independent.Right.NavigateAsync(c);
    Check(independent.Left.CanGoBack && !independent.Right.CanGoBack, "pane histories remain independent");
    var originalRight = independent.Right;
    var originalEntries = independent.Right.Entries;
    independent.Activate(independent.Right);
    Check(ReferenceEquals(independent.ActivePane, independent.Right), "tab tracks active right pane");
    independent.DualPane = false;
    independent.DualPane = true;
    Check(ReferenceEquals(independent.Right, originalRight) && ReferenceEquals(independent.Right.Entries, originalEntries)
        && independent.Right.Location == c && independent.Left.CanGoBack, "layout toggles retain pane objects, locations and history");
    Check(independent.Title == "b | c", "dual tab title follows both folders");
    independent.DualPane = false;
    Check(independent.Title == "b" && ReferenceEquals(independent.ActivePane, independent.Left), "single-pane title and active pane follow visible side");

    var many = Enumerable.Range(0, 5_000).Select(index =>
        new FileEntry($"Item-{index:D5}", Path.Combine(a, $"Item-{index:D5}"), false, "File")).ToArray();
    using var bulk = new PaneViewModel((_, _) => Task.FromResult<IReadOnlyList<FileEntry>>(many));
    var published = bulk.Entries;
    var resets = 0;
    bulk.Entries.CollectionChanged += (_, change) =>
    {
        if (change.Action != NotifyCollectionChangedAction.Reset || bulk.Entries.Count != many.Length)
            throw new InvalidOperationException("A partial large folder listing reached a bound observer.");
        resets++;
    };
    await bulk.NavigateAsync(a);
    Check(resets == 1 && ReferenceEquals(bulk.Entries, published) && bulk.Entries.SequenceEqual(many),
        "large-folder navigation publishes the complete listing with one notification");
    bulk.SortEntries("Name", descending: true);
    Check(resets == 2 && bulk.Entries.SequenceEqual(many.Reverse()),
        "large-folder sorting publishes the reordered listing with one notification");
    await bulk.RefreshAsync();
    Check(resets == 3 && bulk.Entries.SequenceEqual(many.Reverse()),
        "large-folder refresh preserves the active sort and publishes one notification");

    var slow = new TaskCompletionSource<IReadOnlyList<FileEntry>>(TaskCreationOptions.RunContinuationsAsynchronously);
    var fast = new TaskCompletionSource<IReadOnlyList<FileEntry>>(TaskCreationOptions.RunContinuationsAsynchronously);
    using var racing = new PaneViewModel((path, _) => path == a ? slow.Task : fast.Task);
    var oldRequest = racing.NavigateAsync(a);
    var newRequest = racing.NavigateAsync(b);
    slow.SetResult([new("stale", a, true, "Folder")]);
    await oldRequest;
    Check(racing.IsBusy && racing.Location == "", "obsolete completion cannot clear newer loading state");
    fast.SetResult([new("current", b, true, "Folder")]);
    await newRequest;
    Check(racing.Location == b && racing.Entries.Single().Name == "current" && !racing.CanGoBack, "only latest successful request commits history and entries");

    var afterClose = new TaskCompletionSource<IReadOnlyList<FileEntry>>(TaskCreationOptions.RunContinuationsAsynchronously);
    var closed = new PaneViewModel((_, _) => afterClose.Task);
    var loadingClosed = closed.NavigateAsync(a);
    closed.Dispose();
    afterClose.SetResult([new("late", a, true, "Folder")]);
    await loadingClosed;
    Check(closed.Location == "" && closed.Entries.Count == 0 && !closed.CanRefresh, "closing pane blocks late navigation updates");

    var searchRoot = Directory.CreateDirectory(Path.Combine(root, "search-root"));
    var childFolder = searchRoot.CreateSubdirectory("children");
    var matchingFolder = childFolder.CreateSubdirectory("Needle-folder");
    var nestedMatch = Path.Combine(matchingFolder.FullName, "NEEDLE.txt");
    File.WriteAllText(nestedMatch, "A match by name");
    File.WriteAllText(Path.Combine(searchRoot.FullName, "unrelated.txt"), "needle in contents only");
    using (var searchPane = new PaneViewModel())
    {
        await searchPane.NavigateAsync(searchRoot.FullName);
        var listing = searchPane.Entries.ToArray();
        await searchPane.SearchAsync("  needle  ");
        Check(searchPane.IsSearchOpen && !searchPane.IsSearchRunning && searchPane.SearchQuery == "needle" &&
            searchPane.SearchResults.Select(item => item.FullPath).ToHashSet().SetEquals([matchingFolder.FullName, nestedMatch]),
            "folder search matches file and folder names across subfolders without reading contents");
        Check(searchPane.Location == searchRoot.FullName && searchPane.Entries.SequenceEqual(listing),
            "search keeps the normal listing and location intact");
        await searchPane.BackAsync();
        Check(!searchPane.IsSearchOpen && !searchPane.CanGoBack && searchPane.Entries.SequenceEqual(listing),
            "Back exits search without creating a navigation history entry");

        await searchPane.SearchAsync("needle", new(SearchItemKind.Files, " .TXT "));
        Check(searchPane.SearchResults.Select(item => item.FullPath).SequenceEqual([nestedMatch]),
            "search filters by file type and case-insensitive extension");
        var newMatch = Path.Combine(matchingFolder.FullName, "New-needle.txt");
        File.WriteAllText(newMatch, "new");
        await searchPane.RefreshAsync();
        Check(searchPane.SearchResults.Select(item => item.FullPath).ToHashSet().SetEquals([nestedMatch, newMatch]),
            "refresh rescans the folder and reapplies active search filters");
        File.Delete(newMatch);
        await searchPane.SearchAsync("needle", new(SearchItemKind.Folders));
        Check(searchPane.SearchResults.Select(item => item.FullPath).SequenceEqual([matchingFolder.FullName]),
            "folders-only search can still find descendant folders");
        await searchPane.SearchAsync("", new(Extension: "txt", IncludeSubfolders: false));
        Check(searchPane.SearchResults.Select(item => item.FullPath).SequenceEqual([Path.Combine(searchRoot.FullName, "unrelated.txt")]),
            "extension-only search can stay in the current folder");
        await searchPane.BackAsync();

        if (OperatingSystem.IsWindows())
        {
            var hiddenFolder = childFolder.CreateSubdirectory("hidden-parent");
            var hiddenMatch = Path.Combine(hiddenFolder.FullName, "needle-hidden.txt");
            File.WriteAllText(hiddenMatch, "");
            File.SetAttributes(hiddenFolder.FullName, File.GetAttributes(hiddenFolder.FullName) | FileAttributes.Hidden);
            var systemMatch = Path.Combine(childFolder.FullName, "needle-system.txt");
            File.WriteAllText(systemMatch, "");
            File.SetAttributes(systemMatch, File.GetAttributes(systemMatch) | FileAttributes.System);
            await searchPane.SearchAsync("needle");
            Check(searchPane.SearchResults.All(item => item.FullPath != hiddenMatch && item.FullPath != systemMatch),
                "search hides protected entries and does not traverse hidden folders by default");
            await searchPane.BackAsync();
            searchPane.SetItemVisibility(true, false);
            await searchPane.SearchAsync("needle");
            Check(searchPane.SearchResults.Any(item => item.FullPath == hiddenMatch) &&
                searchPane.SearchResults.All(item => item.FullPath != systemMatch),
                "search applies the hidden and system switches independently");
            File.SetAttributes(systemMatch, FileAttributes.Normal);
            File.SetAttributes(hiddenFolder.FullName, FileAttributes.Directory);
        }

        var oldSearch = searchPane.SearchAsync("needle");
        await searchPane.NavigateAsync(childFolder.FullName);
        await oldSearch;
        Check(!searchPane.IsSearchOpen && !searchPane.IsSearchRunning && searchPane.SearchResults.Count == 0 &&
            searchPane.Location == childFolder.FullName, "navigation discards pending or completed search results");
    }
    using (var stopped = new CancellationTokenSource())
    {
        stopped.Cancel();
        bool canceled = false;
        try { await FileSystemBrowser.SearchAsync(searchRoot.FullName, "needle", false, false, stopped.Token); }
        catch (OperationCanceledException) { canceled = true; }
        Check(canceled, "recursive search honors cancellation");
    }

    if (OperatingSystem.IsWindows() && new DriveInfo(Path.GetPathRoot(searchRoot.FullName)!).DriveType == DriveType.Fixed)
    {
        var index = new FolderSearchIndex();
        var options = new FolderSearchOptions(SearchItemKind.Files, "txt");
        var scope = new SearchScope(searchRoot.FullName, false, false, true);
        try
        {
            var cold = await index.SearchAsync(scope, "needle.txt", options, false, CancellationToken.None);
            var warm = await index.SearchAsync(scope, "needle.txt", options, false, CancellationToken.None);
            Check(!cold.FromIndex && warm.FromIndex && warm.Entries.SequenceEqual(cold.Entries),
                "repeat queries reuse a complete index and return the same metadata");
            var filter = await index.SearchAsync(scope, "unrelated", options with { Extension = "TXT" }, false, CancellationToken.None);
            Check(filter.FromIndex && filter.Entries.Single().Name == "unrelated.txt",
                "changing the substring or extension can reuse the index");

            var renamed = Path.Combine(matchingFolder.FullName, "Renamed-needle.txt");
            File.Move(nestedMatch, renamed);
            FolderSearchResult changed = warm;
            var deadline = Stopwatch.StartNew();
            while (deadline.Elapsed < TimeSpan.FromSeconds(3))
            {
                changed = await index.SearchAsync(scope, "needle.txt", options, false, CancellationToken.None);
                if (changed.Entries.Any(item => item.FullPath == renamed)) break;
                await Task.Delay(30);
            }
            Check(changed.Entries.Select(item => item.FullPath).SequenceEqual([renamed]),
                "a nested rename invalidates the index and replaces the old result");

            var currentFolder = await index.SearchAsync(scope with { IncludeSubfolders = false }, "needle.txt", options, false, CancellationToken.None);
            Check(!currentFolder.FromIndex && currentFolder.Entries.Count == 0,
                "an index cannot leak results across search scope changes");

            index.Clear();
            var rebuiltSearch = await index.SearchAsync(scope, "needle.txt", options, false, CancellationToken.None);
            Check(!rebuiltSearch.FromIndex && rebuiltSearch.Entries.Single().FullPath == renamed,
                "a cleared search index is rebuilt on the next search");
        }
        finally { index.Clear(); }
    }

    var metadataFolder = searchRoot.CreateSubdirectory("metadata");
    var metadataNested = metadataFolder.CreateSubdirectory("nested");
    var reportFolder = metadataFolder.CreateSubdirectory("report-folder");
    var firstDate = new DateTime(2024, 6, 1, 0, 0, 0, DateTimeKind.Local);
    var lastDate = new DateTime(2024, 6, 3, 23, 59, 58, DateTimeKind.Local);
    string CreateReport(DirectoryInfo parent, string name, int size, DateTime modified)
    {
        var path = Path.Combine(parent.FullName, name);
        File.WriteAllBytes(path, new byte[size]);
        File.SetLastWriteTime(path, modified);
        return path;
    }

    var firstReport = CreateReport(metadataFolder, "report-first.txt", 1024, firstDate);
    var lastReport = CreateReport(metadataNested, "report-last.txt", 2048, lastDate);
    var tooSmall = CreateReport(metadataNested, "report-small.txt", 1023, firstDate);
    var tooLarge = CreateReport(metadataNested, "report-large.txt", 2049, lastDate);
    CreateReport(metadataFolder, "report-other.bin", 1024, firstDate);
    CreateReport(metadataFolder, "report-old.txt", 1024, firstDate.AddSeconds(-2));
    CreateReport(metadataFolder, "report-future.txt", 1024, lastDate.AddSeconds(2));
    Directory.SetLastWriteTime(reportFolder.FullName, firstDate);

    var metadataOptions = new FolderSearchOptions(Extension: "txt",
        ModifiedFrom: DateOnly.FromDateTime(firstDate), ModifiedThrough: DateOnly.FromDateTime(lastDate),
        MinimumBytes: 1024, MaximumBytes: 2048);
    var directReports = await FileSystemBrowser.SearchAsync(metadataFolder.FullName, "report", false, false,
        CancellationToken.None, metadataOptions);
    Check(directReports.Entries.Select(entry => entry.FullPath).ToHashSet().SetEquals([firstReport, lastReport]),
        "direct search combines inclusive modified dates and byte bounds with name, extension and subfolders");

    var metadataIndex = new FolderSearchIndex();
    try
    {
        var scope = new SearchScope(metadataFolder.FullName, false, false, true);
        await metadataIndex.SearchAsync(scope, "report", new(), false, CancellationToken.None);
        var indexedReports = await metadataIndex.SearchAsync(scope, "report", metadataOptions, false, CancellationToken.None);
        bool fixedWindowsDrive = OperatingSystem.IsWindows() && new DriveInfo(Path.GetPathRoot(metadataFolder.FullName)!).DriveType == DriveType.Fixed;
        Check((!fixedWindowsDrive || indexedReports.FromIndex) && indexedReports.Entries.SequenceEqual(directReports.Entries),
            "a warm index and direct scan agree when metadata filters are applied");

        var bounded = await metadataIndex.SearchAsync(scope, "", new FolderSearchOptions(MinimumBytes: 1024),
            false, CancellationToken.None);
        Check(bounded.Entries.All(entry => !entry.IsDirectory && entry.Bytes >= 1024) &&
            bounded.Entries.Any(entry => entry.FullPath == tooLarge) &&
            bounded.Entries.All(entry => entry.FullPath != tooSmall), "an open-ended minimum size filters files using exact bytes");

        var recentFolders = await metadataIndex.SearchAsync(scope, "report",
            new FolderSearchOptions(SearchItemKind.Folders, ModifiedFrom: DateOnly.FromDateTime(firstDate),
                ModifiedThrough: DateOnly.FromDateTime(firstDate)), false, CancellationToken.None);
        Check(recentFolders.Entries.Single().FullPath == reportFolder.FullName,
            "date-only filtering includes folders and accepts an entire single calendar day");
    }
    finally { metadataIndex.Clear(); }

    using (var metadataPane = new PaneViewModel())
    {
        await metadataPane.NavigateAsync(metadataFolder.FullName);
        await metadataPane.SearchAsync("", new FolderSearchOptions(ModifiedThrough: DateOnly.FromDateTime(firstDate)));
        Check(metadataPane.IsSearchOpen && metadataPane.SearchResults.Any(entry => entry.FullPath == reportFolder.FullName),
            "a modified-date bound alone can start a search");
        await metadataPane.SearchAsync("", new FolderSearchOptions(MaximumBytes: 1023));
        Check(metadataPane.SearchResults.Select(entry => entry.FullPath).SequenceEqual([tooSmall]),
            "a maximum file size alone can start a search");
        await metadataPane.SearchAsync("report", metadataOptions);
        await metadataPane.SearchAsync("report", metadataOptions);
        var addedReport = CreateReport(metadataNested, "report-added.txt", 1500, lastDate);
        var ignoredReport = CreateReport(metadataNested, "report-ignored.txt", 1500, firstDate.AddDays(-1));
        await metadataPane.RefreshAsync();
        Check(metadataPane.SearchResults.Select(entry => entry.FullPath).ToHashSet().SetEquals([firstReport, lastReport, addedReport]) &&
            metadataPane.SearchResults.All(entry => entry.FullPath != ignoredReport),
            "refresh rescans changed files with the current metadata bounds intact");
    }

    var dashboard = await FileSystemBrowser.ReadAsync(FileSystemBrowser.ThisPc, CancellationToken.None);
    Check(dashboard.All(e => e.IsDrive && e.Kind == "Drive"),
        "This PC shows drives only, without duplicate Known Folders or shortcuts");
    Check(dashboard.Any(e => e.IsDrive) && dashboard.Where(e => e.IsDrive).All(e => double.IsFinite(e.UsedPercent) && e.UsedPercent is >= 0 and <= 100),
        "This PC includes drives with bounded capacity values");
    await pane.NavigateAsync(FileSystemBrowser.ThisPc);
    Check(pane.DisplayName == "This PC" && !pane.CanGoUp && pane.IsThisPc && !pane.IsFileSystem, "virtual This PC has drive view and no filesystem parent");
    await pane.BackAsync();
    Check(pane.Location == a && !pane.IsThisPc && pane.IsFileSystem, "Back restores filesystem view from This PC");
    var viewChanges = new List<string?>();
    pane.PropertyChanged += (_, e) => viewChanges.Add(e.PropertyName);
    await pane.NavigateAsync(FileSystemBrowser.ThisPc);
    Check(viewChanges.Contains(nameof(PaneViewModel.IsThisPc)) && viewChanges.Contains(nameof(PaneViewModel.IsFileSystem)),
        "switching to drive cards notifies both view visibility bindings");
    await pane.NavigateAsync(a);
    if (OperatingSystem.IsWindows())
    {
        foreach (var icon in new[] { (FileSystemBrowser.ThisPc, true), (root, true),
            (Path.Combine(root, "one", "sample.txt"), false), (Path.Combine(root, "missing-icon.txt"), false) })
        {
            var pixels = await Task.Run(() => ShellIconPixels.Read(icon.Item1, icon.Item2));
            Check(pixels is { Length: 4096 } && Enumerable.Range(0, 1024).Any(i => pixels[i * 4 + 3] != 0),
                "Windows Shell returns visible RGBA icon for " + (icon.Item1 == FileSystemBrowser.ThisPc ? "This PC" :
                    icon.Item2 ? "folder" : File.Exists(icon.Item1) ? "file association" : "missing-file association fallback"));
        }
    }

    if (OperatingSystem.IsWindows())
    {
        var visibilityRoot = Directory.CreateDirectory(Path.Combine(root, "visibility")).FullName;
        var hiddenFolder = Directory.CreateDirectory(Path.Combine(visibilityRoot, "hidden-folder")).FullName;
        File.SetAttributes(hiddenFolder, File.GetAttributes(hiddenFolder) | FileAttributes.Hidden);
        File.WriteAllText(Path.Combine(hiddenFolder, "content.txt"), "shortcut target");

        foreach (var (name, attributes) in new[]
        {
            ("normal.txt", FileAttributes.Normal), ("hidden.txt", FileAttributes.Hidden),
            ("system.txt", FileAttributes.System), ("protected.txt", FileAttributes.Hidden | FileAttributes.System)
        })
        {
            var path = Path.Combine(visibilityRoot, name);
            File.WriteAllText(path, name);
            File.SetAttributes(path, attributes);
        }

        using var visibility = new TabViewModel { DualPane = true };
        await visibility.Left.NavigateAsync(visibilityRoot);
        await visibility.Right.NavigateAsync(visibilityRoot);
        bool BothList(params string[] names) => new[] { visibility.Left, visibility.Right }
            .All(browser => browser.Entries.Select(entry => entry.Name).ToHashSet().SetEquals(names));
        void SetVisibility(bool hidden, bool system)
        {
            visibility.Left.SetItemVisibility(hidden, system);
            visibility.Right.SetItemVisibility(hidden, system);
        }

        Check(BothList("normal.txt"), "both panes hide hidden and protected items by default");
        SetVisibility(true, false);
        Check(BothList("normal.txt", "hidden.txt", "hidden-folder"), "hidden toggle shows ordinary hidden files and folders");
        SetVisibility(false, true);
        Check(BothList("normal.txt", "system.txt", "protected.txt"), "protected toggle shows System and Hidden plus System independently");
        SetVisibility(true, true);
        Check(BothList("normal.txt", "hidden.txt", "hidden-folder", "system.txt", "protected.txt") &&
            !visibility.Left.CanGoBack && !visibility.Right.CanGoBack, "enabling both groups refilters both panes without adding history");
        SetVisibility(false, false);
        var hiddenShortcut = new KnownFolder { Mode = FolderLocationMode.Custom, CustomPath = hiddenFolder };
        await visibility.Right.NavigateAsync(resolver.Resolve(hiddenShortcut));
        Check(visibility.Right.Location == hiddenFolder && visibility.Right.Entries.Single().Name == "content.txt" &&
            visibility.Left.Entries.Single().Name == "normal.txt", "configured shortcuts can open a hidden folder directly");
        await visibility.Right.BackAsync();
        Check(BothList("normal.txt") && visibility.Right.CanGoForward &&
            (File.GetAttributes(Path.Combine(visibilityRoot, "protected.txt")) & (FileAttributes.Hidden | FileAttributes.System)) ==
                (FileAttributes.Hidden | FileAttributes.System), "Back reapplies visibility and preserves original file attributes");
    }

    var pendingVisibility = new TaskCompletionSource<IReadOnlyList<FileEntry>>(TaskCreationOptions.RunContinuationsAsynchronously);
    using var visibilityDuringNavigation = new PaneViewModel((_, _) => pendingVisibility.Task);
    var visibilityRequest = visibilityDuringNavigation.NavigateAsync(a);
    visibilityDuringNavigation.SetItemVisibility(true, false);
    pendingVisibility.SetResult([
        new("hidden", a, false, "File") { Attributes = FileAttributes.Hidden },
        new("legacy-junction", b, true, "Folder") { Attributes = FileAttributes.Hidden | FileAttributes.System | FileAttributes.ReparsePoint }]);
    await visibilityRequest;
    Check(visibilityDuringNavigation.Location == a && visibilityDuringNavigation.Entries.Single().Name == "hidden",
        "in-flight navigation uses the latest visibility and keeps protected junctions hidden");
    visibilityDuringNavigation.SetItemVisibility(false, true);
    Check(visibilityDuringNavigation.Entries.Single().Name == "legacy-junction",
        "protected junctions follow the protected setting based on their attributes");
    visibilityDuringNavigation.SetItemVisibility(false, false);
    Check(visibilityDuringNavigation.Entries.Count == 0 && visibilityDuringNavigation.Message == "No visible items.",
        "a filtered folder reports no visible items");

    var visibilityFile = Path.Combine(root, "visibility-settings.json");
    File.WriteAllText(visibilityFile, "{}");
    var visibilityService = new SettingsService(visibilityFile);
    var visibilitySettings = visibilityService.Load();
    Check(!visibilitySettings.ShowHiddenItems && !visibilitySettings.ShowProtectedSystemItems,
        "existing settings default both visibility options to off");
    var visibilityDraft = new SettingsDraft(visibilitySettings);
    visibilityDraft.Values.ShowHiddenItems = true;
    Check(!visibilitySettings.ShowHiddenItems, "visibility settings drafts leave live listings until Apply");
    visibilityDraft.Apply(visibilitySettings, visibilityService.Save);
    var reopenedVisibility = visibilityService.Load();
    Check(reopenedVisibility.ShowHiddenItems && !reopenedVisibility.ShowProtectedSystemItems,
        "hidden visibility saves independently and survives restart");
    var protectedDraft = new SettingsDraft(reopenedVisibility);
    protectedDraft.Values.ShowProtectedSystemItems = true;
    try { protectedDraft.Apply(reopenedVisibility, _ => throw new IOException("Write failed")); }
    catch (IOException) { }
    Check(reopenedVisibility.ShowHiddenItems && !reopenedVisibility.ShowProtectedSystemItems,
        "a failed settings save leaves live visibility unchanged");
    protectedDraft.Values.ShowHiddenItems = false;
    protectedDraft.Apply(reopenedVisibility, visibilityService.Save);
    reopenedVisibility = visibilityService.Load();
    Check(!reopenedVisibility.ShowHiddenItems && reopenedVisibility.ShowProtectedSystemItems,
        "protected visibility saves independently and survives restart");

    Check(StartupPolicy.Resolve(new()).Location == FileSystemBrowser.ThisPc, "startup defaults to This PC");
    Check(StartupPolicy.Resolve(new() { Startup = StartupMode.CustomFolder, StartupFolder = root }).Location == root,
        "custom startup path resolves without changing Windows");
    var invalidStartup = StartupPolicy.Resolve(new() { Startup = StartupMode.CustomFolder, StartupFolder = "relative-path" });
    Check(invalidStartup.Location == FileSystemBrowser.ThisPc && invalidStartup.Warning is not null, "invalid startup configuration falls back with a warning");
    Check(!StartupPolicy.TryNormalizeFolder("", out _) && !StartupPolicy.TryNormalizeFolder("relative", out _),
        "startup validation rejects empty and relative paths");
    Check(StartupPolicy.TryNormalizeFolder(root + Path.DirectorySeparatorChar, out var normalizedStartup) && normalizedStartup == root,
        "startup folder normalization retains absolute location");
    using var startupPane = new PaneViewModel((path, _) => path == FileSystemBrowser.ThisPc
        ? Task.FromResult<IReadOnlyList<FileEntry>>([])
        : throw new DirectoryNotFoundException("Deleted startup folder"));
    var startupWarning = await StartupPolicy.OpenAsync(startupPane, new(Path.Combine(root, "deleted-startup")));
    Check(startupPane.Location == FileSystemBrowser.ThisPc && !startupPane.CanGoBack && startupWarning is not null,
        "unavailable startup folder opens This PC without failed history entry");
    using var availableStartup = new PaneViewModel(Read);
    Check(await StartupPolicy.OpenAsync(availableStartup, new(root)) is null && availableStartup.Location == root,
        "available startup folder opens normally");
    using var failedStartup = new PaneViewModel((_, _) => throw new IOException("Unavailable listing"));
    var failedStartupWarning = await StartupPolicy.OpenAsync(failedStartup, new(root));
    Check(failedStartup.Location == "" && failedStartupWarning!.Contains("could not be opened"),
        "failed fallback reports failure instead of claiming This PC opened");
    var pendingStartup = new TaskCompletionSource<IReadOnlyList<FileEntry>>(TaskCreationOptions.RunContinuationsAsynchronously);
    using var abandonedStartup = new PaneViewModel((_, _) => pendingStartup.Task);
    var abandonedOpen = StartupPolicy.OpenAsync(abandonedStartup, new(root), () => false);
    pendingStartup.SetException(new IOException("Closed startup target"));
    Check(await abandonedOpen is null && abandonedStartup.Location == "", "closed startup tab does not load fallback or report a late warning");

    var work = new ScreenRect(0, 0, 1920, 1040);
    var savedWindow = new WindowPlacement(new(300, 120, 1000, 600), work, 1);
    Check(WindowLayout.Restore(savedWindow, work, 1) == savedWindow.Bounds, "same-monitor window bounds restore exactly");
    Check(WindowLayout.Restore(savedWindow, new(0, 0, 3840, 2080), 1.5) == new ScreenRect(450, 180, 1500, 900),
        "DPI change preserves logical window size and offset");
    var removedMonitor = new WindowPlacement(new(2500, 100, 1000, 600), new(1920, 0, 1920, 1040), 1);
    Check(WindowLayout.Restore(removedMonitor, work, 1) == new ScreenRect(580, 100, 1000, 600),
        "removed monitor placement reanchors to available work area");
    Check(WindowLayout.Restore(savedWindow, new(-1920, 40, 1920, 1000), 1) == new ScreenRect(-1620, 160, 1000, 600),
        "negative monitor origins and taskbar offsets remain in screen coordinates");
    Check(WindowLayout.Restore(savedWindow, new(0, 50, 320, 200), 1) == new ScreenRect(0, 50, 320, 200),
        "small screens fit the entire restored window");
    var offscreen = new WindowPlacement(new(-5000, -2000, 1000, 600), work, 1);
    Check(WindowLayout.Restore(offscreen, new(50, 40, 1870, 1000), 1) == new ScreenRect(50, 40, 1000, 600),
        "off-screen windows clamp inside taskbar-adjusted work area");
    Check(!WindowLayout.IsUsable(savedWindow with { Scale = 0 }) && !WindowLayout.IsUsable(savedWindow with { Scale = double.NaN }),
        "invalid saved DPI is rejected");
    Check(!WindowLayout.IsUsable(savedWindow with { Bounds = new(int.MaxValue - 10, 0, 1000, 600) }),
        "corrupt coordinates cannot overflow native monitor rectangles");
    Check(WindowLayout.Restore(null, work, double.NaN) == new ScreenRect(410, 160, 1100, 720),
        "invalid current DPI falls back to safe centered defaults");
    var fitsEveryCase = true;
    foreach (var area in new[] { work, new ScreenRect(-3440, -1400, 3440, 1400), new ScreenRect(40, 30, 320, 200), new ScreenRect(1920, 0, 1080, 1880) })
    foreach (var dpi in new[] { 0.75, 1, 1.5, 2, 3 })
    foreach (var previous in new WindowPlacement?[] { null, savedWindow, removedMonitor, offscreen, savedWindow with { Maximized = true } })
    {
        var rectangle = WindowLayout.Restore(previous, area, dpi);
        fitsEveryCase &= rectangle.Width > 0 && rectangle.Height > 0 && rectangle.X >= area.X && rectangle.Y >= area.Y
            && (long)rectangle.X + rectangle.Width <= (long)area.X + area.Width
            && (long)rectangle.Y + rectangle.Height <= (long)area.Y + area.Height;
    }
    Check(fitsEveryCase, "100 monitor, DPI and saved-state combinations keep entire window visible");

    var preferencesFile = Path.Combine(root, "preferences", "settings.json");
    var preferencesService = new SettingsService(preferencesFile);
    var preferences = new AppSettings
    {
        Startup = StartupMode.CustomFolder, StartupFolder = root, DualPane = true,
        Window = savedWindow with { Maximized = true }
    };
    preferences.Folders[0].Name = "My desktop";
    preferences.Folders[0].Visible = false;
    preferences.Folders.Reverse();
    preferencesService.Save(preferences);
    var reopened = new SettingsService(preferencesFile).Load();
    Check(reopened.Startup == StartupMode.CustomFolder && reopened.StartupFolder == root && reopened.DualPane,
        "startup and existing pane preferences survive settings round trip");
    Check(reopened.Window == preferences.Window && reopened.Window!.Maximized && reopened.Window.Bounds == savedWindow.Bounds,
        "maximized state persists separately from normal restore bounds");
    Check(reopened.Folders.Select(folder => folder.Name).SequenceEqual(preferences.Folders.Select(folder => folder.Name))
        && reopened.Folders.Last().Visible == false, "Known Folder labels, order and visibility survive settings upgrade");
    preferences.RememberWindow = false;
    preferencesService.Save(preferences);
    Check(preferences.Window is null && new SettingsService(preferencesFile).Load().Window is null,
        "disabling window persistence removes saved geometry");
    var serializedPreferences = File.ReadAllText(preferencesFile);
    Check(!serializedPreferences.Contains("\"History\"", StringComparison.OrdinalIgnoreCase)
        && !serializedPreferences.Contains("\"Tabs\"", StringComparison.OrdinalIgnoreCase),
        "settings persist configuration without browsing history or workspace tabs");

    var legacyFile = Path.Combine(root, "legacy.json");
    File.WriteAllText(legacyFile, System.Text.Json.JsonSerializer.Serialize(new { DualPane = true, Folders = preferences.Folders }));
    var legacy = new SettingsService(legacyFile).Load();
    Check(legacy.DualPane && legacy.Startup == StartupMode.ThisPc && legacy.RememberWindow && legacy.Window is null
        && legacy.Folders.Last().Name == "My desktop", "legacy preferences gain new defaults without losing existing configuration");
    var damagedFile = Path.Combine(root, "damaged.json");
    File.WriteAllText(damagedFile, "{ damaged preferences }");
    var damagedService = new SettingsService(damagedFile);
    var recovered = damagedService.Load();
    Check(damagedService.Warning is not null && recovered.Startup == StartupMode.ThisPc, "damaged settings use defaults with visible warning");
    damagedService.Save(recovered);
    var backups = Directory.GetFiles(root, "damaged.json.recovered-*.bak");
    Check(backups.Length == 1 && File.ReadAllText(backups[0]) == "{ damaged preferences }", "damaged original is retained before replacement");
    var invalidFile = Path.Combine(root, "invalid-preferences.json");
    File.WriteAllText(invalidFile, "{\"Startup\":99,\"Folders\":null,\"Window\":{\"Bounds\":null,\"WorkArea\":null,\"Scale\":0}}");
    var invalidService = new SettingsService(invalidFile);
    var sanitized = invalidService.Load();
    Check(sanitized.Startup == StartupMode.ThisPc && sanitized.Folders.Count == 8 && sanitized.Window is null
        && invalidService.Warning is not null, "invalid settings values and null geometry recover safely");


    var builtin = KnownFolderService.Defaults().First(folder => folder.Name == "Documents");
    builtin.Name = "Work documents";
    builtin.Mode = FolderLocationMode.Custom;
    builtin.CustomPath = root;
    var sidebarSettings = new AppSettings { Folders = [builtin], DualPane = true, Startup = StartupMode.CustomFolder, StartupFolder = root };
    var draft = new SidebarEditor(sidebarSettings.Folders);
    var editedBuiltin = draft.Items.Single();
    editedBuiltin.Name = "Renamed documents"; editedBuiltin.Visible = false;
    Check(builtin.Name == "Work documents" && builtin.Visible, "sidebar draft rename and hide leave live preferences unchanged");
    var customShortcut = draft.AddCustom("Project files", Path.Combine(root, "one"));
    Check(sidebarSettings.Folders.Count == 1 && customShortcut.IsCustomShortcut && customShortcut.Id != Guid.Empty,
        "adding a custom shortcut is isolated and has a stable identity");
    Check(draft.Move(customShortcut, -1) && ReferenceEquals(draft.Items.First(), customShortcut), "shortcut ordering moves draft item upward");
    Check(!draft.Move(customShortcut, -1), "shortcut ordering stops at first item");
    Check(draft.Move(customShortcut, int.MaxValue) && ReferenceEquals(draft.Items.Last(), customShortcut), "large reorder offsets stay within draft bounds");
    var builtinPosition = draft.Items.IndexOf(editedBuiltin);
    Check(draft.FollowWindows(editedBuiltin) && editedBuiltin.Mode == FolderLocationMode.FollowWindows
        && editedBuiltin.CustomPath == "" && editedBuiltin.Name == "Renamed documents" && !editedBuiltin.Visible
        && draft.Items.IndexOf(editedBuiltin) == builtinPosition, "Follow Windows reset preserves name, visibility and order");
    Check(builtin.Mode == FolderLocationMode.Custom && builtin.CustomPath == root, "discarding a reset draft leaves original location intact");
    Check(!draft.FollowWindows(customShortcut) && customShortcut.Mode == FolderLocationMode.Custom, "custom shortcuts cannot reset to a Windows Known Folder");
    Check(!draft.RemoveCustom(editedBuiltin) && draft.Items.Contains(editedBuiltin), "Windows Known Folders use visibility instead of shortcut removal");
    Check(draft.RemoveCustom(customShortcut) && File.Exists(Path.Combine(root, "one", "sample.txt")),
        "removing a custom shortcut preserves its files");
    Check(sidebarSettings.Folders.Count == 1 && sidebarSettings.Folders[0].Name == "Work documents",
        "discarding additions, removal and reordering leaves live settings untouched");

    var persistedDraft = new SidebarEditor(sidebarSettings.Folders);
    var disconnectedPath = Path.Combine(root, "disconnected-drive-folder");
    var incomingShortcut = persistedDraft.AddCustom("  Offline project  ", disconnectedPath + Path.DirectorySeparatorChar);
    persistedDraft.Move(incomingShortcut, -1);
    var export = persistedDraft.Export();
    Check(export[0].Name == "Offline project" && export[0].CustomPath == disconnectedPath
        && !Directory.Exists(disconnectedPath), "valid disconnected paths are normalized and retained without creating folders");
    incomingShortcut.Name = "";
    var nameRejected = false;
    try { persistedDraft.Export(); } catch (ArgumentException) { nameRejected = true; }
    Check(nameRejected, "blank shortcut labels are rejected before commit");
    incomingShortcut.Name = "Offline project"; incomingShortcut.CustomPath = "relative-folder";
    var pathRejected = false;
    try { persistedDraft.Export(); } catch (ArgumentException) { pathRejected = true; }
    Check(pathRejected && sidebarSettings.Folders.Count == 1, "invalid custom paths do not alter saved configuration");
    incomingShortcut.CustomPath = disconnectedPath;
    var previousFolders = sidebarSettings.Folders;
    var saveFailed = false;
    try { persistedDraft.Commit(sidebarSettings, _ => throw new IOException("Settings volume unavailable")); }
    catch (IOException) { saveFailed = true; }
    Check(saveFailed && ReferenceEquals(sidebarSettings.Folders, previousFolders) && sidebarSettings.Folders.Count == 1,
        "failed sidebar save rolls live preferences back to their original list");
    var sidebarFile = Path.Combine(root, "sidebar-preferences.json");
    var sidebarStore = new SettingsService(sidebarFile);
    persistedDraft.Commit(sidebarSettings, sidebarStore.Save);
    var reloadedSidebar = new SettingsService(sidebarFile).Load();
    Check(reloadedSidebar.Folders.Count == 2 && reloadedSidebar.Folders[0].IsCustomShortcut
        && reloadedSidebar.Folders[0].Id == incomingShortcut.Id && reloadedSidebar.Folders[0].CustomPath == disconnectedPath,
        "custom shortcut identity, path and ordering survive save and reopen");
    Check(reloadedSidebar.DualPane && reloadedSidebar.StartupFolder == root && reloadedSidebar.Startup == StartupMode.CustomFolder,
        "sidebar save preserves unrelated application preferences");
    incomingShortcut.Name = "Uncommitted later edit";
    Check(sidebarSettings.Folders[0].Name == "Offline project", "committed preferences do not share mutable objects with draft");
    var changedName = false;
    var observableFolder = reloadedSidebar.Folders[0];
    observableFolder.PropertyChanged += (_, args) => changedName |= args.PropertyName == nameof(KnownFolder.Name);
    observableFolder.Name = "Renamed shortcut";
    Check(changedName, "shortcut labels notify native picker and sidebar bindings");

    var duplicateDraft = new SidebarEditor(KnownFolderService.Defaults());
    duplicateDraft.Items[1].Id = duplicateDraft.Items[0].Id;
    var duplicateRejected = false;
    try { duplicateDraft.Export(); } catch (ArgumentException) { duplicateRejected = true; }
    Check(duplicateRejected, "duplicate shortcut identities are rejected before save");
    var escapingLocal = builtin.Clone();
    escapingLocal.Mode = FolderLocationMode.OriginalLocal; escapingLocal.LocalRelativePath = @"..\\..\\outside-profile";
    var escapeRejected = false;
    try { resolver.Resolve(escapingLocal); } catch (ArgumentException) { escapeRejected = true; }
    Check(escapeRejected, "original-local overrides cannot escape the user profile");
    var invalidCustom = new KnownFolder { Id = Guid.NewGuid(), Name = "Bad custom", IsCustomShortcut = true, Mode = FolderLocationMode.Custom, CustomPath = "relative" };
    var invalidCustomRejected = false;
    try { resolver.Resolve(invalidCustom); } catch (ArgumentException) { invalidCustomRejected = true; }
    Check(invalidCustomRejected, "custom resolution requires a full path instead of using process working directory");
    var normalFiles = await FileSystemBrowser.ReadAsync(Path.Combine(root, "one"), CancellationToken.None);
    Check(normalFiles.Single().Name == "sample.txt" && !normalFiles.Single().IsDirectory && !normalFiles.Single().IsDrive,
        "filesystem view retains ordinary files after separating This PC drive cards");
    var normalFolders = await FileSystemBrowser.ReadAsync(root, CancellationToken.None);
    Check(normalFolders.Any(entry => entry.Name == "one" && entry.IsDirectory && !entry.IsDrive),
        "filesystem view retains folders accessible through sidebar paths");
    Check(NavigationErrors.Describe(disconnectedPath, new DirectoryNotFoundException()).Contains("disconnected")
        && NavigationErrors.Describe(disconnectedPath, new UnauthorizedAccessException()).Contains("permission"),
        "missing and permission-denied navigation errors provide actionable messages");
    using var offlinePane = new PaneViewModel();
    await offlinePane.NavigateAsync(Path.Combine(root, "one"));
    await offlinePane.NavigateAsync(disconnectedPath);
    Check(offlinePane.Location == Path.Combine(root, "one") && offlinePane.Entries.Single().Name == "sample.txt"
        && offlinePane.Message.Contains(disconnectedPath), "opening unavailable shortcut preserves current listing and reports attempted path");

    var customRepairFile = Path.Combine(root, "custom-repair.json");
    var repeatedId = Guid.NewGuid();
    File.WriteAllText(customRepairFile, System.Text.Json.JsonSerializer.Serialize(new AppSettings
    {
        Folders =
        [
            new() { Id = repeatedId, Name = "First custom", IsCustomShortcut = true, Mode = FolderLocationMode.FollowWindows, CustomPath = root },
            new() { Id = repeatedId, Name = "Second custom", IsCustomShortcut = true, Mode = FolderLocationMode.Custom, CustomPath = root }
        ]
    }));
    var repairStore = new SettingsService(customRepairFile);
    var repairedShortcuts = repairStore.Load();
    Check(repairedShortcuts.Folders.Count == 2 && repairedShortcuts.Folders.All(folder => folder.Mode == FolderLocationMode.Custom)
        && repairedShortcuts.Folders.Select(folder => folder.Id).Distinct().Count() == 2 && repairStore.Warning is not null,
        "malformed custom shortcut modes and duplicate identities are repaired without losing entries");
    var oldCustomFile = Path.Combine(root, "legacy-custom.json");
    File.WriteAllText(oldCustomFile, System.Text.Json.JsonSerializer.Serialize(new AppSettings
    {
        Folders = [new() { Name = "Legacy custom", Mode = FolderLocationMode.Custom, CustomPath = root }]
    }));
    var migratedCustom = new SettingsService(oldCustomFile).Load().Folders.Single();
    Check(migratedCustom.IsCustomShortcut && migratedCustom.Id != Guid.Empty && migratedCustom.CustomPath == root,
        "legacy custom entries gain stable shortcut identity without changing their path");

    var appearanceFile = Path.Combine(root, "appearance.json");
    var appearanceStore = new SettingsService(appearanceFile);
    var appearanceSettings = new AppSettings();
    Check(appearanceSettings.Appearance.BlueFolders && appearanceSettings.Appearance.PhotoThumbnails && appearanceSettings.Appearance.Theme == ThemeMode.System,
        "appearance defaults enable Sector folders and photo grid while following Windows theme");
    var appearanceDraft = appearanceSettings.Appearance.Clone();
    appearanceDraft.Theme = ThemeMode.Dark; appearanceDraft.Accent = " #4488dd "; appearanceDraft.Background = "#101820";
    appearanceDraft.Sidebar = "#182838"; appearanceDraft.Text = "#FFFFFF"; appearanceDraft.BlueFolders = false; appearanceDraft.PhotoThumbnails = false;
    Check(appearanceSettings.Appearance.Accent == "" && appearanceSettings.Appearance.BlueFolders, "editing or discarding appearance draft leaves live preferences untouched");
    appearanceStore.SaveAppearance(appearanceSettings, appearanceDraft);
    var appearanceReloaded = appearanceStore.Load();
    Check(appearanceReloaded.Appearance.Accent == "#4488DD" && appearanceReloaded.Appearance.Theme == ThemeMode.Dark
        && appearanceReloaded.Appearance.Background == "#101820" && appearanceReloaded.Appearance.Sidebar == "#182838"
        && appearanceReloaded.Appearance.Text == "#FFFFFF" && !appearanceReloaded.Appearance.BlueFolders && !appearanceReloaded.Appearance.PhotoThumbnails,
        "theme colors, folder style and photo view survive save and restart");
    appearanceDraft.Accent = "#FFFFFF";
    Check(appearanceSettings.Appearance.Accent == "#4488DD", "saved appearance does not retain a mutable draft reference");
    var invalidColorRejected = false;
    try { appearanceStore.SaveAppearance(appearanceSettings, new() { Accent = "#GG0000" }); } catch (ArgumentException) { invalidColorRejected = true; }
    Check(invalidColorRejected && appearanceStore.Load().Appearance.Accent == "#4488DD", "invalid theme color is rejected without replacing valid preferences");
    var oldAppearance = appearanceSettings.Appearance;
    var appearanceFailed = false;
    try { new SettingsService(Path.Combine(root, "one", "sample.txt", "settings.json")).SaveAppearance(appearanceSettings, new()); }
    catch (IOException) { appearanceFailed = true; }
    Check(appearanceFailed && ReferenceEquals(oldAppearance, appearanceSettings.Appearance), "failed appearance persistence rolls back the live theme");
    var iconDraft = new SidebarEditor(appearanceSettings.Folders);
    iconDraft.Items[0].IconPath = Path.Combine(root, "custom-icon.png");
    Check(appearanceSettings.Folders[0].IconPath == "", "custom icon editing remains isolated until sidebar Save");
    iconDraft.Commit(appearanceSettings, appearanceStore.Save);
    Check(appearanceStore.Load().Folders[0].IconPath == Path.Combine(root, "custom-icon.png"), "missing custom icon path persists for graceful fallback and later recovery");
    var invalidIcon = new SidebarEditor(appearanceSettings.Folders); invalidIcon.Items[0].IconPath = "relative.svg";
    var invalidIconRejected = false;
    try { invalidIcon.Export(); } catch (ArgumentException) { invalidIconRejected = true; }
    Check(invalidIconRejected, "invalid or relative custom icon paths are rejected");
    var resetIconDraft = new SidebarEditor(appearanceSettings.Folders); resetIconDraft.Items[0].IconPath = "";
    resetIconDraft.Commit(appearanceSettings, appearanceStore.Save);
    Check(appearanceStore.Load().Folders[0].IconPath == "", "resetting an icon preserves the shortcut and restores default icon choice");
    Check(AppearanceSettings.IsPhoto("Picture.JPEG") && AppearanceSettings.IsPhoto("photo.heic") && !AppearanceSettings.IsPhoto("document.txt"), "photo previews are restricted to recognized image extensions");
    using var photoPane = new PaneViewModel(); await photoPane.NavigateAsync(root);
    Check(photoPane.IsPhotoView && !photoPane.IsDetailsView, "filesystem folders expose the photo icon grid by default");
    photoPane.PhotoThumbnails = false;
    Check(photoPane.IsPhotoView && !photoPane.IsDetailsView, "thumbnail preference does not override a pane's selected view");
    photoPane.View = ItemView.Details;
    Check(!photoPane.IsPhotoView && photoPane.IsDetailsView, "Details is an independent pane view");
    await photoPane.NavigateAsync(FileSystemBrowser.ThisPc);
    Check(!photoPane.IsPhotoView && !photoPane.IsDetailsView && photoPane.IsThisPc, "appearance settings never replace This PC drive view");
    File.WriteAllText(appearanceFile, "{\"Appearance\":{\"Accent\":\"bad\"}}");
    Check(appearanceStore.Load().Appearance.Accent == "" && appearanceStore.Warning is not null, "invalid saved colors recover to defaults with a visible warning");
    Check(Enum.GetValues<ItemView>().Length == 8 && ViewMetrics.IconSize(ItemView.ExtraLargeIcons) > ViewMetrics.IconSize(ItemView.LargeIcons)
        && ViewMetrics.IconSize(ItemView.LargeIcons) > ViewMetrics.IconSize(ItemView.MediumIcons), "all eight Explorer view choices have distinct usable icon sizes");
    tabA.Left.View = ItemView.List; tabA.Right.View = ItemView.Content;
    Check(tabA.Left.View != tabA.Right.View && tabB.Left.View == ItemView.LargeIcons, "view choices stay independent across panes and tabs");
    appearanceSettings.Appearance.View = ItemView.Tiles; appearanceStore.Save(appearanceSettings);
    Check(appearanceStore.Load().Appearance.View == ItemView.Tiles, "default view survives preference save and reload");
    var paddedFolder = new byte[8 * 6 * 4];
    for (int y = 2; y <= 3; y++)
        for (int x = 2; x <= 5; x++)
            paddedFolder[(y * 8 + x) * 4 + 3] = 255;
    var fittedFolder = new IconPixels(paddedFolder, 8, 6).TrimTransparentPadding();
    Check(fittedFolder.Width == 6 && fittedFolder.Height == 4 &&
        fittedFolder.Pixels.Count(value => value == 255) == 8 &&
        fittedFolder.Pixels[(1 * 6 + 1) * 4 + 3] == 255,
        "folder artwork trims transparent margins without resampling or removing visible pixels");

    var resourceIcon = Path.Combine(Environment.SystemDirectory, "imageres.dll") + "|2";
    Check(AppearanceSettings.IconFile(resourceIcon) == resourceIcon, "Windows library icon references survive normalization");
    var normalMetadata = await FileSystemBrowser.ReadAsync(Path.Combine(root,"one"), CancellationToken.None);
    Check(normalMetadata.Single().Bytes == 4 && normalMetadata.Single().Modified is not null && normalMetadata.Single().Kind.Length > 0,
        "Details entries include size, modified date and Windows file type");
    if(OperatingSystem.IsWindows())
    {
        var largeIcon = await Task.Run(() => ShellImageFactory.Read(Path.Combine(root,"one","sample.txt"), 96));
        Check(largeIcon is not null && largeIcon.Width > 32 && largeIcon.Pixels.Length == largeIcon.Width * largeIcon.Height * 4, "Shell image factory retrieves high-resolution icons instead of scaling 32px icons");
        var artwork = await Task.WhenAll(Enumerable.Range(0, 24).Select(i => Task.Run(() =>
        {
            var path = i % 2 == 0 ? Path.Combine(root, "one") : resourceIcon;
            var data = ShellIconPixels.Read(path, true, false, 32, out var ordinary);
            return data is { Length: 4096 } && ordinary == (i % 2 == 0);
        })));
        Check(artwork.All(ok => ok), "concurrent Shell reads distinguish generic folders from explicit resource icons");
        var windowsIcon = await Task.Run(() => ShellIconPixels.Read(resourceIcon,false,false,96));
        Check(windowsIcon is {Length:36864} && Enumerable.Range(0,96*96).Any(i=>windowsIcon[i*4+3]>0), "Windows icon library resources render at the requested size");
        var commands = await Task.Run(() => ShellContextMenu.CountCommands(Path.Combine(root,"one","sample.txt")));
        Check(commands > 0, "native Windows item menu can be created without invoking any command");
        var menuFile = Path.Combine(root, "one", "sample.txt");
        var otherMenuFile = Path.Combine(root, "one", "second.txt");
        File.WriteAllText(otherMenuFile, "another selected file");
        try
        {
            Check(await Task.Run(() => ShellContextMenu.CountCommands(menuFile, otherMenuFile)) > 0,
                "the native Windows menu accepts a selection of two file items");
            Check(await Task.Run(() => ShellContextMenu.CountCommands(menuFile, Path.Combine(root, "two"))) > 0,
                "the desktop Shell accepts a file and folder from different parents");
            Check(await Task.Run(() => ShellContextMenu.CountBackgroundCommands(Path.Combine(root, "one"))) > 0,
                "the native folder background exposes commands without selecting a child");
        }
        finally { File.Delete(otherMenuFile); }
    }
    var renameSource = Path.Combine(root,"rename-source.txt"); File.WriteAllText(renameSource,"uncommitted content");
    var renameTarget = ItemOperations.Rename(renameSource,"renamed.txt");
    Check(File.ReadAllText(renameTarget)=="uncommitted content" && !File.Exists(renameSource), "rename preserves file contents");
    File.WriteAllText(renameSource,"existing version"); var conflictBlocked=false;
    try{ItemOperations.Rename(renameSource,"renamed.txt");}catch(IOException){conflictBlocked=true;}
    Check(conflictBlocked && File.ReadAllText(renameSource)=="existing version" && File.ReadAllText(renameTarget)=="uncommitted content", "rename never overwrites a conflicting file");
    var escapeBlocked=false;try{ItemOperations.Rename(renameSource,"../outside.txt");}catch(ArgumentException){escapeBlocked=true;}
    Check(escapeBlocked && File.Exists(renameSource), "rename cannot move an item outside its parent folder");
    var batchFolder = Directory.CreateDirectory(Path.Combine(root, "batch-rename")).FullName;
    FileEntry BatchEntry(string name, bool directory = false)
    {
        var path = Path.Combine(batchFolder, name);
        if (directory) Directory.CreateDirectory(path);
        else File.WriteAllText(path, name);
        return new(name, path, directory, directory ? "File folder" : "TXT File");
    }

    var draftFile = BatchEntry("draft-one.txt");
    var draftFolder = BatchEntry("draft-two", directory: true);
    File.WriteAllText(Path.Combine(draftFolder.FullPath, "contents.txt"), "preserved");
    var occupied = BatchEntry("FINAL-one.txt");
    if (OperatingSystem.IsWindows()) File.SetAttributes(occupied.FullPath, FileAttributes.Hidden);
    FileEntry[] mixed = [draftFile, draftFolder];
    var firstNames = BatchRename.ReadNames(batchFolder);

    var conflict = BatchRename.Preview(batchFolder, mixed, firstNames, false, "draft", "final");
    Check(conflict[0].NewName == "final-one.txt" && conflict[0].Problem == "Name already exists" &&
        conflict[1].NewName == "final-two" && conflict[1].Problem is null &&
        File.Exists(draftFile.FullPath) && Directory.Exists(draftFolder.FullPath),
        "batch preview is read-only and reports case-insensitive collisions with hidden files");
    var rejected = BatchRename.Apply(batchFolder, conflict);
    Check(rejected.Completed == 0 && File.Exists(draftFile.FullPath) &&
        Directory.Exists(draftFolder.FullPath) && File.ReadAllText(occupied.FullPath) == occupied.Name,
        "one occupied target blocks the entire batch before any rename");

    FileEntry[] duplicateSources = [BatchEntry("prea.txt"), BatchEntry("apre.txt")];
    var duplicated = BatchRename.Preview(batchFolder, duplicateSources, BatchRename.ReadNames(batchFolder), false, "pre", "");
    Check(duplicated.All(row => row.NewName == "a.txt" && row.Problem == "Duplicate proposed name"),
        "the preview flags all proposed duplicates");
    var invalidRenamePreview = BatchRename.Preview(batchFolder, mixed, firstNames, false, "draft", "../escape");
    Check(invalidRenamePreview.All(row => row.Problem == "Invalid Windows name"), "the preview rejects path fragments and invalid names");
    Check(new[] { "NUL.txt", "AUX", "file.", "file ", "a:b", "COM1.log", new string('a', 256) }
        .All(name => !ItemOperations.IsValidWindowsName(name)), "Windows device names, trailing dots and spaces, streams and long leaves are rejected");

    var numbered = BatchRename.Preview(batchFolder, mixed, firstNames, true, "Release", "");
    Check(numbered.All(row => row.Problem is null) &&
        numbered.Select(row => row.NewName).SequenceEqual(["Release 01.txt", "Release 02"]),
        "numbered batch preview follows the selection order and preserves file extensions");
    var newlyOccupied = BatchEntry("Release 02");
    var lateConflict = BatchRename.Apply(batchFolder, numbered);
    Check(lateConflict.Completed == 0 && lateConflict.Rows[1].Problem == "Name already exists" &&
        File.Exists(draftFile.FullPath) && Directory.Exists(draftFolder.FullPath),
        "apply rechecks destinations that appeared after preview");
    File.Delete(newlyOccupied.FullPath);
    var appliedBatch = BatchRename.Apply(batchFolder, numbered);
    Check(appliedBatch.Completed == 2 && appliedBatch.Error is null &&
        File.ReadAllText(Path.Combine(batchFolder, "Release 01.txt")) == draftFile.Name &&
        File.ReadAllText(Path.Combine(batchFolder, "Release 02", "contents.txt")) == "preserved" &&
        !File.Exists(draftFile.FullPath) && !Directory.Exists(draftFolder.FullPath),
        "applying a valid batch renames both files and folders without changing their contents");

    FileEntry[] caseSources = [BatchEntry("lowcase.txt"), BatchEntry("lowcase-folder", directory: true)];
    var casePreview = BatchRename.Preview(batchFolder, caseSources, BatchRename.ReadNames(batchFolder), false, "lowcase", "LOWCASE");
    var caseResult = BatchRename.Apply(batchFolder, casePreview);
    var storedNames = BatchRename.ReadNames(batchFolder);
    Check(caseResult.Completed == 2 && storedNames["LOWCASE.txt"].Contains("LOWCASE.txt", StringComparer.Ordinal) &&
        storedNames["LOWCASE-folder"].Contains("LOWCASE-folder", StringComparer.Ordinal),
        "case-only file and folder renames are allowed when no other entry owns the name");

    if (OperatingSystem.IsWindows())
    {
        var renameHistory = new BatchRenameHistory();
        Check(renameHistory.Record(batchFolder, appliedBatch) && renameHistory.CanReplay(batchFolder, undo: true) &&
            !renameHistory.CanReplay(batchFolder, undo: false) && !renameHistory.CanReplay(root, undo: true),
            "a verified batch is available for undo only in its folder");

        var undoBlocker = BatchEntry("DRAFT-TWO");
        File.SetAttributes(undoBlocker.FullPath, FileAttributes.Hidden);
        var blockedUndo = await renameHistory.ReplayAsync(batchFolder, undo: true);
        Check(blockedUndo is { Completed: 0, Error: not null } &&
            blockedUndo.Rows[1].Problem == "Name already exists" &&
            File.ReadAllText(undoBlocker.FullPath) == undoBlocker.Name &&
            File.Exists(Path.Combine(batchFolder, "Release 01.txt")) && !File.Exists(draftFile.FullPath) &&
            Directory.Exists(Path.Combine(batchFolder, "Release 02")) &&
            renameHistory.CanReplay(batchFolder, undo: true) && !renameHistory.CanReplay(batchFolder, undo: false),
            "an occupied undo destination blocks the whole batch and keeps undo available");
        File.Delete(undoBlocker.FullPath);

        var undone = await renameHistory.ReplayAsync(batchFolder, undo: true);
        Check(undone is { Completed: 2, Error: null } &&
            File.ReadAllText(draftFile.FullPath) == draftFile.Name &&
            File.ReadAllText(Path.Combine(draftFolder.FullPath, "contents.txt")) == "preserved" &&
            !File.Exists(Path.Combine(batchFolder, "Release 01.txt")) &&
            !Directory.Exists(Path.Combine(batchFolder, "Release 02")) &&
            !renameHistory.CanReplay(batchFolder, undo: true) && renameHistory.CanReplay(batchFolder, undo: false),
            "undo restores both original names and contents and enables redo");

        var redoBlocker = BatchEntry("RELEASE 02");
        var blockedRedo = await renameHistory.ReplayAsync(batchFolder, undo: false);
        Check(blockedRedo is { Completed: 0, Error: not null } &&
            blockedRedo.Rows[1].Problem == "Name already exists" &&
            File.ReadAllText(redoBlocker.FullPath) == redoBlocker.Name &&
            File.Exists(draftFile.FullPath) && Directory.Exists(draftFolder.FullPath) &&
            !File.Exists(Path.Combine(batchFolder, "Release 01.txt")) && renameHistory.CanReplay(batchFolder, undo: false),
            "an occupied redo destination blocks the whole batch and keeps redo available");
        File.Delete(redoBlocker.FullPath);

        var redone = await renameHistory.ReplayAsync(batchFolder, undo: false);
        Check(redone is { Completed: 2, Error: null } &&
            File.ReadAllText(Path.Combine(batchFolder, "Release 01.txt")) == draftFile.Name &&
            File.ReadAllText(Path.Combine(batchFolder, "Release 02", "contents.txt")) == "preserved" &&
            !File.Exists(draftFile.FullPath) && !Directory.Exists(draftFolder.FullPath) &&
            renameHistory.CanReplay(batchFolder, undo: true) && !renameHistory.CanReplay(batchFolder, undo: false),
            "redo reapplies both names without changing file or folder contents");

        var appliedFile = Path.Combine(batchFolder, "Release 01.txt");
        var relocatedFile = Path.Combine(batchFolder, "externally moved.txt");
        File.Move(appliedFile, relocatedFile);
        File.WriteAllText(appliedFile, "unrelated replacement");
        var blockedIdentity = await renameHistory.ReplayAsync(batchFolder, undo: true);
        Check(blockedIdentity is { Completed: 0, Error: not null } &&
            blockedIdentity.Rows[0].Problem == "Original item has changed or is unavailable" &&
            File.ReadAllText(appliedFile) == "unrelated replacement" && File.ReadAllText(relocatedFile) == draftFile.Name &&
            Directory.Exists(Path.Combine(batchFolder, "Release 02")),
            "undo refuses to rename a different file that reused the recorded name");
        File.Delete(appliedFile);
        File.Move(relocatedFile, appliedFile);
        Check((await renameHistory.ReplayAsync(batchFolder, undo: true))?.Completed == 2,
            "undo can be retried after the original item returns");

        var renamedAgain = BatchRename.Apply(batchFolder,
            BatchRename.Preview(batchFolder, mixed, BatchRename.ReadNames(batchFolder), true, "New phase", ""));
        Check(renameHistory.Record(batchFolder, renamedAgain) && !renameHistory.CanReplay(batchFolder, undo: false),
            "a new successful batch clears the redo stack in its folder");

        var caseHistory = new BatchRenameHistory();
        bool recordedCase = caseHistory.Record(batchFolder, caseResult);
        var undoCase = await caseHistory.ReplayAsync(batchFolder, undo: true);
        bool lowerCaseRestored = BatchRename.ReadNames(batchFolder)["lowcase-folder"].Contains("lowcase-folder", StringComparer.Ordinal);
        var redoCase = await caseHistory.ReplayAsync(batchFolder, undo: false);
        bool upperCaseRestored = BatchRename.ReadNames(batchFolder)["LOWCASE.txt"].Contains("LOWCASE.txt", StringComparer.Ordinal);
        Check(recordedCase && undoCase is { Completed: 2, Error: null } && lowerCaseRestored &&
            redoCase is { Completed: 2, Error: null } && upperCaseRestored, "case-only file and folder renames undo and redo");

        FileEntry[] busySources = [BatchEntry("queued-a.txt"), BatchEntry("queued-b.txt"), BatchEntry("queued-c.txt")];
        var busyPreview = BatchRename.Preview(batchFolder, busySources, BatchRename.ReadNames(batchFolder), false, "queued", "done");
        using var held = new FileStream(busySources[1].FullPath, FileMode.Open, FileAccess.Read, FileShare.None);
        var partial = BatchRename.Apply(batchFolder, busyPreview);
        Check(partial.Completed == 1 && partial.Error?.Contains("queued-b.txt", StringComparison.Ordinal) == true &&
            File.Exists(Path.Combine(batchFolder, "done-a.txt")) && File.Exists(busySources[2].FullPath) &&
            !File.Exists(Path.Combine(batchFolder, "done-c.txt")),
            "a locked item stops the batch and reports how many operations completed");
        var partialHistory = new BatchRenameHistory();
        Check(partialHistory.Record(batchFolder, partial) &&
            (await partialHistory.ReplayAsync(batchFolder, undo: true))?.Completed == 1 &&
            File.Exists(busySources[0].FullPath) && File.Exists(busySources[2].FullPath),
            "undo restores only the completed rows of a partially applied batch");
    }
    Check(ImageErrors.IsRecoverable(new ObjectDisposedException("recycled image")), "recycled image disposal is a recoverable render failure");
    Check(ImageErrors.IsRecoverable(new OperationCanceledException()), "canceled image work is recoverable");
    Check(ImageErrors.IsRecoverable(new System.Runtime.InteropServices.COMException("closed",unchecked((int)0x80000013))), "WinRT RO_E_CLOSED is contained by the image pipeline");
    Check(!ImageErrors.IsRecoverable(new OutOfMemoryException()) && !ImageErrors.IsRecoverable(new AccessViolationException()), "image recovery does not suppress fatal memory or native corruption errors");
    var transferSource=Path.Combine(root,"transfer-source");var transferDest=Path.Combine(root,"transfer-destination");
    Directory.CreateDirectory(transferSource);Directory.CreateDirectory(transferDest);
    var transferFile=Path.Combine(transferSource,"code.txt");File.WriteAllText(transferFile,"uncommitted source");
    Check(TransferService.DefaultMove(new[]{transferFile},transferDest),"drag defaults to move within one volume");
    Check(!TransferService.DefaultMove(new[]{@"C:\example.txt"},@"D:\target"),"drag defaults to copy across volumes");
    var sameFolderBlocked=false;try{TransferService.Prepare(new[]{transferFile},transferSource,true);}catch(ArgumentException){sameFolderBlocked=true;}
    Check(sameFolderBlocked&&File.Exists(transferFile),"move to the current parent is rejected without changing source");
    var selfBlocked=false;try{TransferService.Prepare(new[]{transferSource},transferSource,false);}catch(ArgumentException){selfBlocked=true;}
    Check(selfBlocked,"dropping a folder inside itself is rejected before filesystem changes");
    var overlapBlocked=false;try{TransferService.Prepare(new[]{transferSource,transferFile},transferDest,false);}catch(ArgumentException){overlapBlocked=true;}
    Check(overlapBlocked,"overlapping source selections are rejected before transfer");
    if(OperatingSystem.IsWindows())
    {
        Task<T> OnSta<T>(Func<T> action)
        {
            var completion=new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
            var thread=new Thread(()=>{try{completion.SetResult(action());}catch(Exception ex){completion.SetException(ex);}}){IsBackground=true};
            thread.SetApartmentState(ApartmentState.STA);thread.Start();return completion.Task;
        }
        Task<bool> ExecuteSta(TransferPlan plan) => OnSta(() => TransferService.Execute(plan, quiet: true));
        var copied=await ExecuteSta(TransferService.Prepare(new[]{transferFile},transferDest,false));
        Check(copied&&File.ReadAllText(Path.Combine(transferDest,"code.txt"))=="uncommitted source"&&File.Exists(transferFile),"native drag copy preserves source and destination bytes");
        File.WriteAllText(transferFile,"incoming version");
        await ExecuteSta(TransferService.Prepare(new[]{transferFile},transferDest,false));
        Check(File.ReadAllText(Path.Combine(transferDest,"code.txt"))=="uncommitted source"&&Directory.GetFiles(transferDest).Any(path=>File.ReadAllText(path)=="incoming version"),"native collision handling retains both file versions");
        var repository=Path.Combine(transferSource,"repository");Directory.CreateDirectory(Path.Combine(repository,".git"));File.WriteAllText(Path.Combine(repository,".git","config"),"owned git fixture");
        await ExecuteSta(TransferService.Prepare(new[]{repository},transferDest,false));
        Check(File.ReadAllText(Path.Combine(transferDest,"repository",".git","config"))=="owned git fixture", "native folder copy preserves Git metadata");
        var move=await ExecuteSta(TransferService.Prepare(new[]{transferFile},transferDest,true));
        Check(move&&!File.Exists(transferFile)&&Directory.GetFiles(transferDest).Count(path=>File.ReadAllText(path)=="incoming version")==2,"native drag move preserves incoming data and keeps conflicting destination");
        await OnSta(() =>
        {
            var history = new TransferHistory();
            var originatingFolder = Directory.CreateDirectory(Path.Combine(root, "history-source")).FullName;
            var destination = Directory.CreateDirectory(Path.Combine(root, "history-destination")).FullName;
            var source = Path.Combine(originatingFolder, "sample.txt");
            var occupied = Path.Combine(destination, "sample.txt");
            File.WriteAllText(source, "incoming");
            File.WriteAllText(occupied, "existing");
            var copy = TransferService.ExecuteTracked(TransferService.Prepare([source], destination, false), 0, quiet: true);
            var copiedPath = copy.Changes.Single().Destination!;
            Check(history.Record(destination, copy, 1) && copiedPath != occupied, "copy history captures the actual keep-both path");
            string Replay(string folder, bool undo) => history.Replay(folder, undo, 0, quiet: true);
            Check(Replay(destination, true).StartsWith("Undid") && !File.Exists(copiedPath) &&
                File.ReadAllText(occupied) == "existing" && File.ReadAllText(source) == "incoming",
                "copy undo recycles only the verified copy");
            File.WriteAllText(copiedPath, "new occupant");
            Check(Replay(destination, false).StartsWith("Redo stopped after 0") &&
                File.ReadAllText(copiedPath) == "new occupant" && history.CanReplay(destination, false),
                "copy redo refuses an occupied target and stays retryable");
            File.Delete(copiedPath);
            Check(Replay(destination, false).StartsWith("Redid") && File.ReadAllText(copiedPath) == "incoming",
                "copy redo restores the exact copy");
            File.Delete(occupied);
            var dir = Directory.CreateDirectory(Path.Combine(originatingFolder, "test-folder"));
            File.WriteAllText(Path.Combine(dir.FullName, "child.txt"), "child");
            var moving = TransferService.ExecuteTracked(TransferService.Prepare([source, dir.FullName], destination, true), 0, quiet: true);
            Check(history.Record(originatingFolder, moving, 2) && !File.Exists(source) && !Directory.Exists(dir.FullName),
                "move history records the file and top-level folder");
            File.WriteAllText(source, "blocked");
            Check(Replay(originatingFolder, true).StartsWith("Undo stopped after 0") &&
                File.ReadAllText(source) == "blocked" && Directory.Exists(Path.Combine(destination, dir.Name)),
                "move undo checks all destinations before changing a batch");
            File.Delete(source);
            Check(Replay(originatingFolder, true).StartsWith("Undid") && File.ReadAllText(source) == "incoming" &&
                File.ReadAllText(Path.Combine(dir.FullName, "child.txt")) == "child",
                "move undo restores files and nested directory contents");
            Check(Replay(originatingFolder, false).StartsWith("Redid") && !File.Exists(source) && !Directory.Exists(dir.FullName),
                "move redo reapplies the batch");
            var toDelete = Path.Combine(destination, "test-folder");
            var removed = TransferService.DeleteTracked([toDelete], 0, quiet: true);
            Check(history.Record(destination, removed, 1) && !Directory.Exists(toDelete),
                "delete history captures a native Recycle Bin entry");
            Directory.CreateDirectory(toDelete);
            Check(Replay(destination, true).StartsWith("Undo stopped after 0") && !Directory.EnumerateFileSystemEntries(toDelete).Any(),
                "delete undo refuses to merge into a new folder");
            Directory.Delete(toDelete);
            var restored = Replay(destination, true);
            Check(restored.StartsWith("Undid") && File.ReadAllText(Path.Combine(toDelete, "child.txt")) == "child",
                "delete undo restores the original folder from Recycle Bin (" + restored + ")");
            Check(Replay(destination, false).StartsWith("Redid") && !Directory.Exists(toDelete),
                "delete redo returns the restored folder to the Recycle Bin");
            Check(Replay(destination, true).StartsWith("Undid") && Directory.Exists(toDelete),
                "delete can be undone again after redo");
            return true;
        });
    }
    var viewPath=Path.Combine(root,"folder-views.json");var viewService=new SettingsService(viewPath);var viewSettings=new AppSettings();
    Check(viewSettings.ViewFor(root)==ItemView.MediumIcons,"unconfigured folders default to Medium icons");
    var images=Path.Combine(root,"images");var files=Path.Combine(root,"files");
    viewService.SaveFolderView(viewSettings,images,ItemView.LargeIcons);viewService.SaveFolderView(viewSettings,files,ItemView.Details);
    var draftCommands = new SettingsDraft(viewSettings);
    draftCommands.Values.HiddenCommands = ["Paste"];
    draftCommands.Values.KeyboardShortcuts["Refresh"] = "F6";
    Check(viewSettings.HiddenCommands.Length == 0 && viewSettings.KeyboardShortcuts.Count == 0,
        "command and shortcut changes remain staged before Apply");
    draftCommands.Apply(viewSettings, viewService.Save);
    viewSettings.ShowPreviewPane = true;
    viewSettings.ShowMetadataPane = true;
    viewService.Save(viewSettings);
    var reopenedViews=viewService.Load();
    Check(reopenedViews.HiddenCommands.SequenceEqual(["Paste"]) && reopenedViews.KeyboardShortcuts["Refresh"] == "F6" &&
        reopenedViews.ShowPreviewPane && reopenedViews.ShowMetadataPane, "Pass 4 preferences survive restart");
    Check(reopenedViews.ViewFor(images)==ItemView.LargeIcons&&reopenedViews.ViewFor(files)==ItemView.Details,"different folder preferences survive restart");
    Check(reopenedViews.ViewFor(images.ToUpperInvariant()+Path.DirectorySeparatorChar)==ItemView.LargeIcons,"folder preference lookup ignores case and trailing separators");
    viewService.SaveDefaultFolderView(reopenedViews,ItemView.List);reopenedViews=viewService.Load();
    Check(reopenedViews.ViewFor(root)==ItemView.List&&reopenedViews.ViewFor(images)==ItemView.LargeIcons,"saved default changes only folders without overrides");
    using(var viewPane=new PaneViewModel((path,_)=>path.EndsWith("missing")?Task.FromException<IReadOnlyList<FileEntry>>(new IOException()):Task.FromResult<IReadOnlyList<FileEntry>>(Array.Empty<FileEntry>())){FolderView=reopenedViews.ViewFor})
    {
        await viewPane.NavigateAsync(images);Check(viewPane.View==ItemView.LargeIcons,"successful navigation applies folder image view");
        await viewPane.NavigateAsync(files);Check(viewPane.View==ItemView.Details,"navigation switches to destination file view");
        await viewPane.BackAsync();Check(viewPane.View==ItemView.LargeIcons,"Back restores saved view with folder");
        await viewPane.NavigateAsync(Path.Combine(root,"missing"));Check(viewPane.Location==images&&viewPane.View==ItemView.LargeIcons,"failed navigation preserves previous folder and view");
        await viewPane.NavigateAsync(root);Check(viewPane.View==ItemView.List,"unconfigured navigation uses selected default");
    }
    var invalidViews=Path.Combine(root,"invalid-views.json");File.WriteAllText(invalidViews,"{\"DefaultFolderView\":999,\"FolderViews\":{\"relative\":1}}");
    var recoveredViews=new SettingsService(invalidViews).Load();Check(recoveredViews.DefaultFolderView==ItemView.MediumIcons&&recoveredViews.FolderViews.Count==0,"invalid folder preferences recover to Medium default");
    var blockedViewService=new SettingsService(root);var previousView=reopenedViews.ViewFor(images);var previousDefault=reopenedViews.DefaultFolderView;
    try{blockedViewService.SaveFolderView(reopenedViews,images,ItemView.Tiles);}catch(Exception ex)when(ex is IOException or UnauthorizedAccessException){}
    try{blockedViewService.SaveDefaultFolderView(reopenedViews,ItemView.Content);}catch(Exception ex)when(ex is IOException or UnauthorizedAccessException){}
    Check(reopenedViews.ViewFor(images)==previousView&&reopenedViews.DefaultFolderView==previousDefault,"failed folder/default preference saves roll back live settings");
    File.WriteAllText(invalidViews,"{\"Appearance\":{\"View\":5}}");recoveredViews=new SettingsService(invalidViews).Load();
    Check(recoveredViews.DefaultFolderView==ItemView.MediumIcons,"legacy last-used global view does not override new Medium default");
    var createdFolder = ItemOperations.CreateFolder(root, "Folder creation fixture");
    Check(Directory.Exists(createdFolder), "New folder creates a child inside the selected directory");
    try { ItemOperations.CreateFolder(root, "Folder creation fixture"); throw new Exception("Unexpected collision success"); }
    catch (IOException) { Check(Directory.Exists(createdFolder), "New folder reports collisions without replacing an existing directory"); }
    foreach (string invalid in new[] {"../escape", "NUL.txt", "trailing.", ""})
    {
        try { ItemOperations.CreateFolder(root, invalid); throw new Exception("Unexpected invalid name success"); }
        catch (ArgumentException) { Check(true, "New folder rejects invalid child name"); }
    }
    reopenedViews.Density = InterfaceDensity.Compact;
    reopenedViews.DetailsWidths = [450, 190, 170, 95];
    viewService.Save(reopenedViews);
    var layoutSettings = viewService.Load();
    Check(layoutSettings.Density == InterfaceDensity.Compact && layoutSettings.DetailsWidths.SequenceEqual(reopenedViews.DetailsWidths), "Details widths and compact spacing survive restart");
    var oldColumnsPath = Path.Combine(root, "legacy-columns.json");
    File.WriteAllText(oldColumnsPath, """{"DetailsWidths":[455,175,165,105]}""");
    var columnsService = new SettingsService(oldColumnsPath);
    var columns = columnsService.Load();
    Check(columnsService.Warning is null && columns.DetailsColumnOrder.SequenceEqual(Enum.GetValues<DetailsColumn>()) &&
        columns.DetailsWidths.SequenceEqual(new double[] { 455, 175, 165, 105 }) && columns.HiddenDetailsColumns.Length == 0,
        "legacy Details widths retain their IDs and all columns start visible");
    Check(columns.MoveDetailsColumn(DetailsColumn.Name, DetailsColumn.Bytes, after: true) &&
        columns.SetDetailsColumnVisibility(DetailsColumn.Modified, false) &&
        !columns.MoveDetailsColumn(DetailsColumn.Modified, DetailsColumn.Name, after: true) &&
        !columns.SetDetailsColumnVisibility(DetailsColumn.Name, false),
        "Details columns reorder and toggle visibility while Name stays available");
    columnsService.Save(columns);
    var savedColumns = columnsService.Load();
    Check(savedColumns.DetailsColumnOrder.SequenceEqual(new[] { DetailsColumn.Modified, DetailsColumn.Kind, DetailsColumn.Bytes, DetailsColumn.Name }) &&
        savedColumns.HiddenDetailsColumns.SequenceEqual(new[] { DetailsColumn.Modified }) &&
        savedColumns.DetailsWidths.SequenceEqual(columns.DetailsWidths),
        "Details order, visibility and per-column widths survive restart");
    File.WriteAllText(oldColumnsPath, """{"DetailsWidths":[450,180,155,100],"DetailsColumnOrder":[3,3,99],"HiddenDetailsColumns":[0,2,2,99]}""");
    var repairedColumns = columnsService.Load();
    Check(columnsService.Warning is not null &&
        repairedColumns.DetailsColumnOrder.SequenceEqual(new[] { DetailsColumn.Bytes, DetailsColumn.Name, DetailsColumn.Modified, DetailsColumn.Kind }) &&
        repairedColumns.HiddenDetailsColumns.SequenceEqual(new[] { DetailsColumn.Kind }) &&
        repairedColumns.DetailsWidths[(int)DetailsColumn.Name] == 450,
        "invalid Details column preferences repair only the affected fields");
    var layoutFile = Path.Combine(root, "sidebar-layout.json");
    File.WriteAllText(layoutFile, "{}");
    var sidebarService = new SettingsService(layoutFile);
    var sidebarLayoutSettings = sidebarService.Load();
    Check(sidebarLayoutSettings.LeftSidebar.Width == SidebarLayout.DefaultWidth &&
        sidebarLayoutSettings.RightSidebar.Width == SidebarLayout.DefaultWidth &&
        !sidebarLayoutSettings.LeftSidebar.IconsOnly && !sidebarLayoutSettings.RightSidebar.ShowFolderTree,
        "legacy settings start with two expanded sidebars and optional trees off");
    sidebarLayoutSettings.LeftSidebar.Width = 250;
    sidebarLayoutSettings.RightSidebar.Width = 180;
    sidebarLayoutSettings.RightSidebar.IconsOnly = true;
    sidebarLayoutSettings.RightSidebar.ShowFolderTree = true;
    sidebarLayoutSettings.LeftSidebar.ToggleGroup(SidebarGroup.QuickAccess);
    sidebarService.Save(sidebarLayoutSettings);
    sidebarLayoutSettings = sidebarService.Load();
    Check(sidebarLayoutSettings.LeftSidebar.WidthFor(320) == 250 &&
        sidebarLayoutSettings.RightSidebar.WidthFor(320) == SidebarLayout.RailWidth &&
        sidebarLayoutSettings.LeftSidebar.CollapsedGroups.SequenceEqual(new[] { SidebarGroup.QuickAccess }) &&
        sidebarLayoutSettings.RightSidebar.CollapsedGroups.Length == 0 && sidebarLayoutSettings.RightSidebar.ShowFolderTree,
        "sidebar widths, rail mode, group collapse and folder tree persist independently");
    sidebarLayoutSettings.RightSidebar.IconsOnly = false;
    Check(sidebarLayoutSettings.RightSidebar.WidthFor(120) == SidebarLayout.RailWidth &&
        sidebarLayoutSettings.RightSidebar.WidthFor(300) == 180,
        "automatic icon mode preserves the requested expanded width");
    File.WriteAllText(layoutFile, """{"LeftSidebar":{"Width":912,"CollapsedGroups":[1,1,999]},"RightSidebar":null}""");
    sidebarLayoutSettings = sidebarService.Load();
    Check(sidebarService.Warning is not null && sidebarLayoutSettings.LeftSidebar.Width == SidebarLayout.MaximumWidth &&
        sidebarLayoutSettings.LeftSidebar.CollapsedGroups.SequenceEqual(new[] { SidebarGroup.QuickAccess }) &&
        sidebarLayoutSettings.RightSidebar.Width == SidebarLayout.DefaultWidth, "invalid sidebar settings repair locally");
    var treeRoot = Directory.CreateDirectory(Path.Combine(root, "tree-browse"));
    treeRoot.CreateSubdirectory("child");
    File.WriteAllText(Path.Combine(treeRoot.FullName, "file.txt"), "content");
    if (OperatingSystem.IsWindows())
    {
        var hidden = treeRoot.CreateSubdirectory("hidden");
        hidden.Attributes |= FileAttributes.Hidden;
    }
    var treeChildren = await FileSystemBrowser.ReadTreeFoldersAsync(treeRoot.FullName, false, false, CancellationToken.None);
    Check(treeChildren.Length == 1 && treeChildren[0].Name == "child" && treeChildren[0].CanExpand,
        "sidebar tree enumerates visible child directories only");
    var densityFile = Path.Combine(root, "density-migration.json");
    var densityService = new SettingsService(densityFile);
    File.WriteAllText(densityFile, """{"CompactSpacing":true}""");
    Check(densityService.Load().Density == InterfaceDensity.Compact, "legacy enabled compact spacing migrates to Compact");
    File.WriteAllText(densityFile, """{"CompactSpacing":false}""");
    Check(densityService.Load().Density == InterfaceDensity.Standard, "legacy disabled compact spacing migrates to Standard");
    File.WriteAllText(densityFile, """{"Density":2,"CompactSpacing":true}""");
    var densitySettings = densityService.Load();
    Check(densitySettings.Density == InterfaceDensity.Comfortable, "explicit spacing preference takes precedence over a legacy value");
    densityService.Save(densitySettings);
    Check(densityService.Load().Density == InterfaceDensity.Comfortable &&
        !File.ReadAllText(densityFile).Contains("CompactSpacing", StringComparison.Ordinal), "new spacing preferences round-trip without the legacy flag");
    File.WriteAllText(densityFile, """{"Density":999,"RememberWindow":false}""");
    densitySettings = densityService.Load();
    Check(densityService.Warning is not null && densitySettings.Density == InterfaceDensity.Standard && !densitySettings.RememberWindow,
        "invalid spacing recovers without discarding other preferences");
    Check(!densitySettings.ClassicDriveLayout, "legacy settings default to drive cards");
    var spacingDraft = new SettingsDraft(densitySettings);
    densitySettings.ClassicDriveLayout = true;
    spacingDraft.Values.Density = InterfaceDensity.Compact;
    try { spacingDraft.Apply(densitySettings, _ => throw new IOException("Write failed")); }
    catch (IOException) { }
    Check(densitySettings.Density == InterfaceDensity.Standard, "a failed Settings apply preserves the live spacing");
    spacingDraft.Apply(densitySettings, densityService.Save);
    Check(densitySettings.Density == InterfaceDensity.Compact && densityService.Load().Density == InterfaceDensity.Compact,
        "applying a spacing draft updates the live and saved preference");
    Check(densitySettings.ClassicDriveLayout && densityService.Load().ClassicDriveLayout,
        "a drive layout change survives an already-open Settings draft and application restart");

    var iconModes = new[] { ItemView.SmallIcons, ItemView.MediumIcons, ItemView.LargeIcons, ItemView.ExtraLargeIcons };
    Check(iconModes.Select((mode, step) => ViewMetrics.IconStep(mode) == step && ViewMetrics.IconViewAt(step) == mode).All(matches => matches),
        "the slider and wheel share all four native icon presets");
    Check(ViewMetrics.IconViewAt(-1) == ItemView.SmallIcons && ViewMetrics.IconViewAt(4) == ItemView.ExtraLargeIcons &&
        ViewMetrics.IconStep(ItemView.Details) == null && ViewMetrics.IconStep(ItemView.List) == null,
        "icon sizing stops at both ends and preserves other view modes");
    Check(new[] { 0x202020u, 0xfafafau, 0x808080u, 0x117788u }.All(color =>
        ColorContrast.Ratio(ColorContrast.ReadableOn(color), color) >= 4.5),
        "accent foreground has readable contrast across light, dark and accent backgrounds");
    Check(ColorContrast.Ensure(0x117788, 0xffffff, 3) == 0x117788 &&
        ColorContrast.Ratio(ColorContrast.Ensure(0x222222, 0x202020, 3), 0x202020) >= 3,
        "focus keeps a usable accent and falls back for a low-contrast custom theme");
    var appearanceService = new SettingsService(Path.Combine(root, "appearance.json"));
    var selectionSettings = appearanceService.Load();
    Check(selectionSettings.Appearance.RoundedSelection && !selectionSettings.Appearance.AlternateDetailsRows,
        "selection corners and optional Details shading have compatible defaults");
    var selectionDraft = new SettingsDraft(selectionSettings);
    selectionDraft.Values.Appearance.RoundedSelection = false;
    selectionDraft.Values.Appearance.AlternateDetailsRows = true;
    Check(selectionSettings.Appearance.RoundedSelection && !selectionSettings.Appearance.AlternateDetailsRows,
        "editing selection appearance leaves saved settings alone until apply");
    selectionDraft.Apply(selectionSettings, appearanceService.Save);
    var savedAppearance = appearanceService.Load().Appearance;
    Check(!savedAppearance.RoundedSelection && savedAppearance.AlternateDetailsRows,
        "selection corner and Details shading preferences survive a settings round trip");

    var liveSettings = new AppSettings();
    var settingsDraft = new SettingsDraft(liveSettings);
    settingsDraft.Values.Appearance.Accent = "#225588";
    settingsDraft.Sidebar.Items[0].Name = "Draft shortcut";
    Check(liveSettings.Appearance.Accent == "" && liveSettings.Folders[0].Name != "Draft shortcut",
        "unapplied appearance and sidebar changes stay in the settings draft");

    liveSettings.FolderViews[AppSettings.FolderViewKey(root)] = ItemView.Details;
    liveSettings.Density = InterfaceDensity.Comfortable;
    liveSettings.DetailsWidths[0] = 420;
    liveSettings.MoveDetailsColumn(DetailsColumn.Bytes, DetailsColumn.Name, after: false);
    liveSettings.SetDetailsColumnVisibility(DetailsColumn.Kind, false);
    var separatePlacement = new WindowPlacement(new ScreenRect(30, 40, 1000, 700), new ScreenRect(0, 0, 1920, 1080), 1, true);
    liveSettings.SettingsWindowPlacement = separatePlacement;
    try { settingsDraft.Apply(liveSettings, _ => throw new IOException("Write failed")); }
    catch (IOException) { }
    Check(liveSettings.Appearance.Accent == "" && liveSettings.Folders[0].Name != "Draft shortcut",
        "failed Settings apply leaves committed preferences intact");

    settingsDraft.Apply(liveSettings, viewService.Save);
    var appliedSettings = viewService.Load();
    Check(appliedSettings.Appearance.Accent == "#225588" && appliedSettings.Folders[0].Name == "Draft shortcut",
        "Settings apply persists owned preferences together");
    Check(appliedSettings.Density == InterfaceDensity.Comfortable && appliedSettings.DetailsWidths[0] == 420 &&
        appliedSettings.DetailsColumnOrder[0] == DetailsColumn.Bytes && !appliedSettings.IsDetailsColumnVisible(DetailsColumn.Kind) &&
        appliedSettings.ViewFor(root) == ItemView.Details && appliedSettings.SettingsWindowPlacement == separatePlacement,
        "Settings apply preserves browser edits and independent Settings placement");

    var afterApply = new SettingsDraft(liveSettings);
    afterApply.Values.Appearance.Accent = "#116633";
    afterApply.ResetSidebar();
    Check(liveSettings.Appearance.Accent == "#225588" && liveSettings.Folders[0].Name == "Draft shortcut",
        "cancel after Apply preserves the last committed appearance and sidebar");
    ExplorerIntegrationChecks.Run(root, Check);
    await UpdateManagerChecks.VerifyFeedAsync(root, Check);
    Console.WriteLine($"PASS: {checks} core checks");
}
finally
{
    var fullRoot = Path.GetFullPath(root);
    if (!fullRoot.StartsWith(Path.GetFullPath(Path.GetTempPath()), StringComparison.OrdinalIgnoreCase)
        || !Path.GetFileName(fullRoot).StartsWith("SectorSystem-check-", StringComparison.Ordinal))
        throw new InvalidOperationException("Refusing cleanup outside the test fixture.");
    Directory.Delete(fullRoot, true);
}
void Check(bool condition, string name)
{
    if (!condition) throw new InvalidOperationException("FAIL: " + name);
    checks++;
    Console.WriteLine("PASS: " + name);
}

static async Task MeasureSearchAsync()
{
    const int folders = 120;
    const int filesPerFolder = 100;
    var fixture = Directory.CreateTempSubdirectory("SectorSystem-SearchMeasure-");
    var index = new FolderSearchIndex();
    try
    {
        for (int folder = 0; folder < folders; folder++)
        {
            var directory = fixture.CreateSubdirectory($"folder-{folder:D3}");
            for (int file = 0; file < filesPerFolder; file++)
                File.WriteAllText(Path.Combine(directory.FullName, $"sector-document-{file:D3}.txt"), "");
        }

        var options = new FolderSearchOptions(SearchItemKind.Files, "txt");
        var scope = new SearchScope(fixture.FullName, false, false, true);
        await FileSystemBrowser.SearchAsync(scope.Folder, "document-000", false, false, CancellationToken.None, options);

        var time = Stopwatch.StartNew();
        await index.SearchAsync(scope, "document-000", options, false, CancellationToken.None);
        Console.WriteLine($"Cold index build ({folders * filesPerFolder:N0} files): {time.Elapsed.TotalMilliseconds:F2} ms");

        var scans = new List<double>();
        var indexed = new List<double>();
        for (int file = 1; file <= 9; file++)
        {
            var query = $"document-{file:D3}";
            time.Restart();
            var direct = await FileSystemBrowser.SearchAsync(scope.Folder, query, false, false, CancellationToken.None, options);
            scans.Add(time.Elapsed.TotalMilliseconds);

            time.Restart();
            var reused = await index.SearchAsync(scope, query, options, false, CancellationToken.None);
            indexed.Add(time.Elapsed.TotalMilliseconds);
            if (!reused.FromIndex || direct.Entries.Count != folders || !direct.Entries.SequenceEqual(reused.Entries))
                throw new InvalidOperationException("The indexed query did not reproduce the direct scan results.");
        }
        Console.WriteLine($"Median of nine queries: direct scan {scans.Order().ElementAt(4):F2} ms, index {indexed.Order().ElementAt(4):F2} ms");
    }
    finally
    {
        index.Clear();
        fixture.Delete(recursive: true);
    }
}
