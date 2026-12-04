using BatteryMeter.Settings;

namespace BatteryMeter.Tests.Settings;

public class JsonFileStoreTests
{
    enum Colour { Red, Green }

    sealed record Sample
    {
        public Colour Colour { get; init; }
        public bool Flag { get; init; }
    }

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
        Assert.That(new JsonFileStore<Sample>(path).Load(), Is.EqualTo(new Sample()));
    }

    [Test]
    public void Load_CorruptFile_IsDefaults()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "{ not json");

        Assert.That(new JsonFileStore<Sample>(path).Load(), Is.EqualTo(new Sample()));
    }

    [Test]
    public void SaveThenLoad_GivesTheSameSettings()
    {
        var settings = new Sample { Colour = Colour.Green, Flag = true };
        var store = new JsonFileStore<Sample>(path);

        store.Save(settings);

        Assert.That(store.Load(), Is.EqualTo(settings));
    }

    [Test]
    public void Save_WritesEnumsByName()
    {
        new JsonFileStore<Sample>(path).Save(new Sample { Colour = Colour.Green });

        Assert.That(File.ReadAllText(path), Does.Contain("\"Green\""));
    }
}
