using Avalonia.Input;
using BatteryMeter.Mac.Shortcuts;

namespace BatteryMeter.Mac.Tests.Shortcuts;

public class MacShortcutTests
{
    [Test]
    public void ToString_ModifiersInMacMenuOrder()
    {
        var shortcut = new MacShortcut(MacModifiers.Command | MacModifiers.Shift | MacModifiers.Option | MacModifiers.Control, PhysicalKey.B);

        Assert.That(shortcut.ToString(), Is.EqualTo("⌃⌥⇧⌘B"));
    }

    [TestCase(PhysicalKey.Digit7, "⌥7")]
    [TestCase(PhysicalKey.F5, "⌥F5")]
    [TestCase(PhysicalKey.ArrowUp, "⌥↑")]
    [TestCase(PhysicalKey.Space, "⌥Space")]
    [TestCase(PhysicalKey.NumPad3, "⌥Num 3")]
    [TestCase(PhysicalKey.Slash, "⌥/")]
    public void ToString_KeyNames(PhysicalKey key, string expected)
    {
        Assert.That(new MacShortcut(MacModifiers.Option, key).ToString(), Is.EqualTo(expected));
    }

    [Test]
    public void Describe_OnlyModifiersHeld()
    {
        Assert.That(MacShortcut.Describe(MacModifiers.Control | MacModifiers.Command, null), Is.EqualTo("⌃⌘"));
    }

    [TestCase(MacModifiers.Control)]
    [TestCase(MacModifiers.Option)]
    [TestCase(MacModifiers.Command)]
    [TestCase(MacModifiers.Shift | MacModifiers.Command)]
    public void Problem_WithARequiredModifier_IsNone(MacModifiers modifiers)
    {
        Assert.That(new MacShortcut(modifiers, PhysicalKey.B).Problem, Is.Null);
    }

    [TestCase(MacModifiers.None)]
    [TestCase(MacModifiers.Shift)]
    public void Problem_WithoutARequiredModifier_SaysWhatToAdd(MacModifiers modifiers)
    {
        Assert.That(new MacShortcut(modifiers, PhysicalKey.B).Problem, Does.Contain("Add ⌃, ⌥ or ⌘"));
    }

    [Test]
    public void Problem_KeyWithoutAMacKeyCode_SaysSo()
    {
        Assert.That(new MacShortcut(MacModifiers.Command, PhysicalKey.F24).Problem, Does.Contain("can't be used"));
    }

    [Test]
    public void ModifiersFrom_AltIsOptionAndMetaIsCommand()
    {
        var modifiers = MacShortcut.ModifiersFrom(KeyModifiers.Alt | KeyModifiers.Meta | KeyModifiers.Control | KeyModifiers.Shift);

        Assert.That(modifiers, Is.EqualTo(MacModifiers.Option | MacModifiers.Command | MacModifiers.Control | MacModifiers.Shift));
    }

    [TestCase(PhysicalKey.MetaLeft, true)]
    [TestCase(PhysicalKey.AltRight, true)]
    [TestCase(PhysicalKey.ControlLeft, true)]
    [TestCase(PhysicalKey.ShiftRight, true)]
    [TestCase(PhysicalKey.CapsLock, true)]
    [TestCase(PhysicalKey.B, false)]
    public void IsModifierKey(PhysicalKey key, bool expected)
    {
        Assert.That(MacShortcut.IsModifierKey(key), Is.EqualTo(expected));
    }
}

public class MacKeyCodesTests
{
    [Test]
    public void EveryLetterAndDigit_HasADistinctCode()
    {
        var keys = Enumerable.Range(0, 26).Select(i => PhysicalKey.A + i)
            .Concat(Enumerable.Range(0, 10).Select(i => PhysicalKey.Digit0 + i))
            .ToList();

        var codes = keys.Select(MacKeyCodes.For).ToList();

        Assert.That(codes, Has.None.Null.And.Unique);
    }

    // Spot checks against Carbon's Events.h.
    [TestCase(PhysicalKey.A, 0x00)]
    [TestCase(PhysicalKey.B, 0x0B)]
    [TestCase(PhysicalKey.Digit0, 0x1D)]
    [TestCase(PhysicalKey.F1, 0x7A)]
    [TestCase(PhysicalKey.F19, 0x50)]
    [TestCase(PhysicalKey.Space, 0x31)]
    public void For_MatchesCarbon(PhysicalKey key, int code)
    {
        Assert.That(MacKeyCodes.For(key), Is.EqualTo((ushort)code));
    }
}

public class GlobalHotkeyTests
{
    // cmdKey, shiftKey, optionKey and controlKey in Carbon's Events.h.
    [TestCase(MacModifiers.Command, 0x0100u)]
    [TestCase(MacModifiers.Shift, 0x0200u)]
    [TestCase(MacModifiers.Option, 0x0800u)]
    [TestCase(MacModifiers.Control, 0x1000u)]
    [TestCase(MacModifiers.Control | MacModifiers.Option, 0x1800u)]
    public void CarbonModifiers_MatchCarbon(MacModifiers modifiers, uint expected)
    {
        Assert.That(GlobalHotkey.CarbonModifiers(modifiers), Is.EqualTo(expected));
    }
}
