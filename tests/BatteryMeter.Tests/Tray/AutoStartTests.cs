using BatteryMeter.Settings;
using BatteryMeter.Tray;
using Microsoft.Win32;

namespace BatteryMeter.Tests.Tray;

/// <summary>Uses a test key under HKCU instead of the real Run key, so nothing starts with Windows.</summary>
public class AutoStartTests
{
    const string TestRoot = @"Software\BatteryMeter.Tests";
    const string RunKey = TestRoot + @"\Run";
    const string ExePath = @"C:\Apps\BatteryMeter.exe";

    [TearDown]
    public void DeleteTestKey() => Registry.CurrentUser.DeleteSubKeyTree(TestRoot, throwOnMissingSubKey: false);

    static string? RunValue()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey);
        return key?.GetValue("Battery Meter") as string;
    }

    [Test]
    public void Enable_PointsWindowsAtTheQuotedExecutable()
    {
        new AutoStart(RunKey, ExePath).IsEnabled = true;

        Assert.That(RunValue(), Is.EqualTo($"\"{ExePath}\""));
    }

    [Test]
    public void Disable_RemovesTheEntry()
    {
        var autoStart = new AutoStart(RunKey, ExePath) { IsEnabled = true };

        autoStart.IsEnabled = false;

        Assert.That((autoStart.IsEnabled, RunValue()), Is.EqualTo((false, (string?)null)));
    }

    [Test]
    public void ApplyAtStartup_FirstRun_TurnsItOnAndRemembers()
    {
        var autoStart = new AutoStart(RunKey, ExePath);

        var settings = autoStart.ApplyAtStartup(new AppSettings());

        Assert.That((autoStart.IsEnabled, settings.AutoStartDefaultApplied), Is.EqualTo((true, true)));
    }

    [Test]
    public void ApplyAtStartup_UserTurnedItOff_StaysOff()
    {
        var autoStart = new AutoStart(RunKey, ExePath);

        autoStart.ApplyAtStartup(new AppSettings { AutoStartDefaultApplied = true });

        Assert.That(autoStart.IsEnabled, Is.False);
    }

    [Test]
    public void ApplyAtStartup_ExecutableMoved_PointsAtTheNewPlace()
    {
        new AutoStart(RunKey, @"C:\Old\BatteryMeter.exe").IsEnabled = true;

        new AutoStart(RunKey, ExePath).ApplyAtStartup(new AppSettings { AutoStartDefaultApplied = true });

        Assert.That(RunValue(), Is.EqualTo($"\"{ExePath}\""));
    }
}
