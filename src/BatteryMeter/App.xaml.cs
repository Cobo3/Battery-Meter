using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using BatteryMeter.Batteries;
using BatteryMeter.Bluetooth;
using BatteryMeter.Logitech;
using BatteryMeter.Popup;
using BatteryMeter.Shortcuts;
using BatteryMeter.Tray;

namespace BatteryMeter;

public partial class App : Application
{
    const ModifierKeys ShortcutModifiers = ModifierKeys.Windows | ModifierKeys.Shift;
    const Key ShortcutKey = Key.B;

    /// <summary>Keeps the tray icon current while the popup is closed.</summary>
    static readonly TimeSpan backgroundRefreshInterval = TimeSpan.FromMinutes(5);

    Mutex? singleInstance;
    TrayIcon? trayIcon;
    GlobalHotkey? hotkey;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        singleInstance = new Mutex(initiallyOwned: true, @"Local\BatteryMeter-5B0E2C1A", out var isFirstInstance);
        if (!isFirstInstance)
        {
            Shutdown();
            return;
        }

        var monitor = new BatteryMonitor([new LogitechBatterySource(), new BluetoothBatterySource()]);
        var popup = new DevicesPopup(monitor);
        hotkey = new GlobalHotkey(ShortcutModifiers, ShortcutKey, popup.ShowPopup);
        var shortcutText = hotkey.IsRegistered ? hotkey.DisplayText : $"{hotkey.DisplayText} taken by another app";
        trayIcon = new TrayIcon(monitor, shortcutText, popup.Toggle, Shutdown);

        var timer = new DispatcherTimer { Interval = backgroundRefreshInterval };
        timer.Tick += (_, _) => monitor.RefreshAsync();
        timer.Start();
        _ = monitor.RefreshAsync();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        trayIcon?.Dispose();
        hotkey?.Dispose();
        singleInstance?.Dispose();
        base.OnExit(e);
    }
}
