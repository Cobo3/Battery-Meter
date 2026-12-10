using BatteryMeter.Batteries;
using BatteryMeter.Logitech;

namespace BatteryMeter.Tests.Logitech;

public class HidppBatteryFeaturesTests
{
    [TestCase(0, ChargeState.Discharging)]
    [TestCase(1, ChargeState.Charging)]
    [TestCase(2, ChargeState.Charging)]
    [TestCase(3, ChargeState.Full)]
    [TestCase(4, ChargeState.Unknown)]
    public void UnifiedBattery_WithPercentage_IsExact(int chargingStatus, ChargeState expected)
    {
        var reading = HidppBatteryFeatures.Decode(HidppBatteryFeatures.UnifiedBattery, [65, 4, (byte)chargingStatus, 0]);

        Assert.That(reading, Is.EqualTo(new BatteryReading(65, expected)));
    }

    [TestCase(8, 100)]
    [TestCase(4, 50)]
    [TestCase(2, 20)]
    [TestCase(1, 5)]
    public void UnifiedBattery_OnlyCoarseLevel_IsApproximate(int levelFlags, int expectedPercent)
    {
        var reading = HidppBatteryFeatures.Decode(HidppBatteryFeatures.UnifiedBattery, [0, (byte)levelFlags, 0, 0]);

        Assert.That(reading, Is.EqualTo(new BatteryReading(expectedPercent, ChargeState.Discharging, BatteryAccuracy.Coarse)));
    }

    [TestCase(0, ChargeState.Discharging)]
    [TestCase(1, ChargeState.Charging)]
    [TestCase(2, ChargeState.Charging)]
    [TestCase(3, ChargeState.Full)]
    [TestCase(4, ChargeState.Charging)]
    [TestCase(5, ChargeState.Unknown)]
    public void BatteryStatus_IsExact(int status, ChargeState expected)
    {
        var reading = HidppBatteryFeatures.Decode(HidppBatteryFeatures.BatteryStatus, [40, 30, (byte)status]);

        Assert.That(reading, Is.EqualTo(new BatteryReading(40, expected)));
    }

    [Test]
    public void BatteryStatus_ZeroLevel_MeansNoReading()
    {
        Assert.That(HidppBatteryFeatures.Decode(HidppBatteryFeatures.BatteryStatus, [0, 0, 0]), Is.Null);
    }

    [TestCase(0x00, ChargeState.Discharging)]
    [TestCase(0x80, ChargeState.Charging)]
    [TestCase(0x81, ChargeState.Full)]
    [TestCase(0x82, ChargeState.Unknown)]
    public void BatteryVoltage_IsEstimatedFromVoltage(int flags, ChargeState expected)
    {
        // 3840 mV, big-endian
        var reading = HidppBatteryFeatures.Decode(HidppBatteryFeatures.BatteryVoltage, [0x0F, 0x00, (byte)flags]);

        Assert.That(reading, Is.EqualTo(new BatteryReading(LiIonCurve.PercentFor(3840), expected, BatteryAccuracy.Voltage)));
    }

    [TestCase(0x01, ChargeState.Discharging)]
    [TestCase(0x03, ChargeState.Charging)]
    public void AdcMeasurement_IsEstimatedFromVoltage(int flags, ChargeState expected)
    {
        // 3840 mV, big-endian
        var reading = HidppBatteryFeatures.Decode(HidppBatteryFeatures.AdcMeasurement, [0x0F, 0x00, (byte)flags]);

        Assert.That(reading, Is.EqualTo(new BatteryReading(LiIonCurve.PercentFor(3840), expected, BatteryAccuracy.Voltage)));
    }

    [Test]
    public void AdcMeasurement_NotValid_MeansHeadsetIsOff()
    {
        Assert.That(HidppBatteryFeatures.Decode(HidppBatteryFeatures.AdcMeasurement, [0x0F, 0x00, 0x00]), Is.Null);
    }

    [Test]
    public void ReadFunction_UnifiedBattery_IsGetStatusNotGetCapabilities()
    {
        Assert.That(HidppBatteryFeatures.ReadFunction(HidppBatteryFeatures.UnifiedBattery), Is.EqualTo(1));
    }
}
