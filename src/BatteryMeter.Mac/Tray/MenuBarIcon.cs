using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using BatteryMeter.Batteries;
using BatteryMeter.Updates;

namespace BatteryMeter.Mac.Tray;

/// <summary>The menu bar icon: a click opens the devices popup, a right click the menu.</summary>
internal sealed class MenuBarIcon : IDisposable
{
    readonly StatusItem statusItem;
    readonly BatteryMonitor monitor;
    readonly IPlatformSettings? platformSettings;

    public MenuBarIcon(BatteryMonitor monitor, LoginItem loginItem, Updater updater, Action toggleDevices, Action showDevices, Action quit)
    {
        this.monitor = monitor;

        statusItem = new StatusItem(() => MenuItems(loginItem, showDevices, updater.MenuText(titleCase: true), () => _ = updater.CheckAsync(), quit));
        statusItem.LeftClicked += toggleDevices;

        monitor.Changed += Update;
        platformSettings = Application.Current!.PlatformSettings;
        if (platformSettings is not null)
            platformSettings.ColorValuesChanged += OnColorValuesChanged;
        Update();
    }

    /// <summary>The menu, the same lines as on Windows. Null is a separator.</summary>
    /// <param name="updatesTitle">"Check for Updates", with how the last check went (<see cref="Updater.MenuText"/>).</param>
    internal static IReadOnlyList<StatusMenuItem?> MenuItems(LoginItem loginItem, Action showDevices, string updatesTitle, Action checkForUpdates, Action quit) =>
    [
        new("Show Devices", showDevices),
        new("Open at Login", () => loginItem.IsEnabled = !loginItem.IsEnabled, loginItem.IsEnabled),
        new(updatesTitle, checkForUpdates),
        null,
        new("Quit Battery Meter", quit),
    ];

    void OnColorValuesChanged(object? sender, PlatformColorValues e) => Update();

    void Update()
    {
        var devices = monitor.Devices;
        var fill = BatterySummary.IconFill(devices);
        var darkMenuBar = platformSettings?.GetColorValues().ThemeVariant == PlatformThemeVariant.Dark;
        using var bitmap = MenuBarIconRenderer.Render(BatterySummary.Lowest(devices)?.Device.Battery.Percent, fill, darkMenuBar);
        using var png = new MemoryStream();
        bitmap.Save(png, new PngBitmapEncoderOptions());
        statusItem.SetImage(png.ToArray(), MenuBarIconRenderer.IsTemplate(fill));
        statusItem.ToolTip = BatterySummary.Tooltip(devices);
    }

    public void Dispose()
    {
        if (platformSettings is not null)
            platformSettings.ColorValuesChanged -= OnColorValuesChanged;
        monitor.Changed -= Update;
        statusItem.Dispose();
    }
}
