namespace BatteryMeter.Batteries;

/// <summary>Reads every source and keeps the latest devices. Used from the UI thread only.</summary>
internal sealed class BatteryMonitor(IReadOnlyList<IBatterySource> sources)
{
    static readonly DeviceKind[] kindOrder = [DeviceKind.Keyboard, DeviceKind.Mouse, DeviceKind.Headset, DeviceKind.Gamepad, DeviceKind.Other, DeviceKind.Unknown];

    Task refreshing = Task.CompletedTask;

    /// <summary>Keyboards first, then mice, headsets, gamepads and the rest; by name within each kind.</summary>
    public IReadOnlyList<DeviceBattery> Devices { get; private set; } = [];
    public bool IsRefreshing { get; private set; }

    /// <summary>Raised on the thread that called <see cref="RefreshAsync"/> when a refresh starts and when it ends.</summary>
    public event Action? Changed;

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
            Devices = perSource.SelectMany(devices => devices)
                .OrderBy(device => Array.IndexOf(kindOrder, device.Kind))
                .ThenBy(device => device.Name, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }
        finally
        {
            IsRefreshing = false;
            Changed?.Invoke();
        }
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
