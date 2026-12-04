using BatteryMeter.Batteries;
using BatteryMeter.Mac.Tray;

namespace BatteryMeter.Mac.Tests.Tray;

public class MenuBarIconTests
{
    string folder = "";

    [SetUp]
    public void CreateFolder() => folder = Path.Combine(Path.GetTempPath(), $"BatteryMeter.Mac.Tests-{Guid.NewGuid()}");

    [TearDown]
    public void DeleteFolder()
    {
        if (Directory.Exists(folder))
            Directory.Delete(folder, recursive: true);
    }

    LoginItem NewLoginItem() => new(Path.Combine(folder, "test.plist"), "com.cobo3.batterymeter.tests", "/Applications/BatteryMeter");

    [Test]
    public void Menu_HasShowDevicesOpenAtLoginAndQuit()
    {
        var items = MenuBarIcon.MenuItems(NewLoginItem(), () => { }, "Check for Updates", () => { }, () => { });

        Assert.That(items.Select(item => item?.Title), Is.EqualTo(new[] { "Show Devices", "Open at Login", "Check for Updates", null, "Quit Battery Meter" }));
    }

    [Test]
    public void Menu_ItemsDoWhatTheySay()
    {
        var loginItem = NewLoginItem();
        var shown = 0;
        var checks = 0;
        var quit = 0;
        var items = MenuBarIcon.MenuItems(loginItem, () => shown++, "Check for Updates", () => checks++, () => quit++);

        items[0]!.Click();
        items[1]!.Click();
        items[2]!.Click();
        items[4]!.Click();

        Assert.That((shown, loginItem.IsEnabled, checks, quit), Is.EqualTo((1, true, 1, 1)));
    }

    [Test]
    public void Menu_OpenAtLoginIsCheckedWhenEnabled()
    {
        var loginItem = NewLoginItem();
        var before = MenuBarIcon.MenuItems(loginItem, () => { }, "", () => { }, () => { })[1]!.Checked;
        loginItem.IsEnabled = true;
        var after = MenuBarIcon.MenuItems(loginItem, () => { }, "", () => { }, () => { })[1]!.Checked;

        Assert.That((before, after), Is.EqualTo(((bool?)false, (bool?)true)));
    }

    [TestCase(IconFill.Plain, true)]
    [TestCase(IconFill.Low, false)]
    [TestCase(IconFill.Charging, false)]
    public void OnlyThePlainIconIsATemplate(IconFill fill, bool isTemplate)
    {
        Assert.That(MenuBarIconRenderer.IsTemplate(fill), Is.EqualTo(isTemplate));
    }
}
