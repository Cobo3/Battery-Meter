using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using BatteryMeter.Batteries;
using Microsoft.Win32;

namespace BatteryMeter.Tray;

/// <summary>Draws the tray icon: a battery filled to the most urgent device's level.</summary>
internal static class TrayIconRenderer
{
    static readonly Color lowColor = Color.FromArgb(255, 99, 71);
    static readonly Color chargingColor = Color.FromArgb(108, 203, 95);

    /// <param name="percent">Null when there are no devices: draws a faded, empty battery.</param>
    /// <param name="size">Icon side in pixels; the drawing is designed on a 16-pixel grid and scaled.</param>
    public static Icon Render(int? percent, IconFill fill, int size)
    {
        using var bitmap = new Bitmap(size, size);
        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.SmoothingMode = SmoothingMode.None;
            graphics.ScaleTransform(size / 16f, size / 16f);

            var color = TaskbarForeground();
            if (percent is null)
                color = Color.FromArgb(128, color);

            // Body 13x8 with a 1-pixel outline, then the terminal nub on the right.
            using var outline = new Pen(color, 1);
            graphics.DrawRectangle(outline, 0.5f, 4.5f, 13, 7);
            using var brush = new SolidBrush(color);
            graphics.FillRectangle(brush, 14, 6, 2, 4);

            if (percent is { } level)
            {
                const float innerWidth = 10;
                var width = Math.Max(1, innerWidth * Math.Clamp(level, 0, 100) / 100f);
                using var fillBrush = new SolidBrush(fill switch
                {
                    IconFill.Low => lowColor,
                    IconFill.Charging => chargingColor,
                    _ => color,
                });
                graphics.FillRectangle(fillBrush, 2, 6, width, 4);
            }
        }

        var handle = bitmap.GetHicon();
        try
        {
            // FromHandle does not own the handle; the clone owns its own copy.
            return (Icon)Icon.FromHandle(handle).Clone();
        }
        finally
        {
            DestroyIcon(handle);
        }
    }

    /// <summary>Windows 10 and 11 can have a light taskbar; the icon must stay visible on it.</summary>
    static Color TaskbarForeground()
    {
        var light = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "SystemUsesLightTheme", 0);
        return light is 1 ? Color.Black : Color.White;
    }

    [DllImport("user32.dll")]
    static extern bool DestroyIcon(IntPtr handle);
}
