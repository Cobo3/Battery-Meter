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

## Testing
- Every new test must be seen failing once. For tests written after the code, break the code on purpose
  (mutations of single lines, reverted with git) and check each test fails at least once.
- `[Explicit, Category("Hardware")]` probes in `tests/.../Hardware` read the real devices; use them to check
  protocol changes on Toni's machine.
- UI looks are checked by eye (run the app, open the popup); behaviour behind it lives in testable classes
  (`BatterySummary`, `BatteryMonitor`, `DeviceRow`).
