using System.Text.Json.Serialization;
using Avalonia.Input;

namespace BatteryMeter.Mac.Shortcuts;

[Flags]
public enum MacModifiers
{
    None = 0,
    Control = 1,
    Option = 2,
    Shift = 4,
    Command = 8,
}

/// <summary>
/// A key combination such as ⌃⌥B. The key is a physical one (its position on a US keyboard), which is
/// what macOS hotkeys are registered by.
/// </summary>
internal sealed record MacShortcut(MacModifiers Modifiers, PhysicalKey Key)
{
    /// <summary>
    /// Shift alone is not enough: ⇧B is typing a capital B, and a global shortcut would steal it
    /// from every app.
    /// </summary>
    public const MacModifiers RequiredModifiers = MacModifiers.Control | MacModifiers.Option | MacModifiers.Command;

    [JsonIgnore]
    public bool HasRequiredModifier => (Modifiers & RequiredModifiers) != 0;

    /// <summary>Why this combination can't be a shortcut, in words for the user; null when it can.</summary>
    [JsonIgnore]
    public string? Problem =>
        !HasRequiredModifier ? $"{this} would stop working in every other app. Add ⌃, ⌥ or ⌘."
        : MacKeyCodes.For(Key) is null ? $"{KeyName(Key)} can't be used in a shortcut. Try a letter, a number or an F key."
        : null;

    public override string ToString() => Describe(Modifiers, Key);

    public static MacModifiers ModifiersFrom(KeyModifiers modifiers) =>
        (modifiers.HasFlag(KeyModifiers.Control) ? MacModifiers.Control : 0)
        | (modifiers.HasFlag(KeyModifiers.Alt) ? MacModifiers.Option : 0)
        | (modifiers.HasFlag(KeyModifiers.Shift) ? MacModifiers.Shift : 0)
        | (modifiers.HasFlag(KeyModifiers.Meta) ? MacModifiers.Command : 0);

    /// <summary>In the order macOS menus write them: ⌃⌥⇧⌘ then the key.</summary>
    /// <param name="key">Null while only modifiers are held.</param>
    public static string Describe(MacModifiers modifiers, PhysicalKey? key)
    {
        var text = (modifiers.HasFlag(MacModifiers.Control) ? "⌃" : "")
            + (modifiers.HasFlag(MacModifiers.Option) ? "⌥" : "")
            + (modifiers.HasFlag(MacModifiers.Shift) ? "⇧" : "")
            + (modifiers.HasFlag(MacModifiers.Command) ? "⌘" : "");
        return key is { } pressed ? text + KeyName(pressed) : text;
    }

    static string KeyName(PhysicalKey key) => key switch
    {
        >= PhysicalKey.Digit0 and <= PhysicalKey.Digit9 => ((char)('0' + (key - PhysicalKey.Digit0))).ToString(),
        >= PhysicalKey.NumPad0 and <= PhysicalKey.NumPad9 => $"Num {key - PhysicalKey.NumPad0}",
        PhysicalKey.Space => "Space",
        PhysicalKey.Enter => "↩",
        PhysicalKey.Tab => "⇥",
        PhysicalKey.Backspace => "⌫",
        PhysicalKey.Delete => "⌦",
        PhysicalKey.Escape => "⎋",
        PhysicalKey.ArrowLeft => "←",
        PhysicalKey.ArrowRight => "→",
        PhysicalKey.ArrowUp => "↑",
        PhysicalKey.ArrowDown => "↓",
        PhysicalKey.Home => "↖",
        PhysicalKey.End => "↘",
        PhysicalKey.PageUp => "⇞",
        PhysicalKey.PageDown => "⇟",
        PhysicalKey.Minus => "-",
        PhysicalKey.Equal => "=",
        PhysicalKey.BracketLeft => "[",
        PhysicalKey.BracketRight => "]",
        PhysicalKey.Backslash => "\\",
        PhysicalKey.Semicolon => ";",
        PhysicalKey.Quote => "'",
        PhysicalKey.Backquote => "`",
        PhysicalKey.Comma => ",",
        PhysicalKey.Period => ".",
        PhysicalKey.Slash => "/",
        _ => key.ToString(),
    };

    /// <summary>Keys that only modify others; pressing one does not finish a shortcut.</summary>
    public static bool IsModifierKey(PhysicalKey key) => key is
        PhysicalKey.ControlLeft or PhysicalKey.ControlRight or PhysicalKey.AltLeft or PhysicalKey.AltRight or
        PhysicalKey.ShiftLeft or PhysicalKey.ShiftRight or PhysicalKey.MetaLeft or PhysicalKey.MetaRight or
        PhysicalKey.CapsLock or PhysicalKey.None;
}
