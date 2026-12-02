using System.IO;
using System.Windows.Input;
using BatteryMeter.Settings;
using BatteryMeter.Shortcuts;

namespace BatteryMeter.Tests.Settings;

public class SettingsStoreTests
{
    string path = "";

    [SetUp]
    public void CreatePath() => path = Path.Combine(Path.GetTempPath(), $"BatteryMeter.Tests-{Guid.NewGuid()}", "settings.json");

    [TearDown]
    public void DeleteFolder()
    {
        if (Directory.Exists(Path.GetDirectoryName(path)))
            Directory.Delete(Path.GetDirectoryName(path)!, recursive: true);
    }

    [Test]
    public void Load_NoFile_IsDefaults()
    {
        Assert.That(new SettingsStore(path).Load(), Is.EqualTo(new AppSettings()));
    }

    [Test]
    public void Load_CorruptFile_IsDefaults()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "{ not json");

        Assert.That(new SettingsStore(path).Load(), Is.EqualTo(new AppSettings()));
    }

    [Test]
    public void SaveThenLoad_GivesTheSameSettings()
    {
        var settings = new AppSettings { Shortcut = new Shortcut(ModifierKeys.Control | ModifierKeys.Alt, Key.B), AutoStartDefaultApplied = true };
        var store = new SettingsStore(path);

        store.Save(settings);

        Assert.That(store.Load(), Is.EqualTo(settings));
    }

    [Test]
    public void Save_WritesKeysByName()
    {
        new SettingsStore(path).Save(new AppSettings { Shortcut = new Shortcut(ModifierKeys.Control | ModifierKeys.Alt, Key.B) });

        Assert.That(File.ReadAllText(path), Does.Contain("\"Alt, Control\"").And.Contain("\"B\""));
    }
}
