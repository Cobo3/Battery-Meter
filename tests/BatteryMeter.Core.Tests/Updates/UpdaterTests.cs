using System.Net;
using System.Security.Cryptography;
using System.Text;
using BatteryMeter.Updates;

namespace BatteryMeter.Tests.Updates;

public class UpdaterTests
{
    static readonly Uri latestUrl = new("https://api.example/releases/latest");
    static readonly byte[] newExe = Encoding.UTF8.GetBytes("the new version");

    string folder = null!;
    FakeHttp http = null!;
    FakeInstaller installer = null!;
    ManualTime time = null!;
    int quits;

    [SetUp]
    public void SetUp()
    {
        folder = Directory.CreateTempSubdirectory("BatteryMeter.UpdaterTests").FullName;
        http = new FakeHttp();
        installer = new FakeInstaller(Path.Combine(folder, "download"));
        time = new ManualTime();
        quits = 0;
    }

    [TearDown]
    public void TearDown()
    {
        http.Dispose();
        Directory.Delete(folder, recursive: true);
    }

    Updater Updater(string current = "1.3.0.0") => new(new HttpClient(http), latestUrl, Version.Parse(current), installer, () => quits++, time);

    void PublishRelease(string tag, string assetName = "BatteryMeter.exe", byte[]? content = null, string? digest = null)
    {
        content ??= newExe;
        digest ??= "sha256:" + Convert.ToHexString(SHA256.HashData(newExe)); // Upper case: compared without case.
        var assetUrl = $"https://download.example/{tag}/{assetName}";
        http.Responses[latestUrl.ToString()] = Encoding.UTF8.GetBytes($$"""
            { "tag_name": "{{tag}}", "assets": [ { "name": "{{assetName}}", "browser_download_url": "{{assetUrl}}", "digest": "{{digest}}" } ] }
            """);
        http.Responses[assetUrl] = content;
    }

    async Task<Updater> CheckedUpdater(string tag = "v1.4.0")
    {
        PublishRelease(tag);
        var updater = Updater();
        await updater.CheckAsync();
        return updater;
    }

    [Test]
    public async Task Check_NewerRelease_SaysItIsAvailableWithoutDownloading()
    {
        var updater = await CheckedUpdater();

        Assert.Multiple(() =>
        {
            Assert.That(updater.State, Is.EqualTo(UpdateState.Available));
            Assert.That(updater.Available, Is.EqualTo(new Version(1, 4, 0)));
            Assert.That(http.Requested, Is.EqualTo(new[] { latestUrl.ToString() }));
            Assert.That(installer.Installed, Is.Empty);
            Assert.That(quits, Is.Zero);
        });
    }

    [Test]
    public async Task Update_InstallsTheVerifiedFileAndQuits()
    {
        var updater = await CheckedUpdater();

        await updater.UpdateAsync();

        Assert.Multiple(() =>
        {
            Assert.That(installer.Installed, Is.EqualTo(new[] { newExe }));
            Assert.That(updater.State, Is.EqualTo(UpdateState.Installing));
            Assert.That(quits, Is.EqualTo(1));
        });
    }

    [Test]
    public async Task Update_RaisesChangedForEachStateAndTheProgress()
    {
        var updater = await CheckedUpdater();
        var seen = new List<(UpdateState, double?)>();
        updater.Changed += () => seen.Add((updater.State, updater.DownloadProgress));

        await updater.UpdateAsync();

        Assert.That(seen, Is.EqualTo(new (UpdateState, double?)[]
        {
            (UpdateState.Downloading, 0), (UpdateState.Downloading, 1), (UpdateState.Installing, 1),
        }));
    }

    [Test]
    public async Task Update_BeforeAnyCheck_DoesNothing()
    {
        PublishRelease("v1.4.0");
        var updater = Updater();

        await updater.UpdateAsync();

        Assert.Multiple(() =>
        {
            Assert.That(http.Requested, Is.Empty);
            Assert.That(updater.State, Is.EqualTo(UpdateState.NotChecked));
        });
    }

    [Test]
    public async Task Update_WhenUpToDate_DoesNothing()
    {
        var updater = await CheckedUpdater("v1.3.0");

        await updater.UpdateAsync();

        Assert.Multiple(() =>
        {
            Assert.That(http.Requested, Has.Count.EqualTo(1));
            Assert.That(updater.State, Is.EqualTo(UpdateState.UpToDate));
        });
    }

    [Test]
    public async Task Update_AfterTheNewerReleaseWasWithdrawn_DoesNothing()
    {
        var updater = await CheckedUpdater();
        PublishRelease("v1.3.0");
        await updater.CheckAsync();

        await updater.UpdateAsync();

        Assert.Multiple(() =>
        {
            Assert.That(updater.State, Is.EqualTo(UpdateState.UpToDate));
            Assert.That(updater.Available, Is.Null);
            Assert.That(installer.Installed, Is.Empty);
        });
    }

