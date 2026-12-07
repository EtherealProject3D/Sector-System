using SectorSystem.Models;
using SectorSystem.Services;
using SectorSystem.ViewModels;
var root = Path.Combine(Path.GetTempPath(), "SectorSystem-check-" + Guid.NewGuid());
Directory.CreateDirectory(Path.Combine(root, "one"));
Directory.CreateDirectory(Path.Combine(root, "two"));
File.WriteAllText(Path.Combine(root, "one", "sample.txt"), "test");
var checks = 0;
try
{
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

    var dashboard = await FileSystemBrowser.ReadAsync(FileSystemBrowser.ThisPc, CancellationToken.None,
        [new() { Name = "My test folder", Mode = FolderLocationMode.Custom, CustomPath = root },
         new() { Name = "Hidden test folder", Visible = false, Mode = FolderLocationMode.Custom, CustomPath = root }]);
    Check(dashboard.Any(e => e.Name == "My test folder" && e.FullPath == root) && dashboard.All(e => e.Name != "Hidden test folder"),
        "This PC honors configured folder visibility, label and location");
    Check(dashboard.Any(e => e.IsDrive) && dashboard.Where(e => e.IsDrive).All(e => double.IsFinite(e.UsedPercent) && e.UsedPercent is >= 0 and <= 100),
        "This PC includes drives with bounded capacity values");
    await pane.NavigateAsync(FileSystemBrowser.ThisPc);
    Check(pane.DisplayName == "This PC" && !pane.CanGoUp, "virtual This PC has title and no filesystem parent");
    await pane.BackAsync();
    Check(pane.Location == a, "This PC participates in normal pane history");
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
