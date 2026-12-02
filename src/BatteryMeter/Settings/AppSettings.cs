using BatteryMeter.Shortcuts;

namespace BatteryMeter.Settings;

internal sealed record AppSettings
{
    /// <summary>Opens the popup from anywhere. None until the user sets one.</summary>
    public Shortcut? Shortcut { get; init; }

    /// <summary>
    /// Start with Windows gets turned on once, the first time the app runs. After that the user's
    /// choice in the menu stands, even if they turned it off.
    /// </summary>
    public bool AutoStartDefaultApplied { get; init; }
}
