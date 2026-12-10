#if DEBUG
namespace BatteryMeter.Batteries;

/// <summary>
/// Made-up devices, to look at the UI without the hardware: set <c>BATTERY_METER_DEMO=1</c> and run either app.
/// One of each row state: plain, low, charging, fully charged, charging with no level yet; the gamepad answers the
/// first read only, so it then shows as not connected. Debug builds only.
/// </summary>
internal sealed class DemoBatterySource : IBatterySource
{
    int reads;

    public static bool IsRequested => Environment.GetEnvironmentVariable("BATTERY_METER_DEMO") == "1";

    public Task<IReadOnlyList<DeviceBattery>> ReadAsync(CancellationToken cancellation)
    {
        List<DeviceBattery> devices =
        [
            new("demo:keyboard", "MX Keys S", DeviceKind.Keyboard, new BatteryReading(50, ChargeState.Discharging)),
            new("demo:mouse", "MX Master 4", DeviceKind.Mouse, new BatteryReading(90, ChargeState.Charging)),
            new("demo:mouse2", "MX Anywhere 3S", DeviceKind.Mouse, new BatteryReading(12, ChargeState.Discharging)),
            new("demo:headset", "G733 Gaming Headset", DeviceKind.Headset, new BatteryReading(37, ChargeState.Charging, BatteryAccuracy.Voltage)),
            new("demo:earbuds", "Poly VSurround 80", DeviceKind.Unknown, new BatteryReading(100, ChargeState.Full)),
        ];
        if (reads++ == 0)
            devices.Add(new("demo:gamepad", "DualSense Wireless Controller", DeviceKind.Gamepad, new BatteryReading(55, ChargeState.Charging, BatteryAccuracy.Coarse)));
        return Task.FromResult<IReadOnlyList<DeviceBattery>>(devices);
    }
}
#endif
