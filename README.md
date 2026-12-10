# Battery Meter

Shows the battery level of your wireless devices (mice, keyboards, headsets, controllers) in the
Windows tray or the macOS menu bar.

## Windows

- **Tray icon**: a battery filled to the lowest level among all devices, charging or not. The fill
  turns green while any connected device charges, and red when the lowest is at 15% or less and not
  charging (red wins over green). Hover for the full list.
- **Popup**: left-click the icon to see every device. Escape or clicking elsewhere closes it.
  A charging device's bar turns green, with a glint running along it; fully charged, it stays green.
  A device that is asleep, off or out of range stays in the list, greyed out, with its last known
  level and when it was last seen.
- **Shortcut**: none by default. Click the keyboard button at the top of the popup (its tooltip shows the
  current one) and press the combination you want
  (Ctrl, Alt or Win plus a key); it's saved as soon as you press it, and from then on it opens the
  popup from anywhere. The window stays open, saying it saved, so you can press another one; Esc, Close
  or clicking elsewhere closes it. While that window is open it takes every key, so Win combinations that
  Windows uses itself can be pressed too (Windows then says whether it lets them go).
- **Right-click menu**: Show devices, Start with Windows, Exit.
- **Starts with Windows** from its first run; untick it in the menu to stop that.

Settings live in `%AppData%\Battery Meter\settings.json`.

## macOS

- **Menu bar icon**: the same battery, filled to the lowest level, green while charging and red when low.
  Plain, it follows the menu bar's colours like any other icon. Hover for the full list.
- **Popup**: click the icon to see every device, in the top right corner under the menu bar. Devices that
  aren't connected show when they were last seen. Escape, clicking elsewhere or clicking the icon again
  closes it.
- **Menu**: right-click (or Control-click) the icon for Show Devices, Open at Login and Quit.
- **Shortcut**: none by default. Click the ⌘ button at the top of the popup and press the
  combination you want (⌃, ⌥ or ⌘ plus a key); it's saved as soon as you press it and opens the popup
  from anywhere. No Accessibility or Input Monitoring permission is needed. Combinations macOS keeps for
  itself (⌘Space, ⌘Tab...) can be saved but never reach the app; pick another.
- **Opens at login** from its first run; untick Open at Login in the menu to stop that. It's a launch agent,
  `~/Library/LaunchAgents/com.cobo3.batterymeter.plist`, listed in System Settings > General > Login Items.
- No Dock icon: it lives in the menu bar only.

Settings live in `~/Library/Application Support/Battery Meter/settings.json`.

On both, levels refresh every 5 minutes and whenever the popup opens.

A level marked `~` is approximate: reported in steps (a DualSense in steps of 10%) or estimated from the battery's
voltage (headsets such as the Logitech G733 report nothing else). While a voltage-estimated device charges, the charger raises the voltage, so it keeps showing the level it had when it was
plugged in, or `—` if it was already charging when the app started; the reading is fresh again once it's unplugged.

## Updates

