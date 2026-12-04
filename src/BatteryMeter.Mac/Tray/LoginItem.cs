using System.Reflection;
using System.Security;
using BatteryMeter.Mac.Settings;

namespace BatteryMeter.Mac.Tray;

/// <summary>
/// Opening at login, through a launchd agent in ~/Library/LaunchAgents: works whether or not the app runs
/// from a bundle, which SMAppService requires. macOS lists it in System Settings &gt; General &gt; Login Items.
/// </summary>
internal sealed class LoginItem(string plistPath, string label, string executablePath)
{
    public static LoginItem ForThisApp()
    {
        var label = typeof(LoginItem).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(attribute => attribute.Key == "BundleIdentifier").Value!;
        var plistPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library", "LaunchAgents", $"{label}.plist");
        return new(plistPath, label, Environment.ProcessPath!);
    }

    public bool IsEnabled
    {
        get => File.Exists(plistPath);
        set
        {
            if (value)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(plistPath)!);
                File.WriteAllText(plistPath, Plist());
            }
            else if (File.Exists(plistPath)) // File.Delete throws when the folder is missing too.
                File.Delete(plistPath);
        }
    }

    /// <summary>
    /// Run once at load (login), never kept alive: quitting from the menu must stay quit. Interactive, so
    /// macOS doesn't throttle it like a background job.
    /// </summary>
    string Plist() => $"""
        <?xml version="1.0" encoding="UTF-8"?>
        <!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
        <plist version="1.0">
        <dict>
            <key>Label</key>
            <string>{SecurityElement.Escape(label)}</string>
            <key>ProgramArguments</key>
            <array>
                <string>{SecurityElement.Escape(executablePath)}</string>
            </array>
            <key>RunAtLoad</key>
            <true/>
            <key>ProcessType</key>
            <string>Interactive</string>
        </dict>
        </plist>

        """;

    /// <summary>
    /// On the first run, turns opening at login on. On later runs, if it is on, points it at this
    /// executable, in case the app was moved since.
    /// </summary>
    /// <returns>The settings, recording that the first-run default was applied.</returns>
    public MacSettings ApplyAtStartup(MacSettings settings)
    {
        if (!settings.AutoStartDefaultApplied || IsEnabled)
            IsEnabled = true;
        return settings with { AutoStartDefaultApplied = true };
    }
}
