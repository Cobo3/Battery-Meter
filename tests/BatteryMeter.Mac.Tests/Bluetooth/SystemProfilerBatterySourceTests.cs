using BatteryMeter.Batteries;
using BatteryMeter.Mac.Bluetooth;

namespace BatteryMeter.Mac.Tests.Bluetooth;

public class SystemProfilerBatterySourceTests
{
    // Shaped like `system_profiler SPBluetoothDataType -json` on macOS 15+.
    const string Output = """
        {
          "SPBluetoothDataType" : [
            {
              "controller_properties" : { "controller_address" : "AC:07:75:23:CA:FD" },
              "device_connected" : [
                {
                  "Magic Keyboard" : {
                    "device_address" : "11:22:33:44:55:66",
                    "device_batteryLevelMain" : "85%",
                    "device_minorType" : "Keyboard"
                  }
                },
                {
                  "AirPods Pro" : {
                    "device_address" : "AA:BB:CC:DD:EE:FF",
                    "device_batteryLevelCase" : "10%",
                    "device_batteryLevelLeft" : "70%",
                    "device_batteryLevelRight" : "64%",
                    "device_minorType" : "Headphones"
                  }
                },
                {
                  "TK-MS317 5.0" : {
                    "device_address" : "E0:D0:15:24:0F:10",
                    "device_minorType" : "Mouse"
                  }
                }
              ],
              "device_not_connected" : [
                {
                  "Magic Trackpad" : {
                    "device_address" : "77:88:99:AA:BB:CC",
                    "device_batteryLevelMain" : "40%",
                    "device_minorType" : "Trackpad"
                  }
                }
              ]
            }
          ]
        }
        """;

    [Test]
    public void Parse_ReadsConnectedDevicesWithABattery()
    {
        var devices = SystemProfilerBatterySource.Parse(Output);

        Assert.That(devices.Select(device => device.Name), Is.EqualTo(new[] { "Magic Keyboard", "AirPods Pro" }));
    }

    [Test]
    public void Parse_MainLevel()
    {
        var keyboard = SystemProfilerBatterySource.Parse(Output)[0];

        Assert.That(keyboard, Is.EqualTo(new DeviceBattery("bluetooth:11:22:33:44:55:66", "Magic Keyboard", DeviceKind.Keyboard, new BatteryReading(85, ChargeState.Unknown))));
    }

    [Test]
    public void Parse_Earbuds_LowerBudWithoutTheCase()
    {
        var airPods = SystemProfilerBatterySource.Parse(Output)[1];

        Assert.That((airPods.Battery.Percent, airPods.Kind), Is.EqualTo((64, DeviceKind.Headset)));
    }

    [Test]
    public void Parse_NoLevel_TakesTheAccessoryLevelOfTheSameName()
    {
        var accessories = new Dictionary<string, BatteryReading>
        {
            ["TK-MS317 5.0"] = new(79, ChargeState.Discharging),
            ["Magic Keyboard"] = new(20, ChargeState.Charging),
            ["Magic Trackpad"] = new(40, ChargeState.Discharging),
        };

        var devices = SystemProfilerBatterySource.Parse(Output, accessories);

        Assert.That(devices, Is.EqualTo(new[]
        {
            new DeviceBattery("bluetooth:11:22:33:44:55:66", "Magic Keyboard", DeviceKind.Keyboard, new BatteryReading(85, ChargeState.Unknown)),
            devices[1],
            new DeviceBattery("bluetooth:E0:D0:15:24:0F:10", "TK-MS317 5.0", DeviceKind.Mouse, new BatteryReading(79, ChargeState.Discharging)),
        }));
    }

    [Test]
    public void Parse_OlderMacOSKey()
    {
        const string older = """{ "SPBluetoothDataType" : [ { "device_connected" : [ { "Mouse" : { "device_batteryLevel" : "33%" } } ] } ] }""";

        var mouse = SystemProfilerBatterySource.Parse(older).Single();

        Assert.That((mouse.Id, mouse.Battery.Percent, mouse.Kind), Is.EqualTo(("bluetooth:Mouse", 33, DeviceKind.Unknown)));
    }

    [Test]
    public void Parse_NoBluetooth_IsEmpty()
    {
        Assert.That(SystemProfilerBatterySource.Parse("""{ "SPBluetoothDataType" : [ { } ] }"""), Is.Empty);
        Assert.That(SystemProfilerBatterySource.Parse("{}"), Is.Empty);
    }
}
