using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using BatteryMeter.Batteries;

namespace BatteryMeter.Mac.Tray;

/// <summary>The menu bar icon: a battery filled to the most urgent device's level, as on Windows.</summary>
internal static class MenuBarIconRenderer
{
    static readonly Color lowColor = Color.FromRgb(255, 99, 71);
    static readonly Color chargingColor = Color.FromRgb(108, 203, 95);

    /// <summary>
    /// A plain battery is a template image: macOS tints it like every other menu bar icon. A coloured
    /// fill can't be a template, so it draws its outline for the menu bar's light or dark look.
    /// </summary>
    public static bool IsTemplate(IconFill fill) => fill == IconFill.Plain;

    /// <param name="percent">Null when there are no devices: draws a faded, empty battery.</param>
    /// <param name="darkMenuBar">Only used when the icon isn't a template.</param>
    /// <param name="size">Side in pixels; the drawing is designed on a 16-pixel grid and scaled.</param>
    public static Bitmap Render(int? percent, IconFill fill, bool darkMenuBar, int size = 32)
    {
        var bitmap = new RenderTargetBitmap(new PixelSize(size, size), new Vector(96, 96));
        using (var context = bitmap.CreateDrawingContext())
        using (context.PushTransform(Matrix.CreateScale(size / 16.0, size / 16.0)))
        {
            var color = IsTemplate(fill) || !darkMenuBar ? Colors.Black : Colors.White;
            if (percent is null)
                color = Color.FromArgb(128, color.R, color.G, color.B);

            // Body 13x8 with a 1-pixel outline, then the terminal nub on the right.
            context.DrawRectangle(null, new Pen(new SolidColorBrush(color), 1), new Rect(0.5, 4.5, 13, 7));
            context.FillRectangle(new SolidColorBrush(color), new Rect(14, 6, 2, 4));

            if (percent is { } level)
            {
                const double innerWidth = 10;
                var width = Math.Max(1, innerWidth * Math.Clamp(level, 0, 100) / 100.0);
                var fillColor = fill switch
                {
                    IconFill.Low => lowColor,
                    IconFill.Charging => chargingColor,
                    _ => color,
                };
                context.FillRectangle(new SolidColorBrush(fillColor), new Rect(2, 6, width, 4));
            }
        }
        return bitmap;
    }
}
