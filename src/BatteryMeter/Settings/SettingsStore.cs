namespace BatteryMeter.Settings;

/// <summary>The Windows app's settings, by default in %AppData%\Battery Meter.</summary>
internal sealed class SettingsStore(string path) : JsonFileStore<AppSettings>(path)
{
    public static SettingsStore ForCurrentUser() => new(System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Battery Meter", "settings.json"));
}
