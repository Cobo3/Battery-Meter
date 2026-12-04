using System.Xml.Linq;
using BatteryMeter.Mac.Settings;
using BatteryMeter.Mac.Tray;

namespace BatteryMeter.Mac.Tests.Tray;

public class LoginItemTests
{
    const string Label = "com.cobo3.batterymeter.tests";
    const string Executable = "/Applications/Battery Meter & Co.app/Contents/MacOS/BatteryMeter";

    string folder = "";
    string plistPath = "";

    [SetUp]
    public void CreateFolder()
    {
        folder = Path.Combine(Path.GetTempPath(), $"BatteryMeter.Mac.Tests-{Guid.NewGuid()}");
        plistPath = Path.Combine(folder, "LaunchAgents", $"{Label}.plist");
    }

    [TearDown]
    public void DeleteFolder()
    {
        if (Directory.Exists(folder))
            Directory.Delete(folder, recursive: true);
    }

    LoginItem NewLoginItem(string executable = Executable) => new(plistPath, Label, executable);

    [Test]
    public void Enable_WritesALaunchAgentThatRunsThisExecutableAtLoad()
    {
        NewLoginItem().IsEnabled = true;

        var dict = XDocument.Load(plistPath).Root!.Element("dict")!;
        var values = dict.Elements().ToList();
        string? ValueAfter(string key) => values.SkipWhile(element => element.Value != key).Skip(1).FirstOrDefault()?.ToString(SaveOptions.DisableFormatting);
        Assert.Multiple(() =>
        {
            Assert.That(ValueAfter("Label"), Is.EqualTo($"<string>{Label}</string>"));
            Assert.That(dict.Element("array")!.Element("string")!.Value, Is.EqualTo(Executable));
            Assert.That(ValueAfter("RunAtLoad"), Is.EqualTo("<true />"));
            Assert.That(values.Any(element => element.Value == "KeepAlive"), Is.False, "Quitting must stay quit.");
        });
    }

    [Test]
    public void IsEnabled_FollowsTheAgentFile()
    {
        var loginItem = NewLoginItem();
        Assert.That(loginItem.IsEnabled, Is.False);

        loginItem.IsEnabled = true;
        Assert.That(loginItem.IsEnabled, Is.True);

        loginItem.IsEnabled = false;
        Assert.That((loginItem.IsEnabled, File.Exists(plistPath)), Is.EqualTo((false, false)));
    }

    [Test]
    public void Disable_WhenNotEnabled_DoesNothing()
    {
        Assert.DoesNotThrow(() => NewLoginItem().IsEnabled = false);
    }

    [Test]
    public void ApplyAtStartup_FirstRun_TurnsItOn()
    {
        var settings = NewLoginItem().ApplyAtStartup(new MacSettings());

        Assert.That((NewLoginItem().IsEnabled, settings.AutoStartDefaultApplied), Is.EqualTo((true, true)));
    }

    [Test]
    public void ApplyAtStartup_TurnedOffByTheUser_StaysOff()
    {
        NewLoginItem().ApplyAtStartup(new MacSettings { AutoStartDefaultApplied = true });

        Assert.That(NewLoginItem().IsEnabled, Is.False);
    }

    [Test]
    public void ApplyAtStartup_AppMoved_PointsAtTheNewPlace()
    {
        NewLoginItem("/old/BatteryMeter").IsEnabled = true;

        NewLoginItem().ApplyAtStartup(new MacSettings { AutoStartDefaultApplied = true });

        Assert.That(File.ReadAllText(plistPath), Does.Contain("Battery Meter &amp; Co.app").And.Not.Contain("/old/"));
    }
}
