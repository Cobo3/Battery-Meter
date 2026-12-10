using BatteryMeter.Batteries;

namespace BatteryMeter.Sony;

/// <summary>
/// The battery in a DualSense's input reports, laid out as Linux's hid-playstation.c reads them.
/// </summary>
/// <remarks>
/// Over USB every report 0x01 carries it. Over Bluetooth the controller starts with a short report 0x01
/// without it, and sends the full report 0x31 only once something (Steam, a game) has switched it over.
/// Battery Meter never switches it: games reading the short report through DirectInput would lose the pad.
/// </remarks>
internal static class DualSenseReport
{
    const byte UsbReportId = 0x01;
    const int UsbReportLength = 64;
    const byte BluetoothFullReportId = 0x31;

    // The common part of the report starts after the report id over USB, and after the id and a
    // sequence byte over Bluetooth; its status byte is 52 bytes in.
    const int StatusOffset = 52;

    /// <param name="maxInputReportLength">
    /// The device's longest input report: 64 over USB, 78 over Bluetooth. Windows pads every report to
    /// it, so it is what tells a USB report 0x01 from a Bluetooth short one.
    /// </param>
    /// <returns>Null when the report carries no battery, or the controller reports a battery error.</returns>
    public static BatteryReading? Battery(ReadOnlySpan<byte> report, int maxInputReportLength)
    {
        int? common = report switch
        {
            [UsbReportId, ..] when maxInputReportLength == UsbReportLength => 1,
            [BluetoothFullReportId, ..] => 2,
            _ => null,
        };
        if (common is not { } start || report.Length <= start + StatusOffset)
            return null;

        var status = report[start + StatusOffset];
        var level = Math.Min((status & 0x0F) * 10 + 5, 100); // Steps of 10%: 0 is 0-9%, 10 is 100%.
        return (status >> 4) switch
        {
            0x0 => new BatteryReading(level, ChargeState.Discharging, BatteryAccuracy.Coarse),
            0x1 => new BatteryReading(level, ChargeState.Charging, BatteryAccuracy.Coarse),
            0x2 => new BatteryReading(100, ChargeState.Full, BatteryAccuracy.Coarse),
            _ => null, // Voltage, temperature or charging errors.
        };
    }
}
