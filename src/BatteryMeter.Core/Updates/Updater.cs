using System.Reflection;
using System.Security.Cryptography;

namespace BatteryMeter.Updates;

public enum UpdateState
{
    NotChecked,
    Checking,
    UpToDate,
    /// <summary>A newer version is out (<see cref="Updater.Available"/>), waiting for <see cref="Updater.UpdateAsync"/>.</summary>
    Available,
    CheckFailed,
    Downloading,
    Installing,
    /// <summary>The download or the install failed: the newer version is still <see cref="Updater.Available"/>.</summary>
    UpdateFailed,
}

/// <summary>
/// Looks for a newer GitHub release and, when asked to, downloads this platform's file, checks it against the
/// SHA-256 GitHub published, installs it and quits (the new version is already starting). Nothing installs
/// unless <see cref="UpdateAsync"/> is called. Used from the UI thread only.
/// </summary>
internal sealed class Updater(HttpClient http, Uri latestRelease, Version current, IUpdateInstaller installer, Action quit, TimeProvider time)
{
    /// <summary>
    /// How long a check's answer stands when the popup opens again: GitHub allows 60 unauthenticated requests an hour.
    /// </summary>
    public static readonly TimeSpan CheckLifetime = TimeSpan.FromMinutes(15);

    Task work = Task.CompletedTask;
    ReleaseAsset? asset;
    DateTimeOffset checkedAt;

    public Version Current { get; } = Versions.Normalize(current);
    public UpdateState State { get; private set; }

    /// <summary>The newer version found, once there is one.</summary>
    public Version? Available { get; private set; }

    /// <summary>False in builds that don't install updates (<see cref="IUpdateInstaller.CanInstall"/>): they only say what's out.</summary>
    public bool CanInstall => installer.CanInstall;

    /// <summary>While <see cref="UpdateState.Downloading"/>: the share downloaded, 0 to 1, or null when the size isn't known.</summary>
    public double? DownloadProgress { get; private set; }

    /// <summary>Raised on the thread that called <see cref="CheckAsync"/> or <see cref="UpdateAsync"/> whenever what it shows changes.</summary>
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
        return new Updater(http, new Uri(url), version, installer, quit, TimeProvider.System);
    }

    /// <summary>Looks for a newer version. Joins the check or update in progress instead. Never throws: a failure shows in <see cref="State"/>.</summary>
    public Task CheckAsync() => IsBusy ? work : work = CheckCoreAsync();

    /// <summary>Checks unless the last check found an answer less than <see cref="CheckLifetime"/> ago.</summary>
    public Task CheckIfStaleAsync() =>
        State is UpdateState.UpToDate or UpdateState.Available && time.GetUtcNow() - checkedAt < CheckLifetime ? work : CheckAsync();

    /// <summary>Downloads and installs <see cref="Available"/>, then quits. Does nothing unless the last check found one to install.</summary>
    public Task UpdateAsync() =>
        IsBusy ? work
        : asset is not null && CanInstall ? work = UpdateCoreAsync(asset)
        : Task.CompletedTask;

    /// <summary>
    /// With BATTERY_METER_UPDATE_NOW=1, checks and installs right away, as pressing Update would: for scripts that
    /// test the install (tools/test-windows-update.ps1), which can't press the button.
    /// </summary>
    public async Task UpdateNowIfAskedAsync()
    {
        if (Environment.GetEnvironmentVariable("BATTERY_METER_UPDATE_NOW") != "1")
            return;
        await CheckAsync();
        await UpdateAsync();
    }

    async Task CheckCoreAsync()
    {
        Set(UpdateState.Checking);
        try
        {
            var release = GitHubRelease.Parse(await http.GetStringAsync(latestRelease));
            var found = release.Assets.FirstOrDefault(asset => asset.Name == installer.AssetName);
            checkedAt = time.GetUtcNow();
            if (release.Version <= Current || found is null) // A release without this platform's file has nothing to offer.
            {
                (asset, Available) = (null, null);
                Set(UpdateState.UpToDate);
                return;
            }
            (asset, Available) = (found, release.Version);
            Set(UpdateState.Available);
        }
        catch (Exception e)
        {
            System.Diagnostics.Trace.TraceWarning($"Update check failed: {e}");
            Set(UpdateState.CheckFailed);
        }
    }

    async Task UpdateCoreAsync(ReleaseAsset asset)
    {
        try
        {
            DownloadProgress = 0;
            Set(UpdateState.Downloading);
            var file = installer.DownloadPath;
            await DownloadAsync(asset, file);

            Set(UpdateState.Installing);
            await Task.Run(() => installer.Install(file));
        }
        catch (Exception e)
        {
            System.Diagnostics.Trace.TraceWarning($"Update failed: {e}");
            Set(UpdateState.UpdateFailed);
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
        var length = response.Content.Headers.ContentLength;
        DownloadProgress = length > 0 ? 0 : null;
        string sha256;
        await using (var source = await response.Content.ReadAsStreamAsync())
        await using (var target = File.Create(path))
        {
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            var buffer = new byte[81920];
            long total = 0;
            int read;
            while ((read = await source.ReadAsync(buffer)) > 0)
            {
                hash.AppendData(buffer, 0, read);
                await target.WriteAsync(buffer.AsMemory(0, read));
                total += read;
                if (length > 0)
                    ReportProgress((double)total / length.Value);
            }
            sha256 = Convert.ToHexStringLower(hash.GetHashAndReset());
        }

        if (sha256 != asset.Sha256)
        {
            File.Delete(path);
            throw new InvalidDataException($"{asset.Name} has SHA-256 {sha256}, not the published {asset.Sha256}.");
        }
    }

    /// <summary>Whole percents only: 80 MB in 80 KB reads would otherwise redraw the popup a thousand times.</summary>
    void ReportProgress(double progress)
    {
        progress = Math.Min(progress, 1);
        if ((int)(progress * 100) == (int)((DownloadProgress ?? 0) * 100))
            return;
        DownloadProgress = progress;
        Changed?.Invoke();
    }

    void Set(UpdateState state)
    {
        State = state;
        Changed?.Invoke();
    }
}
