using System.Windows;

namespace BatteryMeter.Popup;

internal static class ScreenCorner
{
    const double Margin = 12;

    /// <summary>Bottom right of the primary screen's work area: above the clock, growing upwards.</summary>
    public static void Place(Window window)
    {
        var workArea = SystemParameters.WorkArea;
        window.Left = workArea.Right - window.ActualWidth - Margin;
        window.Top = workArea.Bottom - window.ActualHeight - Margin;
    }
}
