using Avalonia;
using Avalonia.Controls;

namespace BatteryMeter.Mac.Popup;

internal static class MenuBarCorner
{
    const double Margin = 8;

    /// <summary>Top right of the main screen, under the menu bar: where macOS shows its own panels.</summary>
    public static void Place(Window window)
    {
        var screen = window.Screens.Primary ?? window.Screens.All.FirstOrDefault();
        if (screen is null)
            return;
        var scaling = screen.Scaling;
        var area = screen.WorkingArea;
        var width = (int)Math.Ceiling(window.Bounds.Width * scaling);
        var margin = (int)(Margin * scaling);
        window.Position = new PixelPoint(area.Right - width - margin, area.Y + margin);
    }
}
