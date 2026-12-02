using BatteryMeter.Settings;
using Microsoft.Win32;

namespace BatteryMeter.Tray;

/// <summary>Starting with Windows, through a value in the current user's Run key.</summary>
internal sealed class AutoStart(string runKeyPath, string executablePath)
{
    public const string WindowsRunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string ValueName = "Battery Meter";

    public static AutoStart ForThisExecutable() => new(WindowsRunKey, Environment.ProcessPath!);

    public bool IsEnabled
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(runKeyPath);
            return key?.GetValue(ValueName) is string;
        }
        set
        {
            using var key = Registry.CurrentUser.CreateSubKey(runKeyPath);
            if (value)
                key.SetValue(ValueName, $"\"{executablePath}\"");
            else
                key.DeleteValue(ValueName, throwOnMissingValue: false);
        }
    }

    /// <summary>
    /// On the first run, turns starting with Windows on. On later runs, if it is on, points it at this
    /// executable, in case it was moved since.
    /// </summary>
    /// <returns>The settings, recording that the first-run default was applied.</returns>
    public AppSettings ApplyAtStartup(AppSettings settings)
    {
        if (!settings.AutoStartDefaultApplied || IsEnabled)
            IsEnabled = true;
        return settings with { AutoStartDefaultApplied = true };
    }
}
