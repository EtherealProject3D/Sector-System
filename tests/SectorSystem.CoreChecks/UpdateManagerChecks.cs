using System.Diagnostics;
using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;
using SectorSystem.Services;

internal static class UpdateManagerChecks
{
    private const string Tag = "v0.6.4";
    private const string Download = "https://github.com/EtherealProject3D/Sector-System/releases/download/v0.6.4/";
    private static readonly byte[] Payload = [1, 2, 3, 4];
    private static readonly string Digest = Convert.ToHexString(SHA256.HashData(Payload));

    public static async Task VerifyFeedAsync(string root, Action<bool, string> check)
    {
        var handler = new FeedHandler();
        using var client = new HttpClient(handler);
        var feed = new UpdateFeed(client);
        var portable = await feed.CheckAsync("0.6.4-dev.2", false, default);
        var installed = await feed.CheckAsync("0.6.4-dev.2", true, default);
        check(portable.Asset?.Url.AbsolutePath.EndsWith(".zip", StringComparison.Ordinal) == true &&
            installed.Asset?.Url.AbsolutePath.EndsWith(".msi", StringComparison.Ordinal) == true,
            "GitHub update check selects the correct verified format");
        var tester = await feed.CheckAsync("0.6.5-dev.3", true, default, includePrereleases: true);
        check(tester.Asset?.Version == "0.6.5-dev.10" && tester.Asset.Url.AbsolutePath.EndsWith(".msi", StringComparison.Ordinal),
            "opt-in test channel selects the newest eligible verified prerelease");
        check((await feed.CheckAsync("0.6.5-dev.3", true, default)).Asset is null,
            "normal checks ignore test prereleases");
        check((await feed.CheckAsync("0.6.5-dev.1", false, default)).Asset is null,
            "GitHub update check does not downgrade a newer build");
        check(await feed.ResolveCommitAsync(portable.Asset!, default) == new string('9', 40),
            "update resolves the release tag to an exact Git commit");

        string target = Path.Combine(root, "update-test.zip");
        var progress = new List<UpdateDownloadProgress>();
        await feed.DownloadAsync(portable.Asset!, target, default, progress.Add);
        check(File.ReadAllBytes(target).SequenceEqual(Payload), "update accepts a GitHub CDN redirect and verifies bytes");
        check(progress is [var first, .., var last] &&
            first == new UpdateDownloadProgress(portable.Asset!.Version, 0, Payload.Length) &&
            last == new UpdateDownloadProgress(portable.Asset.Version, Payload.Length, Payload.Length, Verifying: true),
            "download reports its byte total and the transition to verification");

        handler.Corrupt = true;
        await RejectAsync(() => feed.DownloadAsync(portable.Asset!, target + ".bad", default));
        check(!File.Exists(target + ".bad") && !File.Exists(target + ".bad.partial"),
            "update rejects corrupt bytes and removes the partial download");
        handler.Offsite = true;
        await RejectAsync(() => feed.DownloadAsync(portable.Asset!, target + ".offsite", default));
        check(!File.Exists(target + ".offsite"), "update rejects a redirect outside GitHub");

        await VerifySlowDownloadsAsync(root, portable.Asset!, check);

        var poisoned = Path.Combine(root, "update-poisoned.zip");
        using (var zip = ZipFile.Open(poisoned, ZipArchiveMode.Create))
            zip.CreateEntry("../escaped.txt");
        bool blocked = false;
        try { UpdateFeed.ExtractPortable(poisoned, Path.Combine(root, "reject-portable"), "invalid"); }
        catch (IOException) { blocked = true; }
        check(blocked && !File.Exists(Path.Combine(root, "escaped.txt")), "portable updates reject paths outside staging");
    }

