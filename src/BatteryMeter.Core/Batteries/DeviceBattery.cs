namespace BatteryMeter.Batteries;

public enum DeviceKind { Unknown, Keyboard, Mouse, Headset, Gamepad, Other }

public enum ChargeState { Unknown, Discharging, Charging, Full }

/// <param name="Percent">Null when there is no level to show (see <see cref="BatteryMonitor"/>).</param>
/// <param name="IsApproximate">
/// The device does not report a percentage: it was worked out from a voltage or a coarse level.
/// </param>
public sealed record BatteryReading(int? Percent, ChargeState Charge, bool IsApproximate = false);

/// <param name="Id">Stable across reads of the same device, so it can be told apart from devices with the same name.</param>
public sealed record DeviceBattery(string Id, string Name, DeviceKind Kind, BatteryReading Battery);
