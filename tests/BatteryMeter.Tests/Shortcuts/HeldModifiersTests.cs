using System.Windows.Input;
using BatteryMeter.Shortcuts;

namespace BatteryMeter.Tests.Shortcuts;

public class HeldModifiersTests
{
    [Test]
    public void Modifiers_PressedKeys_AreCombined()
    {
        var held = new HeldModifiers();

        held.Change(Key.LWin, isDown: true);
        held.Change(Key.RightShift, isDown: true);

        Assert.That(held.Modifiers, Is.EqualTo(ModifierKeys.Windows | ModifierKeys.Shift));
    }

    [Test]
    public void Modifiers_ReleasedKey_IsDropped()
    {
        var held = new HeldModifiers();
        held.Change(Key.LeftCtrl, isDown: true);
        held.Change(Key.LeftAlt, isDown: true);

        held.Change(Key.LeftCtrl, isDown: false);

        Assert.That(held.Modifiers, Is.EqualTo(ModifierKeys.Alt));
    }

    [Test]
    public void Modifiers_OneOfTwoShiftsReleased_ShiftIsStillHeld()
    {
        var held = new HeldModifiers();
        held.Change(Key.LeftShift, isDown: true);
        held.Change(Key.RightShift, isDown: true);

        held.Change(Key.LeftShift, isDown: false);

        Assert.That(held.Modifiers, Is.EqualTo(ModifierKeys.Shift));
    }

    [Test]
    public void Modifiers_OtherKeys_AreIgnored()
    {
        var held = new HeldModifiers();

        held.Change(Key.B, isDown: true);

        Assert.That(held.Modifiers, Is.EqualTo(ModifierKeys.None));
    }
}
