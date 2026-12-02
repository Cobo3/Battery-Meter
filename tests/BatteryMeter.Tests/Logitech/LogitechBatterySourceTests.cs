using BatteryMeter.Batteries;
using BatteryMeter.Logitech;

namespace BatteryMeter.Tests.Logitech;

public class LogitechBatterySourceTests
{
    const byte TypeKeyboard = 0;
    const byte TypeMouse = 3;
    const byte TypeHeadset = 8;

    static Task<IReadOnlyList<DeviceBattery>> Read(SimulatedHidpp transport, string productName = "USB Receiver")
    {
        var channel = new HidppChannel(transport, TimeSpan.FromMilliseconds(100));
        return LogitechBatterySource.ReadDevicesAsync(channel, "receiver", productName, CancellationToken.None);
    }

    [Test]
    public async Task Receiver_ReadsEveryPairedDevice()
    {
        var receiver = new SimulatedHidpp()
            .With(1, new SimulatedDevice().Named("MX Keys S", TypeKeyboard).WithBattery(HidppBatteryFeatures.UnifiedBattery, 65, 4, 1, 1))
            .With(3, new SimulatedDevice().Named("MX Master 4", TypeMouse).WithBattery(HidppBatteryFeatures.UnifiedBattery, 45, 4, 0, 0));

        var devices = await Read(receiver);

        Assert.That(devices, Is.EqualTo(new[]
        {
            new DeviceBattery("logitech:receiver:01", "MX Keys S", DeviceKind.Keyboard, new BatteryReading(65, ChargeState.Charging)),
            new DeviceBattery("logitech:receiver:03", "MX Master 4", DeviceKind.Mouse, new BatteryReading(45, ChargeState.Discharging)),
        }));
    }

    [Test]
    public async Task DirectDevice_IsReadAtItsOwnIndexOnly()
    {
        var dongle = new SimulatedHidpp()
            .With(HidppDevice.DirectIndex, new SimulatedDevice().Named("G733 Gaming Headset", TypeHeadset).WithBattery(HidppBatteryFeatures.AdcMeasurement, 0x0F, 0x00, 0x01));

        var devices = await Read(dongle);

        Assert.Multiple(() =>
        {
            Assert.That(devices.Select(device => (device.Id, device.Kind)), Is.EqualTo(new[] { ("logitech:receiver:FF", DeviceKind.Headset) }));
            Assert.That(dongle.Written.Select(request => request[1]), Is.All.EqualTo(HidppDevice.DirectIndex));
        });
    }

    [Test]
    public async Task DeviceWithoutName_IsNamedAfterTheUsbProduct()
    {
        var dongle = new SimulatedHidpp()
            .With(HidppDevice.DirectIndex, new SimulatedDevice().WithBattery(HidppBatteryFeatures.AdcMeasurement, 0x0F, 0x00, 0x01));

        var devices = await Read(dongle, productName: "G733 Gaming Headset");

        Assert.That(devices.Select(device => (device.Name, device.Kind)), Is.EqualTo(new[] { ("G733 Gaming Headset", DeviceKind.Unknown) }));
    }

    [Test]
    public async Task DeviceWithSeveralBatteryFeatures_ReportsThePercentageOne()
    {
        var receiver = new SimulatedHidpp()
            .With(1, new SimulatedDevice()
                .WithBattery(HidppBatteryFeatures.BatteryVoltage, 0x0F, 0x00, 0x00)
                .WithBattery(HidppBatteryFeatures.UnifiedBattery, 77, 4, 0, 0));

        var devices = await Read(receiver);

        Assert.That(devices.Single().Battery, Is.EqualTo(new BatteryReading(77, ChargeState.Discharging)));
    }

    [Test]
    public async Task DeviceWithoutBattery_IsLeftOut()
    {
        var receiver = new SimulatedHidpp().With(1, new SimulatedDevice().Named("Wired thing", TypeKeyboard));

        Assert.That(await Read(receiver), Is.Empty);
    }

    [Test]
    public async Task HeadsetSwitchedOff_IsLeftOut()
    {
        var dongle = new SimulatedHidpp()
            .With(HidppDevice.DirectIndex, new SimulatedDevice().WithBattery(HidppBatteryFeatures.AdcMeasurement, 0, 0, 0x00));

        Assert.That(await Read(dongle), Is.Empty);
    }

    [Test]
    public async Task AsleepDevice_IsLeftOutAndTheOthersStillRead()
    {
        var receiver = new SimulatedHidpp()
            .With(1, new SimulatedDevice { IsAsleep = true }.WithBattery(HidppBatteryFeatures.UnifiedBattery, 65, 4, 0, 0))
            .With(2, new SimulatedDevice().WithBattery(HidppBatteryFeatures.UnifiedBattery, 45, 4, 0, 0));

        var devices = await Read(receiver);

        Assert.That(devices.Select(device => device.Id), Is.EqualTo(new[] { "logitech:receiver:02" }));
    }
}
