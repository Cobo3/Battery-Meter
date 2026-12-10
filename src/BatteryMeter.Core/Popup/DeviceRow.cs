using BatteryMeter.Batteries;

namespace BatteryMeter.Popup;

/// <summary>What a row's bar is filled with. Each app picks the colours (see .claude/STYLE.md).</summary>
internal enum BarFill
{
    Level,
    /// <summary>Needs charging soon.</summary>
    Low,
    /// <summary>Charging or fully charged.</summary>
    Charging,
    /// <summary>Not connected: its level and charge are from when it was last seen.</summary>
    Disconnected,
}

/// <summary>One device as the popup shows it. Each app picks its own icon for <paramref name="Kind"/>.</summary>
/// <param name="Percent">The bar's fill: empty when there is no level.</param>
/// <param name="Glints">A glint runs along the filled part of the bar: the device is charging.</param>
/// <param name="StatusText">
/// When a disconnected device was last seen, or "Charging" when there is no level for the bar to show it.
/// Null when there is nothing to add.
/// </param>
/// <param name="IsConnected">False greys the row out: its numbers are from <paramref name="StatusText"/>'s time.</param>
internal sealed record DeviceRow(DeviceKind Kind, string Name, int Percent, string PercentText, BarFill Fill, bool Glints, string? StatusText, bool IsConnected)
{
    public static DeviceRow From(MonitoredDevice monitored, DateTimeOffset now)
    {
        var (device, lastSeen, isConnected) = monitored;
        var battery = device.Battery;
        var charging = isConnected && battery.Charge == ChargeState.Charging;
        var fill = !isConnected ? BarFill.Disconnected
            : battery.Charge is ChargeState.Charging or ChargeState.Full ? BarFill.Charging
            : BatterySummary.IsLow(battery) ? BarFill.Low
            : BarFill.Level;

        return new DeviceRow(
            device.Kind,
            device.Name,
            battery.Percent ?? 0,
            BatterySummary.PercentText(battery),
            fill,
            charging && battery.Percent > 0,
            !isConnected ? BatterySummary.LastSeenText(lastSeen, now)
                : charging && battery.Percent == null ? "Charging"
                : null,
            isConnected);
    }
}
