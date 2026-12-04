using System.Text.Json;

namespace BatteryMeter.Updates;

/// <param name="Sha256">Lower-case hex, from the digest GitHub computes on upload; null if it has none.</param>
internal sealed record ReleaseAsset(string Name, Uri Url, string? Sha256);

/// <summary>A GitHub release: its version (from a tag like v1.4.0) and its files.</summary>
internal sealed record GitHubRelease(Version Version, IReadOnlyList<ReleaseAsset> Assets)
{
    public const string LatestUrl = "https://api.github.com/repos/Cobo3/Battery-Meter/releases/latest";

    /// <summary>Reads the JSON of GitHub's "get a release" API.</summary>
    public static GitHubRelease Parse(string json)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        var tag = root.GetProperty("tag_name").GetString()!;
        var assets = root.GetProperty("assets").EnumerateArray().Select(asset => new ReleaseAsset(
            asset.GetProperty("name").GetString()!,
            new Uri(asset.GetProperty("browser_download_url").GetString()!),
            asset.TryGetProperty("digest", out var digest) && digest.GetString() is { } value && value.StartsWith("sha256:", StringComparison.Ordinal)
                ? value["sha256:".Length..].ToLowerInvariant()
                : null)).ToList();
        return new GitHubRelease(Versions.Normalize(Version.Parse(tag.TrimStart('v', 'V'))), assets);
    }
}

internal static class Versions
{
    /// <summary>Major.minor.patch, so 1.3.0 from a tag and 1.3.0.0 from an assembly compare equal.</summary>
    public static Version Normalize(Version version) => new(version.Major, version.Minor, Math.Max(version.Build, 0));
}
