namespace BatteryMeter.Batteries;

/// <summary>What the tray icon shows: the battery that needs attention first.</summary>
internal static class BatterySummary
{
    /// <summary>Windows truncates tray tooltips longer than this.</summary>
    public const int MaxTooltipLength = 127;

    const int LowPercent = 15;

    /// <returns>
    /// The lowest battery among devices running on it, since one that is charging is already taken
    /// care of; the lowest overall if all are charging. Null when there are no devices.
    /// </returns>
    public static DeviceBattery? MostUrgent(IReadOnlyList<DeviceBattery> devices)
    {
        var onBattery = devices.Where(device => device.Battery.Charge is not (ChargeState.Charging or ChargeState.Full)).ToList();
        return (onBattery.Count > 0 ? onBattery : devices).MinBy(device => device.Battery.Percent);
    }

    /// <summary>Needs charging soon: worth showing in red.</summary>
    public static bool IsLow(BatteryReading battery) =>
        battery.Percent <= LowPercent && battery.Charge is not (ChargeState.Charging or ChargeState.Full);

    public static string PercentText(BatteryReading battery) =>
        battery.IsApproximate ? $"~{battery.Percent}%" : $"{battery.Percent}%";

    public static string? ChargeText(ChargeState charge) => charge switch
    {
        ChargeState.Charging => "Charging",
        ChargeState.Full => "Fully charged",
        _ => null,
    };

    public static string Tooltip(IReadOnlyList<DeviceBattery> devices)
    {
        if (devices.Count == 0)
            return "Battery Meter: no devices found";

        var lines = devices.Select(device => $"{device.Name} {PercentText(device.Battery)}" + (device.Battery.Charge == ChargeState.Charging ? " (charging)" : ""));
        var tooltip = string.Join("\n", lines);
        return tooltip.Length <= MaxTooltipLength ? tooltip : tooltip[..(MaxTooltipLength - 1)] + "…";
    }
}
