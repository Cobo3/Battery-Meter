using System.Windows;
using System.Windows.Input;
using BatteryMeter.Batteries;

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
    DateTime hiddenAt;

    public DevicesPopup(BatteryMonitor monitor)
    {
        InitializeComponent();
        this.monitor = monitor;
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

    void OnRefreshClick(object sender, RoutedEventArgs e) => _ = monitor.RefreshAsync();

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
            HidePopup();
        base.OnKeyDown(e);
    }
}
