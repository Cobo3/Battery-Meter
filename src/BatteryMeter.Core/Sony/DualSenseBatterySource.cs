using System.Diagnostics;
using BatteryMeter.Batteries;
using HidSharp;

namespace BatteryMeter.Sony;

/// <summary>
/// PlayStation 5 controllers (DualSense, DualSense Edge), over USB or Bluetooth. Windows doesn't know
/// their battery: it is in the controller's own input reports, which this only listens to.
/// See <see cref="DualSenseReport"/> for when they carry it.
/// </summary>
internal sealed class DualSenseBatterySource : IBatterySource
{
    const int SonyVendorId = 0x054C;

    /// <summary>By product id: over Bluetooth the controller only calls itself "Wireless Controller".</summary>
    static readonly Dictionary<int, string> names = new()
    {
        [0x0CE6] = "DualSense Wireless Controller",
        [0x0DF2] = "DualSense Edge Wireless Controller",
    };

    /// <summary>A controller sends hundreds of reports a second; one that sends none is asleep or gone.</summary>
    static readonly TimeSpan listenFor = TimeSpan.FromMilliseconds(500);

    public Task<IReadOnlyList<DeviceBattery>> ReadAsync(CancellationToken cancellation)
    {
        var batteries = new List<DeviceBattery>();
        foreach (var device in DeviceList.Local.GetHidDevices(SonyVendorId))
        {
            if (names.TryGetValue(device.ProductID, out var name) && Listen(device, cancellation) is { } battery)
                batteries.Add(new DeviceBattery($"dualsense:{device.DevicePath}", name, DeviceKind.Gamepad, battery));
        }
        return Task.FromResult<IReadOnlyList<DeviceBattery>>(batteries);
    }

    static BatteryReading? Listen(HidDevice device, CancellationToken cancellation)
    {
        try
        {
            using var stream = device.Open();
            var reportLength = device.GetMaxInputReportLength();
            var buffer = new byte[reportLength];
            var listening = Stopwatch.StartNew();
            while (listening.Elapsed < listenFor && !cancellation.IsCancellationRequested)
            {
                stream.ReadTimeout = (int)Math.Max(1, (listenFor - listening.Elapsed).TotalMilliseconds);
                var read = stream.Read(buffer, 0, buffer.Length);
                if (DualSenseReport.Battery(buffer.AsSpan(0, read), reportLength) is { } battery)
                    return battery;
            }
        }
        catch (Exception e) when (e is TimeoutException or IOException or UnauthorizedAccessException)
        {
            // Asleep, gone, or held by an app that opened it exclusively.
        }
        return null;
    }
}
