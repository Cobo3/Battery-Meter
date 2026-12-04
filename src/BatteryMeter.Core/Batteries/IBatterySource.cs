namespace BatteryMeter.Batteries;

/// <summary>One way of finding devices and reading their batteries (a vendor protocol, a Windows API...).</summary>
public interface IBatterySource
{
    /// <summary>The devices this source can reach right now. Devices that are off or asleep are simply missing.</summary>
    Task<IReadOnlyList<DeviceBattery>> ReadAsync(CancellationToken cancellation);
}