The popup's last line shows the version running and, checked against this repository's GitHub releases each time
the popup opens (at most every 15 minutes), whether it is up to date. When the latest release is newer and has this
platform's file, an *Update* button appears there; nothing installs until it is pressed. Pressing it downloads the
file, checks it against the SHA-256 GitHub publishes for it, puts it in place of the running copy and restarts. The exe or app keeps its path, so start-with-Windows and Open at Login keep working. On Windows the
previous exe is kept as `BatteryMeter.exe.old` until the next start; on macOS the new bundle is unpacked next to
the old one (so the app's folder must be writable, as `/Applications` is for an admin user).

Debug builds and `dotnet run` only say when a newer version is out: installing it would overwrite the build
output. `BATTERY_METER_RELEASES_URL` points the check at another URL serving the same JSON as GitHub's
"latest release" API, to try an update against a local server; `BATTERY_METER_UPDATE_NOW=1` installs a newer
version at start, as pressing *Update* would, for scripts.

## Sharing it

### Windows

```powershell
dotnet publish src/BatteryMeter -p:PublishProfile=Shareable
```

This writes `%LocalAppData%\Programs\Battery Meter\BatteryMeter.exe`, where it runs from: one file,
about 80 MB, that runs on 64-bit Windows 10 or 11 without installing anything. Quit the app before
publishing over it. To share it, send that file; whoever gets it should put it somewhere permanent
(start-with-Windows points at where it is) and run it. The exe is not code-signed, so Windows SmartScreen warns on first launch:
*More info > Run anyway*.

### macOS

```bash
tools/make-mac-app.sh            # artifacts/mac/Battery Meter.app, for Apple silicon
tools/make-mac-app.sh --install  # and copies it to /Applications (quit the running copy first)
tools/make-mac-app.sh --rid osx-x64  # for Intel Macs
tools/make-mac-app.sh --zip      # and zips it, BatteryMeter-mac-arm64.zip, as a release carries it
```

A self-contained app bundle that runs on macOS 13 or later without installing .NET. To share it, zip
`Battery Meter.app` and send it; whoever gets it should move it to Applications and open it. It is ad-hoc
signed, not notarized, so the first launch is blocked: right-click the app > Open, or allow it in
System Settings > Privacy & Security.

## Supported devices

| Source | Devices | Windows | macOS |
| --- | --- | --- | --- |
| Logitech | Anything on a Bolt, Unifying or Lightspeed receiver, and Logitech G headsets with a USB dongle | HID++ 2.0, Logitech's protocol, over Windows HID | Not yet: HidSharp finds no HID devices on current macOS (see below) |
| Bluetooth | Devices whose battery the OS shows in its settings (Bluetooth LE with the Battery Service, hands-free headsets, Apple's keyboards, mice, trackpads and AirPods) | The battery property Windows keeps on the device | What `system_profiler SPBluetoothDataType` and the accessory power sources (`pmset -g accps`) report |
| PlayStation | DualSense and DualSense Edge controllers | The controller's own HID input reports: always over USB; over Bluetooth only while Steam or a game has switched it to full reports (the app never switches it, which can break DirectInput games) | Not yet |

Tested on an MX Keys S and MX Master 4 (Bolt) and a G733 headset (Lightspeed dongle), on Windows.
Headsets that only report a voltage show an estimate, written `~40%`; it moves with the load,
so expect a few percent of jitter. AirPods show the lower of the two buds; the case isn't counted.

On macOS, Logitech devices don't show up yet: HidSharp 2.6.4, the HID library, lists no HID devices on
macOS 27 (Apple silicon), though IOKit itself sees them. The fix is a macOS transport over IOKit directly.
Logitech devices connected over Bluetooth, rather than a receiver, still show if macOS reports their battery.

Logi Options+ and G HUB can run at the same time: replies are told apart by HID++ software id.

## Building

Needs the .NET 10 SDK. Everything builds on either OS (the Windows app builds on a Mac but runs on Windows only).

```powershell
dotnet build
dotnet run --project src/BatteryMeter      # Windows
```

```bash
dotnet run --project src/BatteryMeter.Mac  # macOS
BATTERY_METER_DEMO=1 dotnet run --project src/BatteryMeter.Mac  # with made-up devices, to look at the UI
```

Debug builds never touch start-with-Windows or Open at Login, so running from the IDE doesn't point
the OS at the build folder.

## Tests

```powershell
dotnet test tests/BatteryMeter.Core.Tests  # anywhere
dotnet test tests/BatteryMeter.Tests       # Windows
dotnet test tests/BatteryMeter.Mac.Tests   # macOS
```

The unit tests run the HID++ code against a simulated receiver (`tests/BatteryMeter.Core.Tests/Logitech/SimulatedHidpp.cs`),
so no hardware is needed. Windows shortcut tests register real (unused) Ctrl+Alt+Shift+F23/F24 shortcuts, and
start-with-Windows tests write to `HKCU\Software\BatteryMeter.Tests`, deleted afterwards. Mac shortcut tests
register ⌃⌥⇧⌘F18/F19; login item tests write to a temporary folder.
To see what the real devices on your machine report:

```powershell
dotnet test tests/BatteryMeter.Core.Tests --filter Category=Hardware --logger "console;verbosity=detailed"  # Logitech, DualSense
dotnet test tests/BatteryMeter.Tests --filter Category=Hardware --logger "console;verbosity=detailed"       # Windows Bluetooth
```

## Layout

- `src/BatteryMeter.Core`: what both apps share, with no UI or OS APIs.
  - `Batteries`: the device model, the monitor that polls every source and remembers disconnected devices, and the text/summaries.
  - `Logitech`: HID++ wire format, request/reply channel, battery features, HID transport (HidSharp, on Windows and macOS).
  - `Sony`: the DualSense's battery, read from its input reports.
  - `Popup/DeviceRow.cs`, `Settings/JsonFileStore.cs`: a device as the popups show it, and settings as JSON.
- `src/BatteryMeter`: the Windows app (WPF). `Bluetooth` is Windows' Bluetooth battery property; `Tray`, `Popup`, `Shortcuts`, `Settings` are the UI and what it remembers.
- `src/BatteryMeter.Mac`: the macOS app (Avalonia). `Bluetooth` reads system_profiler and the accessory power sources; `Tray` is the menu bar icon and the login item; `Shortcuts` registers through Carbon.
- `tools/make-icon.ps1`: draws `app.ico`, which the Mac app's icon is made from too.
- `tools/make-mac-app.sh`: builds `Battery Meter.app`.
- `tools/test-windows-update.ps1`: tries auto-update end to end on Windows, against a local server.
- `tools/bluetooth-report.ps1`: lists the Bluetooth devices Windows knows, with the battery level and connection state Battery Meter reads; send it to someone whose device is missing.

Adding a vendor means writing another `IBatterySource` (in Core if it works on both) and registering it in
`App.xaml.cs` (Windows) and `App.cs` (macOS).
