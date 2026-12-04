using System.Diagnostics;
using System.Runtime.InteropServices;
using BatteryMeter.Updates;

namespace BatteryMeter.Mac.Updates;

/// <summary>
/// Updates the app bundle in place: the release's zip is unpacked next to it (same volume, so the swap is
/// two renames), the running bundle is moved aside and the new one takes its name. Open at Login keeps
/// pointing at the same path. Downloads made by the app itself aren't quarantined, so Gatekeeper lets the
/// new (ad-hoc signed) bundle start.
/// </summary>
/// <param name="bundlePath">"/Applications/Battery Meter.app", or null when not running from a bundle (dotnet run).</param>
internal sealed class BundleUpdateInstaller(string? bundlePath) : IUpdateInstaller
{
    public static BundleUpdateInstaller ForThisApp() => new(FindBundle(AppContext.BaseDirectory));

    /// <summary>The .app folder that holds <paramref name="directory"/>, if any.</summary>
    internal static string? FindBundle(string directory)
    {
        for (var folder = new DirectoryInfo(directory); folder is not null; folder = folder.Parent)
            if (folder.Name.EndsWith(".app", StringComparison.OrdinalIgnoreCase))
                return folder.FullName;
        return null;
    }

    /// <summary>Built by tools/make-mac-app.sh --zip.</summary>
    public string AssetName => RuntimeInformation.ProcessArchitecture == Architecture.Arm64 ? "BatteryMeter-mac-arm64.zip" : "BatteryMeter-mac-x64.zip";

#if DEBUG
    public bool CanInstall => false; // It would replace the build output.
#else
    public bool CanInstall => bundlePath is not null;
#endif

    public string DownloadPath => Path.Combine(Path.GetTempPath(), "Battery Meter update.zip");

    string Folder => Path.GetDirectoryName(bundlePath)!;
    string Staging => Path.Combine(Folder, ".Battery Meter update");
    string Backup => Path.Combine(Folder, ".Battery Meter previous.app");

    public void Install(string downloadedFile)
    {
        var bundle = bundlePath ?? throw new InvalidOperationException("Not running from an app bundle.");
        InstallSwap.Delete(Staging);
        Directory.CreateDirectory(Staging);
        Run("ditto", "-x", "-k", downloadedFile, Staging); // Keeps the bundle's symlinks and signature.
        File.Delete(downloadedFile);
        var newBundle = Directory.GetDirectories(Staging, "*.app").Single();

        InstallSwap.Replace(bundle, newBundle, Backup);
        try
        {
            Run(["open", "-n", bundle, "--args", .. Relaunch.Arguments(Environment.ProcessId)]);
        }
        catch
        {
            InstallSwap.Replace(bundle, Backup, newBundle); // The old one back in place.
            throw;
        }
    }

    public void CleanUp()
    {
        if (bundlePath is null)
            return;
        InstallSwap.TryDelete(Backup);
        InstallSwap.TryDelete(Staging);
    }

    static void Run(params string[] command)
    {
        var start = new ProcessStartInfo(command[0]) { RedirectStandardError = true };
        foreach (var argument in command[1..])
            start.ArgumentList.Add(argument);
        using var process = Process.Start(start)!;
        var errors = process.StandardError.ReadToEnd();
        process.WaitForExit();
        if (process.ExitCode != 0)
            throw new IOException($"{command[0]} failed ({process.ExitCode}): {errors}");
    }
}
