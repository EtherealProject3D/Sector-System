using System.Globalization;
using System.IO.Compression;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace SectorSystem.Services;

internal sealed record ReleaseAsset(string Version, string Tag, Uri Url, string Sha256, long Size);
internal sealed record UpdateCheck(string Message, ReleaseAsset? Asset = null);
internal readonly record struct UpdateDownloadProgress(string Version, long Received, long Total, bool Verifying = false);

internal sealed partial class UpdateFeed
{
    private const string Repository = "EtherealProject3D/Sector-System";
    private const string ReleaseApi = "https://api.github.com/repos/" + Repository;
    private const long MaxPackage = 512L * 1024 * 1024;
    private const long MaxPayload = 2L * 1024 * 1024 * 1024;
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(25);
    private static readonly HttpClient DefaultClient = new(new HttpClientHandler { AllowAutoRedirect = false })
    {
        Timeout = RequestTimeout,
        DefaultRequestHeaders = { UserAgent = { System.Net.Http.Headers.ProductInfoHeaderValue.Parse("SectorSystem-UpdateManager/1") } }
    };
    private readonly HttpClient http;
    private readonly TimeSpan downloadIdleTimeout;

    public UpdateFeed(HttpClient? client = null, TimeSpan? downloadIdleTimeout = null)
    {
        http = client ?? DefaultClient;
        this.downloadIdleTimeout = downloadIdleTimeout ?? TimeSpan.FromSeconds(90);
    }

    public async Task<UpdateCheck> CheckAsync(string current, bool installed, CancellationToken token,
        bool includePrereleases = false)
    {
        if (!TryVersion(current, out var running))
            throw new IOException("The running application version could not be compared.");
        if (includePrereleases)
            return await CheckPrereleasesAsync(running, installed, token);
        using var release = await ReadApiAsync(ReleaseApi + "/releases/latest", token);
        if (release is null) return new("GitHub has no published stable release.");
        var value = release.RootElement;
        string tag = ReadString(value, "tag_name");
        string version = tag.StartsWith('v') ? tag[1..] : "";
        if (!TryVersion(version, out var available) || available.Channel != 3 ||
            value.TryGetProperty("draft", out var draft) && draft.GetBoolean() ||
            value.TryGetProperty("prerelease", out var prerelease) && prerelease.GetBoolean())
            return new("GitHub did not return a stable Sector System release.");
        if (available.CompareTo(running) <= 0) return new($"No newer stable release. GitHub has {version}.");
        var asset = ReadAsset(value, version, tag, installed);
        return asset is null
            ? new($"Sector System {version} is published without a verified {(installed ? "installer" : "portable ZIP")}.")
            : new($"Sector System {version} is ready to download.", asset);
    }

    private async Task<UpdateCheck> CheckPrereleasesAsync((Version Number, int Channel, int Build) running,
        bool installed, CancellationToken token)
    {
        using var releases = await ReadApiAsync(ReleaseApi + "/releases?per_page=30", token);
        if (releases is null || releases.RootElement.ValueKind != JsonValueKind.Array)
            return new("GitHub has no published test releases.");

        ReleaseAsset? best = null;
        var highest = running;
        foreach (var release in releases.RootElement.EnumerateArray())
        {
            string tag = ReadString(release, "tag_name");
            if (!tag.StartsWith('v') || !TryVersion(tag[1..], out var version) ||
                version.CompareTo(highest) <= 0 ||
                !release.TryGetProperty("draft", out var draft) || draft.ValueKind != JsonValueKind.False ||
                !release.TryGetProperty("prerelease", out var prerelease) ||
                prerelease.ValueKind != (version.Channel == 3 ? JsonValueKind.False : JsonValueKind.True))
                continue;
            var asset = ReadAsset(release, tag[1..], tag, installed);
            if (asset is null) continue;
            best = asset;
            highest = version;
        }
        return best is null ? new("No newer verified release for this package type.") :
            new($"Sector System {best.Version} is ready to download.", best);
    }

    public async Task<ReleaseAsset?> FindVersionAsync(string version, bool installed, CancellationToken token)
    {
        if (!TryVersion(version, out _)) return null;
        string tag = "v" + version;
        using var document = await ReadApiAsync(ReleaseApi + "/releases/tags/" + tag, token);
        return document is not null && ReadString(document.RootElement, "tag_name") == tag
            ? ReadAsset(document.RootElement, version, tag, installed) : null;
    }

