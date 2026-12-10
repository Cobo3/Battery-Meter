using BatteryMeter.Batteries;
using BatteryMeter.Bluetooth;

namespace BatteryMeter.Tests.Bluetooth;

public class BluetoothBatterySourceTests
{
    // DevNodeStatus values read from real paired devices, with and without DN_DEVICE_DISCONNECTED.
    const uint Connected = 0x0180600A;
    const uint Disconnected = 0x0380600A;

    static readonly Guid headset = Guid.Parse("39DD1F75-C575-56D2-A4B9-2B91ACFA6A79");
    static readonly Guid mouse = Guid.Parse("770CE3F9-B40A-5650-81B5-7B52033D6772");

    // A classic headset: the device node has no battery, its Hands-Free AG node (class System) has it.
    static BluetoothNode HeadsetDevice(uint status = Connected) =>
        new(@"BTHENUM\DEV_00023CA23C4A\A&1D440A10&0&BLUETOOTHDEVICE_00023CA23C4A", "Isolate", headset, status, null);
    static BluetoothNode HeadsetHandsFree(byte? battery = 70, uint status = Connected) =>
        new(@"BTHENUM\{0000111E-0000-1000-8000-00805F9B34FB}_VID&000210D6_PID&B009\A&1D440A10&0&00023CA23C4A_C00000000", "Isolate Hands-Free AG", headset, status, battery);

    // A Bluetooth LE mouse: the battery is on the device node itself.
    static BluetoothNode MouseDevice(byte? battery = 40, uint status = Connected) =>
        new(@"BTHLE\DEV_AC8EBD577056\A&68EC0A8&0&AC8EBD577056", "Mouse", mouse, status, battery);
    static BluetoothNode MouseService() =>
        new(@"BTHLEDEVICE\{0000180F-0000-1000-8000-00805F9B34FB}_DEV_VID&02045E_PID&0B22_REV&0523_AC8EBD577056\9&3993B66F&2&0012", "Generic Attribute Service", mouse, Connected, null);

    [Test]
    public void Batteries_LeDevice_ReadsItsOwnBattery()
    {
        var batteries = BluetoothBatterySource.Batteries([MouseDevice(), MouseService()]);

        Assert.That(batteries.Select(b => (b.Name, b.Battery.Percent)), Is.EqualTo(new[] { ("Mouse", 40) }));
    }

    [Test]
    public void Batteries_ClassicHeadset_ReadsTheBatteryOfAnotherNodeInItsContainer()
    {
        var batteries = BluetoothBatterySource.Batteries([HeadsetHandsFree(), HeadsetDevice()]);

        Assert.That(batteries.Select(b => (b.Name, b.Battery.Percent)), Is.EqualTo(new[] { ("Isolate", 70) }));
    }

    [Test]
    public void Batteries_DeviceDisconnected_IsLeftOut()
    {
        var batteries = BluetoothBatterySource.Batteries([HeadsetDevice(Disconnected), HeadsetHandsFree(), MouseDevice(status: Disconnected)]);

        Assert.That(batteries, Is.Empty);
    }

    [Test]
    public void Batteries_NoNodeWithABattery_IsLeftOut()
    {
        var batteries = BluetoothBatterySource.Batteries([HeadsetDevice(), HeadsetHandsFree(battery: null)]);

        Assert.That(batteries, Is.Empty);
    }

    [Test]
    public void Batteries_BatteryOnlyOnADisconnectedNode_IsLeftOut()
    {
        // The level a node kept from before it disconnected is stale.
        var batteries = BluetoothBatterySource.Batteries([HeadsetDevice(), HeadsetHandsFree(status: Disconnected)]);

        Assert.That(batteries, Is.Empty);
    }

    [Test]
    public void Batteries_ContainerWithoutABluetoothDeviceNode_IsLeftOut()
    {
        var batteries = BluetoothBatterySource.Batteries([HeadsetHandsFree()]);

        Assert.That(batteries, Is.Empty);
    }

    [Test]
    public void Batteries_SeveralDevices_IdsTellThemApart()
    {
        var batteries = BluetoothBatterySource.Batteries([HeadsetDevice(), HeadsetHandsFree(), MouseDevice()]);

        Assert.That(batteries.Select(b => b.Id).Distinct().Count(), Is.EqualTo(2));
    }
}
