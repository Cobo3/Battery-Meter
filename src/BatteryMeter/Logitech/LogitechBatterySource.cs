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

    /// <param name="interfaceKey">Makes device ids unique across receivers.</param>
    /// <param name="productName">USB product name, for devices that do not report their own name.</param>
    internal static async Task<IReadOnlyList<DeviceBattery>> ReadDevicesAsync(HidppChannel channel, string interfaceKey, string productName, CancellationToken cancellation)
    {
        var direct = new HidppDevice(channel, HidppDevice.DirectIndex);
        if (await direct.IsReachableHidpp20Async(cancellation))
            return await ReadDeviceAsync(direct, interfaceKey, productName, cancellation) is { } reading ? [reading] : [];

        // Not a device itself, so a receiver: ask each slot.
        var devices = new List<DeviceBattery>();
        for (var slot = FirstReceiverSlot; slot <= LastReceiverSlot; slot++)
        {
            var paired = new HidppDevice(channel, slot);
            if (await paired.IsReachableHidpp20Async(cancellation) && await ReadDeviceAsync(paired, interfaceKey, productName, cancellation) is { } reading)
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
            return new DeviceBattery($"logitech:{interfaceKey}:{device.Index:X2}", name, kind, battery);
        }
        catch (Exception e) when (e is HidppErrorException or TimeoutException)
        {
            return null; // Went to sleep mid-read.
        }
    }
}