    private static async Task VerifySlowDownloadsAsync(string root, ReleaseAsset asset, Action<bool, string> check)
    {
        var handler = new FeedHandler { Stream = new TimedDownloadStream(TimeSpan.FromMilliseconds(125)) };
        using var client = new HttpClient(handler);
        var feed = new UpdateFeed(client, downloadIdleTimeout: TimeSpan.FromMilliseconds(450));
        string target = Path.Combine(root, "slow-update.zip");
        var progress = new List<UpdateDownloadProgress>();
        var elapsed = Stopwatch.StartNew();
        await feed.DownloadAsync(asset, target, default, progress.Add);
        check(elapsed.ElapsedMilliseconds >= 450 && File.ReadAllBytes(target).SequenceEqual(Payload) &&
            progress.Any(value => value.Received > 0 && value.Received < value.Total),
            "a slow download completes and reports progress after exceeding one inactivity interval");

        handler.Stream = new TimedDownloadStream(Timeout.InfiniteTimeSpan);
        string stalled = Path.Combine(root, "stalled-update.zip");
        bool reportedStall = false;
        try { await feed.DownloadAsync(asset, stalled, default); }
        catch (IOException error) { reportedStall = error.Message.Contains("stalled", StringComparison.Ordinal); }
        check(reportedStall && !File.Exists(stalled) && !File.Exists(stalled + ".partial"),
            "an inactive download reports a stall and removes the partial archive");

        var canceledStream = new TimedDownloadStream(Timeout.InfiniteTimeSpan);
        handler.Stream = canceledStream;
        using var cancel = new CancellationTokenSource();
        var cancelableFeed = new UpdateFeed(client, downloadIdleTimeout: TimeSpan.FromSeconds(5));
        string canceled = Path.Combine(root, "canceled-update.zip");
        var operation = cancelableFeed.DownloadAsync(asset, canceled, cancel.Token);
        await canceledStream.ReadStarted.Task.WaitAsync(TimeSpan.FromSeconds(2));
        cancel.Cancel();
        bool honoredCancellation = false;
        try { await operation; }
        catch (OperationCanceledException) when (cancel.IsCancellationRequested) { honoredCancellation = true; }
        check(honoredCancellation && !File.Exists(canceled) && !File.Exists(canceled + ".partial"),
            "an explicit cancellation remains distinct from inactivity");
    }

