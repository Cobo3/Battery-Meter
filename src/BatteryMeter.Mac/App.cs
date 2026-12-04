using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;
using BatteryMeter.Batteries;
using BatteryMeter.Logitech;
using BatteryMeter.Mac.Bluetooth;
using BatteryMeter.Mac.Popup;
using BatteryMeter.Mac.Settings;
using BatteryMeter.Mac.Shortcuts;
using BatteryMeter.Mac.Tray;
using BatteryMeter.Mac.Updates;
using BatteryMeter.Updates;

namespace BatteryMeter.Mac;

internal sealed class App : Application
{
    /// <summary>Keeps the menu bar icon current while the popup is closed.</summary>
    static readonly TimeSpan backgroundRefreshInterval = TimeSpan.FromMinutes(5);

    MenuBarIcon? menuBarIcon;
    ShortcutService? shortcuts;

    public override void Initialize()
    {
        Name = "Battery Meter";
        Styles.Add(new FluentTheme());
        RequestedThemeVariant = ThemeVariant.Dark; // The popup's colours are the dark Windows flyout's.
    }

    public override void OnFrameworkInitializationCompleted()
    {
        base.OnFrameworkInitializationCompleted();
        if (ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop)
            return;

        var settingsStore = MacSettingsStore.ForCurrentUser();
        var settings = settingsStore.Load();
        var loginItem = LoginItem.ForThisApp();
#if !DEBUG
        // Debug builds leave it alone: they would point launchd at the build folder.
        settings = loginItem.ApplyAtStartup(settings);
        settingsStore.Save(settings);
#endif

        var updateInstaller = BundleUpdateInstaller.ForThisApp();
        updateInstaller.CleanUp();
        var updater = Updater.ForThisApp(updateInstaller, () => desktop.Shutdown());

        List<IBatterySource> sources = [new LogitechBatterySource(), new SystemProfilerBatterySource()];
#if DEBUG
        if (DemoBatterySource.IsRequested)
            sources.Add(new DemoBatterySource());
#endif
        var monitor = new BatteryMonitor(sources, TimeProvider.System);
        DevicesPopup? popup = null;
        shortcuts = new ShortcutService(() => popup?.Toggle()); // Never pressed before Load, below.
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

        menuBarIcon = new MenuBarIcon(monitor, shortcuts, loginItem, updater, popup.ShowPopup, SetShortcut, () => desktop.Shutdown());
        desktop.Exit += (_, _) =>
        {
            menuBarIcon?.Dispose();
            shortcuts?.Dispose();
        };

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
}
