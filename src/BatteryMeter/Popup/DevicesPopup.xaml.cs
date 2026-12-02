using System.Windows;
using System.Windows.Input;
using BatteryMeter.Batteries;
using BatteryMeter.Shortcuts;

namespace BatteryMeter.Popup;

/// <summary>The device list that opens above the notification area, like the Windows flyouts.</summary>
internal partial class DevicesPopup : Window
{
    /// <summary>
    /// Clicking the tray icon while the popup is open first deactivates (and hides) it, then
    /// reports the click. A click this soon after hiding is that same click: it must not reopen it.
    /// </summary>
    static readonly TimeSpan reopenGuard = TimeSpan.FromMilliseconds(300);

    readonly BatteryMonitor monitor;
    readonly ShortcutService shortcuts;
    readonly Action setShortcut;
    DateTime hiddenAt;

    /// <param name="setShortcut">Opens the window that records a new shortcut.</param>
    public DevicesPopup(BatteryMonitor monitor, ShortcutService shortcuts, Action setShortcut)
    {
        InitializeComponent();
        this.monitor = monitor;
        this.shortcuts = shortcuts;
        this.setShortcut = setShortcut;
        monitor.Changed += ShowDevices;
        Deactivated += (_, _) => HidePopup();
        SizeChanged += (_, _) => ScreenCorner.Place(this);
        ShowDevices();
    }

    public void Toggle()
    {
        if (IsVisible)
            HidePopup();
        else if (DateTime.UtcNow - hiddenAt > reopenGuard)
            ShowPopup();
    }

    public void ShowPopup()
    {
        ShowDevices(); // "Last seen" times have moved on since the last refresh.
        ShortcutButton.ToolTip = ShortcutToolTip(shortcuts); // The shortcut may have changed, or been freed by another app.
        Show();
        ScreenCorner.Place(this);
        Activate();
        _ = monitor.RefreshAsync();
    }

    void HidePopup()
    {
        if (!IsVisible)
            return;
        Hide();
        hiddenAt = DateTime.UtcNow;
    }

    void ShowDevices()
    {
        var devices = monitor.Devices;
        var now = monitor.Now;
        DeviceList.ItemsSource = devices.Select(device => DeviceRow.From(device, now)).ToList();
        StatusText.Text = monitor.IsRefreshing && devices.Count == 0 ? "Looking for devices…"
            : devices.Count == 0 ? "No devices with a battery found. Devices that are off or asleep show up once they're on."
            : "";
        StatusText.Visibility = StatusText.Text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
        RefreshButton.IsEnabled = !monitor.IsRefreshing;
    }

    internal static string ShortcutToolTip(ShortcutService shortcuts) => shortcuts switch
    {
        { Current: null } => "Set shortcut",
        { IsActive: true, Current: var shortcut } => $"Shortcut: {shortcut}",
        { Current: var shortcut } => $"Shortcut: {shortcut}, used by another app",
    };

    void OnRefreshClick(object sender, RoutedEventArgs e) => _ = monitor.RefreshAsync();

    void OnShortcutClick(object sender, RoutedEventArgs e)
    {
        HidePopup(); // The shortcut window opens in the same corner.
        setShortcut();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
            HidePopup();
        base.OnKeyDown(e);
    }
}
