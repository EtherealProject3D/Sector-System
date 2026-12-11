using System.Diagnostics;
using System.Text.Json;

namespace SectorSystem.Services;

internal sealed class SectorUpdateManager
{
    private readonly UpdateFeed feed = new();
    private readonly BuildInformation build = BuildInformation.Current;
    private readonly string executable = Environment.ProcessPath ?? Path.Combine(AppContext.BaseDirectory, UpdateTransaction.ApplicationExe);
    private readonly string store = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "SectorSystem", "Updates");

    private bool Installed => UpdateTransaction.SamePath(executable, UpdateTransaction.InstalledExecutable);
    public bool CanApply => build.State == "clean" && File.Exists(Helper);
    private string Helper => Path.Combine(AppContext.BaseDirectory, UpdateTransaction.HelperExe);
    public string Mode => Installed ? "Windows installer" : "Portable ZIP";
    public string? Result
    {
        get
        {
            try
            {
                string path = UpdateTransaction.ResultPath(store, Installed);
                return File.Exists(path) ? File.ReadAllText(path) : null;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return null; }
        }
    }

    public UpdateHistory? History => UpdateTransaction.LoadHistory(store, Installed, executable, build.Identity);

    public Task<UpdateCheck> CheckAsync(CancellationToken token, bool includePrereleases = false) =>
        feed.CheckAsync(build.Version, Installed, token, includePrereleases);

    public async Task<UpdatePlan> PrepareAsync(ReleaseAsset asset, CancellationToken cancellationToken,
        Action<UpdateDownloadProgress>? report = null)
    {
        if (!CanApply) throw new IOException("Install a clean Sector System package to apply updates here.");
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromMinutes(5));
        var token = timeout.Token;
        var folder = NewStagingDirectory();
        var current = new UpdateBuild(build.Version, build.Identity, executable, UpdateTransaction.Hash(executable));
        string commit = await feed.ResolveCommitAsync(asset, token);
        string identity = $"{asset.Version}+{commit}";
        var staged = Installed
            ? await PrepareInstalledAsync(asset, identity, folder, current, token, report)
            : (current, await PreparePortableAsync(asset, identity, folder, token, report));
        return Plan(staged.Item1, staged.Item2, rollback: false);
    }

    public UpdatePlan PrepareRollback()
    {
        if (!CanApply || History is not { } history) throw new IOException("No previous build is available for this copy.");
        UpdateTransaction.VerifyExecutable(history.Current);
        if (Installed)
        {
            UpdateTransaction.VerifyInstaller(history.Current);
            UpdateTransaction.VerifyInstaller(history.Previous);
        }
        else UpdateTransaction.VerifyExecutable(history.Previous);
        return Plan(history.Current, history.Previous, rollback: true);
    }

    public void Start(UpdatePlan plan)
    {
        string folder = NewStagingDirectory();
        string helper = Path.Combine(folder, UpdateTransaction.HelperExe);
        File.Copy(Helper, helper);
        string manifest = Path.Combine(folder, "UpdatePlan.json");
        File.WriteAllText(manifest, JsonSerializer.Serialize(plan, UpdateJson.Default.UpdatePlan));
        var start = new ProcessStartInfo(helper) { UseShellExecute = false, WorkingDirectory = folder };
        start.ArgumentList.Add(manifest);
        using var child = Process.Start(start) ?? throw new IOException("Could not start the update helper.");
    }

    private async Task<(UpdateBuild, UpdateBuild)> PrepareInstalledAsync(ReleaseAsset asset, string identity,
        string folder, UpdateBuild current, CancellationToken token, Action<UpdateDownloadProgress>? report)
    {
        string product = UpdateTransaction.InstalledProduct() ??
            throw new IOException("Sector System is missing its Windows Installer registration.");
        var cached = History?.Current;
        if (cached is not null && string.Equals(cached.ProductCode, product, StringComparison.OrdinalIgnoreCase))
        {
            try { UpdateTransaction.VerifyInstaller(cached); }
            catch (IOException) { cached = null; }
        }
        else cached = null;
        if (cached is null)
        {
            var previous = await feed.FindVersionAsync(build.Version, installed: true, token)
                ?? throw new IOException("GitHub does not have a verified installer for this build. Windows setup needs it for rollback.");
            if (await feed.ResolveCommitAsync(previous, token) != build.Commit)
                throw new IOException("GitHub's previous installer does not match the running build.");
            string previousPath = await feed.DownloadAsync(previous, Path.Combine(folder, "Previous.msi"), token, report);
            cached = current with { Package = previousPath, PackageSha256 = previous.Sha256, ProductCode = product };
            UpdateTransaction.VerifyInstaller(cached);
        }
        string nextPath = await feed.DownloadAsync(asset, Path.Combine(folder, "Update.msi"), token, report);
        var package = UpdateTransaction.ReadPackage(nextPath);
        var next = new UpdateBuild(asset.Version, identity, executable, "", nextPath, asset.Sha256, package.Code);
        UpdateTransaction.VerifyInstaller(next);
        return (cached, next);
    }

    private async Task<UpdateBuild> PreparePortableAsync(ReleaseAsset asset, string identity, string folder,
        CancellationToken token, Action<UpdateDownloadProgress>? report)
    {
        string archive = await feed.DownloadAsync(asset, Path.Combine(folder, "Update.zip"), token, report);
        // Use a new sibling. The running portable folder may contain arbitrary user files.
        string parent = Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory))
            ?? throw new IOException("Move the portable copy into a folder before updating.");
        string suffix = Guid.NewGuid().ToString("N")[..8];
        string target = Path.Combine(parent, $"SectorSystem-v{asset.Version}-win-x64-{suffix}");
        Directory.CreateDirectory(target);
        try { return await Task.Run(() => UpdateFeed.ExtractPortable(archive, target, identity), token); }
        catch
        {
            // Only files created by this extraction can be present in the uniquely named directory.
            var staged = new DirectoryInfo(target);
            if (staged.Exists && staged.Parent is { } owner && UpdateTransaction.SamePath(owner.FullName, parent) &&
                (staged.Attributes & FileAttributes.ReparsePoint) == 0)
                staged.Delete(recursive: true);
            throw;
        }
        finally { File.Delete(archive); }
    }

    private UpdatePlan Plan(UpdateBuild from, UpdateBuild to, bool rollback)
    {
        using var parent = Process.GetCurrentProcess();
        return new(parent.Id, parent.StartTime.ToUniversalTime().Ticks, from, to, rollback, store);
    }

    private string NewStagingDirectory() =>
        Directory.CreateDirectory(Path.Combine(store, Guid.NewGuid().ToString("N"))).FullName;
}
