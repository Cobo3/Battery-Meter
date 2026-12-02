using System.Drawing;
using System.Windows.Forms;
using BatteryMeter.Batteries;
using BatteryMeter.Shortcuts;
using Microsoft.Win32;

namespace BatteryMeter.Tray;

/// <summary>The notification area icon and its right-click menu.</summary>
internal sealed class TrayIcon : IDisposable
{
    readonly NotifyIcon notifyIcon;
    readonly BatteryMonitor monitor;
    Icon? currentIcon;

    public TrayIcon(BatteryMonitor monitor, ShortcutService shortcuts, AutoStart autoStart, Action toggleDevices, Action setShortcut, Action exit)
    {
        this.monitor = monitor;

        var showDevices = new ToolStripMenuItem("Show devices", null, (_, _) => toggleDevices());
        var startWithWindows = new ToolStripMenuItem("Start with Windows") { CheckOnClick = true };
        startWithWindows.CheckedChanged += (_, _) => autoStart.IsEnabled = startWithWindows.Checked;

        var menu = new ContextMenuStrip();
        menu.Items.Add(showDevices);
        menu.Items.Add(new ToolStripMenuItem("Refresh", null, (_, _) => monitor.RefreshAsync()));
        menu.Items.Add(new ToolStripMenuItem("Set shortcut…", null, (_, _) => setShortcut()));
        menu.Items.Add(startWithWindows);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem("Exit", null, (_, _) => exit()));
        showDevices.Font = new Font(menu.Font, System.Drawing.FontStyle.Bold);

        menu.Opening += (_, _) =>
        {
            showDevices.Text = ShowDevicesText(shortcuts);
            startWithWindows.Checked = autoStart.IsEnabled;
        };

        notifyIcon = new NotifyIcon { ContextMenuStrip = menu, Visible = true };
        notifyIcon.MouseClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left)
                toggleDevices();
        };

        monitor.Changed += Update;
        SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
        Update();
    }

    internal static string ShowDevicesText(ShortcutService shortcuts) => shortcuts switch
    {
        { Current: null } => "Show devices",
        { IsActive: true, Current: var shortcut } => $"Show devices ({shortcut})",
        { Current: var shortcut } => $"Show devices ({shortcut} is used by another app)",
    };

    void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        if (e.Category == UserPreferenceCategory.General) // Light/dark taskbar switch.
            Update();
    }

    void Update()
    {
        var devices = monitor.Devices;
        var lowest = BatterySummary.Lowest(devices)?.Device.Battery;
        var newIcon = TrayIconRenderer.Render(lowest?.Percent, lowest is not null && BatterySummary.IsLow(lowest), SystemInformation.SmallIconSize.Width);
        notifyIcon.Icon = newIcon;
        currentIcon?.Dispose();
        currentIcon = newIcon;
        notifyIcon.Text = BatterySummary.Tooltip(devices);
    }

    public void Dispose()
    {
        SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
        monitor.Changed -= Update;
        notifyIcon.Visible = false; // Otherwise the icon lingers until the mouse passes over it.
        notifyIcon.Dispose();
        currentIcon?.Dispose();
    }
}
