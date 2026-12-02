using System.Drawing;
using System.Windows.Forms;
using BatteryMeter.Batteries;
using Microsoft.Win32;

namespace BatteryMeter.Tray;

/// <summary>The notification area icon and its right-click menu.</summary>
internal sealed class TrayIcon : IDisposable
{
    readonly NotifyIcon notifyIcon;
    readonly BatteryMonitor monitor;
    Icon? currentIcon;

    public TrayIcon(BatteryMonitor monitor, string shortcutText, Action toggleDevices, Action exit)
    {
        this.monitor = monitor;

        var startWithWindows = new ToolStripMenuItem("Start with Windows") { Checked = AutoStart.IsEnabled, CheckOnClick = true };
        startWithWindows.CheckedChanged += (_, _) => AutoStart.IsEnabled = startWithWindows.Checked;

        var menu = new ContextMenuStrip();
        menu.Items.Add(new ToolStripMenuItem($"Show devices ({shortcutText})", null, (_, _) => toggleDevices()) { Font = new Font(menu.Font, System.Drawing.FontStyle.Bold) });
        menu.Items.Add(new ToolStripMenuItem("Refresh", null, (_, _) => monitor.RefreshAsync()));
        menu.Items.Add(startWithWindows);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem("Exit", null, (_, _) => exit()));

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

    void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        if (e.Category == UserPreferenceCategory.General) // Light/dark taskbar switch.
            Update();
    }

    void Update()
    {
        var devices = monitor.Devices;
        var mostUrgent = BatterySummary.MostUrgent(devices)?.Battery;
        var newIcon = TrayIconRenderer.Render(mostUrgent?.Percent, mostUrgent is not null && BatterySummary.IsLow(mostUrgent), SystemInformation.SmallIconSize.Width);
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
