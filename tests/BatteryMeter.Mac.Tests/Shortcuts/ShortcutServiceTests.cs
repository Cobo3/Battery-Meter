using Avalonia.Input;
using BatteryMeter.Mac.Popup;
using BatteryMeter.Mac.Shortcuts;
using BatteryMeter.Mac.Tray;

namespace BatteryMeter.Mac.Tests.Shortcuts;

/// <summary>
/// Registers real hotkeys with macOS: ⌃⌥⇧⌘F19 and F18, which nothing uses. A second registration of the same
/// combination stands in for "another app holds it", as Carbon refuses a duplicate either way.
/// </summary>
[NonParallelizable]
public class ShortcutServiceTests
{
    static readonly MacShortcut free = new(MacModifiers.Control | MacModifiers.Option | MacModifiers.Shift | MacModifiers.Command, PhysicalKey.F19);
    static readonly MacShortcut other = free with { Key = PhysicalKey.F18 };

    readonly List<IDisposable> disposables = [];

    [SetUp]
    public void RequireMacOS()
    {
        if (!OperatingSystem.IsMacOS())
            Assert.Ignore("Registers macOS hotkeys.");
    }

    [TearDown]
    public void DisposeAll()
    {
        foreach (var disposable in disposables)
            disposable.Dispose();
        disposables.Clear();
    }

    T Track<T>(T disposable) where T : IDisposable
    {
        disposables.Add(disposable);
        return disposable;
    }

    ShortcutService NewService() => Track(new ShortcutService(() => { }));

    [Test]
    public void TrySet_FreeShortcut_IsActive()
    {
        var service = NewService();

        Assert.That((service.TrySet(free), service.IsActive, service.Current), Is.EqualTo((true, true, free)));
    }

    [Test]
    public void TrySet_HeldElsewhere_KeepsThePreviousOne()
    {
        Track(new GlobalHotkey(other, () => { }));
        var service = NewService();
        service.TrySet(free);

        Assert.That((service.TrySet(other), service.Current, service.IsActive), Is.EqualTo((false, free, true)));
    }

    [Test]
    public void TrySet_Null_RemovesIt()
    {
        var service = NewService();
        service.TrySet(free);

        Assert.That((service.TrySet(null), service.Current, service.IsActive), Is.EqualTo((true, (MacShortcut?)null, false)));
    }

    [Test]
    public void Suspend_FreesTheCombination_ResumeTakesItBack()
    {
        var service = NewService();
        service.TrySet(free);

        service.Suspend();
        using (var probe = new GlobalHotkey(free, () => { }))
            Assert.That(probe.IsRegistered, Is.True, "Free while suspended.");

        service.Resume();
        Assert.That(service.IsActive, Is.True);
    }

    [Test]
    public void Load_HeldElsewhere_KeepsItButInactive()
    {
        Track(new GlobalHotkey(free, () => { }));
        var service = NewService();

        service.Load(free);

        Assert.That((service.Current, service.IsActive), Is.EqualTo((free, false)));
    }

    [Test]
    public void Dispose_UnregistersIt()
    {
        var service = new ShortcutService(() => { });
        service.TrySet(free);

        service.Dispose();

        using var probe = new GlobalHotkey(free, () => { });
        Assert.That(probe.IsRegistered, Is.True);
    }

    [Test]
    public void Texts_SayWhetherTheShortcutWorks()
    {
        Track(new GlobalHotkey(other, () => { }));
        var none = NewService();
        var active = NewService();
        active.TrySet(free);
        var taken = NewService();
        taken.Load(other);

        Assert.Multiple(() =>
        {
            Assert.That(MenuBarIcon.ShowDevicesText(none), Is.EqualTo("Show Devices"));
            Assert.That(MenuBarIcon.ShowDevicesText(active), Is.EqualTo("Show Devices (⌃⌥⇧⌘F19)"));
            Assert.That(MenuBarIcon.ShowDevicesText(taken), Is.EqualTo("Show Devices (⌃⌥⇧⌘F18 is used by another app)"));
            Assert.That(DevicesPopup.ShortcutToolTip(none), Is.EqualTo("Set shortcut"));
            Assert.That(DevicesPopup.ShortcutToolTip(active), Is.EqualTo("Shortcut: ⌃⌥⇧⌘F19"));
            Assert.That(DevicesPopup.ShortcutToolTip(taken), Is.EqualTo("Shortcut: ⌃⌥⇧⌘F18, used by another app"));
        });
    }
}
