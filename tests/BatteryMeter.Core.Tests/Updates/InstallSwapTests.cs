using BatteryMeter.Updates;

namespace BatteryMeter.Tests.Updates;

public class InstallSwapTests
{
    string folder = null!;

    [SetUp]
    public void SetUp() => folder = Directory.CreateTempSubdirectory("BatteryMeter.InstallSwapTests").FullName;

    [TearDown]
    public void TearDown() => Directory.Delete(folder, recursive: true);

    string PathOf(string name) => Path.Combine(folder, name);

    [Test]
    public void Replace_File_PutsTheNewOneInPlaceAndKeepsTheOld()
    {
        File.WriteAllText(PathOf("app.exe"), "old");
        File.WriteAllText(PathOf("app.exe.new"), "new");

        InstallSwap.Replace(PathOf("app.exe"), PathOf("app.exe.new"), PathOf("app.exe.old"));

        Assert.Multiple(() =>
        {
            Assert.That(File.ReadAllText(PathOf("app.exe")), Is.EqualTo("new"));
            Assert.That(File.ReadAllText(PathOf("app.exe.old")), Is.EqualTo("old"));
            Assert.That(File.Exists(PathOf("app.exe.new")), Is.False);
        });
    }

    [Test]
    public void Replace_BackupLeftFromAnEarlierUpdate_IsReplaced()
    {
        File.WriteAllText(PathOf("app.exe"), "old");
        File.WriteAllText(PathOf("app.exe.new"), "new");
        File.WriteAllText(PathOf("app.exe.old"), "older");

        InstallSwap.Replace(PathOf("app.exe"), PathOf("app.exe.new"), PathOf("app.exe.old"));

        Assert.That(File.ReadAllText(PathOf("app.exe.old")), Is.EqualTo("old"));
    }

    [Test]
    public void Replace_Directory_PutsTheNewOneInPlaceAndKeepsTheOld()
    {
        Directory.CreateDirectory(PathOf("App.app/Contents"));
        File.WriteAllText(PathOf("App.app/Contents/version"), "old");
        Directory.CreateDirectory(PathOf("staging/App.app/Contents"));
        File.WriteAllText(PathOf("staging/App.app/Contents/version"), "new");
        Directory.CreateDirectory(PathOf("old.app")); // From an earlier update.

        InstallSwap.Replace(PathOf("App.app"), PathOf("staging/App.app"), PathOf("old.app"));

        Assert.Multiple(() =>
        {
            Assert.That(File.ReadAllText(PathOf("App.app/Contents/version")), Is.EqualTo("new"));
            Assert.That(File.ReadAllText(PathOf("old.app/Contents/version")), Is.EqualTo("old"));
        });
    }

    [Test]
    public void Replace_ReplacementMissing_PutsTheOldOneBackAndThrows()
    {
        File.WriteAllText(PathOf("app.exe"), "old");

        Assert.Throws<FileNotFoundException>(() => InstallSwap.Replace(PathOf("app.exe"), PathOf("app.exe.new"), PathOf("app.exe.old")));
        Assert.Multiple(() =>
        {
            Assert.That(File.ReadAllText(PathOf("app.exe")), Is.EqualTo("old"));
            Assert.That(File.Exists(PathOf("app.exe.old")), Is.False);
        });
    }

    [Test]
    public void TryDelete_FileOrDirectoryOrNothing_LeavesNothing()
    {
        File.WriteAllText(PathOf("file"), "");
        Directory.CreateDirectory(PathOf("dir/sub"));

        InstallSwap.TryDelete(PathOf("file"));
        InstallSwap.TryDelete(PathOf("dir"));
        InstallSwap.TryDelete(PathOf("missing"));

        Assert.That(Directory.EnumerateFileSystemEntries(folder), Is.Empty);
    }
}
