using System.Diagnostics;

namespace BatteryMeter.Updates;

/// <summary>
/// Updates the single-file exe in place: Windows won't overwrite a running exe but will rename it, so the
/// new one is downloaded next to it, the running one is renamed to .old and the new one takes its name.
/// Start with Windows keeps pointing at the same path.
/// </summary>
internal sealed class ExeUpdateInstaller(string exePath) : IUpdateInstaller
{
    public static ExeUpdateInstaller ForThisExecutable() => new(Environment.ProcessPath!);

    public string AssetName => "BatteryMeter.exe";

#if DEBUG
    public bool CanInstall => false; // It would replace the build output.
#else
    public bool CanInstall => true;
#endif

    public string DownloadPath => exePath + ".new";
    string Backup => exePath + ".old";

    public void Install(string downloadedFile)
    {
        InstallSwap.Replace(exePath, downloadedFile, Backup);
        try
        {
            Process.Start(exePath, Relaunch.Arguments(Environment.ProcessId))?.Dispose();
        }
        catch
        {
            InstallSwap.Replace(exePath, Backup, downloadedFile); // The old one back in place.
            throw;
        }
    }

    public void CleanUp()
    {
        InstallSwap.TryDelete(Backup);
        InstallSwap.TryDelete(DownloadPath); // A download that failed.
    }
}
