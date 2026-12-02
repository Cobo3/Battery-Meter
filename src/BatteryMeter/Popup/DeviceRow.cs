using BatteryMeter.Batteries;

namespace BatteryMeter.Popup;

/// <summary>One device as the popup shows it.</summary>
internal sealed record DeviceRow(string Glyph, string Name, int Percent, string PercentText, string? ChargeText, bool IsLow)
{
    public static DeviceRow From(DeviceBattery device) => new(
        GlyphFor(device.Kind),
        device.Name,
        device.Battery.Percent,
        BatterySummary.PercentText(device.Battery),
        BatterySummary.ChargeText(device.Battery.Charge),
        BatterySummary.IsLow(device.Battery));

    // Segoe MDL2 Assets
    static string GlyphFor(DeviceKind kind) => kind switch
    {
        DeviceKind.Keyboard => "",
        DeviceKind.Mouse => "",
        DeviceKind.Headset => "",
        DeviceKind.Gamepad => "",
        _ => "",
    };
}
