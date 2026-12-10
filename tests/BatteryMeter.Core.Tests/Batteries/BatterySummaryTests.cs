using BatteryMeter.Batteries;

namespace BatteryMeter.Tests.Batteries;

public class BatterySummaryTests
{
    static readonly DateTimeOffset now = new(2026, 12, 2, 18, 0, 0, TimeSpan.Zero);

    static MonitoredDevice Device(string name, int? percent, ChargeState charge = ChargeState.Discharging, bool approximate = false, bool connected = true) =>
        new(new DeviceBattery(name, name, DeviceKind.Mouse, new BatteryReading(percent, charge, approximate ? BatteryAccuracy.Voltage : BatteryAccuracy.Exact)), now, connected);

    [Test]
    public void Lowest_IsTheLowest()
    {
        var devices = new[] { Device("A", 60), Device("B", 30), Device("C", 45) };

        Assert.That(BatterySummary.Lowest(devices)?.Device.Name, Is.EqualTo("B"));
    }

    [Test]
    public void Lowest_IncludesChargingDevices()
    {
        var devices = new[] { Device("A", 60), Device("Charging", 10, ChargeState.Charging) };

        Assert.That(BatterySummary.Lowest(devices)?.Device.Name, Is.EqualTo("Charging"));
    }

    [Test]
    public void Lowest_IncludesDisconnectedDevices()
    {
        var devices = new[] { Device("A", 60), Device("Asleep", 10, connected: false) };

        Assert.That(BatterySummary.Lowest(devices)?.Device.Name, Is.EqualTo("Asleep"));
    }

    [Test]
    public void Lowest_DeviceWithoutALevel_IsLeftOut()
    {
        var devices = new[] { Device("A", 60), Device("Charging", null, ChargeState.Charging, approximate: true) };

        Assert.That(BatterySummary.Lowest(devices)?.Device.Name, Is.EqualTo("A"));
    }

    [Test]
    public void Lowest_NoDevices_IsNull()
    {
        Assert.That(BatterySummary.Lowest([]), Is.Null);
    }

    [Test]
    public void IconFill_NoDevices_IsPlain()
    {
        Assert.That(BatterySummary.IconFill([]), Is.EqualTo(IconFill.Plain));
    }

    [Test]
    public void IconFill_NothingCharging_IsPlain()
    {
        Assert.That(BatterySummary.IconFill([Device("A", 60), Device("B", 90, ChargeState.Full)]), Is.EqualTo(IconFill.Plain));
    }

    [Test]
    public void IconFill_AnotherDeviceThanTheLowestCharging_IsCharging()
    {
        var devices = new[] { Device("Lowest", 60), Device("Charging", 95, ChargeState.Charging) };

        Assert.That(BatterySummary.IconFill(devices), Is.EqualTo(IconFill.Charging));
    }

    [Test]
    public void IconFill_LowestChargingWhileLow_IsCharging()
    {
        Assert.That(BatterySummary.IconFill([Device("A", 60), Device("Charging", 5, ChargeState.Charging)]), Is.EqualTo(IconFill.Charging));
    }

    [Test]
    public void IconFill_LowestLowWhileAnotherCharges_IsLow()
    {
        var devices = new[] { Device("Low", 10), Device("Charging", 95, ChargeState.Charging) };

        Assert.That(BatterySummary.IconFill(devices), Is.EqualTo(IconFill.Low));
    }

    [Test]
    public void IconFill_ChargingWhenLastSeenButNotConnected_IsPlain()
    {
        var devices = new[] { Device("A", 60), Device("Asleep", 80, ChargeState.Charging, connected: false) };

        Assert.That(BatterySummary.IconFill(devices), Is.EqualTo(IconFill.Plain));
    }