    [TestCase("1", 1)]
    [TestCase(null, 0)]
    public async Task UpdateNowIfAsked_InstallsOnlyWithTheVariableSet(string? value, int installs)
    {
        PublishRelease("v1.4.0");
        var updater = Updater();
        Environment.SetEnvironmentVariable("BATTERY_METER_UPDATE_NOW", value);
        try
        {
            await updater.UpdateNowIfAskedAsync();
        }
        finally
        {
            Environment.SetEnvironmentVariable("BATTERY_METER_UPDATE_NOW", null);
        }

        Assert.That((installer.Installed.Count, quits), Is.EqualTo((installs, installs)));
    }

    [Test]
    public async Task Check_SameVersion_UpToDate()
    {
        var updater = await CheckedUpdater("v1.3.0");

        Assert.Multiple(() =>
        {
            Assert.That(updater.State, Is.EqualTo(UpdateState.UpToDate));
            Assert.That(updater.Available, Is.Null);
        });
    }

    [Test]
    public async Task Check_OlderRelease_UpToDate()
    {
        var updater = await CheckedUpdater("v1.2.0");

        Assert.That(updater.State, Is.EqualTo(UpdateState.UpToDate));
    }

    [Test]
    public async Task Check_ReleaseWithoutThisPlatformsFile_UpToDate()
    {
        PublishRelease("v1.4.0", assetName: "BatteryMeter-mac-arm64.zip");
        var updater = Updater();

        await updater.CheckAsync();

        Assert.That(updater.State, Is.EqualTo(UpdateState.UpToDate));
    }

    [Test]
    public async Task Update_DownloadNotMatchingDigest_FailsWithoutInstallingOrKeepingIt()
    {
        PublishRelease("v1.4.0", content: Encoding.UTF8.GetBytes("something else"));
        var updater = Updater();
        await updater.CheckAsync();

        await updater.UpdateAsync();

        Assert.Multiple(() =>
        {
            Assert.That(updater.State, Is.EqualTo(UpdateState.UpdateFailed));
            Assert.That(updater.Available, Is.EqualTo(new Version(1, 4, 0)));
            Assert.That(installer.Installed, Is.Empty);
            Assert.That(File.Exists(installer.DownloadPath), Is.False);
            Assert.That(quits, Is.Zero);
        });
    }

    [Test]
    public async Task Update_AssetWithoutDigest_FailsWithoutDownloading()
    {
        PublishRelease("v1.4.0", digest: "");
        var updater = Updater();
        await updater.CheckAsync();

        await updater.UpdateAsync();

        Assert.Multiple(() =>
        {
            Assert.That(updater.State, Is.EqualTo(UpdateState.UpdateFailed));
            Assert.That(http.Requested, Is.EqualTo(new[] { latestUrl.ToString() }), "Not downloaded");
        });
    }

    [Test]
    public async Task Update_BuildThatCantInstall_SaysWhatIsOutAndNeverDownloads()
    {
        installer.CanInstall = false;
        var updater = await CheckedUpdater();

        await updater.UpdateAsync();

        Assert.Multiple(() =>
        {
            Assert.That(updater.State, Is.EqualTo(UpdateState.Available));
            Assert.That(updater.Available, Is.EqualTo(new Version(1, 4, 0)));
            Assert.That(http.Requested, Is.EqualTo(new[] { latestUrl.ToString() }));
        });
    }

    [Test]
    public async Task Check_GitHubUnreachable_Fails()
    {
        var updater = Updater(); // No responses: every request is a 404.

        await updater.CheckAsync();

        Assert.That(updater.State, Is.EqualTo(UpdateState.CheckFailed));
    }

    [Test]
    public async Task Update_InstallFails_FailsWithoutQuittingAndCanBeTriedAgain()
    {
        installer.Fails = true;
        var updater = await CheckedUpdater();

        await updater.UpdateAsync();
        var afterFailure = (updater.State, quits);
        installer.Fails = false;
        await updater.UpdateAsync();

        Assert.Multiple(() =>
        {
            Assert.That(afterFailure, Is.EqualTo((UpdateState.UpdateFailed, 0)));
            Assert.That(installer.Installed, Is.EqualTo(new[] { newExe }));
            Assert.That(quits, Is.EqualTo(1));
        });
    }

    [Test]
    public async Task Check_WhileChecking_JoinsTheRunningCheck()
    {
        PublishRelease("v1.3.0");
        http.Gate = new TaskCompletionSource();
        var updater = Updater();

        var first = updater.CheckAsync();
        var second = updater.CheckAsync();
        http.Gate.SetResult();
        await Task.WhenAll(first, second);

        Assert.Multiple(() =>
        {
            Assert.That(second, Is.SameAs(first));
            Assert.That(http.Requested, Has.Count.EqualTo(1));
        });
    }

    [Test]
    public async Task Check_RaisesChangedForEachState()
    {
        PublishRelease("v1.4.0");
        var updater = Updater();
        var states = new List<UpdateState>();
        updater.Changed += () => states.Add(updater.State);

        await updater.CheckAsync();

        Assert.That(states, Is.EqualTo(new[] { UpdateState.Checking, UpdateState.Available }));
    }

