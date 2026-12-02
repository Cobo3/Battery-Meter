using BatteryMeter.Batteries;
using Windows.Devices.Enumeration;

namespace BatteryMeter.Bluetooth;

/// <summary>
/// Bluetooth devices whose battery Windows itself tracks: the percentage shown in
/// Settings > Bluetooth &amp; devices. Covers Bluetooth LE devices with the standard Battery
/// Service and classic headsets that report it over hands-free.
/// </summary>
internal sealed class BluetoothBatterySource : IBatterySource
{
    // DEVPKEY_Bluetooth_Battery: not named in the Windows SDK headers, so only usable by GUID.
    const string BatteryPercentKey = "{104EA319-6EE2-4701-BD47-8DDBF425BBE5} 2";
    // DEVPKEY_Device_DevNodeStatus
    const string DevNodeStatusKey = "{4340A6C5-93FA-4706-972C-7B648008A5A7} 2";
    const string BluetoothClassGuid = "{e0cbf06c-cd8b-4647-bb8a-263b43f0f974}";

    public async Task<IReadOnlyList<DeviceBattery>> ReadAsync(CancellationToken cancellation)
    {
        var query = $"System.Devices.ClassGuid:=\"{BluetoothClassGuid}\" AND System.Devices.Present:=System.StructuredQueryType.Boolean#True";
        var devices = await DeviceInformation.FindAllAsync(query, [BatteryPercentKey, DevNodeStatusKey], DeviceInformationKind.Device).AsTask(cancellation);

        var batteries = new List<DeviceBattery>();
        foreach (var device in devices)
        {
            if (device.Properties.TryGetValue(BatteryPercentKey, out var percent) && percent is byte level
                && device.Properties.TryGetValue(DevNodeStatusKey, out var status) && status is uint devNodeStatus
                && DevNode.IsConnected(devNodeStatus))
                batteries.Add(new DeviceBattery($"bluetooth:{device.Id}", device.Name, DeviceKind.Unknown, new BatteryReading(level, ChargeState.Unknown)));
        }
        return batteries;
    }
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