    [TestCase(15, ChargeState.Discharging, true, TestName = "IsLow_AtThreshold_IsLow")]
    [TestCase(16, ChargeState.Discharging, false, TestName = "IsLow_AboveThreshold_IsNotLow")]
    [TestCase(5, ChargeState.Unknown, true, TestName = "IsLow_UnknownCharge_IsLow")]
    [TestCase(5, ChargeState.Charging, false, TestName = "IsLow_Charging_IsNotLow")]
    public void IsLow(int percent, ChargeState charge, bool expected)
    {
        Assert.That(BatterySummary.IsLow(new BatteryReading(percent, charge)), Is.EqualTo(expected));
    }

    [TestCase(false, "35%", TestName = "PercentText_Exact_IsPlain")]
    [TestCase(true, "~35%", TestName = "PercentText_Approximate_HasTilde")]
    public void PercentText(bool approximate, string expected)
    {
        Assert.That(BatterySummary.PercentText(new BatteryReading(35, ChargeState.Discharging, approximate ? BatteryAccuracy.Coarse : BatteryAccuracy.Exact)), Is.EqualTo(expected));
    }

    [Test]
    public void PercentText_NoLevel_IsADash()
    {
        Assert.That(BatterySummary.PercentText(new BatteryReading(null, ChargeState.Charging, Accuracy: BatteryAccuracy.Voltage)), Is.EqualTo("—"));
    }

    [Test]
    public void IsLow_NoLevel_IsNotLow()
    {
        Assert.That(BatterySummary.IsLow(new BatteryReading(null, ChargeState.Unknown)), Is.False);
    }

    [TestCase(ChargeState.Charging, "Charging")]
    [TestCase(ChargeState.Full, "Fully charged")]
    [TestCase(ChargeState.Discharging, null)]
    [TestCase(ChargeState.Unknown, null)]
    public void ChargeText(ChargeState charge, string? expected)
    {
        Assert.That(BatterySummary.ChargeText(charge), Is.EqualTo(expected));
    }

    [TestCase(0, "Last seen just now", TestName = "LastSeenText_UnderAMinute_IsJustNow")]
    [TestCase(59, "Last seen 59 min ago", TestName = "LastSeenText_UnderAnHour_IsMinutes")]
    [TestCase(60, "Last seen 1 h ago", TestName = "LastSeenText_AnHour_IsHours")]
    [TestCase(24 * 60 - 1, "Last seen 23 h ago", TestName = "LastSeenText_UnderADay_IsHours")]
    [TestCase(24 * 60, "Last seen 1 day ago", TestName = "LastSeenText_ADay_IsSingular")]
    [TestCase(3 * 24 * 60, "Last seen 3 days ago", TestName = "LastSeenText_Days_IsPlural")]
    public void LastSeenText(int minutesAgo, string expected)
    {
        Assert.That(BatterySummary.LastSeenText(now - TimeSpan.FromMinutes(minutesAgo), now), Is.EqualTo(expected));
    }

    [Test]
    public void Tooltip_ListsEveryDeviceOnItsOwnLine()
    {
        var devices = new[] { Device("MX Keys S", 65, ChargeState.Charging), Device("G733", 35, approximate: true), Device("Earbuds", 45, connected: false) };

        Assert.That(BatterySummary.Tooltip(devices), Is.EqualTo("MX Keys S 65% (charging)\nG733 ~35%\nEarbuds 45% (not connected)"));
    }

    [Test]
    public void Tooltip_NoDevices_SaysSo()
    {
        Assert.That(BatterySummary.Tooltip([]), Is.EqualTo("Battery Meter: no devices found"));
    }

    [Test]
    public void Tooltip_TooLongForWindows_IsCutWithEllipsis()
    {
        var devices = Enumerable.Range(1, 10).Select(i => Device($"A device with a long name {i}", 50)).ToList();

        var tooltip = BatterySummary.Tooltip(devices);

        Assert.That((tooltip.Length, tooltip[^1]), Is.EqualTo((BatterySummary.MaxTooltipLength, '…')));
    }
}
