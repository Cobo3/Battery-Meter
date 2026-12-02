using BatteryMeter.Batteries;

namespace BatteryMeter.Tests.Batteries;

public class BatteryMonitorTests
{
    static DeviceBattery Device(string name, DeviceKind kind = DeviceKind.Mouse, int percent = 50) =>
        new(name, name, kind, new BatteryReading(percent, ChargeState.Discharging));

    [Test]
    public async Task Refresh_CombinesSourcesKindsFirstThenByName()
    {
        var monitor = new BatteryMonitor(
        [
            new SwitchableSource(Device("Zeta mouse"), Device("Earbuds", DeviceKind.Unknown)),
            new SwitchableSource(Device("Headset", DeviceKind.Headset), Device("alpha mouse"), Device("Keyboard", DeviceKind.Keyboard)),
        ], new ManualTime());

        await monitor.RefreshAsync();

        Assert.That(monitor.Devices.Select(device => device.Device.Name), Is.EqualTo(new[] { "Keyboard", "alpha mouse", "Zeta mouse", "Headset", "Earbuds" }));
    }

    [Test]
    public async Task Refresh_FailingSource_OthersStillShow()
    {
        var monitor = new BatteryMonitor([new FailingSource(), new SwitchableSource(Device("Mouse"))], new ManualTime());

        await monitor.RefreshAsync();

        Assert.That(monitor.Devices.Select(device => device.Device.Name), Is.EqualTo(new[] { "Mouse" }));
    }

    [Test]
    public async Task Refresh_DeviceFound_IsConnectedAndSeenNow()
    {
        var time = new ManualTime();
        var monitor = new BatteryMonitor([new SwitchableSource(Device("Mouse"))], time);

        await monitor.RefreshAsync();

        Assert.That(monitor.Devices, Is.EqualTo(new[] { new MonitoredDevice(Device("Mouse"), time.Now, IsConnected: true) }));
    }

    [Test]
    public async Task Refresh_DeviceGoneToSleep_StaysWithItsLastReadingAndTime()
    {
        var time = new ManualTime();
        var source = new SwitchableSource(Device("Mouse", percent: 45));
        var monitor = new BatteryMonitor([source], time);
        await monitor.RefreshAsync();
        var seenAt = time.Now;

        source.Devices = [];
        time.Now += TimeSpan.FromMinutes(10);
        await monitor.RefreshAsync();

        Assert.That(monitor.Devices, Is.EqualTo(new[] { new MonitoredDevice(Device("Mouse", percent: 45), seenAt, IsConnected: false) }));
    }

    [Test]
    public async Task Refresh_DeviceBackAfterSleeping_IsConnectedWithTheNewReading()
    {
        var time = new ManualTime();
        var source = new SwitchableSource(Device("Mouse", percent: 45));
        var monitor = new BatteryMonitor([source], time);
        await monitor.RefreshAsync();
        source.Devices = [];
        await monitor.RefreshAsync();

        source.Devices = [Device("Mouse", percent: 40)];
        time.Now += TimeSpan.FromMinutes(10);
        await monitor.RefreshAsync();

        Assert.That(monitor.Devices, Is.EqualTo(new[] { new MonitoredDevice(Device("Mouse", percent: 40), time.Now, IsConnected: true) }));
    }

    [Test]
    public async Task Refresh_DisconnectedDevice_KeepsItsPlaceInTheOrder()
    {
        var source = new SwitchableSource(Device("Keyboard", DeviceKind.Keyboard), Device("Mouse"));
        var monitor = new BatteryMonitor([source], new ManualTime());
        await monitor.RefreshAsync();

        source.Devices = [Device("Mouse")];
        await monitor.RefreshAsync();

        Assert.That(monitor.Devices.Select(device => (device.Device.Name, device.IsConnected)), Is.EqualTo(new[] { ("Keyboard", false), ("Mouse", true) }));
    }

    [Test]
    public async Task Refresh_WhileRefreshing_JoinsTheRefreshInProgress()
    {
        var source = new GatedSource();
        var monitor = new BatteryMonitor([source], new ManualTime());

        var first = monitor.RefreshAsync();
        var second = monitor.RefreshAsync();
        source.Gate.SetResult();
        await Task.WhenAll(first, second);

        Assert.That(source.Reads, Is.EqualTo(1));
    }

    [Test]
    public async Task Refresh_AfterARefreshEnded_ReadsAgain()
    {
        var source = new GatedSource();
        source.Gate.SetResult();
        var monitor = new BatteryMonitor([source], new ManualTime());

        await monitor.RefreshAsync();
        await monitor.RefreshAsync();

        Assert.That(source.Reads, Is.EqualTo(2));
    }

    [Test]
    public async Task Refresh_ReportsStartAndEnd()
    {
        var monitor = new BatteryMonitor([new SwitchableSource(Device("Mouse"))], new ManualTime());
        var seen = new List<(bool IsRefreshing, int Devices)>();
        monitor.Changed += () => seen.Add((monitor.IsRefreshing, monitor.Devices.Count));

        await monitor.RefreshAsync();

        Assert.That(seen, Is.EqualTo(new[] { (true, 0), (false, 1) }));
    }

    sealed class SwitchableSource(params DeviceBattery[] devices) : IBatterySource
    {
        public DeviceBattery[] Devices { get; set; } = devices;

        public Task<IReadOnlyList<DeviceBattery>> ReadAsync(CancellationToken cancellation) => Task.FromResult<IReadOnlyList<DeviceBattery>>(Devices);
    }

    sealed class FailingSource : IBatterySource
    {
        public Task<IReadOnlyList<DeviceBattery>> ReadAsync(CancellationToken cancellation) => throw new InvalidOperationException("Unplugged");
    }

    sealed class GatedSource : IBatterySource
    {
        public TaskCompletionSource Gate { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public int Reads;

        public async Task<IReadOnlyList<DeviceBattery>> ReadAsync(CancellationToken cancellation)
        {
            Interlocked.Increment(ref Reads);
            await Gate.Task;
            return [];
        }
    }
}
