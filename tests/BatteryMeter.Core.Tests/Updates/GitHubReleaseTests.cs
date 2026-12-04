using BatteryMeter.Updates;

namespace BatteryMeter.Tests.Updates;

public class GitHubReleaseTests
{
    [Test]
    public void Parse_ReadsVersionFromTagAndAssetsWithDigests()
    {
        // Cut down from GET /repos/Cobo3/Battery-Meter/releases/latest.
        var release = GitHubRelease.Parse("""
            {
              "tag_name": "v1.3.0",
              "name": "Battery Meter 1.3.0",
              "assets": [
                {
                  "name": "BatteryMeter.exe",
                  "size": 81848084,
                  "digest": "sha256:6FA22FF271266D5D93126C73C0400AC4219B95B274D5A478FB1DBF380F3EBC9D",
                  "browser_download_url": "https://github.com/Cobo3/Battery-Meter/releases/download/v1.3.0/BatteryMeter.exe"
                },
                {
                  "name": "notes.txt",
                  "digest": null,
                  "browser_download_url": "https://github.com/Cobo3/Battery-Meter/releases/download/v1.3.0/notes.txt"
                }
              ]
            }
            """);

        Assert.That(release, Is.EqualTo(new GitHubRelease(new Version(1, 3, 0), release.Assets)));
        Assert.That(release.Assets, Is.EqualTo(new[]
        {
            new ReleaseAsset("BatteryMeter.exe", new Uri("https://github.com/Cobo3/Battery-Meter/releases/download/v1.3.0/BatteryMeter.exe"),
                "6fa22ff271266d5d93126c73c0400ac4219b95b274d5a478fb1dbf380f3ebc9d"),
            new ReleaseAsset("notes.txt", new Uri("https://github.com/Cobo3/Battery-Meter/releases/download/v1.3.0/notes.txt"), null),
        }));
    }

    [Test]
    public void Normalize_AssemblyVersionEqualsTagVersion() =>
        Assert.That(Versions.Normalize(new Version(1, 3, 0, 0)), Is.EqualTo(Versions.Normalize(new Version(1, 3))));
}

public class RelaunchTests
{
    [Test]
    public void PreviousProcessId_RoundTripsThroughArguments() =>
        Assert.That(Relaunch.PreviousProcessId(["--something", .. Relaunch.Arguments(4242)]), Is.EqualTo(4242));

    [Test]
    public void PreviousProcessId_NormalStart_None() =>
        Assert.That(Relaunch.PreviousProcessId([]), Is.Null);
}
