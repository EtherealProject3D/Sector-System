using System.Reflection;

namespace SectorSystem.Services;

internal sealed class BuildInformation
{
    private static readonly Assembly Assembly = typeof(BuildInformation).Assembly;
    private static readonly Dictionary<string, string?> Metadata = Assembly
        .GetCustomAttributes<AssemblyMetadataAttribute>()
        .ToDictionary(attribute => attribute.Key, attribute => attribute.Value, StringComparer.Ordinal);

    public static BuildInformation Current { get; } = new();

    public string Product { get; } = Assembly.GetCustomAttribute<AssemblyProductAttribute>()!.Product;
    public string Publisher { get; } = Assembly.GetCustomAttribute<AssemblyCompanyAttribute>()!.Company;
    public string Identity { get; } = Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion;
    public string Version { get; } = Read("ApplicationVersion");
    public string Commit { get; } = Read("BuildCommit");
    public string State { get; } = Read("BuildState");
    public string Architecture { get; } = Read("Architecture");
    public string Tagline { get; } = Read("Tagline");

    public string Channel => (State, Version.Split('-', 2).ElementAtOrDefault(1)?.Split('.')[0]) switch
    {
        ("clean", null) => "Release",
        ("clean", "preview") => "Preview",
        ("clean", "rc") => "Release candidate",
        _ => "Development"
    };

    public string[] Details =>
    [
        $"Version: {Version}", $"Git commit: {Commit}", $"Channel: {Channel}",
        $"Architecture: {Architecture}", $"Publisher: {Publisher}",
        $"Source: {State}", $"Build identity: {Identity}"
    ];

    public string ClipboardText => string.Join(Environment.NewLine, [Product, Tagline, .. Details]);

    private static string Read(string key) => Metadata[key] ?? throw new InvalidOperationException($"Missing build metadata: {key}.");
}
