using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using BatteryMeter.Batteries;

namespace BatteryMeter.Mac.Bluetooth;

/// <summary>
/// Bluetooth devices whose battery macOS itself tracks: the percentage shown in the Bluetooth menu and
/// System Settings. Covers Apple's keyboards, mice, trackpads and AirPods, and other devices with the
/// standard Battery Service. Read through system_profiler; it shows no level for some Bluetooth LE devices
/// (third-party mice) that macOS does track, so those come from the accessory power sources by name.
/// </summary>
internal sealed class SystemProfilerBatterySource : IBatterySource
{
    static readonly TimeSpan timeout = TimeSpan.FromSeconds(30);

    public async Task<IReadOnlyList<DeviceBattery>> ReadAsync(CancellationToken cancellation)
    {
        using var process = Process.Start(new ProcessStartInfo("/usr/sbin/system_profiler", ["SPBluetoothDataType", "-json", "-detailLevel", "basic"])
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        })!;

        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        timeoutSource.CancelAfter(timeout);
        try
        {
            var output = await process.StandardOutput.ReadToEndAsync(timeoutSource.Token);
            await process.WaitForExitAsync(timeoutSource.Token);
            return Parse(output, AccessoryPowerSources.Read());
        }
        catch (OperationCanceledException)
        {
            process.Kill();
            throw;
        }
    }

    /// <summary>
    /// The connected devices in system_profiler's JSON that report a battery. AirPods report each bud
    /// (and the case) apart; the lower bud is the one that runs out first, so that is the level shown.
    /// A device without a level there takes its level from <paramref name="accessoryLevels"/>, by name.
    /// </summary>
    internal static IReadOnlyList<DeviceBattery> Parse(string json, IReadOnlyDictionary<string, BatteryReading>? accessoryLevels = null)
    {
        using var document = JsonDocument.Parse(json);
        var batteries = new List<DeviceBattery>();
        if (!document.RootElement.TryGetProperty("SPBluetoothDataType", out var controllers))
            return batteries;

        foreach (var controller in controllers.EnumerateArray())
        {
            if (!controller.TryGetProperty("device_connected", out var connected))
                continue;

            // An array of one-property objects: { "<device name>": { properties } }.
            foreach (var entry in connected.EnumerateArray())
            foreach (var device in entry.EnumerateObject())
            {
                var battery = BatteryPercent(device.Value) is { } percent
                    ? new BatteryReading(percent, ChargeState.Unknown)
                    : accessoryLevels?.GetValueOrDefault(device.Name);
                if (battery is null)
                    continue;
                var id = device.Value.TryGetProperty("device_address", out var address) ? address.GetString() : device.Name;
                var kind = device.Value.TryGetProperty("device_minorType", out var minorType) ? KindFor(minorType.GetString()) : DeviceKind.Unknown;
                batteries.Add(new DeviceBattery($"bluetooth:{id}", device.Name, kind, battery));
            }
        }
        return batteries;
    }

    static int? BatteryPercent(JsonElement device)
    {
        int? lowest = null;
        foreach (var property in device.EnumerateObject())
        {
            // device_batteryLevelMain, ...Left, ...Right; older macOS: device_batteryLevel. Not ...Case.
            if (!property.Name.StartsWith("device_batteryLevel", StringComparison.Ordinal) || property.Name.EndsWith("Case", StringComparison.Ordinal))
                continue;
            if (property.Value.ValueKind == JsonValueKind.String
                && int.TryParse(property.Value.GetString()!.TrimEnd('%', ' '), NumberStyles.None, CultureInfo.InvariantCulture, out var percent))
                lowest = Math.Min(lowest ?? percent, percent);
        }
        return lowest;
    }

    static DeviceKind KindFor(string? minorType) => minorType switch
    {
        "Keyboard" => DeviceKind.Keyboard,
        "Mouse" or "Trackpad" => DeviceKind.Mouse,
        "Headphones" or "Headset" => DeviceKind.Headset,
        "Gamepad" => DeviceKind.Gamepad,
        _ => DeviceKind.Other,
    };
}
