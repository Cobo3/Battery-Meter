using BatteryMeter.Bluetooth;

namespace BatteryMeter.Tests.Bluetooth;

public class DevNodeTests
{
    // Read from a real paired Bluetooth LE device that was switched off.
    const uint OutOfRange = 0x0380200A;
    // The same without DN_DEVICE_DISCONNECTED.
    const uint Connected = 0x0180200A;

    [Test]
    public void IsConnected_DisconnectedFlagSet_IsNotConnected()
    {
        Assert.That(DevNode.IsConnected(OutOfRange), Is.False);
    }

    [Test]
    public void IsConnected_DisconnectedFlagClear_IsConnected()
    {
        Assert.That(DevNode.IsConnected(Connected), Is.True);
    }
}
