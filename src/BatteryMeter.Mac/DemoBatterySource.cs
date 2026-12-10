#if DEBUG
using BatteryMeter.Batteries;

namespace BatteryMeter.Mac;

/// <summary>
/// Made-up devices, to look at the UI without the hardware: <c>BATTERY_METER_DEMO=1 dotnet run --project src/BatteryMeter.Mac</c>.
/// The gamepad answers the first read only, so it then shows as not connected. Debug builds only.
/// </summary>
internal sealed class DemoBatterySource : IBatterySource
{
    int reads;

    public static bool IsRequested => Environment.GetEnvironmentVariable("BATTERY_METER_DEMO") == "1";

    public Task<IReadOnlyList<DeviceBattery>> ReadAsync(CancellationToken cancellation)
    {
        List<DeviceBattery> devices =
        [
            new("demo:keyboard", "MX Keys S", DeviceKind.Keyboard, new BatteryReading(80, ChargeState.Discharging)),
            new("demo:mouse", "MX Master 4", DeviceKind.Mouse, new BatteryReading(12, ChargeState.Discharging)),
            new("demo:headset", "G733", DeviceKind.Headset, new BatteryReading(41, ChargeState.Charging, BatteryAccuracy.Voltage)),
        ];
        if (reads++ == 0)
            devices.Add(new("demo:gamepad", "DUALSHOCK 4", DeviceKind.Gamepad, new BatteryReading(55, ChargeState.Discharging)));
        return Task.FromResult<IReadOnlyList<DeviceBattery>>(devices);
    }
}
#endif