    [TestCase("v1.4.0", 14, 1)]
    [TestCase("v1.4.0", 16, 2)]
    [TestCase("v1.3.0", 14, 1)]
    [TestCase("v1.3.0", 16, 2)]
    public async Task CheckIfStale_ReusesAnAnswerYoungerThan15Minutes(string tag, int minutesLater, int requests)
    {
        var updater = await CheckedUpdater(tag);

        time.Now += TimeSpan.FromMinutes(minutesLater);
        await updater.CheckIfStaleAsync();

        Assert.That(http.Requested, Has.Count.EqualTo(requests));
    }

    [Test]
    public async Task CheckIfStale_AfterAFailedCheck_ChecksAgain()
    {
        var updater = Updater();
        await updater.CheckAsync();
        PublishRelease("v1.4.0");

        await updater.CheckIfStaleAsync();

        Assert.That(updater.State, Is.EqualTo(UpdateState.Available));
    }

    [Test]
    public async Task CheckIfStale_NeverChecked_Checks()
    {
        PublishRelease("v1.4.0");
        var updater = Updater();

        await updater.CheckIfStaleAsync();

        Assert.That(updater.State, Is.EqualTo(UpdateState.Available));
    }

    [Test]
    public void Footer_BeforeTheFirstCheck_IsChecking()
    {
        Assert.That(UpdateFooter.From(Updater()), Is.EqualTo(new UpdateFooter("Version 1.3.0", "Checking…", UpdateFooterTone.Plain, UpdateFooterAction.None, "", null)));
    }

    [Test]
    public async Task Footer_UpToDate()
    {
        var updater = await CheckedUpdater("v1.3.0");

        Assert.That(UpdateFooter.From(updater), Is.EqualTo(new UpdateFooter("Version 1.3.0", "✓ Up to date", UpdateFooterTone.Good, UpdateFooterAction.None, "", null)));
    }

    [Test]
    public async Task Footer_Available_OffersToUpdate()
    {
        var updater = await CheckedUpdater();

        Assert.That(UpdateFooter.From(updater), Is.EqualTo(new UpdateFooter("Version 1.3.0", "1.4.0 is out", UpdateFooterTone.Accent, UpdateFooterAction.Update, "Update", null)));
    }

    [Test]
    public async Task Footer_AvailableInABuildThatCantInstall_HasNoButton()
    {
        installer.CanInstall = false;
        var updater = await CheckedUpdater();

        Assert.That(UpdateFooter.From(updater), Is.EqualTo(new UpdateFooter("Version 1.3.0", "1.4.0 is out", UpdateFooterTone.Accent, UpdateFooterAction.None, "", null)));
    }

    [Test]
    public async Task Footer_CheckFailed_OffersToCheckAgain()
    {
        var updater = Updater();
        await updater.CheckAsync();

        Assert.That(UpdateFooter.From(updater), Is.EqualTo(new UpdateFooter("Version 1.3.0", "Couldn't check", UpdateFooterTone.Plain, UpdateFooterAction.Check, "Try again", null)));
    }

    [Test]
    public async Task Footer_UpdateFailed_OffersToUpdateAgain()
    {
        installer.Fails = true;
        var updater = await CheckedUpdater();
        await updater.UpdateAsync();

        Assert.That(UpdateFooter.From(updater), Is.EqualTo(new UpdateFooter("Version 1.3.0", "Update failed", UpdateFooterTone.Plain, UpdateFooterAction.Update, "Try again", null)));
    }

    [Test]
    public async Task Footer_WhileUpdating_ShowsTheProgress()
    {
        var updater = await CheckedUpdater();
        var footers = new List<UpdateFooter>();
        updater.Changed += () => footers.Add(UpdateFooter.From(updater));

        await updater.UpdateAsync();

        Assert.That(footers, Is.EqualTo(new[]
        {
            new UpdateFooter("Updating to 1.4.0…", "0%", UpdateFooterTone.Plain, UpdateFooterAction.None, "", 0),
            new UpdateFooter("Updating to 1.4.0…", "100%", UpdateFooterTone.Plain, UpdateFooterAction.None, "", 1),
            new UpdateFooter("Updating to 1.4.0…", "", UpdateFooterTone.Plain, UpdateFooterAction.None, "", 1),
        }));
    }

    sealed class FakeHttp : HttpMessageHandler
    {
        public Dictionary<string, byte[]> Responses { get; } = [];
        public List<string> Requested { get; } = [];
        public TaskCompletionSource? Gate { get; set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var url = request.RequestUri!.ToString();
            Requested.Add(url);
            if (Gate is not null)
                await Gate.Task;
            return Responses.TryGetValue(url, out var body)
                ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(body) }
                : new HttpResponseMessage(HttpStatusCode.NotFound);
        }
    }

    sealed class FakeInstaller(string downloadPath) : IUpdateInstaller
    {
        public string AssetName => "BatteryMeter.exe";
        public bool CanInstall { get; set; } = true;
        public string DownloadPath => downloadPath;
        public bool Fails { get; set; }
        public List<byte[]> Installed { get; } = [];

        public void Install(string downloadedFile)
        {
            if (Fails)
                throw new IOException("The file is in use.");
            Installed.Add(File.ReadAllBytes(downloadedFile));
        }

        public void CleanUp() { }
    }
}
