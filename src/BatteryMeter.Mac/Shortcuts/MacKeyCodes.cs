using Avalonia.Input;

namespace BatteryMeter.Mac.Shortcuts;

/// <summary>macOS virtual key codes (kVK_* in Carbon's Events.h), which name physical keys like <see cref="PhysicalKey"/> does.</summary>
internal static class MacKeyCodes
{
    static readonly Dictionary<PhysicalKey, ushort> codes = new()
    {
        [PhysicalKey.A] = 0x00, [PhysicalKey.S] = 0x01, [PhysicalKey.D] = 0x02, [PhysicalKey.F] = 0x03,
        [PhysicalKey.H] = 0x04, [PhysicalKey.G] = 0x05, [PhysicalKey.Z] = 0x06, [PhysicalKey.X] = 0x07,
        [PhysicalKey.C] = 0x08, [PhysicalKey.V] = 0x09, [PhysicalKey.B] = 0x0B, [PhysicalKey.Q] = 0x0C,
        [PhysicalKey.W] = 0x0D, [PhysicalKey.E] = 0x0E, [PhysicalKey.R] = 0x0F, [PhysicalKey.Y] = 0x10,
        [PhysicalKey.T] = 0x11, [PhysicalKey.O] = 0x1F, [PhysicalKey.U] = 0x20, [PhysicalKey.I] = 0x22,
        [PhysicalKey.P] = 0x23, [PhysicalKey.L] = 0x25, [PhysicalKey.J] = 0x26, [PhysicalKey.K] = 0x28,
        [PhysicalKey.N] = 0x2D, [PhysicalKey.M] = 0x2E,

        [PhysicalKey.Digit1] = 0x12, [PhysicalKey.Digit2] = 0x13, [PhysicalKey.Digit3] = 0x14, [PhysicalKey.Digit4] = 0x15,
        [PhysicalKey.Digit6] = 0x16, [PhysicalKey.Digit5] = 0x17, [PhysicalKey.Digit9] = 0x19, [PhysicalKey.Digit7] = 0x1A,
        [PhysicalKey.Digit8] = 0x1C, [PhysicalKey.Digit0] = 0x1D,

        [PhysicalKey.Equal] = 0x18, [PhysicalKey.Minus] = 0x1B, [PhysicalKey.BracketRight] = 0x1E, [PhysicalKey.BracketLeft] = 0x21,
        [PhysicalKey.Quote] = 0x27, [PhysicalKey.Semicolon] = 0x29, [PhysicalKey.Backslash] = 0x2A, [PhysicalKey.Comma] = 0x2B,
        [PhysicalKey.Slash] = 0x2C, [PhysicalKey.Period] = 0x2F, [PhysicalKey.Backquote] = 0x32,

        [PhysicalKey.Enter] = 0x24, [PhysicalKey.Tab] = 0x30, [PhysicalKey.Space] = 0x31, [PhysicalKey.Backspace] = 0x33,
        [PhysicalKey.Escape] = 0x35, [PhysicalKey.Delete] = 0x75, [PhysicalKey.Home] = 0x73, [PhysicalKey.End] = 0x77,
        [PhysicalKey.PageUp] = 0x74, [PhysicalKey.PageDown] = 0x79,
        [PhysicalKey.ArrowLeft] = 0x7B, [PhysicalKey.ArrowRight] = 0x7C, [PhysicalKey.ArrowDown] = 0x7D, [PhysicalKey.ArrowUp] = 0x7E,

        [PhysicalKey.F1] = 0x7A, [PhysicalKey.F2] = 0x78, [PhysicalKey.F3] = 0x63, [PhysicalKey.F4] = 0x76,
        [PhysicalKey.F5] = 0x60, [PhysicalKey.F6] = 0x61, [PhysicalKey.F7] = 0x62, [PhysicalKey.F8] = 0x64,
        [PhysicalKey.F9] = 0x65, [PhysicalKey.F10] = 0x6D, [PhysicalKey.F11] = 0x67, [PhysicalKey.F12] = 0x6F,
        [PhysicalKey.F13] = 0x69, [PhysicalKey.F14] = 0x6B, [PhysicalKey.F15] = 0x71, [PhysicalKey.F16] = 0x6A,
        [PhysicalKey.F17] = 0x40, [PhysicalKey.F18] = 0x4F, [PhysicalKey.F19] = 0x50, [PhysicalKey.F20] = 0x5A,

        [PhysicalKey.NumPad0] = 0x52, [PhysicalKey.NumPad1] = 0x53, [PhysicalKey.NumPad2] = 0x54, [PhysicalKey.NumPad3] = 0x55,
        [PhysicalKey.NumPad4] = 0x56, [PhysicalKey.NumPad5] = 0x57, [PhysicalKey.NumPad6] = 0x58, [PhysicalKey.NumPad7] = 0x59,
        [PhysicalKey.NumPad8] = 0x5B, [PhysicalKey.NumPad9] = 0x5C,
    };

    /// <returns>Null for keys a hotkey can't be registered on.</returns>
    public static ushort? For(PhysicalKey key) => codes.TryGetValue(key, out var code) ? code : null;
}
