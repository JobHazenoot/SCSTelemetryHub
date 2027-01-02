using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace SCSTelemetryHub.Tray;

internal sealed record AvailableUpdate(Version Version, Uri Download);

internal static class ReleaseUpdates
{
    private const string Repository = "JobHazenoot/SCSTelemetryHub";
    public const string RepositoryPage = $"https://github.com/{Repository}";
    public const string ReleasesPage = RepositoryPage + "/releases";
    private static readonly HttpClient Client = new()
    {
        Timeout = TimeSpan.FromSeconds(8),
        DefaultRequestHeaders =
        {
            { "User-Agent", "SCSTelemetryHub" },
            { "Accept", "application/vnd.github+json" }
        }
    };

    public static Version InstalledVersion { get; } = typeof(ReleaseUpdates).Assembly.GetName().Version!;

    public static async Task<AvailableUpdate?> CheckAsync(Version installed, HttpClient? client = null)
    {
        using var response = await (client ?? Client).GetAsync(
            $"https://api.github.com/repos/{Repository}/releases/latest");
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();

        var release = await response.Content.ReadFromJsonAsync<Release>();
        if (release?.Tag is not { } tag || release.Draft || release.Prerelease ||
            !tag.StartsWith('v') || !Version.TryParse(tag[1..], out var version) ||
            version.Build < 0 || version.Revision >= 0 || tag != $"v{version}" ||
            new Version(version.Major, version.Minor, version.Build, 0) <= installed)
            return null;

        var installer = $"SCSTelemetryHub-Setup-{version}-win-x64.exe";
        if (release.Assets?.Any(asset => asset.Name == installer && asset.State == "uploaded") != true)
            return null;

        return new(version, new Uri($"https://github.com/{Repository}/releases/download/{tag}/{installer}"));
    }

    private sealed record Release(
        [property: JsonPropertyName("tag_name")] string? Tag,
        bool Draft,
        bool Prerelease,
        Asset[]? Assets);

    private sealed record Asset(string Name, string State);
}
