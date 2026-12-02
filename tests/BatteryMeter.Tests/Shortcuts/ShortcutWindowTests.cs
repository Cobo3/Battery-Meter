using System.Windows.Input;
using System.Windows.Threading;
using BatteryMeter.Shortcuts;

namespace BatteryMeter.Tests.Shortcuts;

/// <summary>
/// Opens the real window and types into it as the user would, on combinations nobody uses.
/// STA: the window, its keyboard hook and the hotkey all live on a WPF dispatcher thread.
/// </summary>
[Apartment(ApartmentState.STA)]
public class ShortcutWindowTests
{
    static readonly Shortcut free = new(ModifierKeys.Control | ModifierKeys.Alt | ModifierKeys.Shift, Key.F23);
    static readonly Shortcut otherFree = new(ModifierKeys.Control | ModifierKeys.Alt | ModifierKeys.Shift, Key.F24);
    static readonly TimeSpan wait = TimeSpan.FromSeconds(2);

    ShortcutService service = null!;
    List<Shortcut?> saved = null!;
    List<Exception> errors = null!;
    ShortcutWindow window = null!;
    bool closed;

    [SetUp]
    public void OpenWindow()
    {
        service = new ShortcutService(() => { });
        saved = [];
        errors = [];
        closed = false;
        Dispatcher.CurrentDispatcher.UnhandledException += RecordError;

        window = new ShortcutWindow(service, saved.Add);
        window.Closed += (_, _) => closed = true;
        window.Show();
        window.Activate();
        SimulatedKeyboard.PumpUntil(() => window.IsLoaded, wait);
    }

    [TearDown]
    public void CloseWindow()
    {
        if (!closed)
            window.Close();
        Dispatcher.CurrentDispatcher.UnhandledException -= RecordError;
        service.Dispose();
    }

    void RecordError(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        errors.Add(e.Exception);
        e.Handled = true;
    }

    [Test]
    public void Window_FreeCombinationTyped_SavesItAndStaysOpen()
    {
        SimulatedKeyboard.Type(Key.LeftCtrl, Key.LeftAlt, Key.LeftShift, Key.F23);
        SimulatedKeyboard.PumpUntil(() => saved.Count > 0, wait);

        Assert.Multiple(() =>
        {
            Assert.That(saved, Is.EqualTo(new[] { free }));
            Assert.That((service.Current, service.IsActive), Is.EqualTo((free, true)));
            Assert.That(closed, Is.False);
            Assert.That(window.Hint.Text, Does.StartWith("Saved."));
        });
    }

    [Test]
    public void Window_AnotherCombinationTypedAfterSaving_ReplacesIt()
    {
        SimulatedKeyboard.Type(Key.LeftCtrl, Key.LeftAlt, Key.LeftShift, Key.F23);
        SimulatedKeyboard.PumpUntil(() => saved.Count > 0, wait);
        SimulatedKeyboard.Type(Key.LeftCtrl, Key.LeftAlt, Key.LeftShift, Key.F24);
        SimulatedKeyboard.PumpUntil(() => saved.Count > 1, wait);

        Assert.Multiple(() =>
        {
            Assert.That(saved, Is.EqualTo(new[] { free, otherFree }));
            Assert.That((service.Current, service.IsActive), Is.EqualTo((otherFree, true)));
        });
    }

    [Test]
    public void Window_EscapeAfterSaving_ClosesCleanlyKeepingTheShortcut()
    {
        SimulatedKeyboard.Type(Key.LeftCtrl, Key.LeftAlt, Key.LeftShift, Key.F23);
        SimulatedKeyboard.PumpUntil(() => saved.Count > 0, wait);
        SimulatedKeyboard.Type(Key.Escape);
        SimulatedKeyboard.PumpUntil(() => closed, wait);
        SimulatedKeyboard.PumpUntil(() => false, TimeSpan.FromMilliseconds(200)); // What closing leaves queued.

        Assert.Multiple(() =>
        {
            Assert.That(closed, Is.True);
            Assert.That((service.Current, service.IsActive), Is.EqualTo((free, true)));
            Assert.That(errors, Is.Empty);
        });
    }
}
