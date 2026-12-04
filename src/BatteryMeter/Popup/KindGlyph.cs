using System.Globalization;
using System.Windows.Data;
using BatteryMeter.Batteries;

namespace BatteryMeter.Popup;

/// <summary>A device's icon in the popup, as a Segoe MDL2 Assets glyph.</summary>
internal sealed class KindGlyph : IValueConverter
{
    public static string For(DeviceKind kind) => kind switch
    {
        DeviceKind.Keyboard => "\uE765",
        DeviceKind.Mouse => "\uE962",
        DeviceKind.Headset => "\uE7F6",
        DeviceKind.Gamepad => "\uE7FC",
        _ => "\uE772",
    };

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => For((DeviceKind)value);

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
}
