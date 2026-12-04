namespace BatteryMeter.Logitech;

/// <summary>Request/reply over a <see cref="IHidppTransport"/>, one request at a time.</summary>
internal sealed class HidppChannel : IDisposable
{
    /// <summary>
    /// Tags our requests so their replies can be told apart from replies to other software talking
    /// to the same device (Logi Options+, G HUB). Any non-zero value works; zero means notification.
    /// </summary>
    const byte SoftwareId = 0x0B;

    readonly IHidppTransport transport;
    readonly TimeSpan timeout;
    readonly SemaphoreSlim oneRequestAtATime = new(1, 1);
    readonly Lock pendingLock = new();
    byte[]? pendingRequest;
    TaskCompletionSource<byte[]>? pendingReply;

    public HidppChannel(IHidppTransport transport, TimeSpan timeout)
    {
        this.transport = transport;
        this.timeout = timeout;
        transport.ReportReceived += OnReportReceived;
    }

    /// <returns>The reply's parameter bytes.</returns>
    /// <exception cref="HidppErrorException">The device or receiver refused the request.</exception>
    /// <exception cref="TimeoutException">Nothing replied in time.</exception>
    public async Task<byte[]> RequestAsync(byte deviceIndex, byte featureIndex, byte function, byte[] parameters, CancellationToken cancellation)
    {
        await oneRequestAtATime.WaitAsync(cancellation);
        try
        {
            var request = HidppReport.Build(transport.SupportsLongReports, deviceIndex, featureIndex, function, SoftwareId, parameters);
            var reply = new TaskCompletionSource<byte[]>(TaskCreationOptions.RunContinuationsAsynchronously);
            lock (pendingLock)
            {
                pendingRequest = request;
                pendingReply = reply;
            }

            transport.Write(request);
            try
            {
                var report = await reply.Task.WaitAsync(timeout, cancellation);
                return report[HidppReport.HeaderLength..];
            }
            catch (TimeoutException)
            {
                throw new TimeoutException($"HID++ device {deviceIndex:X2} did not reply to feature {featureIndex:X2} function {function:X}.");
            }
        }
        finally
        {
            lock (pendingLock)
            {
                pendingRequest = null;
                pendingReply = null;
            }
            oneRequestAtATime.Release();
        }
    }

    void OnReportReceived(byte[] report)
    {
        lock (pendingLock)
        {
            if (pendingRequest is null || pendingReply is null)
                return;
            if (HidppReport.IsErrorFor(report, pendingRequest, out var errorCode))
                pendingReply.TrySetException(new HidppErrorException(pendingRequest[1], errorCode));
            else if (HidppReport.IsReplyTo(report, pendingRequest))
                pendingReply.TrySetResult(report);
        }
    }

    public void Dispose()
    {
        transport.ReportReceived -= OnReportReceived;
        transport.Dispose();
        oneRequestAtATime.Dispose();
    }
}