    private sealed class TimedDownloadStream(TimeSpan delay) : MemoryStream(Payload)
    {
        public TaskCompletionSource ReadStarted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            ReadStarted.TrySetResult();
            if (Position == Length) return 0;
            await Task.Delay(delay, cancellationToken);
            return await base.ReadAsync(buffer[..1], cancellationToken);
        }
    }

    public static void RunInstalled(string[] args)
    {
        if (args is not [var operation, var exe, var previousPackage, var currentPackage,
            var previousIdentity, var currentIdentity, var family, var store])
            throw new ArgumentException("Supply the installed test fixture and packages.");
        Directory.CreateDirectory(store);
        bool rollback = operation == "rollback";
        var from = FixturePackage(exe, rollback ? currentPackage : previousPackage, rollback ? currentIdentity : previousIdentity, true);
        var to = FixturePackage(exe, rollback ? previousPackage : currentPackage, rollback ? previousIdentity : currentIdentity, false);
        var plan = new UpdatePlan(0, 0, from, to, rollback, store, VerifyWindow: false);
        UpdateTransaction.Run(plan, family, exe);
        var history = UpdateTransaction.LoadHistory(store, true, exe, to.Identity);
        if (history?.Previous.Identity != from.Identity || history.Current.Sha256 != UpdateTransaction.Hash(exe))
            throw new InvalidOperationException("The updater did not store the verified installed rollback point.");
        Console.WriteLine($"Installed Update Manager {(rollback ? "rollback" : "upgrade")} passed.");
    }

    public static void RunPortable(string[] args)
    {
        if (args is not [var previous, var archive, var identity, var helper, var store])
            throw new ArgumentException("Supply the portable test fixtures.");
        Directory.CreateDirectory(store);
        string destination = Path.Combine(store, "Next");
        Directory.CreateDirectory(destination);
        string exe = Path.Combine(previous, UpdateTransaction.ApplicationExe);
        var before = UpdateTransaction.FileIdentity(exe);
        var from = new UpdateBuild(before.Split('+', 2)[0], before, exe, UpdateTransaction.Hash(exe));
        var to = UpdateFeed.ExtractPortable(archive, destination, identity);
        string marker = Path.Combine(previous, "keep-this.txt");
        File.WriteAllText(marker, "keep this");
        string settings = Path.Combine(store, "settings.json");
        File.WriteAllText(settings, """{"Density":2,"RememberWindow":false}""");
        string originalSettings = UpdateTransaction.Hash(settings);
        RunHelper(helper, new UpdatePlan(0, 0, from, to, false, store, VerifyWindow: false));
        var updated = UpdateTransaction.LoadHistory(store, false, to.Executable, to.Identity);
        if (updated?.Previous != from) throw new InvalidOperationException("Portable rollback point is missing.");
        RunHelper(helper, new UpdatePlan(0, 0, to, from, true, store, VerifyWindow: false));
        var restored = UpdateTransaction.LoadHistory(store, false, from.Executable, from.Identity);
        if (restored?.Previous != to || File.ReadAllText(marker) != "keep this" || !UpdateTransaction.Matches(settings, originalSettings))
            throw new InvalidOperationException("Portable rollback did not preserve its settings or previous files.");
        UpdateTransaction.VerifyExecutable(from);
        UpdateTransaction.VerifyExecutable(to);
        Console.WriteLine("Detached portable Update Manager update and rollback passed.");
    }

    private static void RunHelper(string helper, UpdatePlan plan)
    {
        string manifest = Path.Combine(plan.Store, "plan.json");
        File.WriteAllText(manifest, JsonSerializer.Serialize(plan, UpdateJson.Default.UpdatePlan));
        var process = new ProcessStartInfo(helper) { UseShellExecute = false };
        process.ArgumentList.Add(manifest);
        using var child = Process.Start(process) ?? throw new InvalidOperationException("Could not start the updater fixture.");
        if (!child.WaitForExit(45000) || child.ExitCode != 0)
            throw new InvalidOperationException($"The portable helper failed. See {UpdateTransaction.ResultPath(plan.Store, false)}.");
    }

    private static UpdateBuild FixturePackage(string exe, string msi, string identity, bool installed)
    {
        var package = UpdateTransaction.ReadPackage(msi);
        return new(identity.Split('+', 2)[0], identity, exe, installed ? UpdateTransaction.Hash(exe) : "",
            msi, UpdateTransaction.Hash(msi), package.Code);
    }

    private static async Task RejectAsync(Func<Task<string>> action)
    {
        try { await action(); }
        catch (IOException) { return; }
        throw new InvalidOperationException("Expected the update download to be rejected.");
    }

    private sealed class FeedHandler : HttpMessageHandler
    {
        public bool Corrupt { get; set; }
        public bool Offsite { get; set; }
        public Stream? Stream { get; set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            var uri = request.RequestUri!;
            if (uri.Host == "api.github.com")
            {
                if (uri.AbsolutePath.EndsWith("/releases", StringComparison.Ordinal))
                {
                    object TestRelease(string version, bool draft, bool verified)
                    {
                        string tag = "v" + version;
                        string name = $"SectorSystem-{tag}-win-x64.msi";
                        return new
                        {
                            tag_name = tag, draft, prerelease = true,
                            assets = new[] { new
                            {
                                name, state = "uploaded", size = Payload.Length,
                                digest = verified ? "sha256:" + Digest : "",
                                browser_download_url = $"https://github.com/EtherealProject3D/Sector-System/releases/download/{tag}/{name}"
                            } }
                        };
                    }
                    string list = JsonSerializer.Serialize(new[]
                    {
                        TestRelease("0.6.5-dev.11", true, true),
                        TestRelease("0.6.5-dev.9", false, true),
                        TestRelease("0.6.5-dev.12", false, false),
                        TestRelease("0.6.5-dev.10", false, true)
                    });
                    return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(list) });
                }
                string body = uri.AbsolutePath.Contains("/commits/", StringComparison.Ordinal) ?
                    JsonSerializer.Serialize(new { sha = new string('9', 40) }) :
                    JsonSerializer.Serialize(new
                    {
                        tag_name = Tag, draft = false, prerelease = false,
                        assets = new[] { "zip", "msi" }.Select(extension =>
                        {
                            string name = $"SectorSystem-{Tag}-win-x64.{extension}";
                            return new { name, state = "uploaded", browser_download_url = Download + name,
                                digest = "sha256:" + Digest, size = Payload.Length };
                        }).ToArray()
                    });
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body) });
            }
            if (uri.Host == "github.com")
            {
                var redirect = new HttpResponseMessage(HttpStatusCode.Redirect);
                redirect.Headers.Location = new Uri(Offsite ? "https://example.org/asset" : "https://release-assets.githubusercontent.com/asset");
                return Task.FromResult(redirect);
            }
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = Stream is { } stream ? new StreamContent(stream) :
                    new ByteArrayContent(Corrupt ? new byte[Payload.Length] : Payload)
            });
        }
    }
}
