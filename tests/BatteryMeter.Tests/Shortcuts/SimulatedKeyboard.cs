using System.Runtime.InteropServices;
using System.Windows.Input;
using System.Windows.Threading;

namespace BatteryMeter.Tests.Shortcuts;

/// <summary>
/// Types keys as if on a real keyboard, through SendInput, and pumps the calling thread's message loop,
/// which a low-level keyboard hook calls back through. Needs an interactive desktop: the test goes
/// Inconclusive without one.
/// </summary>
internal static class SimulatedKeyboard
{
    const uint KeyUp = 0x0002;

    /// <summary>Presses the keys in order, then releases them in reverse, as a person types a combination.</summary>
    public static void Type(params Key[] keys)
    {
        var inputs = keys.Select(key => Input.Key(key, 0))
            .Concat(keys.Reverse().Select(key => Input.Key(key, KeyUp)))
            .ToArray();
        if (SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<Input>()) != inputs.Length)
            Assert.Inconclusive("SendInput was blocked (no interactive desktop?).");
    }

    public static void PumpUntil(Func<bool> done, TimeSpan timeout)
    {
        var frame = new DispatcherFrame();
        var deadline = DateTime.UtcNow + timeout;
        var timer = new DispatcherTimer(TimeSpan.FromMilliseconds(10), DispatcherPriority.Background,
            (_, _) => frame.Continue = !done() && DateTime.UtcNow < deadline, Dispatcher.CurrentDispatcher);
        timer.Start();
        Dispatcher.PushFrame(frame);
        timer.Stop();
    }

    [StructLayout(LayoutKind.Sequential)]
    struct Input
    {
        public uint Type;
        public KeyboardInput Keyboard;

        public static Input Key(Key key, uint flags) => new()
        {
            Type = 1,
            Keyboard = new KeyboardInput { VirtualKey = (ushort)KeyInterop.VirtualKeyFromKey(key), Flags = flags },
        };
    }

    /// <summary>KEYBDINPUT, padded to the size of the union's largest member (MOUSEINPUT).</summary>
    [StructLayout(LayoutKind.Sequential)]
    struct KeyboardInput
    {
        public ushort VirtualKey;
        public ushort ScanCode;
        public uint Flags;
        public uint Time;
        public IntPtr ExtraInfo;
        readonly long padding;
    }

    [DllImport("user32.dll", SetLastError = true)]
    static extern uint SendInput(uint count, Input[] inputs, int size);
}
