namespace BatteryMeter.Logitech;

/// <summary>The receiver or device refused a request, e.g. because no device is paired at that index or it is asleep.</summary>
internal sealed class HidppErrorException(byte deviceIndex, byte errorCode)
    : Exception($"HID++ device {deviceIndex:X2} replied with error {errorCode:X2}.")
{
    public byte ErrorCode { get; } = errorCode;
}
