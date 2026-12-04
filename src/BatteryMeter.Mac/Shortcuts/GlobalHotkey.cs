using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace BatteryMeter.Mac.Shortcuts;

/// <summary>
/// A keyboard shortcut that works whichever app has the focus, through Carbon's RegisterEventHotKey: still
/// the macOS API for this, and the only one that needs no Accessibility or Input Monitoring permission.
/// Presses arrive on the main thread, through the app's run loop.
/// </summary>
internal sealed unsafe class GlobalHotkey : IDisposable
{
    const string Carbon = "/System/Library/Frameworks/Carbon.framework/Carbon";
    const uint Signature = 'B' << 24 | 't' << 16 | 'M' << 8 | 't';
    const uint EventClassKeyboard = 'k' << 24 | 'e' << 16 | 'y' << 8 | 'b';
    const uint EventHotKeyPressed = 5;
    const uint EventParamDirectObject = '-' << 24 | '-' << 16 | '-' << 8 | '-';
    const uint TypeEventHotKeyId = 'h' << 24 | 'k' << 16 | 'i' << 8 | 'd';
    /// <summary>kEventHotKeyExclusive: fail when another app holds the combination, rather than share it.</summary>
    const uint Exclusive = 1;

    const uint CmdKey = 0x0100, ShiftKey = 0x0200, OptionKey = 0x0800, ControlKey = 0x1000;

    static readonly Dictionary<uint, Action> pressedById = [];
    static bool handlerInstalled;
    static uint lastId;

    readonly uint id;
    readonly IntPtr hotKeyRef;

    /// <summary>False when another app already owns the shortcut, or the key can't be a hotkey.</summary>
    public bool IsRegistered { get; }

    /// <summary>The Carbon status of the registration: 0 when it worked.</summary>
    public int Status { get; }

    public GlobalHotkey(MacShortcut shortcut, Action pressed)
    {
        InstallHandler();
        id = ++lastId;
        if (MacKeyCodes.For(shortcut.Key) is not { } keyCode)
        {
            Status = -1;
            return;
        }

        Status = RegisterEventHotKey(keyCode, CarbonModifiers(shortcut.Modifiers), new EventHotKeyId(Signature, id), GetApplicationEventTarget(), Exclusive, out hotKeyRef);
        IsRegistered = Status == 0;
        if (IsRegistered)
            pressedById[id] = pressed;
    }

    internal static uint CarbonModifiers(MacModifiers modifiers) =>
        (modifiers.HasFlag(MacModifiers.Command) ? CmdKey : 0)
        | (modifiers.HasFlag(MacModifiers.Shift) ? ShiftKey : 0)
        | (modifiers.HasFlag(MacModifiers.Option) ? OptionKey : 0)
        | (modifiers.HasFlag(MacModifiers.Control) ? ControlKey : 0);

    static void InstallHandler()
    {
        if (handlerInstalled)
            return;
        var pressedEvent = new EventTypeSpec(EventClassKeyboard, EventHotKeyPressed);
        var status = InstallEventHandler(GetApplicationEventTarget(), &OnHotKeyEvent, 1, &pressedEvent, IntPtr.Zero, IntPtr.Zero);
        if (status != 0)
            throw new InvalidOperationException($"InstallEventHandler failed: {status}");
        handlerInstalled = true;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    static int OnHotKeyEvent(IntPtr nextHandler, IntPtr theEvent, IntPtr userData)
    {
        EventHotKeyId hotKey;
        var status = GetEventParameter(theEvent, EventParamDirectObject, TypeEventHotKeyId, IntPtr.Zero, (nuint)sizeof(EventHotKeyId), IntPtr.Zero, &hotKey);
        if (status == 0 && hotKey.Signature == Signature && pressedById.TryGetValue(hotKey.Id, out var pressed))
        {
            try
            {
                pressed();
            }
            catch (Exception e)
            {
                // An exception must not cross back into Carbon.
                System.Diagnostics.Trace.TraceError($"Hotkey handler failed: {e}");
            }
        }
        return 0;
    }

    public void Dispose()
    {
        if (!IsRegistered)
            return;
        UnregisterEventHotKey(hotKeyRef);
        pressedById.Remove(id);
    }

    [StructLayout(LayoutKind.Sequential)]
    readonly record struct EventHotKeyId(uint Signature, uint Id);

    [StructLayout(LayoutKind.Sequential)]
    readonly record struct EventTypeSpec(uint EventClass, uint EventKind);

    [DllImport(Carbon)]
    static extern IntPtr GetApplicationEventTarget();

    [DllImport(Carbon)]
    static extern int RegisterEventHotKey(uint keyCode, uint modifiers, EventHotKeyId id, IntPtr target, uint options, out IntPtr hotKeyRef);

    [DllImport(Carbon)]
    static extern int UnregisterEventHotKey(IntPtr hotKeyRef);

    [DllImport(Carbon)]
    static extern int InstallEventHandler(IntPtr target, delegate* unmanaged[Cdecl]<IntPtr, IntPtr, IntPtr, int> handler, uint numTypes, EventTypeSpec* types, IntPtr userData, IntPtr handlerRef);

    [DllImport(Carbon)]
    static extern int GetEventParameter(IntPtr theEvent, uint name, uint desiredType, IntPtr actualType, nuint bufferSize, IntPtr actualSize, EventHotKeyId* data);
}
