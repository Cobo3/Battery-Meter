using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using BatteryMeter.Batteries;
using BatteryMeter.Shortcuts;
using BatteryMeter.Updates;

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
    readonly Updater updater;
    readonly ShortcutService shortcuts;
    readonly Action setShortcut;
    DateTime hiddenAt;

    /// <param name="setShortcut">Opens the window that records a new shortcut.</param>
    public DevicesPopup(BatteryMonitor monitor, Updater updater, ShortcutService shortcuts, Action setShortcut)
    {
        InitializeComponent();
        this.monitor = monitor;
        this.updater = updater;
        this.shortcuts = shortcuts;
        this.setShortcut = setShortcut;
        monitor.Changed += ShowDevices;
        updater.Changed += ShowUpdate;
        Deactivated += (_, _) => HidePopup();
        SizeChanged += (_, _) => ScreenCorner.Place(this);
        ShowDevices();
        ShowUpdate();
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
        _ = updater.CheckIfStaleAsync();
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

    void ShowUpdate()
    {
        var footer = UpdateFooter.From(updater);
        UpdateLeft.Text = footer.Left;
        UpdateRight.Text = footer.Right;
        UpdateRight.Foreground = footer.Tone switch
        {
            UpdateFooterTone.Good => (Brush)FindResource("Good"),
            UpdateFooterTone.Accent => (Brush)FindResource("Fill"),
            _ => (Brush)FindResource("SecondaryText"),
        };
        UpdateButton.Content = footer.ActionText;
        UpdateButton.Visibility = footer.Action == UpdateFooterAction.None ? Visibility.Collapsed : Visibility.Visible;
        UpdateProgress.Visibility = footer.Progress is null ? Visibility.Collapsed : Visibility.Visible;
        UpdateProgress.Value = footer.Progress ?? 0;
    }

    void OnUpdateClick(object sender, RoutedEventArgs e)
    {
        switch (UpdateFooter.From(updater).Action)
        {
            case UpdateFooterAction.Update:
                _ = updater.UpdateAsync();
                break;
            case UpdateFooterAction.Check:
                _ = updater.CheckAsync();
                break;
        }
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
