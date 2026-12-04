using BatteryMeter.Batteries;
using BatteryMeter.Mac.Tray;
using BatteryMeter.Popup;

namespace BatteryMeter.Mac.Tests.Tray;

public class MenuBarIconTests
{
    [Test]
    public void DeviceMenuText_WithStatus()
    {
        var row = new DeviceRow(DeviceKind.Mouse, "MX Master 4", 80, "80%", "Charging", IsLow: false, IsConnected: true);

        Assert.That(MenuBarIcon.DeviceMenuText(row), Is.EqualTo("🖱️  MX Master 4 — 80%, Charging"));
    }

    [Test]
    public void DeviceMenuText_WithoutStatus()
    {
        var row = new DeviceRow(DeviceKind.Headset, "G733", 41, "~41%", null, IsLow: false, IsConnected: true);

        Assert.That(MenuBarIcon.DeviceMenuText(row), Is.EqualTo("🎧  G733 — ~41%"));
    }

    [TestCase(IconFill.Plain, true)]
    [TestCase(IconFill.Low, false)]
    [TestCase(IconFill.Charging, false)]
    public void OnlyThePlainIconIsATemplate(IconFill fill, bool isTemplate)
    {
        Assert.That(MenuBarIconRenderer.IsTemplate(fill), Is.EqualTo(isTemplate));
    }
}
