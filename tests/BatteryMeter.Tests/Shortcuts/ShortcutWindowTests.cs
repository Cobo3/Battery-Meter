using System.Windows.Input;
using System.Windows.Threading;
using BatteryMeter.Shortcuts;

namespace BatteryMeter.Tests.Shortcuts;

/// <summary>
/// Opens the real window and types into it as the user would, on a combination nobody uses.
/// STA: the window, its keyboard hook and the hotkey all live on a WPF dispatcher thread.
/// </summary>
[Apartment(ApartmentState.STA)]
public class ShortcutWindowTests
{
    static readonly Shortcut free = new(ModifierKeys.Control | ModifierKeys.Alt | ModifierKeys.Shift, Key.F23);

    [Test]
    public void Window_FreeCombinationTyped_SavesItAndClosesCleanly()
    {
        using var service = new ShortcutService(() => { });
        var saved = new List<Shortcut?>();
        var closed = false;
        var errors = new List<Exception>();
        DispatcherUnhandledExceptionEventHandler recordError = (_, e) =>
        {
            errors.Add(e.Exception);
            e.Handled = true;
        };
        Dispatcher.CurrentDispatcher.UnhandledException += recordError;
        var window = new ShortcutWindow(service, saved.Add);
        window.Closed += (_, _) => closed = true;

        try
        {
            window.Show();
            window.Activate();
            SimulatedKeyboard.PumpUntil(() => window.IsLoaded, TimeSpan.FromSeconds(2));
            SimulatedKeyboard.Type(Key.LeftCtrl, Key.LeftAlt, Key.LeftShift, Key.F23);
            SimulatedKeyboard.PumpUntil(() => closed, TimeSpan.FromSeconds(2));
            SimulatedKeyboard.PumpUntil(() => false, TimeSpan.FromMilliseconds(200)); // What closing leaves queued.
        }
        finally
        {
            if (!closed)
                window.Close();
            Dispatcher.CurrentDispatcher.UnhandledException -= recordError;
        }

        Assert.Multiple(() =>
        {
            Assert.That(saved, Is.EqualTo(new[] { free }));
            Assert.That((service.Current, service.IsActive), Is.EqualTo((free, true)));
            Assert.That(closed, Is.True);
            Assert.That(errors, Is.Empty);
        });
    }
}
