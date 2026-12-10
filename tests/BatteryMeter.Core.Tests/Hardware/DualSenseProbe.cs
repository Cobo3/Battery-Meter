using BatteryMeter.Sony;
using HidSharp;

namespace BatteryMeter.Tests.Hardware;

/// <summary>
/// Reads the PlayStation controllers connected to this machine and prints what was found. A Bluetooth
/// DualSense shows only while Steam (or a game) has switched it to full reports.
/// Run with <c>dotnet test --filter Category=Hardware</c>.
/// </summary>
[Explicit, Category("Hardware")]
public class DualSenseProbe
{
    [Test]
    public async Task DualSense()
    {
        foreach (var device in DeviceList.Local.GetHidDevices(0x054C))
            TestContext.Out.WriteLine($"Sony HID {device.ProductID:X4} maxInput={device.GetMaxInputReportLength()} [{device.DevicePath}]");

        LogitechProbe.Print(await new DualSenseBatterySource().ReadAsync(CancellationToken.None));
    }
}
