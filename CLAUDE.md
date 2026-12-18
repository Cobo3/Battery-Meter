# Battery Meter: notes for Claude

See README.md for what the app does and how it is laid out.

## Stack
- Three projects: `BatteryMeter.Core` (net10.0: devices, HID++, settings; no UI, no OS APIs), `BatteryMeter`
  (Windows) and `BatteryMeter.Mac` (macOS). Core's types are internal, visible to both apps and all test projects.
- Windows: .NET 10, WPF for windows, WinForms only for `NotifyIcon`. TFM `net10.0-windows10.0.19041.0` for the WinRT
  device APIs. `EnableWindowsTargeting` lets it (and its tests) build on a Mac; they only run on Windows.
- macOS: Avalonia 12, UI built in code (no XAML), Fluent theme forced dark to match the Windows popup.
- HidSharp for HID access on both. NUnit 4 tests: `BatteryMeter.Core.Tests` (anywhere), `BatteryMeter.Tests` (Windows),
  `BatteryMeter.Mac.Tests` (macOS); each references its app project directly.

## HID++ facts learnt the hard way
- Windows exposes each HID top-level collection as its own device: the short (0x10) and long (0x11)
  HID++ reports live in different collections of the same USB interface. `HidSharpTransport` groups them
  by `InterfaceKey` and listens to both, because a receiver answers long requests for an empty slot with a
  short HID++ 1.0 error.
- macOS doesn't split collections: one IOHIDDevice has both report ids, so `HidppInterface` holds it as both
  short and long and `Collections` opens it once. Its paths are IOService paths; `InterfaceKey` leaves them whole.
- Index 0xFF: a direct device answers the root ping with protocol 4.x; a receiver answers with a 1.0 error,
  and its paired devices are at 1-6.
- A device can be paired to one receiver in several slots (Toni's MX Master 4 was in 2, 3 and 4, only one connected;
  the others answer a ping with 1.0 error 0x04, empty ones 0x09), and it moves slot when paired again. So a device's
  id is its unit id (feature 0x0003, `logitech:8B08742C`), the same one the receiver's pairing info holds; only a
  device without one (all zeros or no 0x0003) falls back to `logitech:{InterfaceKey}:{slot}`.
- The G733 has no percentage feature, only 0x1F20 (ADC measurement, millivolts); `LiIonCurve` estimates.
- Only one refresh at a time (`BatteryMonitor` joins the running one): two channels with the same software
  id on one device would take each other's replies.

## Windows Bluetooth facts
- The level Settings shows is `DEVPKEY_Bluetooth_Battery`, but not always on the device's own node: a Bluetooth LE
  device has it on `BTHLE\DEV_...`, a classic headset (a Belkin SoundForm Isolate) on its Hands-Free AG node
  (`BTHENUM\{0000111E-...}`, class System). `BluetoothBatterySource` looks across the device's container.
- `DN_DEVICE_DISCONNECTED` in the device node's status marks a paired device that is off or out of range, for
  classic devices as for LE ones.
- A DualSense shows no level in Settings: Windows doesn't get one. It is in the controller's own HID input reports
  (`DualSenseReport`, after Linux's hid-playstation.c). Over Bluetooth only the full report 0x31 has it, and the
  controller sends it only once switched (Steam does); Toni chose to only listen, never switch it. Windows pads every
  report to the longest, so USB vs Bluetooth is told by the max input report length (64 vs 78). Not yet checked on a
  real controller: none on Toni's PC.

## Mac app facts
- The menu bar icon is our own NSStatusItem (`StatusItem`, through the Objective-C runtime): Avalonia's TrayIcon
  on macOS only attaches a menu, which takes every click. A click toggles the popup (top right under the menu bar);
  a right or Control-click opens the menu by setting it on the item for one `performClick:`. Menu actions are
  posted to the dispatcher, so Quit doesn't shut down from inside AppKit's menu tracking. A click activates the app first, or the popup
  opens behind the frontmost app; clicking the icon closes the popup on mouse down, so `Toggle` ignores a reopen
  within 500 ms (as on Windows).
- The menu bar icon is a template image when plain (macOS tints it) and a coloured one when low or charging, with
  its outline drawn for the system's light or dark look (`PlatformSettings`, not the app's forced dark theme).
- The shortcut is a Carbon `RegisterEventHotKey` with `kEventHotKeyExclusive`: no permissions needed, and a second
  registration of the same combination fails, which stands in for "another app holds it". Keys are `PhysicalKey`s
  mapped to `kVK_*` codes (`MacKeyCodes`). After a successful set the shortcut window suspends it again, or pressing
  it a second time would fire the hotkey instead of reaching the window.
- Open at Login is a launchd agent plist, not SMAppService, which needs a signed bundle. No KeepAlive: Quit stays quit.
- Bluetooth batteries come from `system_profiler SPBluetoothDataType -json` (connected devices only; `~1 s`). It shows
  levels for Apple's accessories but not for third-party BLE ones (a TK-MS317 mouse): those come from the accessory
  power sources (`pmset -g accps`; the private `IOPSCopyPowerSourcesByType(4)`, found with dlsym), matched by name.
- `BATTERY_METER_DEMO=1` (Debug builds, both apps) adds made-up devices, one per row state (`Core/Batteries/DemoBatterySource`).
- Logitech doesn't work on macOS yet: HidSharp 2.6.4's macOS backend lists 0 HID devices on macOS 27 / Apple silicon,
  while IOHIDManager called directly from .NET lists them all (no permission needed to enumerate). The fix is an
  IOKit `IHidppTransport` in the Mac app. Only checked on a Mac without a Logitech receiver.

