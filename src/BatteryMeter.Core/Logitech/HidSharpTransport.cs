using System.Text.RegularExpressions;
using HidSharp;

namespace BatteryMeter.Logitech;

/// <summary>
/// HID++ over the OS's HID stack. Windows splits a USB interface into one HID device per top-level
/// collection, and HID++ uses two of them: one for short reports and one for long reports.
/// This transport writes to one and listens to both, since a receiver answers some long
/// requests (e.g. for an empty slot) with a short error. macOS keeps the interface whole: one
/// device carries both reports, so it is both collections at once and opened once.
/// </summary>
internal sealed partial class HidSharpTransport : IHidppTransport
{
    public const int LogitechVendorId = 0x046D;

    readonly HidStream writeStream;
    readonly List<HidStream> streams = [];
    readonly CancellationTokenSource stopReading = new();

    public bool SupportsLongReports { get; }
    public event Action<byte[]>? ReportReceived;

    HidSharpTransport(HidppInterface hidppInterface)
    {
        try
        {
            foreach (var collection in hidppInterface.Collections)
            {
                var stream = collection.Open();
                stream.ReadTimeout = Timeout.Infinite;
                streams.Add(stream);
                _ = Task.Run(() => ReadLoop(stream, collection.GetMaxInputReportLength()));
            }
        }
        catch
        {
            Dispose();
            throw;
        }

        SupportsLongReports = hidppInterface.LongCollection is not null;
        var writeCollection = hidppInterface.LongCollection ?? hidppInterface.ShortCollection!;
        writeStream = streams[hidppInterface.Collections.IndexOf(writeCollection)];
    }

    public static HidSharpTransport Open(HidppInterface hidppInterface) => new(hidppInterface);

    /// <summary>The Logitech USB interfaces that speak HID++: receivers and directly connected devices.</summary>
    public static IReadOnlyList<HidppInterface> FindInterfaces()
    {
        var byInterface = new Dictionary<string, (HidDevice? Short, HidDevice? Long)>();
        foreach (var device in DeviceList.Local.GetHidDevices(LogitechVendorId))
        {
            var outputReportIds = OutputReportIds(device);
            var isShort = outputReportIds.Contains(HidppReport.ShortId);
            var isLong = outputReportIds.Contains(HidppReport.LongId);
            if (!isShort && !isLong)
                continue;

            var key = InterfaceKey(device.DevicePath);
            byInterface.TryGetValue(key, out var pair);
            byInterface[key] = (isShort ? device : pair.Short, isLong ? device : pair.Long);
        }

        return byInterface
            .Select(entry => new HidppInterface(entry.Key, ProductName(entry.Value.Long ?? entry.Value.Short!), entry.Value.Short, entry.Value.Long))
            .ToList();
    }

    /// <summary>
    /// What the collections of one USB interface have in common in their Windows device paths:
    /// everything but the collection number and the trailing instance number. Other paths (macOS
    /// IOService paths, one per interface already) are their own key.
    /// <c>\\?\hid#vid_046d&amp;pid_c548&amp;mi_02&amp;col01#8&amp;27d3c5f7&amp;0&amp;0000#{guid}</c>
    /// becomes <c>vid_046d&amp;pid_c548&amp;mi_02#8&amp;27d3c5f7&amp;0</c>.
    /// </summary>
    internal static string InterfaceKey(string devicePath)
    {
        var match = InterfacePathPattern().Match(devicePath);
        return match.Success
            ? $"{match.Groups["hardware"].Value}#{match.Groups["instance"].Value}".ToLowerInvariant()
            : devicePath.ToLowerInvariant();
    }

    [GeneratedRegex(@"hid#(?<hardware>[^#]+?)(&col[0-9a-f]+)?#(?<instance>[^#]+)&[0-9a-f]+#", RegexOptions.IgnoreCase)]
    private static partial Regex InterfacePathPattern();

    static HashSet<byte> OutputReportIds(HidDevice device)
    {
        try
        {
            return device.GetReportDescriptor().OutputReports.Select(report => report.ReportID).ToHashSet();
        }
        catch
        {
            return []; // Some system collections cannot be inspected; they are never HID++ ones.
        }
    }

    static string ProductName(HidDevice device)
    {
        try
        {
            return device.GetProductName();
        }
        catch
        {
            return $"Logitech {device.ProductID:X4}";
        }
    }

    public void Write(byte[] report) => writeStream.Write(report);

    void ReadLoop(HidStream stream, int reportLength)
    {
        var buffer = new byte[reportLength];
        while (!stopReading.IsCancellationRequested)
        {
            int read;
            try
            {
                read = stream.Read(buffer, 0, buffer.Length);
            }
            catch (Exception) when (stopReading.IsCancellationRequested)
            {
                return;
            }
            catch (TimeoutException)
            {
                continue;
            }
            catch (Exception)
            {
                return; // Unplugged. Requests will time out.
            }

            if (read > 0 && HidppReport.IsHidpp(buffer.AsSpan(0, read)))
                ReportReceived?.Invoke(buffer[..read]);
        }
    }

    public void Dispose()
    {
        stopReading.Cancel();
        foreach (var stream in streams)
            stream.Dispose();
    }
}

/// <param name="Key">Identifies the USB interface while it stays plugged in the same port.</param>
internal sealed record HidppInterface(string Key, string ProductName, HidDevice? ShortCollection, HidDevice? LongCollection)
{
    /// <summary>The HID devices to open: one on macOS, where the same device has both reports.</summary>
    public List<HidDevice> Collections { get; } = new[] { ShortCollection, LongCollection }.OfType<HidDevice>().Distinct().ToList();
}
