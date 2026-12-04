using BatteryMeter.Batteries;
using BatteryMeter.Popup;

namespace BatteryMeter.Tests.Popup;

public class DeviceRowTests
{
    static readonly DateTimeOffset now = new(2026, 12, 2, 18, 0, 0, TimeSpan.Zero);
    static readonly DeviceBattery chargingMouse = new("mouse", "MX Master 4", DeviceKind.Mouse, new BatteryReading(10, ChargeState.Charging));

    [Test]
    public void Connected_ShowsChargingState()
    {
        var row = DeviceRow.From(new MonitoredDevice(chargingMouse, now), now);

        Assert.That((row.StatusText, row.IsConnected), Is.EqualTo(("Charging", true)));
    }

    [Test]
    public void Disconnected_ShowsWhenItWasLastSeenInsteadOfChargingState()
    {
        var row = DeviceRow.From(new MonitoredDevice(chargingMouse, now - TimeSpan.FromMinutes(12), IsConnected: false), now);

        Assert.That((row.StatusText, row.IsConnected), Is.EqualTo(("Last seen 12 min ago", false)));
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
