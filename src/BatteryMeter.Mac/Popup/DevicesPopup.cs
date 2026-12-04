using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using BatteryMeter.Batteries;
using BatteryMeter.Mac.Shortcuts;
using BatteryMeter.Popup;
using BatteryMeter.Updates;

namespace BatteryMeter.Mac.Popup;

/// <summary>The device list, opened from the menu bar icon or the shortcut, in the top right corner like macOS's own panels.</summary>
internal sealed class DevicesPopup : Window
{
    /// <summary>
    /// Clicking the menu bar icon while the popup is open deactivates it (on mouse down) before the click toggles
    /// it (on mouse up): that click must leave it closed, not reopen it.
    /// </summary>
    static readonly TimeSpan reopenGuard = TimeSpan.FromMilliseconds(500);

    readonly BatteryMonitor monitor;
    readonly Updater updater;
    readonly ShortcutService shortcuts;
    readonly Action setShortcut;
    readonly StackPanel deviceList = new();
    readonly TextBlock statusText = new() { Foreground = Palette.SecondaryText, Margin = new Thickness(0, 7), TextWrapping = TextWrapping.Wrap };
    readonly Button refreshButton;
    readonly Button shortcutButton;
    readonly TextBlock updateLeft = new() { Foreground = Palette.SecondaryText, FontSize = 12, VerticalAlignment = VerticalAlignment.Center };
    readonly TextBlock updateRight = new() { FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) };
    readonly Button updateButton;
    readonly ProgressBar updateProgress = new() { Minimum = 0, Maximum = 1, Height = 3, MinHeight = 3, Margin = new Thickness(0, 6, 0, 0), Background = Palette.Track, Foreground = Palette.Fill };
    DateTime hiddenAt;

    /// <param name="setShortcut">Opens the window that records a new shortcut.</param>
    public DevicesPopup(BatteryMonitor monitor, Updater updater, ShortcutService shortcuts, Action setShortcut)
    {
        this.monitor = monitor;
        this.updater = updater;
        this.shortcuts = shortcuts;
        this.setShortcut = setShortcut;

        Title = "Battery Meter";
        Width = 320;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        ShowInTaskbar = false;
        Topmost = true;
        WindowDecorations = WindowDecorations.None;
        Background = Brushes.Transparent;
        TransparencyLevelHint = [WindowTransparencyLevel.Transparent];

        refreshButton = IconButton("↻", "Refresh", () => _ = monitor.RefreshAsync());
        shortcutButton = IconButton("⌘", "Set shortcut", () =>
        {
            HidePopup(); // The shortcut window opens in the same corner.
            setShortcut();
        });

        var header = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
        DockPanel.SetDock(refreshButton, Dock.Right);
        DockPanel.SetDock(shortcutButton, Dock.Right);
        header.Children.Add(refreshButton);
        header.Children.Add(shortcutButton);
        header.Children.Add(new TextBlock { Text = "Battery Meter", Foreground = Palette.SecondaryText, FontSize = 12, VerticalAlignment = VerticalAlignment.Center });

        updateButton = new Button
        {
            FontSize = 12,
            Padding = new Thickness(10, 2),
            Margin = new Thickness(8, 0, 0, 0),
            Background = Palette.Accent,
            Foreground = Palette.OnAccent,
            CornerRadius = new CornerRadius(5),
            Focusable = false,
            Cursor = new Cursor(StandardCursorType.Hand),
            VerticalAlignment = VerticalAlignment.Center,
        };
        updateButton.Click += (_, _) => OnUpdateClick();
        var updateLine = new DockPanel();
        DockPanel.SetDock(updateButton, Dock.Right);
        DockPanel.SetDock(updateRight, Dock.Right);
        updateLine.Children.Add(updateButton);
        updateLine.Children.Add(updateRight);
        updateLine.Children.Add(updateLeft);
        var footer = new Border
        {
            BorderBrush = Palette.Border,
            BorderThickness = new Thickness(0, 1, 0, 0),
            Margin = new Thickness(0, 8, 0, 0),
            Padding = new Thickness(0, 10, 0, 0),
            MinHeight = 33, // The button's height, so the line doesn't jump when it comes and goes.
            Child = new StackPanel { Children = { updateLine, updateProgress } },
        };

        Content = new Border
        {
            Background = Palette.Background,
            BorderBrush = Palette.Border,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(16, 12, 16, 14),
            Child = new StackPanel { Children = { header, deviceList, statusText, footer } },
        };

        Styles.Add(DisabledIconButtonStyle);

        monitor.Changed += ShowDevices;
        updater.Changed += ShowUpdate;
        Deactivated += (_, _) => HidePopup();
        SizeChanged += (_, _) => MenuBarCorner.Place(this);
        ShowDevices();
        ShowUpdate();
    }

    /// <summary>
    /// A disabled button dims, as on Windows. Fluent paints a grey box behind it instead, and refresh is disabled while
    /// it runs, which on opening is often a fraction of a second: the box flickered next to the corner.
    /// </summary>
    static Styles DisabledIconButtonStyle => new()
    {
        new Style(x => x.OfType<Button>().Class(":disabled"))
        {
            Setters = { new Setter(OpacityProperty, 0.4) },
        },
        new Style(x => x.OfType<Button>().Class(":disabled").Template().OfType<ContentPresenter>().Name("PART_ContentPresenter"))
        {
            Setters =
            {
                new Setter(ContentPresenter.BackgroundProperty, Brushes.Transparent),
                new Setter(ContentPresenter.ForegroundProperty, Palette.SecondaryText),
            },
        },
    };

    static Button IconButton(string symbol, string toolTip, Action click)
    {
        var button = new Button
        {
            Content = symbol,
            FontSize = 13,
            Padding = new Thickness(6, 2),
            Margin = new Thickness(2, 0, 0, 0),
            Background = Brushes.Transparent,
            Foreground = Palette.SecondaryText,
            Focusable = false,
            Cursor = new Cursor(StandardCursorType.Hand),
        };
        ToolTip.SetTip(button, toolTip);
        button.Click += (_, _) => click();
        return button;
    }

    public void ShowPopup()
    {
        ShowDevices(); // "Last seen" times have moved on since the last refresh.
        ToolTip.SetTip(shortcutButton, ShortcutToolTip(shortcuts)); // The shortcut may have changed, or been freed by another app.
        Show();
        MenuBarCorner.Place(this);
        Activate();
        _ = monitor.RefreshAsync();
        _ = updater.CheckIfStaleAsync();
    }

    public void Toggle()
    {
        if (IsVisible)
            HidePopup();
        else if (DateTime.UtcNow - hiddenAt > reopenGuard)
            ShowPopup();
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
        deviceList.Children.Clear();
        foreach (var device in devices)
            deviceList.Children.Add(RowView(DeviceRow.From(device, now)));

        statusText.Text = monitor.IsRefreshing && devices.Count == 0 ? "Looking for devices…"
            : devices.Count == 0 ? "No devices with a battery found. Devices that are off or asleep show up once they're on."
            : "";
        statusText.IsVisible = statusText.Text.Length > 0;
        refreshButton.IsEnabled = !monitor.IsRefreshing;
    }

    void ShowUpdate()
    {
        var footer = UpdateFooter.From(updater);
        updateLeft.Text = footer.Left;
        updateRight.Text = footer.Right;
        updateRight.Foreground = footer.Tone switch
        {
            UpdateFooterTone.Good => Palette.Good,
            UpdateFooterTone.Accent => Palette.Accent,
            _ => Palette.SecondaryText,
        };
        updateButton.Content = footer.ActionText;
        updateButton.IsVisible = footer.Action != UpdateFooterAction.None;
        updateProgress.IsVisible = footer.Progress is not null;
        updateProgress.Value = footer.Progress ?? 0;
    }

    void OnUpdateClick()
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

    static Control RowView(DeviceRow row)
    {
        var grid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("30,*,50"),
            Margin = new Thickness(0, 7),
            Opacity = row.IsConnected ? 1 : 0.5,
        };

        var icon = new TextBlock { Text = KindSymbol.For(row.Kind), FontSize = 16, VerticalAlignment = VerticalAlignment.Center };
        grid.Children.Add(icon);

        var bar = new ProgressBar
        {
            Minimum = 0,
            Maximum = 100,
            Value = row.Percent,
            Height = 4,
            MinHeight = 4,
            Margin = new Thickness(0, 5, 0, 0),
            Background = Palette.Track,
            // A disconnected device is grey even when low.
            Foreground = !row.IsConnected ? Palette.DisconnectedFill : row.IsLow ? Palette.LowFill : Palette.Fill,
        };
        var middle = new StackPanel { Children = { new TextBlock { Text = row.Name, Foreground = Palette.Text, TextTrimming = TextTrimming.CharacterEllipsis }, bar } };
        if (row.StatusText is { } status)
            middle.Children.Add(new TextBlock { Text = status, Foreground = Palette.SecondaryText, FontSize = 11, Margin = new Thickness(0, 3, 0, 0) });
        Grid.SetColumn(middle, 1);
        grid.Children.Add(middle);

        var percent = new TextBlock { Text = row.PercentText, Foreground = Palette.Text, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
        Grid.SetColumn(percent, 2);
        grid.Children.Add(percent);
        return grid;
    }

    internal static string ShortcutToolTip(ShortcutService shortcuts) => shortcuts switch
    {
        { Current: null } => "Set shortcut",
        { IsActive: true, Current: var shortcut } => $"Shortcut: {shortcut}",
        { Current: var shortcut } => $"Shortcut: {shortcut}, used by another app",
    };

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
            HidePopup();
        base.OnKeyDown(e);
    }

    /// <summary>Hidden, never closed: the app reuses it.</summary>
    protected override void OnClosing(WindowClosingEventArgs e)
    {
        e.Cancel = true;
        HidePopup();
        base.OnClosing(e);
    }
}
