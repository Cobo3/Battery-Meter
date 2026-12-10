using BatteryMeter.Batteries;
using BatteryMeter.Popup;

namespace BatteryMeter.Tests.Popup;

public class DeviceRowTests
{
    static readonly DateTimeOffset now = new(2026, 12, 2, 18, 0, 0, TimeSpan.Zero);
    static readonly DeviceBattery chargingMouse = new("mouse", "MX Master 4", DeviceKind.Mouse, new BatteryReading(10, ChargeState.Charging));

    static DeviceRow Row(int? percent, ChargeState charge, bool connected = true) =>
        DeviceRow.From(new MonitoredDevice(new DeviceBattery("mouse", "MX Master 4", DeviceKind.Mouse, new BatteryReading(percent, charge)), now - TimeSpan.FromMinutes(12), connected), now);

    [Test]
    public void Discharging_PlainBarNoStatus()
    {
        var row = Row(50, ChargeState.Discharging);

        Assert.That((row.Fill, row.Glints, row.StatusText), Is.EqualTo((BarFill.Level, false, (string?)null)));
    }

    [Test]
    public void Low_RedBar()
    {
        Assert.That(Row(10, ChargeState.Discharging).Fill, Is.EqualTo(BarFill.Low));
    }

    [Test]
    public void Charging_GreenBarThatGlints_InsteadOfAStatusLine()
    {
        var row = Row(10, ChargeState.Charging);

        Assert.That((row.Fill, row.Glints, row.StatusText, row.IsConnected), Is.EqualTo((BarFill.Charging, true, (string?)null, true)));
    }

    [Test]
    public void FullyCharged_GreenBarStill()
    {
        var row = Row(100, ChargeState.Full);

        Assert.That((row.Fill, row.Glints, row.StatusText), Is.EqualTo((BarFill.Charging, false, (string?)null)));
    }

    [Test]
    public void ChargingWithoutALevel_EmptyBarAndSaysSoInWords()
    {
        // An empty bar can't show it charges.
        var row = Row(null, ChargeState.Charging);

        Assert.That((row.Percent, row.PercentText, row.Glints, row.StatusText), Is.EqualTo((0, "—", false, "Charging")));
    }

    [Test]
    public void Disconnected_GreyBarAndWhenItWasLastSeen()
    {
        // Its last "charging" is stale, and so is a low level.
        Assert.That(new[] { Row(10, ChargeState.Charging, connected: false), Row(10, ChargeState.Discharging, connected: false) }
                .Select(row => (row.Fill, row.Glints, row.StatusText, row.IsConnected)),
            Is.All.EqualTo((BarFill.Disconnected, false, "Last seen 12 min ago", false)));
    }

    [Test]
    public void KeepsTheKind_EachAppPicksItsIcon()
    {
        var row = DeviceRow.From(new MonitoredDevice(chargingMouse, now), now);

        Assert.That(row.Kind, Is.EqualTo(DeviceKind.Mouse));
    }

    [Test]
    public void ShowsNameAndPercentage()
    {
        var row = DeviceRow.From(new MonitoredDevice(chargingMouse, now), now);

        Assert.That((row.Name, row.Percent, row.PercentText), Is.EqualTo(("MX Master 4", 10, "10%")));
    }
}