## App behaviour worth knowing
- Updates (`Core/Updates`): the popup's footer (`UpdateFooter`) shows the version and checks GitHub when the popup
  opens (`CheckIfStaleAsync`: at most every 15 minutes, GitHub allows 60 requests an hour). Nothing installs until
  Update is pressed (`UpdateAsync`): no background checks. `Updater` downloads to the installer's path and refuses a file whose
  SHA-256 isn't the asset's `digest`; `IUpdateInstaller` swaps by renames (`InstallSwap`: a running exe can be renamed,
  not overwritten) and starts the new copy with `--updated-from <pid>`, which waits for the old one to exit before
  taking the single-instance mutex (`Relaunch`). The new copy's `CleanUp` deletes the old one. Debug builds never install.
  Checked end to end on macOS against a local server (`BATTERY_METER_RELEASES_URL`), pressing Update through System
  Events (`click button "Update" of ... window 1`; find it with `entire contents of window 1`); the Windows swap only
  built, not run. `BATTERY_METER_UPDATE_NOW=1` checks and installs at start, for scripts that can't press the button.
- Start with Windows / Open at Login is applied only in Release builds (`#if !DEBUG` in `App.xaml.cs` and the Mac
  `App.cs`): a Debug run would point the OS at the build folder. Test it with the published exe or app bundle.
- Disconnected devices are remembered for the session only (`BatteryMonitor`), not saved to disk.
- A voltage estimate reads ~100% while charging, so `BatteryMonitor` holds the level read before the device was
  plugged in (`Percent` null, shown as "—", when there is none). A few minutes after unplugging the voltage is still
  settling: expect it a few points high at first.
- The shareable exe is `dotnet publish src/BatteryMeter -p:PublishProfile=Shareable` (self-contained single
  file, ~80 MB). It publishes straight to `%LocalAppData%\Programs\Battery Meter`, the copy Toni runs: the
  publish fails while that app is running, so ask him to quit it first. WPF can't be trimmed; a framework-dependent build would be ~3 MB but needs the .NET 10
  Desktop Runtime installed.

- The Mac app bundle is `tools/make-mac-app.sh` (`--install` copies it to `/Applications`). Ad-hoc signed, not notarized.

## Workflow
- This project works through pull requests: when a task is done, push its branch and open a PR against `main`
  without asking (merging it follows Toni's global rule).

## Releasing
- After changing the Windows updater, a session on Windows runs `tools/test-windows-update.ps1` itself (Toni doesn't
  run tests by hand): it publishes an old and a new exe to `%TEMP%`, serves the new one locally and checks the old one
  updates and restarts. It stops and restarts Toni's running copy and puts the Start with Windows entry back. It
  last passed on 2026-12-04 (1.3.0 to 1.3.1) at 13b0311, with the popup's Update button (PR #9) in.
- A release is a "Version X.Y.Z" commit bumping `<Version>` in `Directory.Build.props` (both apps), an annotated tag `vX.Y.Z`
  ("Battery Meter X.Y.Z"), and a GitHub release of the same name with `BatteryMeter.exe`, `BatteryMeter-mac-arm64.zip`
  and `BatteryMeter-mac-x64.zip` attached (`tools/make-mac-app.sh --zip [--rid osx-x64]`). The apps offer updates from
  `releases/latest` by those exact asset names: a release missing a platform's file leaves that platform on its version.
  Never mark a broken build as latest: every copy offers it the next time its popup opens. Its notes
  keep the previous release's sections (What's new, Install, Use, Supported devices), written for users.
- Build the release exe with `-p:PublishDir=<another folder>` added to the publish command: it doesn't touch
  the running copy, so Toni needn't quit the app.

## Testing
- Every new test must be seen failing once. For tests written after the code, break the code on purpose
  (mutations of single lines, reverted with git) and check each test fails at least once.
- `[Explicit, Category("Hardware")]` probes in `tests/.../Hardware` read the real devices; use them to check
  protocol changes on Toni's machine.
- The shortcut window records through `KeyboardCapture`, a low-level keyboard hook that swallows every key
  while the window is open: the shell acts on Win+letter before any window sees it. WPF's `Keyboard.Modifiers`
  can't see swallowed keys, hence `HeldModifiers`.
- Shortcut tests register real hotkeys (Ctrl+Alt+Shift+F23/F24) on an STA thread; a second registration of
  the same combination in the process stands in for "another app holds it". `KeyboardCaptureTests` and
  `ShortcutWindowTests` type through `SendInput` (`SimulatedKeyboard`), so they need an interactive desktop
  (they go Inconclusive without one).
- A WPF `HwndSource` is created `WS_VISIBLE` by default, and creating one activates it, even message-only:
  `GlobalHotkey` passes no style, or the shortcut window (which closes on deactivation) closes mid-`TrySet`.
- Mac UI can be driven from the shell for checks: `screencapture -x -R x,y,w,h file.png`, and System Events
  (`tell process ... to click menu bar item 1 of last menu bar`). Use `last menu bar`: while a popup is open the
  app is active and `menu bar 1` is its main menu (Apple menu included).
- UI looks are checked by eye (run the app, open the popup); behaviour behind it lives in testable classes
  (`BatterySummary`, `BatteryMonitor`, `DeviceRow`). On Windows, `PopupLook` (`--filter Category=Look`) renders the real
  popup with the demo devices to PNGs half a second apart, from a window off screen (WPF animations only run in a
  shown window), so nothing opens in front of Toni.
- The charging glint runs only while the popup shows (WPF: a trigger on the window's `IsVisible`; Mac: `LevelBar`'s
  timer stops when its window hides). Left running in the hidden popup it cost ~0.5% of a core for good.
