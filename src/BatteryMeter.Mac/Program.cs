using Avalonia;
using Avalonia.Controls;
using BatteryMeter.Updates;

namespace BatteryMeter.Mac;

static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        Relaunch.WaitForPreviousInstance(args); // After an update, the old version may still hold the mutex.
        using var singleInstance = new Mutex(initiallyOwned: true, @"Local\BatteryMeter-5B0E2C1A", out var isFirstInstance);
        if (!isFirstInstance)
            return 0;

        return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args, ShutdownMode.OnExplicitShutdown);
    }

    static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>()
        .UsePlatformDetect()
        // A menu bar app: no Dock icon, no app menu (its ⌘Q would quit while recording a shortcut).
        .With(new MacOSPlatformOptions { ShowInDock = false, DisableDefaultApplicationMenuItems = true })
        .LogToTrace();
}
