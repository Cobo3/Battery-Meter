namespace BatteryMeter.Updates;

/// <summary>What the footer's button does.</summary>
public enum UpdateFooterAction
{
    None,
    /// <summary><see cref="Updater.UpdateAsync"/>.</summary>
    Update,
    /// <summary><see cref="Updater.CheckAsync"/>.</summary>
    Check,
}

public enum UpdateFooterTone
{
    Plain,
    Good,
    Accent,
}

/// <summary>
/// The popup's last line, the same on both apps: the version running on the left, how updates stand on the
/// right, and a button when there is something to do.
/// </summary>
/// <param name="Progress">0 to 1 while updating, for a bar under the line; null for no bar.</param>
internal sealed record UpdateFooter(string Left, string Right, UpdateFooterTone Tone, UpdateFooterAction Action, string ActionText, double? Progress)
{
    public static UpdateFooter From(Updater updater)
    {
        var version = $"Version {updater.Current}";
        return updater.State switch
        {
            UpdateState.UpToDate => new(version, "✓ Up to date", UpdateFooterTone.Good, UpdateFooterAction.None, "", null),
            UpdateState.Available when updater.CanInstall => new(version, $"{updater.Available} is out", UpdateFooterTone.Accent, UpdateFooterAction.Update, "Update", null),
            UpdateState.Available => new(version, $"{updater.Available} is out", UpdateFooterTone.Accent, UpdateFooterAction.None, "", null),
            UpdateState.CheckFailed => new(version, "Couldn't check", UpdateFooterTone.Plain, UpdateFooterAction.Check, "Try again", null),
            UpdateState.Downloading => new($"Updating to {updater.Available}…", updater.DownloadProgress is { } share ? $"{(int)(share * 100)}%" : "",
                UpdateFooterTone.Plain, UpdateFooterAction.None, "", updater.DownloadProgress ?? 0),
            UpdateState.Installing => new($"Updating to {updater.Available}…", "", UpdateFooterTone.Plain, UpdateFooterAction.None, "", 1),
            UpdateState.UpdateFailed => new(version, "Update failed", UpdateFooterTone.Plain, UpdateFooterAction.Update, "Try again", null),
            _ => new(version, "Checking…", UpdateFooterTone.Plain, UpdateFooterAction.None, "", null),
        };
    }
}
