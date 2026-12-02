using System.Runtime.InteropServices;
using System.Windows.Input;
using System.Windows.Interop;

namespace BatteryMeter.Shortcuts;

/// <summary>A keyboard shortcut that works whichever app has the focus.</summary>
internal sealed class GlobalHotkey : IDisposable
{
    const int WmHotkey = 0x0312;
    const int ModNoRepeat = 0x4000;
    const int HotkeyId = 1;
    static readonly IntPtr messageOnlyParent = new(-3); // HWND_MESSAGE

    readonly HwndSource window;
    readonly Action pressed;

    /// <summary>False when another app already owns the shortcut.</summary>
    public bool IsRegistered { get; }

    public GlobalHotkey(Shortcut shortcut, Action pressed)
    {
        this.pressed = pressed;
        // No style: WPF's default, WS_VISIBLE, gets the window activated as it is created, taking the
        // activation from the app's own windows (the shortcut window closes when it loses it).
        window = new HwndSource(new HwndSourceParameters("Battery Meter hotkey") { ParentWindow = messageOnlyParent, WindowStyle = 0 });
        window.AddHook(OnMessage);
        // WPF's ModifierKeys values match RegisterHotKey's MOD_ALT/CONTROL/SHIFT/WIN.
        IsRegistered = RegisterHotKey(window.Handle, HotkeyId, (uint)shortcut.Modifiers | ModNoRepeat, (uint)KeyInterop.VirtualKeyFromKey(shortcut.Key));
    }

    IntPtr OnMessage(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message == WmHotkey && wParam == HotkeyId)
        {
            pressed();
            handled = true;
        }
        return IntPtr.Zero;
    }

    public void Dispose()
    {
        if (IsRegistered)
            UnregisterHotKey(window.Handle, HotkeyId);
        window.Dispose();
    }

    [DllImport("user32.dll", SetLastError = true)]
    static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint virtualKey);

    [DllImport("user32.dll", SetLastError = true)]
    static extern bool UnregisterHotKey(IntPtr window, int id);
}
