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
    int quits;

    [SetUp]
    public void SetUp()
    {
        folder = Directory.CreateTempSubdirectory("BatteryMeter.UpdaterTests").FullName;
        http = new FakeHttp();
        installer = new FakeInstaller(Path.Combine(folder, "download"));
        quits = 0;
    }

    [TearDown]
    public void TearDown()
    {
        http.Dispose();
        Directory.Delete(folder, recursive: true);
    }

    Updater Updater(string current = "1.3.0.0") => new(new HttpClient(http), latestUrl, Version.Parse(current), installer, () => quits++);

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

    [Test]
    public async Task Check_NewerRelease_InstallsItsVerifiedFileAndQuits()
    {
        PublishRelease("v1.4.0");
        var updater = Updater();

        await updater.CheckAsync();

        Assert.Multiple(() =>
        {
            Assert.That(installer.Installed, Is.EqualTo(new[] { newExe }));
            Assert.That(updater.State, Is.EqualTo(UpdateState.Installing));
            Assert.That(updater.Available, Is.EqualTo(new Version(1, 4, 0)));
            Assert.That(quits, Is.EqualTo(1));
        });
    }

    [Test]
    public async Task Check_SameVersion_UpToDateWithoutDownloading()
    {
        PublishRelease("v1.3.0");
        var updater = Updater();

        await updater.CheckAsync();

        Assert.Multiple(() =>
        {
            Assert.That(updater.State, Is.EqualTo(UpdateState.UpToDate));
            Assert.That(http.Requested, Is.EqualTo(new[] { latestUrl.ToString() }));
            Assert.That(quits, Is.Zero);
        });
    }

    [Test]
    public async Task Check_OlderRelease_UpToDate()
    {
        PublishRelease("v1.2.0");
        var updater = Updater();

        await updater.CheckAsync();

        Assert.That(updater.State, Is.EqualTo(UpdateState.UpToDate));
    }

    [Test]
    public async Task Check_ReleaseWithoutThisPlatformsFile_UpToDate()
    {
        PublishRelease("v1.4.0", assetName: "BatteryMeter-mac-arm64.zip");
        var updater = Updater();

        await updater.CheckAsync();

        Assert.Multiple(() =>
        {
            Assert.That(updater.State, Is.EqualTo(UpdateState.UpToDate));
            Assert.That(installer.Installed, Is.Empty);
        });
    }

    [Test]
    public async Task Check_DownloadNotMatchingDigest_FailsWithoutInstallingOrKeepingIt()
    {
        PublishRelease("v1.4.0", content: Encoding.UTF8.GetBytes("something else"));
        var updater = Updater();

        await updater.CheckAsync();

        Assert.Multiple(() =>
        {
            Assert.That(updater.State, Is.EqualTo(UpdateState.Failed));
            Assert.That(installer.Installed, Is.Empty);
            Assert.That(File.Exists(installer.DownloadPath), Is.False);
            Assert.That(quits, Is.Zero);
        });
    }

    [Test]
    public async Task Check_AssetWithoutDigest_FailsWithoutInstalling()
    {
        PublishRelease("v1.4.0", digest: "");
        var updater = Updater();

        await updater.CheckAsync();

        Assert.Multiple(() =>
        {
            Assert.That(updater.State, Is.EqualTo(UpdateState.Failed));
            Assert.That(http.Requested, Is.EqualTo(new[] { latestUrl.ToString() }), "Not downloaded");
        });
    }

    [Test]
    public async Task Check_BuildThatCantInstall_SaysWhatIsOutWithoutDownloading()
    {
        PublishRelease("v1.4.0");
        installer.CanInstall = false;
        var updater = Updater();

        await updater.CheckAsync();

        Assert.Multiple(() =>
        {
            Assert.That(updater.State, Is.EqualTo(UpdateState.NotInstalled));
            Assert.That(updater.Available, Is.EqualTo(new Version(1, 4, 0)));
            Assert.That(http.Requested, Is.EqualTo(new[] { latestUrl.ToString() }));
        });
    }

    [Test]
    public async Task Check_GitHubUnreachable_Fails()
    {
        var updater = Updater(); // No responses: every request is a 404.

        await updater.CheckAsync();

        Assert.That(updater.State, Is.EqualTo(UpdateState.Failed));
    }

    [Test]
    public async Task Check_InstallFails_FailsWithoutQuitting()
    {
        PublishRelease("v1.4.0");
        installer.Fails = true;
        var updater = Updater();

        await updater.CheckAsync();

        Assert.Multiple(() =>
        {
            Assert.That(updater.State, Is.EqualTo(UpdateState.Failed));
            Assert.That(quits, Is.Zero);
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

        Assert.That(states, Is.EqualTo(new[] { UpdateState.Checking, UpdateState.Downloading, UpdateState.Installing }));
    }

    [TestCase(UpdateState.NotChecked, false, "Check for updates (you have 1.3.0)")]
    [TestCase(UpdateState.Checking, true, "Checking for Updates (you have 1.3.0)…")]
    [TestCase(UpdateState.UpToDate, false, "Check for updates (1.3.0, up to date)")]
    [TestCase(UpdateState.Installing, false, "Updating from 1.3.0 to 1.4.0…")]
    [TestCase(UpdateState.NotInstalled, true, "Check for Updates (you have 1.3.0; 1.4.0 is out, but this build doesn't install it)")]
    [TestCase(UpdateState.Failed, false, "Check for updates (you have 1.3.0; the last check failed)")]
    public async Task MenuText(UpdateState state, bool titleCase, string expected)
    {
        PublishRelease(state is UpdateState.UpToDate ? "v1.3.0" : "v1.4.0");
        installer.CanInstall = state is not UpdateState.NotInstalled;
        installer.Fails = state is UpdateState.Failed;
        var updater = Updater();
        string? text = null;
        updater.Changed += () =>
        {
            if (updater.State == state)
                text = updater.MenuText(titleCase);
        };
        if (state is UpdateState.NotChecked)
            text = updater.MenuText(titleCase);

        await updater.CheckAsync();

        Assert.That(text, Is.EqualTo(expected));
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