    public async Task<string> ResolveCommitAsync(ReleaseAsset asset, CancellationToken token)
    {
        using var document = await ReadApiAsync(ReleaseApi + "/commits/" + asset.Tag, token);
        string sha = document is null ? "" : ReadString(document.RootElement, "sha");
        if (!CommitPattern().IsMatch(sha)) throw new IOException("GitHub did not identify the release commit.");
        return sha;
    }

    public async Task<string> DownloadAsync(ReleaseAsset asset, string destination, CancellationToken token,
        Action<UpdateDownloadProgress>? report = null)
    {
        if (asset.Size is <= 0 or > MaxPackage || !HashPattern().IsMatch(asset.Sha256))
            throw new IOException("GitHub returned invalid download metadata.");
        report?.Invoke(new(asset.Version, 0, asset.Size));
        var url = asset.Url;
        for (int hop = 0; hop < 5; hop++)
        {
            if (!IsDownloadHost(url)) throw new IOException("GitHub redirected the download to an unexpected host.");
            using var response = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, token);
            if ((int)response.StatusCode is >= 300 and < 400 && response.Headers.Location is { } location)
            {
                url = new Uri(url, location);
                continue;
            }
            response.EnsureSuccessStatusCode();
            if (response.Content.Headers.ContentLength is { } length && length != asset.Size)
                throw new IOException("The download size does not match the GitHub release.");
            string partial = destination + ".partial";
            try
            {
                await using (var output = new FileStream(partial, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                await using (var input = await response.Content.ReadAsStreamAsync(token))
                {
                    var bytes = new byte[131072];
                    long total = 0;
                    long lastReport = Environment.TickCount64;
                    using var idle = CancellationTokenSource.CreateLinkedTokenSource(token);
                    while (true)
                    {
                        idle.CancelAfter(downloadIdleTimeout);
                        int count;
                        try { count = await input.ReadAsync(bytes, idle.Token); }
                        catch (OperationCanceledException) when (!token.IsCancellationRequested && idle.IsCancellationRequested)
                        {
                            throw new IOException("The download stalled because GitHub stopped sending data. Try again.");
                        }
                        finally { idle.CancelAfter(Timeout.InfiniteTimeSpan); }

                        if (count == 0) break;
                        total += count;
                        if (total > asset.Size) throw new IOException("The download exceeded its published size.");
                        await output.WriteAsync(bytes.AsMemory(0, count), token);
                        long now = Environment.TickCount64;
                        if (report is not null && now - lastReport >= 100 && total < asset.Size)
                        {
                            report(new(asset.Version, total, asset.Size));
                            lastReport = now;
                        }
                    }
                    if (total != asset.Size) throw new IOException("The update download is incomplete.");
                }
                report?.Invoke(new(asset.Version, asset.Size, asset.Size, Verifying: true));
                if (!await Task.Run(() => UpdateTransaction.Matches(partial, asset.Sha256), token))
                    throw new IOException("The download did not match GitHub's SHA-256 digest.");
                token.ThrowIfCancellationRequested();
                File.Move(partial, destination);
                return destination;
            }
            finally { File.Delete(partial); }
        }
        throw new IOException("GitHub did not complete the download redirect.");
    }

    public static UpdateBuild ExtractPortable(string archive, string directory, string expectedIdentity)
    {
        using var zip = ZipFile.OpenRead(archive);
        if (zip.Entries.Count is <= 0 or > 10000 || zip.Entries.Sum(entry => entry.Length) > MaxPayload)
            throw new IOException("The portable update is too large.");
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in zip.Entries)
        {
            if (!names.Add(entry.FullName) || !ValidPortablePath(entry.FullName))
                throw new IOException("The portable update contains an invalid or duplicate path.");
            string path = Path.Combine(directory, entry.FullName.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            entry.ExtractToFile(path);
        }
        string[] required =
        [
            "SectorSystem.exe", "SectorSystem.dll", "SectorSystem.pri", "MainWindow.xbf",
            "Microsoft.WindowsAppRuntime.dll", "Microsoft.UI.Xaml.dll", "hostfxr.dll", "coreclr.dll"
        ];
        if (required.Any(name => !File.Exists(Path.Combine(directory, name))))
            throw new IOException("The portable update is missing required application files.");
        string exe = Path.Combine(directory, UpdateTransaction.ApplicationExe);
        if (UpdateTransaction.FileIdentity(exe) != expectedIdentity)
            throw new IOException("The portable application does not match the release tag.");
        return new(expectedIdentity.Split('+', 2)[0], expectedIdentity, exe, UpdateTransaction.Hash(exe));
    }

    private async Task<JsonDocument?> ReadApiAsync(string url, CancellationToken token)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(RequestTimeout);
        var requestToken = timeout.Token;
        using var response = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, requestToken);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        await response.Content.LoadIntoBufferAsync(2 * 1024 * 1024, requestToken);
        await using var stream = await response.Content.ReadAsStreamAsync(requestToken);
        return await JsonDocument.ParseAsync(stream, cancellationToken: requestToken);
    }

    private static ReleaseAsset? ReadAsset(JsonElement release, string version, string tag, bool installed)
    {
        string name = $"SectorSystem-v{version}-win-x64.{(installed ? "msi" : "zip")}";
        string expected = $"https://github.com/{Repository}/releases/download/{tag}/{name}";
        if (!release.TryGetProperty("assets", out var assets) || assets.ValueKind != JsonValueKind.Array) return null;
        foreach (var asset in assets.EnumerateArray())
        {
            if (ReadString(asset, "name") != name || ReadString(asset, "state") != "uploaded" ||
                ReadString(asset, "browser_download_url") != expected) continue;
            string digest = ReadString(asset, "digest");
            if (!digest.StartsWith("sha256:", StringComparison.Ordinal) || !HashPattern().IsMatch(digest[7..]) ||
                !asset.TryGetProperty("size", out var length) || !length.TryGetInt64(out long size) ||
                size is <= 0 or > MaxPackage)
                continue;
            return new(version, tag, new Uri(expected), digest[7..], size);
        }
        return null;
    }

    private static bool IsDownloadHost(Uri url) => url.Scheme == Uri.UriSchemeHttps && url.IsDefaultPort &&
        url.UserInfo.Length == 0 && url.Host is "github.com" or "release-assets.githubusercontent.com" or
            "objects.githubusercontent.com" or "github-releases.githubusercontent.com";

    private static string ReadString(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString()! : "";

    private static bool ValidPortablePath(string name)
    {
        if (name.Length == 0 || name.Length > 220 || name.Any(ch => ch < 32 || "\\:*?\"<>|".Contains(ch)))
            return false;
        foreach (var segment in name.Split('/'))
        {
            if (segment is "" or "." or ".." || segment.EndsWith('.') || segment.EndsWith(' ') ||
                DevicePattern().IsMatch(segment.Split('.')[0])) return false;
        }
        return true;
    }

    private static bool TryVersion(string version, out (Version Number, int Channel, int Build) result)
    {
        result = default;
        var match = VersionPattern().Match(version);
        if (!match.Success || !Version.TryParse(match.Groups["number"].Value, out var number)) return false;
        var stamp = match.Groups["build"];
        int build = stamp.Success ? int.Parse(stamp.Value, CultureInfo.InvariantCulture) : 0;
        result = (number, match.Groups["channel"].Value switch
        {
            "dev" => 0, "preview" => 1, "rc" => 2, _ => 3
        }, build);
        return true;
    }

    [GeneratedRegex(@"^(?<number>(0|[1-9][0-9]{0,4})\.(0|[1-9][0-9]{0,4})\.(0|[1-9][0-9]{0,4}))(-(?'channel'dev|preview|rc)\.(?<build>[1-9][0-9]{0,4}))?\z")]
    private static partial Regex VersionPattern();
    [GeneratedRegex(@"\A[0-9a-fA-F]{64}\z")]
    private static partial Regex HashPattern();
    [GeneratedRegex(@"\A[0-9a-f]{40}\z")]
    private static partial Regex CommitPattern();
    [GeneratedRegex(@"\A(CON|PRN|AUX|NUL|CONIN\$|CONOUT\$|COM[0-9¹²³]|LPT[0-9¹²³])\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DevicePattern();
}
