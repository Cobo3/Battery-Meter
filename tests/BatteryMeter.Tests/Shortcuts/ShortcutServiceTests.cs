using System.Windows.Input;
using BatteryMeter.Popup;
using BatteryMeter.Shortcuts;
using BatteryMeter.Tray;

namespace BatteryMeter.Tests.Shortcuts;

/// <summary>
/// Registers real shortcuts with Windows, on combinations nobody uses (F21-F24), so it can be
/// told whether Windows accepted them. STA: the hotkey window needs a WPF dispatcher thread.
/// </summary>
[Apartment(ApartmentState.STA)]
public class ShortcutServiceTests
{
    static readonly Shortcut first = new(ModifierKeys.Control | ModifierKeys.Alt | ModifierKeys.Shift, Key.F23);
    static readonly Shortcut second = new(ModifierKeys.Control | ModifierKeys.Alt | ModifierKeys.Shift, Key.F24);

    [Test]
    public void Default_NoShortcut()
    {
        using var service = new ShortcutService(() => { });

        Assert.That((service.Current, service.IsActive), Is.EqualTo(((Shortcut?)null, false)));
    }

    [Test]
    public void TrySet_FreeCombination_IsActive()
    {
        using var service = new ShortcutService(() => { });

        Assert.Multiple(() =>
        {
            Assert.That(service.TrySet(first), Is.True);
            Assert.That((service.Current, service.IsActive), Is.EqualTo((first, true)));
        });
    }

    [Test]
    public void TrySet_CombinationAnotherAppHolds_RefusesAndKeepsThePreviousOne()
    {
        using var otherApp = new ShortcutService(() => { });
        otherApp.TrySet(second);
        using var service = new ShortcutService(() => { });
        service.TrySet(first);

        Assert.Multiple(() =>
        {
            Assert.That(service.TrySet(second), Is.False);
            Assert.That((service.Current, service.IsActive), Is.EqualTo((first, true)));
        });
    }

    [Test]
    public void TrySet_Null_RemovesTheShortcutAndFreesTheCombination()
    {
        using var service = new ShortcutService(() => { });
        service.TrySet(first);

        service.TrySet(null);
        using var otherApp = new ShortcutService(() => { });

        Assert.Multiple(() =>
        {
            Assert.That((service.Current, service.IsActive), Is.EqualTo(((Shortcut?)null, false)));
            Assert.That(otherApp.TrySet(first), Is.True);
        });
    }

    [Test]
    public void Suspend_FreesTheCombinationAndResumeTakesItBack()
    {
        using var service = new ShortcutService(() => { });
        service.TrySet(first);

        service.Suspend();
        var activeWhileSuspended = service.IsActive;
        service.Resume();

        Assert.That((activeWhileSuspended, service.IsActive, service.Current), Is.EqualTo((false, true, first)));
    }

    [Test]
    public void Load_CombinationAnotherAppHolds_KeepsItButInactive()
    {
        using var otherApp = new ShortcutService(() => { });
        otherApp.TrySet(first);
        using var service = new ShortcutService(() => { });

        service.Load(first);

        Assert.That((service.Current, service.IsActive), Is.EqualTo((first, false)));
    }

    [Test]
    public void MenuText_NoShortcut_IsPlain()
    {
        using var service = new ShortcutService(() => { });

        Assert.That(TrayIcon.ShowDevicesText(service), Is.EqualTo("Show devices"));
    }

    [Test]
    public void MenuText_ActiveShortcut_ShowsIt()
    {
        using var service = new ShortcutService(() => { });
        service.TrySet(first);

        Assert.That(TrayIcon.ShowDevicesText(service), Is.EqualTo("Show devices (Ctrl+Alt+Shift+F23)"));
    }

    [Test]
    public void MenuText_ShortcutHeldByAnotherApp_SaysSo()
    {
        using var otherApp = new ShortcutService(() => { });
        otherApp.TrySet(first);
        using var service = new ShortcutService(() => { });
        service.Load(first);

        Assert.That(TrayIcon.ShowDevicesText(service), Is.EqualTo("Show devices (Ctrl+Alt+Shift+F23 is used by another app)"));
    }

    [Test]
    public void ButtonToolTip_NoShortcut_OffersToSetOne()
    {
        using var service = new ShortcutService(() => { });

        Assert.That(DevicesPopup.ShortcutToolTip(service), Is.EqualTo("Set shortcut"));
    }

    [Test]
    public void ButtonToolTip_ActiveShortcut_ShowsIt()
    {
        using var service = new ShortcutService(() => { });
        service.TrySet(first);

        Assert.That(DevicesPopup.ShortcutToolTip(service), Is.EqualTo("Shortcut: Ctrl+Alt+Shift+F23"));
    }

    [Test]
    public void ButtonToolTip_ShortcutHeldByAnotherApp_SaysSo()
    {
        using var otherApp = new ShortcutService(() => { });
        otherApp.TrySet(first);
        using var service = new ShortcutService(() => { });
        service.Load(first);

        Assert.That(DevicesPopup.ShortcutToolTip(service), Is.EqualTo("Shortcut: Ctrl+Alt+Shift+F23, used by another app"));
    }
}
