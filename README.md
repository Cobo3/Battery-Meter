# Battery Meter

A Windows tray app that shows the battery level of your wireless devices: mice, keyboards,
headsets, controllers.

- **Tray icon**: a battery filled to the lowest level among all devices, charging or not. The fill
  turns green while any connected device charges, and red when the lowest is at 15% or less and not
  charging (red wins over green). Hover for the full list.
- **Popup**: left-click the icon to see every device. Escape or clicking elsewhere closes it.
  A device that is asleep, off or out of range stays in the list, greyed out, with its last known
  level and when it was last seen.
- **Shortcut**: none by default. Click the keyboard button at the top of the popup (its tooltip shows the
  current one) and press the combination you want
  (Ctrl, Alt or Win plus a key); it's saved as soon as you press it, and from then on it opens the
  popup from anywhere. The window stays open, saying it saved, so you can press another one; Esc, Close
  or clicking elsewhere closes it. While that window is open it takes every key, so Win combinations that
  Windows uses itself can be pressed too (Windows then says whether it lets them go).
- **Right-click menu**: Show devices, Refresh, Start with Windows, Exit.
- **Starts with Windows** from its first run; untick it in the menu to stop that.

Levels refresh every 5 minutes and whenever the popup opens. Settings live in
`%AppData%\Battery Meter\settings.json`.

## Sharing it

```powershell
dotnet publish src/BatteryMeter -p:PublishProfile=Shareable
```

This writes `%LocalAppData%\Programs\Battery Meter\BatteryMeter.exe`, where it runs from: one file,
about 80 MB, that runs on 64-bit Windows 10 or 11 without installing anything. Quit the app before
publishing over it. To share it, send that file; whoever gets it should put it somewhere permanent
(start-with-Windows points at where it is) and run it. The exe is not code-signed, so Windows SmartScreen warns on first launch:
*More info > Run anyway*.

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

Debug builds never touch the start-with-Windows entry, so running from the IDE doesn't point
Windows at the build folder.

## Tests

```powershell
dotnet test
```

The unit tests run the HID++ code against a simulated receiver (`tests/BatteryMeter.Tests/Logitech/SimulatedHidpp.cs`),
so no hardware is needed. Shortcut tests register real (unused) Ctrl+Alt+Shift+F23/F24 shortcuts, and
start-with-Windows tests write to `HKCU\Software\BatteryMeter.Tests`, deleted afterwards.
To see what the real devices on your machine report:

```powershell
dotnet test --filter Category=Hardware --logger "console;verbosity=detailed"
```

## Layout

- `src/BatteryMeter/Batteries`: the device model, the monitor that polls every source and remembers disconnected devices, and the text/summaries.
- `src/BatteryMeter/Logitech`: HID++ wire format, request/reply channel, battery features, HID transport.
- `src/BatteryMeter/Bluetooth`: Windows' Bluetooth battery property.
- `src/BatteryMeter/Tray`, `Popup`, `Shortcuts`, `Settings`: the UI and what it remembers.
- `tools/make-icon.ps1`: draws `app.ico`.
- `tools/bluetooth-report.ps1`: lists the Bluetooth devices Windows knows, with the battery level and connection state Battery Meter reads; send it to someone whose device is missing.

Adding a vendor means writing another `IBatterySource` and registering it in `App.xaml.cs`.
