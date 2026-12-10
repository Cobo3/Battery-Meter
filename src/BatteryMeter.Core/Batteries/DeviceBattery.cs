namespace BatteryMeter.Batteries;

public enum DeviceKind { Unknown, Keyboard, Mouse, Headset, Gamepad, Other }

public enum ChargeState { Unknown, Discharging, Charging, Full }

/// <param name="Percent">Null when there is no level to show (see <see cref="BatteryMonitor"/>).</param>
public enum BatteryAccuracy
{
    /// <summary>The device reports its percentage.</summary>
    Exact,
    /// <summary>The device reports a level in a few steps (full, good, low...), turned into a percentage.</summary>
    Coarse,
    /// <summary>Estimated from the battery's voltage; meaningless while charging.</summary>
    Voltage,
}

public sealed record BatteryReading(int? Percent, ChargeState Charge, BatteryAccuracy Accuracy = BatteryAccuracy.Exact)
{
    public bool IsApproximate => Accuracy != BatteryAccuracy.Exact;
}

/// <param name="Id">Stable across reads of the same device, so it can be told apart from devices with the same name.</param>
public sealed record DeviceBattery(string Id, string Name, DeviceKind Kind, BatteryReading Battery);
