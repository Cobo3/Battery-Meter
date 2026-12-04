namespace BatteryMeter.Updates;

/// <summary>What differs between the Windows exe and the Mac app bundle when updating.</summary>
internal interface IUpdateInstaller
{
    /// <summary>The release file for this platform, like BatteryMeter.exe.</summary>
    string AssetName { get; }

    /// <summary>False for Debug builds and runs outside an installed app: they would overwrite the build output.</summary>
    bool CanInstall { get; }

    /// <summary>Where to download the asset to.</summary>
    string DownloadPath { get; }

    /// <summary>
    /// Puts the downloaded asset in place of this app and starts it with <see cref="Relaunch.Arguments"/>;
    /// the caller quits right after. Puts things back as they were and throws if it can't.
    /// </summary>
    void Install(string downloadedFile);

    /// <summary>At startup, removes what an update left behind (the previous version). Never throws.</summary>
    void CleanUp();
}
