namespace BatteryMeter.Batteries;

public enum IconFill
{
    /// <summary>The taskbar's own text colour.</summary>
    Plain,
    /// <summary>The lowest device needs charging soon.</summary>
    Low,
    /// <summary>A connected device is charging.</summary>
    Charging,
}

/// <summary>How batteries read as words and in the tray icon.</summary>
internal static class BatterySummary
{
    /// <summary>Windows truncates tray tooltips longer than this.</summary>
    public const int MaxTooltipLength = 127;

    const int LowPercent = 15;

    /// <returns>
    /// The lowest battery, whether the device is charging or not connected right now.
    /// Null when no device has a level.
    /// </returns>
    public static MonitoredDevice? Lowest(IReadOnlyList<MonitoredDevice> devices) =>
        devices.MinBy(device => device.Device.Battery.Percent); // MinBy skips null keys

    /// <summary>
    /// How the tray icon fills its battery, drawn to the lowest level. Charging shows whichever device
    /// charges, unless the lowest one needs charging: that is the more urgent news.
    /// A disconnected device's last "charging" is stale and doesn't count.
    /// </summary>
    public static IconFill IconFill(IReadOnlyList<MonitoredDevice> devices) =>
        Lowest(devices) is { } lowest && IsLow(lowest.Device.Battery) ? Batteries.IconFill.Low
        : devices.Any(device => device.IsConnected && device.Device.Battery.Charge == ChargeState.Charging) ? Batteries.IconFill.Charging
        : Batteries.IconFill.Plain;

    /// <summary>Needs charging soon: worth showing in red.</summary>
    public static bool IsLow(BatteryReading battery) =>
        battery.Percent <= LowPercent && battery.Charge is not (ChargeState.Charging or ChargeState.Full);

    public static string PercentText(BatteryReading battery) =>
        battery.Percent == null ? "—"
        : battery.IsApproximate ? $"~{battery.Percent}%"
        : $"{battery.Percent}%";

    public static string? ChargeText(ChargeState charge) => charge switch
    {
        ChargeState.Charging => "Charging",
        ChargeState.Full => "Fully charged",
        _ => null,
    };

    public static string LastSeenText(DateTimeOffset lastSeen, DateTimeOffset now)
    {
        var ago = now - lastSeen;
        return ago.TotalMinutes < 1 ? "Last seen just now"
            : ago.TotalHours < 1 ? $"Last seen {(int)ago.TotalMinutes} min ago"
            : ago.TotalDays < 1 ? $"Last seen {(int)ago.TotalHours} h ago"
            : (int)ago.TotalDays == 1 ? "Last seen 1 day ago"
            : $"Last seen {(int)ago.TotalDays} days ago";
    }

    public static string Tooltip(IReadOnlyList<MonitoredDevice> devices)
    {
        if (devices.Count == 0)
            return "Battery Meter: no devices found";

        var tooltip = string.Join("\n", devices.Select(TooltipLine));
        return tooltip.Length <= MaxTooltipLength ? tooltip : tooltip[..(MaxTooltipLength - 1)] + "…";
    }

    static string TooltipLine(MonitoredDevice monitored)
    {
        var (device, _, isConnected) = monitored;
        var state = !isConnected ? " (not connected)"
            : device.Battery.Charge == ChargeState.Charging ? " (charging)"
            : "";
        return $"{device.Name} {PercentText(device.Battery)}{state}";
    }
}
