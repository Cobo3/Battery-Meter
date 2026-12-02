using System.Text.Json.Serialization;
using System.Windows.Input;

namespace BatteryMeter.Shortcuts;

/// <summary>A key combination such as Ctrl+Alt+B.</summary>
internal sealed record Shortcut(ModifierKeys Modifiers, Key Key)
{
    /// <summary>
    /// Shift alone is not enough: Shift+B is typing a capital B, and a global shortcut would steal it
    /// from every app.
    /// </summary>
    public const ModifierKeys RequiredModifiers = ModifierKeys.Control | ModifierKeys.Alt | ModifierKeys.Windows;

    [JsonIgnore]
    public bool HasRequiredModifier =>(Modifiers & RequiredModifiers) != 0;

    /// <summary>Why this combination can't be a shortcut, in words for the user; null when it can.</summary>
    [JsonIgnore]
    public string? Problem => HasRequiredModifier ? null : $"{this} would stop working in every other app. Add Ctrl, Alt or Win.";

    public override string ToString() => Describe(Modifiers, Key);

    /// <param name="key">Null while only modifiers are held: ends with a "+" to show more is expected.</param>
    public static string Describe(ModifierKeys modifiers, Key? key)
    {
        var parts = new List<string>();
        if (modifiers.HasFlag(ModifierKeys.Windows)) parts.Add("Win");
        if (modifiers.HasFlag(ModifierKeys.Control)) parts.Add("Ctrl");
        if (modifiers.HasFlag(ModifierKeys.Alt)) parts.Add("Alt");
        if (modifiers.HasFlag(ModifierKeys.Shift)) parts.Add("Shift");
        parts.Add(key is { } pressed ? KeyName(pressed) : "");
        return string.Join("+", parts);
    }

    static string KeyName(Key key) => key switch
    {
        >= Key.D0 and <= Key.D9 => ((char)('0' + (key - Key.D0))).ToString(),
        >= Key.NumPad0 and <= Key.NumPad9 => $"Num {key - Key.NumPad0}",
        _ => key.ToString(),
    };

    /// <summary>Keys that only modify others; pressing one does not finish a shortcut.</summary>
    public static bool IsModifierKey(Key key) => key is
        Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or
        Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin;
}
