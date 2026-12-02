using System.Windows.Input;

namespace BatteryMeter.Shortcuts;

/// <summary>
/// The modifiers held down, followed key by key. Keys swallowed by a <see cref="KeyboardCapture"/>
/// never reach WPF, so <see cref="Keyboard.Modifiers"/> can't tell.
/// </summary>
internal sealed class HeldModifiers
{
    /// <summary>
    /// Every key down, left and right apart: releasing one Shift while the other is down keeps Shift held.
    /// Keys that modify nothing add nothing to <see cref="Modifiers"/>.
    /// </summary>
    readonly HashSet<Key> keys = [];

    public ModifierKeys Modifiers => keys.Aggregate(ModifierKeys.None, (modifiers, key) => modifiers | ModifierOf(key));

    public void Change(Key key, bool isDown)
    {
        if (isDown)
            keys.Add(key);
        else
            keys.Remove(key);
    }

    static ModifierKeys ModifierOf(Key key) => key switch
    {
        Key.LeftCtrl or Key.RightCtrl => ModifierKeys.Control,
        Key.LeftAlt or Key.RightAlt => ModifierKeys.Alt,
        Key.LeftShift or Key.RightShift => ModifierKeys.Shift,
        Key.LWin or Key.RWin => ModifierKeys.Windows,
        _ => ModifierKeys.None,
    };
}
