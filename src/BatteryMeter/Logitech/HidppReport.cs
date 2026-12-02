namespace BatteryMeter.Logitech;

/// <summary>
/// Logitech HID++ wire format:
/// <c>[reportId, deviceIndex, featureIndex, function &lt;&lt; 4 | softwareId, parameters...]</c>.
/// </summary>
internal static class HidppReport
{
    public const byte ShortId = 0x10;
    public const byte LongId = 0x11;
    public const int ShortLength = 7;
    public const int LongLength = 20;

    /// <summary>Header bytes before the parameters: report id, device index, feature index, function/software id.</summary>
    public const int HeaderLength = 4;

    // An error reply replaces the feature index with one of these and moves the request's
    // feature index and function byte one position to the right, followed by the error code.
    const byte Hidpp10Error = 0x8F;
    const byte Hidpp20Error = 0xFF;

    public static byte[] Build(bool isLong, byte deviceIndex, byte featureIndex, byte function, byte softwareId, ReadOnlySpan<byte> parameters)
    {
        var report = new byte[isLong ? LongLength : ShortLength];
        if (parameters.Length > report.Length - HeaderLength)
            throw new ArgumentException($"{parameters.Length} parameter bytes do not fit in a {report.Length}-byte report.", nameof(parameters));

        report[0] = isLong ? LongId : ShortId;
        report[1] = deviceIndex;
        report[2] = featureIndex;
        report[3] = (byte)(function << 4 | softwareId & 0x0F);
        parameters.CopyTo(report.AsSpan(HeaderLength));
        return report;
    }

    public static bool IsHidpp(ReadOnlySpan<byte> report) =>
        report.Length >= HeaderLength && report[0] is ShortId or LongId;

    public static bool IsReplyTo(ReadOnlySpan<byte> reply, ReadOnlySpan<byte> request) =>
        IsHidpp(reply) && reply[1] == request[1] && reply[2] == request[2] && reply[3] == request[3];

    public static bool IsErrorFor(ReadOnlySpan<byte> reply, ReadOnlySpan<byte> request, out byte errorCode)
    {
        errorCode = 0;
        if (!IsHidpp(reply) || reply.Length < 6 || reply[1] != request[1] || reply[2] is not (Hidpp10Error or Hidpp20Error))
            return false;
        if (reply[3] != request[2] || reply[4] != request[3])
            return false;
        errorCode = reply[5];
        return true;
    }
}
