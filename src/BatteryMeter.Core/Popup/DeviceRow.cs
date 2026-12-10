using BatteryMeter.Batteries;

namespace BatteryMeter.Popup;

/// <summary>One device as the popup shows it. Each app picks its own icon for <paramref name="Kind"/>.</summary>
/// <param name="StatusText">Charging state, or when a disconnected device was last seen. Null when there is nothing to add.</param>
/// <param name="Percent">The bar's fill: empty when there is no level.</param>
/// <param name="IsConnected">False greys the row out: its numbers are from <paramref name="StatusText"/>'s time.</param>
internal sealed record DeviceRow(DeviceKind Kind, string Name, int Percent, string PercentText, string? StatusText, bool IsLow, bool IsConnected)
{
    public static DeviceRow From(MonitoredDevice monitored, DateTimeOffset now)
    {
        var (device, lastSeen, isConnected) = monitored;
        return new DeviceRow(
            device.Kind,
            device.Name,
            device.Battery.Percent ?? 0,
            BatterySummary.PercentText(device.Battery),
            isConnected ? BatterySummary.ChargeText(device.Battery.Charge) : BatterySummary.LastSeenText(lastSeen, now),
            BatterySummary.IsLow(device.Battery),
            isConnected);
    }
}
