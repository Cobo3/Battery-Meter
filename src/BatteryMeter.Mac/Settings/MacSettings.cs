using BatteryMeter.Mac.Shortcuts;
using BatteryMeter.Settings;

namespace BatteryMeter.Mac.Settings;

internal sealed record MacSettings
{
    /// <summary>Opens the popup from anywhere. None until the user sets one.</summary>
    public MacShortcut? Shortcut { get; init; }

    /// <summary>
    /// Open at Login gets turned on once, the first time the app runs. After that the user's
    /// choice in the menu stands, even if they turned it off.
    /// </summary>
    public bool AutoStartDefaultApplied { get; init; }
}

/// <summary>The Mac app's settings, by default in ~/Library/Application Support/Battery Meter.</summary>
internal sealed class MacSettingsStore(string path) : JsonFileStore<MacSettings>(path)
{
    public static MacSettingsStore ForCurrentUser() => new(System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library", "Application Support", "Battery Meter", "settings.json"));
}
