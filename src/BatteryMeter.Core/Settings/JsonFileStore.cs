using System.Text.Json;
using System.Text.Json.Serialization;

namespace BatteryMeter.Settings;

/// <summary>Settings of type <typeparamref name="T"/> kept as a JSON file at <paramref name="path"/>.</summary>
internal class JsonFileStore<T>(string path) where T : new()
{
    static readonly JsonSerializerOptions options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public string Path => path;

    /// <returns>Defaults when the file is missing or unreadable: settings are not worth failing to start for.</returns>
    public T Load()
    {
        try
        {
            return JsonSerializer.Deserialize<T>(File.ReadAllText(path), options) ?? new T();
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException)
        {
            return new T();
        }
    }

    public void Save(T settings)
    {
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
        File.WriteAllText(path, JsonSerializer.Serialize(settings, options));
    }
}
