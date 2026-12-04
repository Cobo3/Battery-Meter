using BatteryMeter.Batteries;
using BatteryMeter.Mac.Bluetooth;

namespace BatteryMeter.Mac.Tests.Bluetooth;

public class AccessoryPowerSourcesTests
{
    // Shaped like IOPSGetPowerSourceDescription for a Bluetooth LE mouse on macOS 27.
    static Dictionary<string, object> Mouse(long current = 79) => new()
    {
        ["Type"] = "Accessory Source",
        ["Name"] = "TK-MS317 5.0",
        ["Accessory Category"] = "Mouse",
        ["Current Capacity"] = current,
        ["Max Capacity"] = 100L,
        ["Power Source State"] = "Battery Power",
        ["Transport Type"] = "Bluetooth LE",
    };

    [Test]
    public void Levels_ByName()
    {
        var levels = AccessoryPowerSources.Levels([Mouse()]);

        Assert.That(levels, Is.EqualTo(new Dictionary<string, BatteryReading> { ["TK-MS317 5.0"] = new(79, ChargeState.Discharging) }));
    }

    [Test]
    public void Levels_PercentOfMaxCapacity()
    {
        var mouse = Mouse(current: 30);
        mouse["Max Capacity"] = 60L;

        Assert.That(AccessoryPowerSources.Levels([mouse])["TK-MS317 5.0"].Percent, Is.EqualTo(50));
    }

    [Test]
    public void Levels_ChargingAndCharged()
    {
        var charging = Mouse();
        charging["Is Charging"] = true;
        charging["Power Source State"] = "AC Power";
        var charged = Mouse();
        charged["Name"] = "Charged";
        charged["Is Charged"] = true;
        charged["Power Source State"] = "AC Power";

        var levels = AccessoryPowerSources.Levels([charging, charged]);

        Assert.That((levels["TK-MS317 5.0"].Charge, levels["Charged"].Charge), Is.EqualTo((ChargeState.Charging, ChargeState.Full)));
    }

    [Test]
    public void Levels_SeveralPartsOfOneName_TakesTheLowest()
    {
        var levels = AccessoryPowerSources.Levels([Mouse(70), Mouse(64), Mouse(90)]);

        Assert.That(levels["TK-MS317 5.0"].Percent, Is.EqualTo(64));
    }

    [Test]
    public void Levels_SkipsOtherSourcesAndIncompleteOnes()
    {
        var internalBattery = Mouse();
        internalBattery["Type"] = "InternalBattery";
        var noMax = Mouse();
        noMax.Remove("Max Capacity");
        var zeroMax = Mouse();
        zeroMax["Max Capacity"] = 0L;

        Assert.That(AccessoryPowerSources.Levels([internalBattery, noMax, zeroMax]), Is.Empty);
    }

    [Test, Explicit, Category("Hardware")]
    public void Read_ThisMac()
    {
        var levels = AccessoryPowerSources.Read();
        TestContext.Out.WriteLine($"{levels.Count} accessories");
        foreach (var (name, reading) in levels)
            TestContext.Out.WriteLine($"{name}: {reading}");
    }
}
