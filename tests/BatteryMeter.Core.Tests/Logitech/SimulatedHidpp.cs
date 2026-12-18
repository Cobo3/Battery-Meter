using BatteryMeter.Logitech;

namespace BatteryMeter.Tests.Logitech;

/// <summary>
/// A receiver or direct-connection interface with simulated HID++ 2.0 devices behind it.
/// Replies synchronously, the way the real hardware would, including the errors.
/// </summary>
sealed class SimulatedHidpp : IHidppTransport
{
    public const byte ErrorUnknownDevice = 0x08;
    public const byte ErrorInvalidFunction = 0x07;

    readonly Dictionary<byte, SimulatedDevice> devices = [];

    public bool SupportsLongReports { get; init; } = true;
    public event Action<byte[]>? ReportReceived;
    public List<byte[]> Written { get; } = [];

    public SimulatedHidpp With(byte index, SimulatedDevice device)
    {
        devices[index] = device;
        return this;
    }

    public void Write(byte[] request)
    {
        Written.Add(request);
        if (!devices.TryGetValue(request[1], out var device))
        {
            // Receivers answer for empty slots, and for themselves, with a short HID++ 1.0 error.
            ReportReceived?.Invoke([HidppReport.ShortId, request[1], 0x8F, request[2], request[3], ErrorUnknownDevice, 0]);
            return;
        }

        if (device.Reply(request[2], (byte)(request[3] >> 4), request[HidppReport.HeaderLength..]) is { } parameters)
        {
            var reply = new byte[HidppReport.LongLength];
            request.AsSpan(0, HidppReport.HeaderLength).CopyTo(reply);
            reply[0] = HidppReport.LongId;
            parameters.CopyTo(reply, HidppReport.HeaderLength);
            ReportReceived?.Invoke(reply);
        }
        else
            ReportReceived?.Invoke([HidppReport.LongId, request[1], 0xFF, request[2], request[3], ErrorInvalidFunction, .. new byte[14]]);
    }

    public void Send(byte[] report) => ReportReceived?.Invoke(report);

    public void Dispose() { }
}

/// <summary>A HID++ 2.0 device with the given features, at indices in the order given.</summary>
sealed class SimulatedDevice
{
    readonly List<ushort> features = [0x0000];
    string? name;
    byte type;
    uint unitId;
    readonly Dictionary<ushort, byte[]> batteryReplies = [];

    /// <summary>Has feature 0x0003, so it reports its own unit id.</summary>
    public SimulatedDevice WithUnitId(uint id)
    {
        features.Add(0x0003);
        unitId = id;
        return this;
    }

    /// <summary>Has feature 0x0005, so it reports its own name and type.</summary>
    public SimulatedDevice Named(string deviceName, byte deviceType)
    {
        features.Add(0x0005);
        name = deviceName;
        type = deviceType;
        return this;
    }

    public SimulatedDevice WithBattery(ushort feature, params byte[] reply)
    {
        features.Add(feature);
        batteryReplies[feature] = reply;
        return this;
    }

    public bool IsAsleep { get; set; }

    /// <returns>The reply parameters, or null for an error reply.</returns>
    public byte[]? Reply(byte featureIndex, byte function, byte[] parameters)
    {
        if (IsAsleep || featureIndex >= features.Count)
            return null;

        return features[featureIndex] switch
        {
            0x0000 when function == 0 => [(byte)Math.Max(0, features.IndexOf((ushort)(parameters[0] << 8 | parameters[1]))), 0, 0],
            0x0000 when function == 1 => [4, 2, parameters[2]],
            // getDeviceInfo: entity count, unit id, transports, model ids (an MX Master 4 on Bolt), extended model id, capabilities.
            0x0003 when function == 0 => [3, (byte)(unitId >> 24), (byte)(unitId >> 16), (byte)(unitId >> 8), (byte)unitId, 0x00, 0x0E, 0xB0, 0x42, 0, 0, 0, 0, 0, 0],
            0x0005 when function == 0 => [(byte)name!.Length],
            0x0005 when function == 1 => System.Text.Encoding.ASCII.GetBytes(name!.PadRight(name.Length + 16, '\0').Substring(parameters[0], 16)),
            0x0005 when function == 2 => [type],
            var feature when batteryReplies.TryGetValue(feature, out var reply) && function == HidppBatteryFeatures.ReadFunction(feature) => reply,
            _ => null,
        };
    }
}
