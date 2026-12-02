using System.Runtime.InteropServices;
using System.Windows.Input;
using System.Windows.Threading;
using BatteryMeter.Shortcuts;

namespace BatteryMeter.Tests.Shortcuts;

/// <summary>
/// Installs the real low-level hook and types F24, a key no keyboard has, through SendInput.
/// STA: the hook calls back through this thread's message loop, pumped here by a dispatcher frame.
/// </summary>
[Apartment(ApartmentState.STA)]
public class KeyboardCaptureTests
{
    static readonly TimeSpan wait = TimeSpan.FromSeconds(2);

    [Test]
    public void Capture_KeyTyped_ReportsItGoingDownAndUp()
    {
        var keys = new List<(Key, bool)>();
        using var capture = new KeyboardCapture((key, isDown) => keys.Add((key, isDown)));

        TypeF24();
        PumpUntil(() => keys.Count >= 2);

        Assert.That(keys, Is.EqualTo(new[] { (Key.F24, true), (Key.F24, false) }));
    }

    [Test]
    public void Capture_Disposed_ReportsNothing()
    {
        var keys = new List<(Key, bool)>();
        var capture = new KeyboardCapture((key, isDown) => keys.Add((key, isDown)));
        capture.Dispose();

        TypeF24();
        PumpUntil(() => false, TimeSpan.FromMilliseconds(300));

        Assert.That(keys, Is.Empty);
    }

    static void PumpUntil(Func<bool> done, TimeSpan? timeout = null)
    {
        var frame = new DispatcherFrame();
        var deadline = DateTime.UtcNow + (timeout ?? wait);
        var timer = new DispatcherTimer(TimeSpan.FromMilliseconds(10), DispatcherPriority.Background,
            (_, _) => frame.Continue = !done() && DateTime.UtcNow < deadline, Dispatcher.CurrentDispatcher);
        timer.Start();
        Dispatcher.PushFrame(frame);
        timer.Stop();
    }

    static void TypeF24()
    {
        const ushort vkF24 = 0x87;
        Input[] inputs = [Input.Key(vkF24, 0), Input.Key(vkF24, KeyUp)];
        if (SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<Input>()) != inputs.Length)
            Assert.Inconclusive("SendInput was blocked (no interactive desktop?).");
    }

    const uint KeyUp = 0x0002;

    [StructLayout(LayoutKind.Sequential)]
    struct Input
    {
        public uint Type;
        public KeyboardInput Keyboard;

        public static Input Key(ushort virtualKey, uint flags) =>
            new() { Type = 1, Keyboard = new KeyboardInput { VirtualKey = virtualKey, Flags = flags } };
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
