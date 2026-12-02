using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BatteryMeter.Settings;

/// <summary>Settings as a JSON file, by default in %AppData%\Battery Meter.</summary>
internal sealed class SettingsStore(string path)
{
    static readonly JsonSerializerOptions options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public static SettingsStore ForCurrentUser() => new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Battery Meter", "settings.json"));

    /// <returns>Defaults when the file is missing or unreadable: settings are not worth failing to start for.</returns>
    public AppSettings Load()
    {
        try
        {
            return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path), options) ?? new AppSettings();
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException)
        {
            return new AppSettings();
        }
    }

    public void Save(AppSettings settings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, JsonSerializer.Serialize(settings, options));
    }
}
