using BatteryMeter.Batteries;

namespace BatteryMeter.Tests.Batteries;

public class BatteryMonitorTests
{
    static DeviceBattery Device(string name, DeviceKind kind) => new(name, name, kind, new BatteryReading(50, ChargeState.Discharging));

    [Test]
    public async Task Refresh_CombinesSourcesKindsFirstThenByName()
    {
        var monitor = new BatteryMonitor(
        [
            new FixedSource(Device("Zeta mouse", DeviceKind.Mouse), Device("Earbuds", DeviceKind.Unknown)),
            new FixedSource(Device("Headset", DeviceKind.Headset), Device("alpha mouse", DeviceKind.Mouse), Device("Keyboard", DeviceKind.Keyboard)),
        ]);

        await monitor.RefreshAsync();

        Assert.That(monitor.Devices.Select(device => device.Name), Is.EqualTo(new[] { "Keyboard", "alpha mouse", "Zeta mouse", "Headset", "Earbuds" }));
    }

    [Test]
    public async Task Refresh_FailingSource_OthersStillShow()
    {
        var monitor = new BatteryMonitor([new FailingSource(), new FixedSource(Device("Mouse", DeviceKind.Mouse))]);

        await monitor.RefreshAsync();

        Assert.That(monitor.Devices.Select(device => device.Name), Is.EqualTo(new[] { "Mouse" }));
    }

    [Test]
    public async Task Refresh_WhileRefreshing_JoinsTheRefreshInProgress()
    {
        var source = new GatedSource();
        var monitor = new BatteryMonitor([source]);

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
        var monitor = new BatteryMonitor([source]);

        await monitor.RefreshAsync();
        await monitor.RefreshAsync();

        Assert.That(source.Reads, Is.EqualTo(2));
    }

    [Test]
    public async Task Refresh_ReportsStartAndEnd()
    {
        var monitor = new BatteryMonitor([new FixedSource(Device("Mouse", DeviceKind.Mouse))]);
        var seen = new List<(bool IsRefreshing, int Devices)>();
        monitor.Changed += () => seen.Add((monitor.IsRefreshing, monitor.Devices.Count));

        await monitor.RefreshAsync();

        Assert.That(seen, Is.EqualTo(new[] { (true, 0), (false, 1) }));
    }

    sealed class FixedSource(params DeviceBattery[] devices) : IBatterySource
    {
        public Task<IReadOnlyList<DeviceBattery>> ReadAsync(CancellationToken cancellation) => Task.FromResult<IReadOnlyList<DeviceBattery>>(devices);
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
