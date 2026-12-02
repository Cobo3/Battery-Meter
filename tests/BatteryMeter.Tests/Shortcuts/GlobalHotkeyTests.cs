using System.Windows.Input;
using BatteryMeter.Shortcuts;

namespace BatteryMeter.Tests.Shortcuts;

public class GlobalHotkeyTests
{
    [Test]
    public void Describe_ListsModifiersInWindowsOrder()
    {
        var text = GlobalHotkey.Describe(ModifierKeys.Shift | ModifierKeys.Alt | ModifierKeys.Control | ModifierKeys.Windows, Key.B);

        Assert.That(text, Is.EqualTo("Win+Ctrl+Alt+Shift+B"));
    }
}
