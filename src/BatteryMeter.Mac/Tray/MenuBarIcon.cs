using Avalonia;
using Avalonia.Controls;
using Avalonia.Platform;
using BatteryMeter.Batteries;
using BatteryMeter.Mac.Popup;
using BatteryMeter.Mac.Shortcuts;
using BatteryMeter.Popup;
using BatteryMeter.Updates;

namespace BatteryMeter.Mac.Tray;

/// <summary>
/// The menu bar icon and its menu. Clicking a menu bar icon opens its menu on macOS, so the devices are
/// listed right there, the way the Bluetooth menu lists them; the popup has the fuller view.
/// </summary>
internal sealed class MenuBarIcon : IDisposable
{
    readonly TrayIcon trayIcon;
    readonly NativeMenu menu = new();
    readonly BatteryMonitor monitor;
    readonly ShortcutService shortcuts;
    readonly LoginItem loginItem;
    readonly Updater updater;
    readonly Action showDevices;
    readonly Action setShortcut;
    readonly Action quit;
    readonly IPlatformSettings? platformSettings;

    public MenuBarIcon(BatteryMonitor monitor, ShortcutService shortcuts, LoginItem loginItem, Updater updater, Action showDevices, Action setShortcut, Action quit)
    {
        this.monitor = monitor;
        this.shortcuts = shortcuts;
        this.loginItem = loginItem;
        this.updater = updater;
        this.showDevices = showDevices;
        this.setShortcut = setShortcut;
        this.quit = quit;

        trayIcon = new TrayIcon { Menu = menu, IsVisible = true };
        TrayIcon.SetIcons(Application.Current!, [trayIcon]);
        menu.Opening += (_, _) =>
        {
            Rebuild(); // The shortcut may have been freed by another app; "last seen" has moved on.
            _ = monitor.RefreshAsync();
        };

        monitor.Changed += Update;
        updater.Changed += Rebuild;
        platformSettings = Application.Current!.PlatformSettings;
        if (platformSettings is not null)
            platformSettings.ColorValuesChanged += OnColorValuesChanged;
        Update();
    }

    void OnColorValuesChanged(object? sender, PlatformColorValues e) => Update();

    void Update()
    {
        var devices = monitor.Devices;
        var fill = BatterySummary.IconFill(devices);
        var darkMenuBar = platformSettings?.GetColorValues().ThemeVariant == PlatformThemeVariant.Dark;
        using var bitmap = MenuBarIconRenderer.Render(BatterySummary.Lowest(devices)?.Device.Battery.Percent, fill, darkMenuBar);
        trayIcon.Icon = new WindowIcon(bitmap);
        MacOSProperties.SetIsTemplateIcon(trayIcon, MenuBarIconRenderer.IsTemplate(fill));
        trayIcon.ToolTipText = BatterySummary.Tooltip(devices);
        Rebuild();
    }

    void Rebuild()
    {
        menu.Items.Clear();

        var now = monitor.Now;
        foreach (var device in monitor.Devices)
            menu.Items.Add(Item(DeviceMenuText(DeviceRow.From(device, now)), showDevices));
        if (monitor.Devices.Count == 0)
            menu.Items.Add(new NativeMenuItem(monitor.IsRefreshing ? "Looking for devices…" : "No devices with a battery found") { IsEnabled = false });

        menu.Items.Add(new NativeMenuItemSeparator());
        menu.Items.Add(Item(ShowDevicesText(shortcuts), showDevices));
        menu.Items.Add(Item(monitor.IsRefreshing ? "Refreshing…" : "Refresh", () => _ = monitor.RefreshAsync()));
        menu.Items.Add(Item("Set Shortcut…", setShortcut));
        var openAtLogin = Item("Open at Login", () => loginItem.IsEnabled = !loginItem.IsEnabled);
        openAtLogin.ToggleType = MenuItemToggleType.CheckBox;
        openAtLogin.IsChecked = loginItem.IsEnabled;
        menu.Items.Add(openAtLogin);
        var checkForUpdates = Item(updater.MenuText(titleCase: true), () => _ = updater.CheckAsync());
        checkForUpdates.IsEnabled = !updater.IsBusy;
        menu.Items.Add(checkForUpdates);
        menu.Items.Add(new NativeMenuItemSeparator());
        menu.Items.Add(Item("Quit Battery Meter", quit));
    }

    static NativeMenuItem Item(string header, Action click)
    {
        var item = new NativeMenuItem(header);
        item.Click += (_, _) => click();
        return item;
    }

    /// <summary>"MX Master 4 — 80%, Charging", or with when a disconnected device was last seen.</summary>
    internal static string DeviceMenuText(DeviceRow row) =>
        $"{KindSymbol.For(row.Kind)}  {row.Name} — {row.PercentText}" + (row.StatusText is { } status ? $", {status}" : "");

    internal static string ShowDevicesText(ShortcutService shortcuts) => shortcuts switch
    {
        { Current: null } => "Show Devices",
        { IsActive: true, Current: var shortcut } => $"Show Devices ({shortcut})",
        { Current: var shortcut } => $"Show Devices ({shortcut} is used by another app)",
    };

    public void Dispose()
    {
        if (platformSettings is not null)
            platformSettings.ColorValuesChanged -= OnColorValuesChanged;
        monitor.Changed -= Update;
        updater.Changed -= Rebuild;
        trayIcon.IsVisible = false;
        trayIcon.Dispose();
    }
}
