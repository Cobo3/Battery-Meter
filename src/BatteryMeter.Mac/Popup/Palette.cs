using Avalonia.Media;

namespace BatteryMeter.Mac.Popup;

/// <summary>The Windows popup's colours, so both apps look alike.</summary>
internal static class Palette
{
    public static readonly IBrush Background = new SolidColorBrush(Color.Parse("#2B2B2B"));
    public static readonly IBrush Border = new SolidColorBrush(Color.Parse("#454545"));
    public static readonly IBrush Text = Brushes.White;
    public static readonly IBrush SecondaryText = new SolidColorBrush(Color.Parse("#A6A6A6"));
    public static readonly IBrush Track = new SolidColorBrush(Color.Parse("#454545"));
    public static readonly IBrush Fill = new SolidColorBrush(Color.Parse("#4CC2FF"));
    public static readonly IBrush LowFill = new SolidColorBrush(Color.Parse("#FF6347"));
    public static readonly IBrush DisconnectedFill = new SolidColorBrush(Color.Parse("#9A9A9A"));
    public static readonly IBrush Accent = Fill;
    public static readonly IBrush OnAccent = Brushes.Black;
    public static readonly IBrush Good = new SolidColorBrush(Color.Parse("#6CCB5F"));
    public static readonly IBrush Problem = LowFill;
    public static readonly IBrush ButtonHover = new SolidColorBrush(Color.Parse("#3A3A3A"));
}
