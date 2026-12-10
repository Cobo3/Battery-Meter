namespace BatteryMeter.Batteries;

/// <param name="IsConnected">
/// False for a device seen earlier that the last refresh did not reach (asleep, off, out of range):
/// its battery is the last one read, at <paramref name="LastSeen"/>.
/// </param>
public sealed record MonitoredDevice(DeviceBattery Device, DateTimeOffset LastSeen, bool IsConnected = true);

/// <summary>
/// Reads every source and keeps the devices found, including the ones seen earlier that cannot be
/// reached now. Used from the UI thread only.
/// </summary>
internal sealed class BatteryMonitor(IReadOnlyList<IBatterySource> sources, TimeProvider time)
{
    static readonly DeviceKind[] kindOrder = [DeviceKind.Keyboard, DeviceKind.Mouse, DeviceKind.Headset, DeviceKind.Gamepad, DeviceKind.Other, DeviceKind.Unknown];

    Task refreshing = Task.CompletedTask;

    /// <summary>
    /// Keyboards first, then mice, headsets, gamepads and the rest; by name within each kind.
    /// Disconnected devices keep their place so rows don't jump around.
    /// </summary>
    public IReadOnlyList<MonitoredDevice> Devices { get; private set; } = [];
    public bool IsRefreshing { get; private set; }

    /// <summary>Raised on the thread that called <see cref="RefreshAsync"/> when a refresh starts and when it ends.</summary>
    public event Action? Changed;

    public DateTimeOffset Now => time.GetUtcNow();

    /// <summary>
    /// Joins the refresh in progress instead of starting another one: two reads at once would
    /// talk to the same devices with the same HID++ software id and take each other's replies.
    /// </summary>
    public Task RefreshAsync() => IsRefreshing ? refreshing : refreshing = RefreshCoreAsync();

    async Task RefreshCoreAsync()
    {
        IsRefreshing = true;
        Changed?.Invoke();
        try
        {
            var perSource = await Task.WhenAll(sources.Select(ReadOrNothingAsync));
            var now = time.GetUtcNow();
            var connected = perSource.SelectMany(devices => devices).Select(device => new MonitoredDevice(HoldWhileCharging(device), now)).ToList();
            var connectedIds = connected.Select(device => device.Device.Id).ToHashSet();
            var disconnected = Devices.Where(known => !connectedIds.Contains(known.Device.Id)).Select(known => known with { IsConnected = false });

            Devices = connected.Concat(disconnected)
                .OrderBy(device => Array.IndexOf(kindOrder, device.Device.Kind))
                .ThenBy(device => device.Device.Name, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }
        finally
        {
            IsRefreshing = false;
            Changed?.Invoke();
        }
    }

    /// <summary>
    /// A level estimated from the voltage is meaningless while charging: the charger raises the voltage,
    /// which then reads near full whatever the charge. Such a device keeps the level read before it was
    /// plugged in, or has none if it was charging from the start.
    /// </summary>
    DeviceBattery HoldWhileCharging(DeviceBattery device)
    {
        if (device.Battery.Accuracy != BatteryAccuracy.Voltage || device.Battery.Charge != ChargeState.Charging)
            return device;

        var before = Devices.FirstOrDefault(known => known.Device.Id == device.Id)?.Device.Battery.Percent;
        return device with { Battery = device.Battery with { Percent = before } };
    }

    /// <summary>A failing source only loses its own devices.</summary>
    static async Task<IReadOnlyList<DeviceBattery>> ReadOrNothingAsync(IBatterySource source)
    {
        try
        {
            // Off the calling thread: device discovery and opening are blocking calls.
            return await Task.Run(() => source.ReadAsync(CancellationToken.None));
        }
        catch (Exception e)
        {
            System.Diagnostics.Trace.TraceWarning($"{source.GetType().Name} failed: {e}");
            return [];
        }
    }
}
