using BatteryMeter.Logitech;

namespace BatteryMeter.Tests.Logitech;

public class HidppChannelTests
{
    static readonly TimeSpan shortTimeout = TimeSpan.FromMilliseconds(100);

    [Test]
    public async Task Request_DeviceReplies_ReturnsReplyParameters()
    {
        var transport = new SimulatedHidpp().With(0x01, new SimulatedDevice());
        using var channel = new HidppChannel(transport, shortTimeout);

        var reply = await channel.RequestAsync(0x01, 0x00, 1, [0, 0, 0x5A], CancellationToken.None);

        Assert.That(reply[..3], Is.EqualTo(new byte[] { 4, 2, 0x5A }));
    }

    [Test]
    public void Request_DeviceRefuses_ThrowsWithErrorCode()
    {
        using var channel = new HidppChannel(new SimulatedHidpp(), shortTimeout);

        var error = Assert.ThrowsAsync<HidppErrorException>(() => channel.RequestAsync(0x01, 0x00, 1, [], CancellationToken.None));

        Assert.That(error.ErrorCode, Is.EqualTo(SimulatedHidpp.ErrorUnknownDevice));
    }

    [Test]
    public void Request_NothingReplies_TimesOut()
    {
        using var channel = new HidppChannel(new SilentTransport(), shortTimeout);

        Assert.ThrowsAsync<TimeoutException>(() => channel.RequestAsync(0x01, 0x00, 1, [], CancellationToken.None));
    }

    [Test]
    public async Task Request_ReplyForOtherSoftwareArrivesFirst_WaitsForOurs()
    {
        var transport = new ReplyingTransport(request =>
        [
            [request[0], request[1], request[2], (byte)(request[3] & 0xF0 | 0x01), 11],
            [request[0], request[1], request[2], request[3], 22],
        ]);
        using var channel = new HidppChannel(transport, shortTimeout);

        var reply = await channel.RequestAsync(0x01, 0x02, 0, [], CancellationToken.None);

        Assert.That(reply[0], Is.EqualTo(22));
    }

    [Test]
    public async Task Request_TransportWithoutLongReports_SendsShortReport()
    {
        var transport = new SimulatedHidpp { SupportsLongReports = false }.With(0x01, new SimulatedDevice());
        using var channel = new HidppChannel(transport, shortTimeout);

        await channel.RequestAsync(0x01, 0x00, 1, [], CancellationToken.None);

        var request = transport.Written.Single();
        Assert.That((request.Length, request[0]), Is.EqualTo((HidppReport.ShortLength, HidppReport.ShortId)));
    }

    sealed class SilentTransport : IHidppTransport
    {
        public bool SupportsLongReports => true;
        public event Action<byte[]>? ReportReceived { add { } remove { } }
        public void Write(byte[] report) { }
        public void Dispose() { }
    }

    sealed class ReplyingTransport(Func<byte[], byte[][]> replies) : IHidppTransport
    {
        public bool SupportsLongReports => true;
        public event Action<byte[]>? ReportReceived;
        public void Write(byte[] report)
        {
            foreach (var reply in replies(report))
                ReportReceived?.Invoke(reply);
        }
        public void Dispose() { }
    }
}
