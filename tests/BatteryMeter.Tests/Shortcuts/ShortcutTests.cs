using System.Windows.Input;
using BatteryMeter.Shortcuts;

namespace BatteryMeter.Tests.Shortcuts;

public class ShortcutTests
{
    [Test]
    public void ToString_ListsModifiersInWindowsOrder()
    {
        var shortcut = new Shortcut(ModifierKeys.Shift | ModifierKeys.Alt | ModifierKeys.Control | ModifierKeys.Windows, Key.B);

        Assert.That(shortcut.ToString(), Is.EqualTo("Win+Ctrl+Alt+Shift+B"));
    }

    [TestCase(Key.D7, "Ctrl+7", TestName = "ToString_DigitKey_IsTheDigit")]
    [TestCase(Key.NumPad7, "Ctrl+Num 7", TestName = "ToString_NumPadKey_SaysNum")]
    [TestCase(Key.F5, "Ctrl+F5", TestName = "ToString_FunctionKey_IsItsName")]
    public void ToString_KeyNames(Key key, string expected)
    {
        Assert.That(new Shortcut(ModifierKeys.Control, key).ToString(), Is.EqualTo(expected));
    }

    [Test]
    public void Describe_OnlyModifiersHeld_EndsWaitingForAKey()
    {
        Assert.That(Shortcut.Describe(ModifierKeys.Control | ModifierKeys.Alt, null), Is.EqualTo("Ctrl+Alt+"));
    }

    [TestCase(ModifierKeys.Control, true)]
    [TestCase(ModifierKeys.Alt, true)]
    [TestCase(ModifierKeys.Windows, true)]
    [TestCase(ModifierKeys.Shift | ModifierKeys.Windows, true)]
    [TestCase(ModifierKeys.Shift, false)]
    [TestCase(ModifierKeys.None, false)]
    public void HasRequiredModifier(ModifierKeys modifiers, bool expected)
    {
        Assert.That(new Shortcut(modifiers, Key.B).HasRequiredModifier, Is.EqualTo(expected));
    }

    [Test]
    public void Problem_ShiftAndALetter_SaysWhyAndWhatToAdd()
    {
        Assert.That(new Shortcut(ModifierKeys.Shift, Key.B).Problem,
            Is.EqualTo("Shift+B would stop working in every other app. Add Ctrl, Alt or Win."));
    }

    [Test]
    public void Problem_WithARequiredModifier_IsNone()
    {
        Assert.That(new Shortcut(ModifierKeys.Windows | ModifierKeys.Shift, Key.B).Problem, Is.Null);
    }

    [TestCase(Key.LeftCtrl, true)]
    [TestCase(Key.RightAlt, true)]
    [TestCase(Key.LWin, true)]
    [TestCase(Key.RightShift, true)]
    [TestCase(Key.B, false)]
    public void IsModifierKey(Key key, bool expected)
    {
        Assert.That(Shortcut.IsModifierKey(key), Is.EqualTo(expected));
    }
}
