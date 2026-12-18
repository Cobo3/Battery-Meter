using System.Text;
using BatteryMeter.Batteries;

namespace BatteryMeter.Logitech;

/// <summary>A HID++ 2.0 device: one behind a receiver (index 1-6) or a directly connected one (index 0xFF).</summary>
internal sealed class HidppDevice(HidppChannel channel, byte index)
{
    public const byte DirectIndex = 0xFF;

    const byte RootFeatureIndex = 0x00;
    const byte RootGetFeature = 0;
    const byte RootGetProtocolVersion = 1;
    const ushort DeviceInformation = 0x0003;
    const ushort DeviceNameAndType = 0x0005;

    readonly Dictionary<ushort, byte?> featureIndices = [];

    public byte Index => index;

    /// <summary>
    /// False for anything that cannot be queried now: nothing paired at this index, a device that is
    /// off or asleep, or a receiver itself (receivers only speak HID++ 1.0).
    /// </summary>
    public async Task<bool> IsReachableHidpp20Async(CancellationToken cancellation)
    {
        try
        {
            var reply = await channel.RequestAsync(index, RootFeatureIndex, RootGetProtocolVersion, [0, 0, 0], cancellation);
            return reply[0] >= 2;
        }
        catch (Exception e) when (e is HidppErrorException or TimeoutException)
        {
            return false;
        }
    }

    /// <summary>
    /// The device's own serial, from feature 0x0003 (Device Information), as 8 hex digits: the same whichever
    /// receiver slot or connection the device answers from. Null if the device has none to give.
    /// </summary>
    public async Task<string?> GetUnitIdAsync(CancellationToken cancellation)
    {
        if (await FindFeatureAsync(DeviceInformation, cancellation) is not { } feature)
            return null;

        // getDeviceInfo: entity count, then the unit id.
        var unitId = (await channel.RequestAsync(index, feature, 0, [], cancellation)).AsSpan(1, 4);
        return unitId.ContainsAnyExcept((byte)0) ? Convert.ToHexString(unitId) : null;
    }

    public async Task<string?> GetNameAsync(CancellationToken cancellation)
    {
        if (await FindFeatureAsync(DeviceNameAndType, cancellation) is not { } feature)
            return null;

        var length = (await channel.RequestAsync(index, feature, 0, [], cancellation))[0];
        var name = new StringBuilder(length);
        while (name.Length < length)
        {
            var chunk = await channel.RequestAsync(index, feature, 1, [(byte)name.Length], cancellation);
            var take = Math.Min(chunk.Length, length - name.Length);
            name.Append(Encoding.ASCII.GetString(chunk, 0, take));
        }
        return name.ToString().TrimEnd('\0').Trim();
    }

    public async Task<DeviceKind> GetKindAsync(CancellationToken cancellation)
    {
        if (await FindFeatureAsync(DeviceNameAndType, cancellation) is not { } feature)
            return DeviceKind.Unknown;

        var type = (await channel.RequestAsync(index, feature, 2, [], cancellation))[0];
        return type switch
        {
            0 or 2 => DeviceKind.Keyboard, // keyboard, numpad
            3 or 4 or 5 => DeviceKind.Mouse, // mouse, trackpad, trackball
            8 => DeviceKind.Headset,
            12 => DeviceKind.Gamepad,
            _ => DeviceKind.Other,
        };
    }

    public async Task<BatteryReading?> GetBatteryAsync(CancellationToken cancellation)
    {
        foreach (var batteryFeature in HidppBatteryFeatures.All)
        {
            if (await FindFeatureAsync(batteryFeature, cancellation) is not { } feature)
                continue;

            var reply = await channel.RequestAsync(index, feature, HidppBatteryFeatures.ReadFunction(batteryFeature), [], cancellation);
            return HidppBatteryFeatures.Decode(batteryFeature, reply);
        }
        return null;
    }

    /// <returns>Where the device keeps the feature, or null if it does not have it.</returns>
    async Task<byte?> FindFeatureAsync(ushort featureId, CancellationToken cancellation)
    {
        if (featureIndices.TryGetValue(featureId, out var known))
            return known;

        var reply = await channel.RequestAsync(index, RootFeatureIndex, RootGetFeature, [(byte)(featureId >> 8), (byte)featureId], cancellation);
        byte? found = reply[0] == 0 ? null : reply[0];
        featureIndices[featureId] = found;
        return found;
    }
}
