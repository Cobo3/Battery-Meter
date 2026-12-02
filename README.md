# Battery Meter

A Windows tray app that shows the battery level of your wireless devices: mice, keyboards,
headsets, controllers.

- **Tray icon**: a battery filled to the lowest level among devices running on battery
  (charging ones are already taken care of). It turns red at 15% or less. Hover for the full list.
- **Popup**: left-click the icon, or press **Win+Shift+B** from anywhere, to see every device.
  Escape or clicking elsewhere closes it.
- **Right-click menu**: Refresh, Start with Windows, Exit.

Levels refresh every 5 minutes and whenever the popup opens. Devices that are off or asleep
don't show up.

## Supported devices

| Source | Devices | How |
| --- | --- | --- |
| Logitech | Anything on a Bolt, Unifying or Lightspeed receiver, and Logitech G headsets with a USB dongle | HID++ 2.0, Logitech's protocol, over Windows HID |
| Bluetooth | Devices whose battery Windows shows in Settings (Bluetooth LE with the Battery Service, hands-free headsets) | The battery property Windows keeps on the device |

Tested on an MX Keys S and MX Master 4 (Bolt) and a G733 headset (Lightspeed dongle).
Headsets that only report a voltage show an estimate, written `~40%`; it moves with the load,
so expect a few percent of jitter.

Logi Options+ and G HUB can run at the same time: replies are told apart by HID++ software id.

## Building

Needs the .NET 10 SDK.

```powershell
dotnet build
dotnet run --project src/BatteryMeter
```

## Tests

```powershell
dotnet test
```

The unit tests run the HID++ code against a simulated receiver (`tests/BatteryMeter.Tests/Logitech/SimulatedHidpp.cs`),
so no hardware is needed. To see what the real devices on your machine report:

```powershell
dotnet test --filter Category=Hardware --logger "console;verbosity=detailed"
```

## Layout

- `src/BatteryMeter/Batteries`: the device model, the monitor that polls every source, and the tray/popup summaries.
- `src/BatteryMeter/Logitech`: HID++ wire format, request/reply channel, battery features, HID transport.
- `src/BatteryMeter/Bluetooth`: Windows' Bluetooth battery property.
- `src/BatteryMeter/Tray`, `Popup`, `Shortcuts`: the UI.

Adding a vendor means writing another `IBatterySource` and registering it in `App.xaml.cs`.
