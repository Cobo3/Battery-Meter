using System.Windows;
using System.Windows.Threading;
using BatteryMeter.Batteries;
using BatteryMeter.Bluetooth;
using BatteryMeter.Logitech;
using BatteryMeter.Popup;
using BatteryMeter.Settings;
using BatteryMeter.Shortcuts;
using BatteryMeter.Tray;
using BatteryMeter.Updates;

namespace BatteryMeter;

public partial class App : Application
{
    /// <summary>Keeps the tray icon current while the popup is closed.</summary>
    static readonly TimeSpan backgroundRefreshInterval = TimeSpan.FromMinutes(5);

    Mutex? singleInstance;
    TrayIcon? trayIcon;
    ShortcutService? shortcuts;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        Relaunch.WaitForPreviousInstance(e.Args); // After an update, the old version may still hold the mutex.
        singleInstance = new Mutex(initiallyOwned: true, @"Local\BatteryMeter-5B0E2C1A", out var isFirstInstance);
        if (!isFirstInstance)
        {
            Shutdown();
            return;
        }

        var settingsStore = SettingsStore.ForCurrentUser();
        var settings = settingsStore.Load();
        var autoStart = AutoStart.ForThisExecutable();
#if !DEBUG
        // Debug builds leave it alone: they would point Windows at the build folder.
        settings = autoStart.ApplyAtStartup(settings);
        settingsStore.Save(settings);
#endif

        var updateInstaller = ExeUpdateInstaller.ForThisExecutable();
        updateInstaller.CleanUp();
        var updater = Updater.ForThisApp(updateInstaller, Shutdown);

        var monitor = new BatteryMonitor([new LogitechBatterySource(), new BluetoothBatterySource()], TimeProvider.System);
        DevicesPopup? popup = null;
        shortcuts = new ShortcutService(() => popup?.ShowPopup()); // Never pressed before Load, below.
        popup = new DevicesPopup(monitor, shortcuts, SetShortcut);
        shortcuts.Load(settings.Shortcut);

        void SetShortcut()
        {
            var window = new ShortcutWindow(shortcuts!, shortcut =>
            {
                settings = settings with { Shortcut = shortcut };
                settingsStore.Save(settings);
            });
            window.Show();
            window.Activate(); // It listens to the keyboard.
        }

        trayIcon = new TrayIcon(monitor, shortcuts, autoStart, updater, popup.Toggle, Shutdown);

        var timer = new DispatcherTimer { Interval = backgroundRefreshInterval };
        timer.Tick += (_, _) => monitor.RefreshAsync();
        timer.Start();
        _ = monitor.RefreshAsync();

        var updateTimer = new DispatcherTimer { Interval = Updater.FirstCheckDelay };
        updateTimer.Tick += (_, _) =>
        {
            updateTimer.Interval = Updater.CheckInterval;
            _ = updater.CheckAsync();
        };
        updateTimer.Start();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        trayIcon?.Dispose();
        shortcuts?.Dispose();
        singleInstance?.Dispose();
        base.OnExit(e);
    }
}
