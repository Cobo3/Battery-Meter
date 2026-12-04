namespace BatteryMeter.Logitech;

/// <summary>Raw HID++ reports to and from one USB interface (a receiver or a directly connected device).</summary>
internal interface IHidppTransport : IDisposable
{
    /// <summary>Whether <see cref="Write"/> takes 20-byte long reports; otherwise only 7-byte short ones.</summary>
    bool SupportsLongReports { get; }

    void Write(byte[] report);

    /// <summary>Every HID++ report the interface sends: replies to anyone's requests and notifications. Raised on any thread.</summary>
    event Action<byte[]> ReportReceived;
}
