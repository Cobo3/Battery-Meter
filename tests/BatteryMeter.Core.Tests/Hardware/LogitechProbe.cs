using BatteryMeter.Batteries;
using BatteryMeter.Logitech;

namespace BatteryMeter.Tests.Hardware;

/// <summary>
/// Reads the real Logitech devices plugged into this machine and prints what was found.
/// Explicit: results depend on the hardware, so they only mean something to someone looking at them.
/// Run with <c>dotnet test --filter Category=Hardware</c>.
/// </summary>
[Explicit, Category("Hardware")]
public class LogitechProbe
{
    [Test]
    public async Task Logitech()
    {
        foreach (var hidppInterface in HidSharpTransport.FindInterfaces())
            TestContext.Out.WriteLine($"HID++ interface {hidppInterface.ProductName} [{hidppInterface.Key}] short={hidppInterface.ShortCollection is not null} long={hidppInterface.LongCollection is not null} opens={hidppInterface.Collections.Count}");

        Print(await new LogitechBatterySource().ReadAsync(CancellationToken.None));
    }

    internal static void Print(IReadOnlyList<DeviceBattery> devices)
    {
        foreach (var device in devices)
            TestContext.Out.WriteLine($"{device.Kind,-9} {device.Name}: {device.Battery} [{device.Id}]");
        if (devices.Count == 0)
            TestContext.Out.WriteLine("No devices.");
    }
}
