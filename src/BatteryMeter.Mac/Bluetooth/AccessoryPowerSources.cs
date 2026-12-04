using System.Runtime.InteropServices;
using BatteryMeter.Batteries;

namespace BatteryMeter.Mac.Bluetooth;

/// <summary>
/// The accessory batteries macOS publishes as power sources (what `pmset -g accps` lists). Bluetooth LE
/// devices with the standard Battery Service land here, even when system_profiler shows no level for them.
/// </summary>
internal static class AccessoryPowerSources
{
    const string IOKit = "/System/Library/Frameworks/IOKit.framework/IOKit";
    const string CoreFoundation = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";

    // kIOPSSourceForAccessories. IOPSCopyPowerSourcesByType is private (IOPowerSourcesPrivate.h), so it is
    // looked up at run time: if a macOS drops it, there are simply no accessory levels.
    const int sourceForAccessories = 4;

    /// <summary>Battery readings by device name. Empty when macOS doesn't offer them.</summary>
    public static IReadOnlyDictionary<string, BatteryReading> Read()
    {
        try
        {
            return Levels(Descriptions());
        }
        catch (Exception exception) when (exception is DllNotFoundException or EntryPointNotFoundException)
        {
            return new Dictionary<string, BatteryReading>();
        }
    }

    /// <summary>
    /// The readings in power source descriptions (Name, Current Capacity, Max Capacity...), by name. A device
    /// with several parts under one name (earbuds and their case) gets the lowest.
    /// </summary>
    internal static IReadOnlyDictionary<string, BatteryReading> Levels(IEnumerable<IReadOnlyDictionary<string, object>> descriptions)
    {
        var levels = new Dictionary<string, BatteryReading>();
        foreach (var description in descriptions)
        {
            if (description.GetValueOrDefault("Type") is not "Accessory Source"
                || description.GetValueOrDefault("Name") is not string name
                || description.GetValueOrDefault("Current Capacity") is not long current
                || description.GetValueOrDefault("Max Capacity") is not long max || max <= 0)
                continue;

            var percent = (int)Math.Clamp(current * 100 / max, 0, 100);
            var charge = description.GetValueOrDefault("Is Charging") is true ? ChargeState.Charging
                : description.GetValueOrDefault("Is Charged") is true ? ChargeState.Full
                : description.GetValueOrDefault("Power Source State") is "Battery Power" ? ChargeState.Discharging
                : ChargeState.Unknown;
            if (!levels.TryGetValue(name, out var known) || percent < known.Percent)
                levels[name] = new BatteryReading(percent, charge);
        }
        return levels;
    }

    static List<IReadOnlyDictionary<string, object>> Descriptions()
    {
        var descriptions = new List<IReadOnlyDictionary<string, object>>();
        if (!NativeLibrary.TryLoad(IOKit, out var library)
            || !NativeLibrary.TryGetExport(library, "IOPSCopyPowerSourcesByType", out var export))
            return descriptions;

        nint blob;
        unsafe { blob = ((delegate* unmanaged<int, nint>)export)(sourceForAccessories); }
        if (blob == 0)
            return descriptions;
        try
        {
            var list = IOPSCopyPowerSourcesList(blob);
            if (list == 0)
                return descriptions;
            try
            {
                for (nint i = 0, count = CFArrayGetCount(list); i < count; i++)
                {
                    var description = IOPSGetPowerSourceDescription(blob, CFArrayGetValueAtIndex(list, i));
                    if (description != 0)
                        descriptions.Add(ToDictionary(description));
                }
            }
            finally { CFRelease(list); }
        }
        finally { CFRelease(blob); }
        return descriptions;
    }

    /// <summary>A CFDictionary's string, number and boolean values; the rest are left out.</summary>
    static Dictionary<string, object> ToDictionary(nint dictionary)
    {
        var count = (int)CFDictionaryGetCount(dictionary);
        var keys = new nint[count];
        var values = new nint[count];
        CFDictionaryGetKeysAndValues(dictionary, keys, values);

        var result = new Dictionary<string, object>();
        for (var i = 0; i < count; i++)
            if (ToManaged(keys[i]) is string key && ToManaged(values[i]) is { } value)
                result[key] = value;
        return result;
    }

    static object? ToManaged(nint value)
    {
        var type = CFGetTypeID(value);
        if (type == CFStringGetTypeID())
        {
            var length = CFStringGetLength(value);
            var characters = new char[length];
            CFStringGetCharacters(value, new CFRange(0, length), characters);
            return new string(characters);
        }
        if (type == CFNumberGetTypeID())
            return CFNumberGetValue(value, kCFNumberSInt64Type, out long number) ? number : null;
        if (type == CFBooleanGetTypeID())
            return CFBooleanGetValue(value);
        return null;
    }

    const int kCFNumberSInt64Type = 4;

    [StructLayout(LayoutKind.Sequential)]
    readonly record struct CFRange(nint Location, nint Length);

    [DllImport(IOKit)] static extern nint IOPSCopyPowerSourcesList(nint blob);
    [DllImport(IOKit)] static extern nint IOPSGetPowerSourceDescription(nint blob, nint powerSource);
    [DllImport(CoreFoundation)] static extern void CFRelease(nint value);
    [DllImport(CoreFoundation)] static extern nint CFGetTypeID(nint value);
    [DllImport(CoreFoundation)] static extern nint CFArrayGetCount(nint array);
    [DllImport(CoreFoundation)] static extern nint CFArrayGetValueAtIndex(nint array, nint index);
    [DllImport(CoreFoundation)] static extern nint CFDictionaryGetCount(nint dictionary);
    [DllImport(CoreFoundation)] static extern void CFDictionaryGetKeysAndValues(nint dictionary, [Out] nint[] keys, [Out] nint[] values);
    [DllImport(CoreFoundation)] static extern nint CFStringGetTypeID();
    [DllImport(CoreFoundation)] static extern nint CFStringGetLength(nint text);
    [DllImport(CoreFoundation, CharSet = CharSet.Unicode)] static extern void CFStringGetCharacters(nint text, CFRange range, [Out] char[] buffer);
    [DllImport(CoreFoundation)] static extern nint CFNumberGetTypeID();
    [DllImport(CoreFoundation)] [return: MarshalAs(UnmanagedType.U1)] static extern bool CFNumberGetValue(nint number, int type, out long value);
    [DllImport(CoreFoundation)] static extern nint CFBooleanGetTypeID();
    [DllImport(CoreFoundation)] [return: MarshalAs(UnmanagedType.U1)] static extern bool CFBooleanGetValue(nint boolean);
}
