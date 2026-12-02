using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Input;

namespace BatteryMeter.Shortcuts;

/// <summary>
/// Takes every key press, system-wide, until disposed, and keeps it from Windows and other apps.
/// Recording a shortcut needs this: the shell acts on most Win combinations (Win+B, Win+E…) before
/// any window sees them, and Win alone would open Start.
/// </summary>
/// <remarks>A low-level hook calls back on the thread that installed it, through its message loop.</remarks>
internal sealed class KeyboardCapture : IDisposable
{
    const int WhKeyboardLowLevel = 13;
    const int WmKeyDown = 0x0100;
    const int WmSysKeyDown = 0x0104;

    readonly HookProc callback; // Held so the delegate outlives the hook that points at it.
    readonly Action<Key, bool> keyChanged;
    IntPtr hook;

    /// <param name="keyChanged">Called with each key and whether it went down (true) or up.</param>
    public KeyboardCapture(Action<Key, bool> keyChanged)
    {
        this.keyChanged = keyChanged;
        callback = OnKey;
        hook = SetWindowsHookEx(WhKeyboardLowLevel, callback, GetModuleHandle(null), 0);
        if (hook == IntPtr.Zero)
            throw new Win32Exception();
    }

    IntPtr OnKey(int code, IntPtr message, IntPtr data)
    {
        if (code < 0)
            return CallNextHookEx(hook, code, message, data);

        var virtualKey = Marshal.ReadInt32(data); // KBDLLHOOKSTRUCT.vkCode
        keyChanged(KeyInterop.KeyFromVirtualKey(virtualKey), message is WmKeyDown or WmSysKeyDown);
        return 1;
    }

    public void Dispose()
    {
        if (hook == IntPtr.Zero)
            return;
        UnhookWindowsHookEx(hook);
        hook = IntPtr.Zero;
    }

    delegate IntPtr HookProc(int code, IntPtr message, IntPtr data);

    [DllImport("user32.dll", SetLastError = true)]
    static extern IntPtr SetWindowsHookEx(int hookType, HookProc callback, IntPtr module, uint threadId);

    [DllImport("user32.dll")]
    static extern bool UnhookWindowsHookEx(IntPtr hook);

    [DllImport("user32.dll")]
    static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr message, IntPtr data);

    [DllImport("kernel32.dll")]
    static extern IntPtr GetModuleHandle(string? moduleName);
}
