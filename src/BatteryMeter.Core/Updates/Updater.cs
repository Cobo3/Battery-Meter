using System.Reflection;
using System.Security.Cryptography;

namespace BatteryMeter.Updates;

public enum UpdateState
{
    NotChecked,
    Checking,
    UpToDate,
    Downloading,
    Installing,
    /// <summary>A newer version is out, but this build doesn't install updates (<see cref="IUpdateInstaller.CanInstall"/>).</summary>
    NotInstalled,
    Failed,
}

/// <summary>
/// Looks for a newer GitHub release and, if there is one, downloads this platform's file, checks it against
/// the SHA-256 GitHub published, installs it and quits (the new version is already starting). Used from
/// the UI thread only.
/// </summary>
internal sealed class Updater(HttpClient http, Uri latestRelease, Version current, IUpdateInstaller installer, Action quit)
{
    /// <summary>First check after start: the network may not be up yet at login, and the app should start fast.</summary>
    public static readonly TimeSpan FirstCheckDelay = TimeSpan.FromMinutes(1);
    public static readonly TimeSpan CheckInterval = TimeSpan.FromHours(6);

    Task checking = Task.CompletedTask;

    public Version Current { get; } = Versions.Normalize(current);
    public UpdateState State { get; private set; }

    /// <summary>The newer version found, once there is one.</summary>
    public Version? Available { get; private set; }

    /// <summary>Raised on the thread that called <see cref="CheckAsync"/> whenever <see cref="State"/> changes.</summary>
    public event Action? Changed;

    public bool IsBusy => State is UpdateState.Checking or UpdateState.Downloading or UpdateState.Installing;

    /// <summary>The updater for this app, from GitHub (or BATTERY_METER_RELEASES_URL, to try an update against a local server).</summary>
    public static Updater ForThisApp(IUpdateInstaller installer, Action quit)
    {
        var version = Assembly.GetEntryAssembly()?.GetName().Version ?? new Version(0, 0, 0);
        var http = new HttpClient { Timeout = TimeSpan.FromMinutes(10) }; // The Windows exe is 80 MB.
        http.DefaultRequestHeaders.UserAgent.ParseAdd($"BatteryMeter/{Versions.Normalize(version)}"); // GitHub's API requires one.
        http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        var url = Environment.GetEnvironmentVariable("BATTERY_METER_RELEASES_URL") is { Length: > 0 } custom ? custom : GitHubRelease.LatestUrl;
        return new Updater(http, new Uri(url), version, installer, quit);
    }

    /// <summary>Joins the check in progress instead of starting another one. Never throws: a failure shows in <see cref="State"/>.</summary>
    public Task CheckAsync() => IsBusy ? checking : checking = CheckCoreAsync();

    async Task CheckCoreAsync()
    {
        Set(UpdateState.Checking);
        try
        {
            var release = GitHubRelease.Parse(await http.GetStringAsync(latestRelease));
            var asset = release.Assets.FirstOrDefault(asset => asset.Name == installer.AssetName);
            if (release.Version <= Current || asset is null) // A release without this platform's file has nothing to offer.
            {
                Set(UpdateState.UpToDate);
                return;
            }

            Available = release.Version;
            if (!installer.CanInstall)
            {
                Set(UpdateState.NotInstalled);
                return;
            }

            Set(UpdateState.Downloading);
            var file = installer.DownloadPath;
            await Task.Run(() => DownloadAsync(asset, file));

            Set(UpdateState.Installing);
            await Task.Run(() => installer.Install(file));
        }
        catch (Exception e)
        {
            System.Diagnostics.Trace.TraceWarning($"Update failed: {e}");
            Set(UpdateState.Failed);
            return;
        }
        quit();
    }

    /// <summary>Writes the asset to <paramref name="path"/>, or nothing if its SHA-256 isn't the one GitHub published.</summary>
    async Task DownloadAsync(ReleaseAsset asset, string path)
    {
        if (asset.Sha256 is null)
            throw new InvalidDataException($"{asset.Name} has no SHA-256 digest to check it against.");

        using var response = await http.GetAsync(asset.Url, HttpCompletionOption.ResponseHeadersRead);
        response.EnsureSuccessStatusCode();
        string sha256;
        await using (var source = await response.Content.ReadAsStreamAsync())
        await using (var target = File.Create(path))
        {
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            var buffer = new byte[81920];
            int read;
            while ((read = await source.ReadAsync(buffer)) > 0)
            {
                hash.AppendData(buffer, 0, read);
                await target.WriteAsync(buffer.AsMemory(0, read));
            }
            sha256 = Convert.ToHexStringLower(hash.GetHashAndReset());
        }

        if (sha256 != asset.Sha256)
        {
            File.Delete(path);
            throw new InvalidDataException($"{asset.Name} has SHA-256 {sha256}, not the published {asset.Sha256}.");
        }
    }

    void Set(UpdateState state)
    {
        State = state;
        Changed?.Invoke();
    }

    /// <summary>
    /// The menu item, always with the version running: "Check for updates (you have 1.3.0)",
    /// "Check for updates (1.3.0, up to date)", "Updating from 1.3.0 to 1.4.0…".
    /// </summary>
    /// <param name="titleCase">"Check for Updates", as macOS menus have it.</param>
    public string MenuText(bool titleCase)
    {
        var check = titleCase ? "Check for Updates" : "Check for updates";
        return State switch
        {
            UpdateState.Checking => (titleCase ? "Checking for Updates" : "Checking for updates") + $" (you have {Current})…",
            UpdateState.UpToDate => $"{check} ({Current}, up to date)",
            UpdateState.Downloading or UpdateState.Installing => $"Updating from {Current} to {Available}…",
            UpdateState.NotInstalled => $"{check} (you have {Current}; {Available} is out, but this build doesn't install it)",
            UpdateState.Failed => $"{check} (you have {Current}; the last check failed)",
            _ => $"{check} (you have {Current})",
        };
    }
}
