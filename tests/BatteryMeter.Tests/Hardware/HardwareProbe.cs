using BatteryMeter.Batteries;
using BatteryMeter.Bluetooth;

namespace BatteryMeter.Tests.Hardware;

/// <summary>
/// Reads the real Bluetooth devices Windows knows and prints what was found. Logitech's probe is in
/// BatteryMeter.Core.Tests. Explicit: results depend on the hardware, so they only mean something to
/// someone looking at them. Run with <c>dotnet test --filter Category=Hardware</c>.
/// </summary>
[Explicit, Category("Hardware")]
public class HardwareProbe
{
    [Test]
    public async Task Bluetooth() => Print(await new BluetoothBatterySource().ReadAsync(CancellationToken.None));

    static void Print(IReadOnlyList<DeviceBattery> devices)
    {
        foreach (var device in devices)
            TestContext.Out.WriteLine($"{device.Kind,-9} {device.Name}: {device.Battery} [{device.Id}]");
        if (devices.Count == 0)
            TestContext.Out.WriteLine("No devices.");
    }
}
