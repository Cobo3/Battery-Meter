using BatteryMeter.Batteries;
using Windows.Devices.Enumeration;

namespace BatteryMeter.Bluetooth;

/// <summary>
/// Bluetooth devices whose battery Windows itself tracks: the percentage shown in
/// Settings > Bluetooth &amp; devices. Covers Bluetooth LE devices with the standard Battery
/// Service and classic headsets that report it over hands-free.
/// </summary>
/// <remarks>
/// Windows doesn't keep the level on the same node for both: an LE device has it on its own device
/// node, a classic headset on its Hands-Free AG node, which is in the System class. Every node of one
/// physical device shares its container, so the battery is looked up across the container.
/// </remarks>
internal sealed class BluetoothBatterySource : IBatterySource
{
    // DEVPKEY_Bluetooth_Battery: not named in the Windows SDK headers, so only usable by GUID.
    const string BatteryPercentKey = "{104EA319-6EE2-4701-BD47-8DDBF425BBE5} 2";
    // DEVPKEY_Device_DevNodeStatus
    const string DevNodeStatusKey = "{4340A6C5-93FA-4706-972C-7B648008A5A7} 2";
    const string ContainerIdKey = "System.Devices.ContainerId";
    const string BluetoothClassGuid = "{e0cbf06c-cd8b-4647-bb8a-263b43f0f974}";
    const string Present = "System.Devices.Present:=System.StructuredQueryType.Boolean#True";

    public async Task<IReadOnlyList<DeviceBattery>> ReadAsync(CancellationToken cancellation)
    {
        var bluetoothNodes = await FindAsync($"System.Devices.ClassGuid:=\"{BluetoothClassGuid}\" AND {Present}", cancellation);
        var containers = bluetoothNodes.Where(node => node.IsBluetoothDevice).Select(node => node.Container).OfType<Guid>().Distinct().ToList();
        if (containers.Count == 0)
            return [];

        var anyOfThem = string.Join(" OR ", containers.Select(container => $"{ContainerIdKey}:=\"{container:B}\""));
        return Batteries(await FindAsync($"({anyOfThem}) AND {Present}", cancellation));
    }

    /// <summary>
    /// One battery per connected Bluetooth device, from any connected node of its container.
    /// </summary>
    internal static IReadOnlyList<DeviceBattery> Batteries(IEnumerable<BluetoothNode> nodes)
    {
        var batteries = new List<DeviceBattery>();
        foreach (var container in nodes.Where(node => node.Container != null).GroupBy(node => node.Container))
        {
            var device = container.FirstOrDefault(node => node.IsBluetoothDevice && node.IsConnected);
            var level = container.Where(node => node.IsConnected).OrderByDescending(node => node == device).Select(node => node.Battery).FirstOrDefault(battery => battery != null);
            if (device != null && level != null)
                batteries.Add(new DeviceBattery($"bluetooth:{container.Key:D}", device.Name, DeviceKind.Unknown, new BatteryReading(level.Value, ChargeState.Unknown)));
        }
        return batteries;
    }

    static async Task<IEnumerable<BluetoothNode>> FindAsync(string query, CancellationToken cancellation)
    {
        var found = await DeviceInformation.FindAllAsync(query, [BatteryPercentKey, DevNodeStatusKey, ContainerIdKey], DeviceInformationKind.Device).AsTask(cancellation);
        return found.Select(device => new BluetoothNode(
            device.Id,
            device.Name,
            device.Properties.TryGetValue(ContainerIdKey, out var container) ? container as Guid? : null,
            device.Properties.TryGetValue(DevNodeStatusKey, out var status) ? status as uint? : null,
            device.Properties.TryGetValue(BatteryPercentKey, out var percent) ? percent as byte? : null));
    }
}

/// <summary>A device node (one of several a physical device has: services, profiles...) as Windows lists it.</summary>
/// <param name="Id">The device instance id.</param>
/// <param name="Status">DEVPKEY_Device_DevNodeStatus; null when Windows didn't give one.</param>
/// <param name="Battery">DEVPKEY_Bluetooth_Battery, a percentage; null when the node doesn't have one.</param>
internal sealed record BluetoothNode(string Id, string Name, Guid? Container, uint? Status, byte? Battery)
{
    /// <summary>The node that stands for the device itself (the one named after it), not one of its services.</summary>
    public bool IsBluetoothDevice =>
        Id.StartsWith(@"BTHENUM\DEV_", StringComparison.OrdinalIgnoreCase) || Id.StartsWith(@"BTHLE\DEV_", StringComparison.OrdinalIgnoreCase);

    public bool IsConnected => Status is { } status && DevNode.IsConnected(status);
}

internal static class DevNode
{
    /// <summary>
    /// DN_DEVICE_DISCONNECTED. Windows keeps paired Bluetooth devices present while they are out of
    /// range or off, with the last battery level they reported; this flag tells those apart.
    /// </summary>
    const uint DeviceDisconnected = 0x02000000;

    public static bool IsConnected(uint devNodeStatus) => (devNodeStatus & DeviceDisconnected) == 0;
}
