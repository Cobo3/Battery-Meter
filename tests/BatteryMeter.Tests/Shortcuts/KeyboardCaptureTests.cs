using System.Windows.Input;
using BatteryMeter.Shortcuts;

namespace BatteryMeter.Tests.Shortcuts;

/// <summary>
/// Installs the real low-level hook and types F24, a key no keyboard has.
/// STA: the hook calls back through this thread's message loop.
/// </summary>
[Apartment(ApartmentState.STA)]
public class KeyboardCaptureTests
{
    [Test]
    public void Capture_KeyTyped_ReportsItGoingDownAndUp()
    {
        var keys = new List<(Key, bool)>();
        // F24 only: keys typed meanwhile, by a person or a previous test, would get in the way.
        using var capture = new KeyboardCapture((key, isDown) =>
        {
            if (key == Key.F24)
                keys.Add((key, isDown));
        });

        SimulatedKeyboard.Type(Key.F24);
        SimulatedKeyboard.PumpUntil(() => keys.Count >= 2, TimeSpan.FromSeconds(2));

        Assert.That(keys, Is.EqualTo(new[] { (Key.F24, true), (Key.F24, false) }));
    }

    [Test]
    public void Capture_Disposed_ReportsNothing()
    {
        var keys = new List<(Key, bool)>();
        var capture = new KeyboardCapture((key, isDown) => keys.Add((key, isDown)));
        capture.Dispose();

        SimulatedKeyboard.Type(Key.F24);
        SimulatedKeyboard.PumpUntil(() => false, TimeSpan.FromMilliseconds(300));

        Assert.That(keys, Is.Empty);
    }
}
