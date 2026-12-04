using BatteryMeter.Batteries;

namespace BatteryMeter.Mac.Popup;

internal static class KindSymbol
{
    public static string For(DeviceKind kind) => kind switch
    {
        DeviceKind.Keyboard => "⌨️",
        DeviceKind.Mouse => "🖱️",
        DeviceKind.Headset => "🎧",
        DeviceKind.Gamepad => "🎮",
        _ => "🔋",
    };
}
