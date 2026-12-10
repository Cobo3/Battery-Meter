using BatteryMeter.Batteries;

namespace BatteryMeter.Logitech;

/// <summary>
/// The HID++ 2.0 features that report a battery, and how to read each one's reply.
/// Devices implement one of them; which one depends on the model.
/// </summary>
internal static class HidppBatteryFeatures
{
    /// <summary>Percentage plus coarse level. Recent mice and keyboards.</summary>
    public const ushort UnifiedBattery = 0x1004;
    /// <summary>Percentage. Older devices.</summary>
    public const ushort BatteryStatus = 0x1000;
    /// <summary>Voltage only. Some gaming mice.</summary>
    public const ushort BatteryVoltage = 0x1001;
    /// <summary>Voltage only. Gaming headsets.</summary>
    public const ushort AdcMeasurement = 0x1F20;

    /// <summary>In order of preference: a reported percentage beats one estimated from a voltage.</summary>
    public static readonly ushort[] All = [UnifiedBattery, BatteryStatus, BatteryVoltage, AdcMeasurement];

    /// <summary>The function that reads the battery, per feature.</summary>
    public static byte ReadFunction(ushort feature) => feature == UnifiedBattery ? (byte)1 : (byte)0;

    /// <returns>Null when the reply says there is no usable reading (e.g. the headset is off).</returns>
    public static BatteryReading? Decode(ushort feature, ReadOnlySpan<byte> reply) => feature switch
    {
        UnifiedBattery => DecodeUnifiedBattery(reply),
        BatteryStatus => DecodeBatteryStatus(reply),
        BatteryVoltage => DecodeBatteryVoltage(reply),
        AdcMeasurement => DecodeAdcMeasurement(reply),
        _ => throw new ArgumentOutOfRangeException(nameof(feature), $"{feature:X4} is not a battery feature."),
    };

    // [stateOfCharge %, level flags, charging status, external power]
    static BatteryReading DecodeUnifiedBattery(ReadOnlySpan<byte> reply)
    {
        var charge = reply[2] switch
        {
            0 => ChargeState.Discharging,
            1 or 2 => ChargeState.Charging,
            3 => ChargeState.Full,
            _ => ChargeState.Unknown,
        };

        if (reply[0] > 0)
            return new BatteryReading(reply[0], charge);

        // Devices without a fuel gauge only report a coarse level.
        var levelPercent = reply[1] switch
        {
            >= 8 => 100, // full
            >= 4 => 50,  // good
            >= 2 => 20,  // low
            _ => 5,      // critical
        };
        return new BatteryReading(levelPercent, charge, BatteryAccuracy.Coarse);
    }

    // [level %, next level %, status]
    static BatteryReading? DecodeBatteryStatus(ReadOnlySpan<byte> reply)
    {
        if (reply[0] == 0)
            return null;

        var charge = reply[2] switch
        {
            0 => ChargeState.Discharging,
            1 or 2 or 4 => ChargeState.Charging,
            3 => ChargeState.Full,
            _ => ChargeState.Unknown,
        };
        return new BatteryReading(reply[0], charge);
    }

    // [millivolts big-endian, flags]; flags bit 7 = external power, bits 0-2 = charging status.
    static BatteryReading DecodeBatteryVoltage(ReadOnlySpan<byte> reply)
    {
        var millivolts = reply[0] << 8 | reply[1];
        var flags = reply[2];
        var charge = (flags & 0x80) == 0 ? ChargeState.Discharging
            : (flags & 0x07) switch
            {
                0 => ChargeState.Charging,
                1 => ChargeState.Full,
                _ => ChargeState.Unknown,
            };
        return new BatteryReading(LiIonCurve.PercentFor(millivolts), charge, BatteryAccuracy.Voltage);
    }

    // [millivolts big-endian, flags]; flags bit 0 = measurement valid (device on), bit 1 = charging.
    static BatteryReading? DecodeAdcMeasurement(ReadOnlySpan<byte> reply)
    {
        var flags = reply[2];
        if ((flags & 0x01) == 0)
            return null;

        var millivolts = reply[0] << 8 | reply[1];
        var charge = (flags & 0x02) != 0 ? ChargeState.Charging : ChargeState.Discharging;
        return new BatteryReading(LiIonCurve.PercentFor(millivolts), charge, BatteryAccuracy.Voltage);
    }
}
