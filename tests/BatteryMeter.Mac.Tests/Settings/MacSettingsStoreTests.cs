using Avalonia.Input;
using BatteryMeter.Mac.Settings;
using BatteryMeter.Mac.Shortcuts;

namespace BatteryMeter.Mac.Tests.Settings;

public class MacSettingsStoreTests
{
    string path = "";

    [SetUp]
    public void CreatePath() => path = Path.Combine(Path.GetTempPath(), $"BatteryMeter.Mac.Tests-{Guid.NewGuid()}", "settings.json");

    [TearDown]
    public void DeleteFolder()
    {
        if (Directory.Exists(Path.GetDirectoryName(path)))
            Directory.Delete(Path.GetDirectoryName(path)!, recursive: true);
    }

    [Test]
    public void SaveThenLoad_GivesTheSameSettings()
    {
        var settings = new MacSettings { Shortcut = new MacShortcut(MacModifiers.Control | MacModifiers.Option, PhysicalKey.B), AutoStartDefaultApplied = true };
        var store = new MacSettingsStore(path);

        store.Save(settings);

        Assert.That(store.Load(), Is.EqualTo(settings));
    }

    [Test]
    public void Save_WritesKeysByName()
    {
        new MacSettingsStore(path).Save(new MacSettings { Shortcut = new MacShortcut(MacModifiers.Control | MacModifiers.Option, PhysicalKey.B) });

        Assert.That(File.ReadAllText(path), Does.Contain("\"Control, Option\"").And.Contain("\"B\""));
    }

    [Test]
    public void ForCurrentUser_IsInApplicationSupport()
    {
        Assert.That(MacSettingsStore.ForCurrentUser().Path, Does.EndWith("/Library/Application Support/Battery Meter/settings.json"));
    }
}
