using BatteryMeter.Batteries;

namespace BatteryMeter.Logitech;

/// <summary>Logitech devices over HID++: on receivers (Bolt, Unifying, Lightspeed) and headset dongles.</summary>
internal sealed class LogitechBatterySource : IBatterySource
{
    static readonly TimeSpan requestTimeout = TimeSpan.FromSeconds(1);
    const byte FirstReceiverSlot = 1;
    const byte LastReceiverSlot = 6;

    public async Task<IReadOnlyList<DeviceBattery>> ReadAsync(CancellationToken cancellation)
    {
        var interfaces = HidSharpTransport.FindInterfaces();
        var perInterface = await Task.WhenAll(interfaces.Select(hidppInterface => ReadInterfaceAsync(hidppInterface, cancellation)));
        return perInterface.SelectMany(devices => devices).ToList();
    }

    static async Task<IReadOnlyList<DeviceBattery>> ReadInterfaceAsync(HidppInterface hidppInterface, CancellationToken cancellation)
    {
        try
        {
            using var channel = new HidppChannel(HidSharpTransport.Open(hidppInterface), requestTimeout);
            return await ReadDevicesAsync(channel, hidppInterface.Key, hidppInterface.ProductName, cancellation);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            // Unplugged mid-read, or held exclusively by another app. Not worth failing the other interfaces.
            return [];
        }
    }

    /// <param name="interfaceKey">Makes the ids of devices without a unit id unique across receivers.</param>
    /// <param name="productName">USB product name, for devices that do not report their own name.</param>
    internal static async Task<IReadOnlyList<DeviceBattery>> ReadDevicesAsync(HidppChannel channel, string interfaceKey, string productName, CancellationToken cancellation)
    {
        var direct = new HidppDevice(channel, HidppDevice.DirectIndex);
        if (await direct.IsReachableHidpp20Async(cancellation))
            return await ReadDeviceAsync(direct, interfaceKey, productName, cancellation) is { } reading ? [reading] : [];

        // Not a device itself, so a receiver: ask each slot. A device paired more than once answers from each of its
        // slots that is connected; it is one device all the same.
        var devices = new List<DeviceBattery>();
        for (var slot = FirstReceiverSlot; slot <= LastReceiverSlot; slot++)
        {
            var paired = new HidppDevice(channel, slot);
            if (await paired.IsReachableHidpp20Async(cancellation) && await ReadDeviceAsync(paired, interfaceKey, productName, cancellation) is { } reading
                && devices.All(device => device.Id != reading.Id))
                devices.Add(reading);
        }
        return devices;
    }

    static async Task<DeviceBattery?> ReadDeviceAsync(HidppDevice device, string interfaceKey, string productName, CancellationToken cancellation)
    {
        try
        {
            if (await device.GetBatteryAsync(cancellation) is not { } battery)
                return null;

            var name = await device.GetNameAsync(cancellation) ?? productName;
            var kind = await device.GetKindAsync(cancellation);
            return new DeviceBattery(await IdOfAsync(device, interfaceKey, cancellation), name, kind, battery);
        }
        catch (Exception e) when (e is HidppErrorException or TimeoutException)
        {
            return null; // Went to sleep mid-read.
        }
    }

    /// <summary>
    /// The device's unit id, which stays the same when it is paired again in another slot, moves to another receiver
    /// or the app restarts. A device without one is told apart by where it answers.
    /// </summary>
    static async Task<string> IdOfAsync(HidppDevice device, string interfaceKey, CancellationToken cancellation) =>
        await device.GetUnitIdAsync(cancellation) is { } unitId ? $"logitech:{unitId}" : $"logitech:{interfaceKey}:{device.Index:X2}";
}
