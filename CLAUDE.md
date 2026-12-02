# Battery Meter: notes for Claude

See README.md for what the app does and how it is laid out.

## Stack
- .NET 10, WPF for windows, WinForms only for `NotifyIcon`. TFM `net10.0-windows10.0.19041.0` for the WinRT device APIs.
- HidSharp for HID access. NUnit 4 tests; the test project references the app project directly (internals visible).

## HID++ facts learnt the hard way
- Windows exposes each HID top-level collection as its own device: the short (0x10) and long (0x11)
  HID++ reports live in different collections of the same USB interface. `HidSharpTransport` groups them
  by `InterfaceKey` and listens to both, because a receiver answers long requests for an empty slot with a
  short HID++ 1.0 error.
- Index 0xFF: a direct device answers the root ping with protocol 4.x; a receiver answers with a 1.0 error,
  and its paired devices are at 1-6.
- The G733 has no percentage feature, only 0x1F20 (ADC measurement, millivolts); `LiIonCurve` estimates.
- Only one refresh at a time (`BatteryMonitor` joins the running one): two channels with the same software
  id on one device would take each other's replies.

## App behaviour worth knowing
- Start with Windows is applied only in Release builds (`#if !DEBUG` in `App.xaml.cs`): a Debug run would
  point the Run key at the build folder. Test it with the published exe.
- Disconnected devices are remembered for the session only (`BatteryMonitor`), not saved to disk.
- The shareable exe is `dotnet publish src/BatteryMeter -p:PublishProfile=Shareable` (self-contained single
  file, ~80 MB). It publishes straight to `%LocalAppData%\Programs\Battery Meter`, the copy Toni runs: the
  publish fails while that app is running, so ask him to quit it first. WPF can't be trimmed; a framework-dependent build would be ~3 MB but needs the .NET 10
  Desktop Runtime installed.

## Releasing
- A release is a "Version X.Y.Z" commit bumping `<Version>` in the csproj, an annotated tag `vX.Y.Z`
  ("Battery Meter X.Y.Z"), and a GitHub release of the same name with `BatteryMeter.exe` attached. Its notes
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
- UI looks are checked by eye (run the app, open the popup); behaviour behind it lives in testable classes
  (`BatterySummary`, `BatteryMonitor`, `DeviceRow`).
