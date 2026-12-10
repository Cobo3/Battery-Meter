using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;

namespace BatteryMeter.Mac.Popup;

/// <summary>
/// A device's bar: the track, the level, and while charging a glint running along the level only, as on Windows.
/// The glint redraws only while its window shows: the popup is hidden, not closed.
/// </summary>
internal sealed class LevelBar : Control
{
    static readonly TimeSpan period = TimeSpan.FromSeconds(2.2);
    /// <summary>Shared, so every glint in the popup moves in step.</summary>
    static readonly Stopwatch clock = Stopwatch.StartNew();

    readonly double fraction;
    readonly IBrush fill;
    readonly bool glints;
    DispatcherTimer? redraw;

    public LevelBar(int percent, IBrush fill, bool glints)
    {
        fraction = Math.Clamp(percent, 0, 100) / 100.0;
        this.fill = fill;
        this.glints = glints;
        Height = 4;
    }

    public override void Render(DrawingContext context)
    {
        var bar = new Rect(Bounds.Size);
        context.FillRectangle(Palette.Track, bar);
        var level = bar.WithWidth(bar.Width * fraction);
        context.FillRectangle(fill, level);
        if (redraw is null || level.Width <= 0)
            return;

        // A soft white band 30% of the level wide, its centre sweeping from just before the level to just after it.
        var phase = clock.Elapsed.TotalSeconds % period.TotalSeconds / period.TotalSeconds;
        var centre = level.Width * (-0.2 + 1.4 * phase);
        var half = level.Width * 0.15;
        var glint = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(centre - half, 0, RelativeUnit.Absolute),
            EndPoint = new RelativePoint(centre + half, 0, RelativeUnit.Absolute),
            GradientStops = { new GradientStop(Color.FromArgb(0, 255, 255, 255), 0), new GradientStop(Color.FromArgb(191, 255, 255, 255), 0.5), new GradientStop(Color.FromArgb(0, 255, 255, 255), 1) },
        };
        using (context.PushClip(level))
            context.FillRectangle(glint, level);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        if (!glints)
            return;
        redraw = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1 / 30.0) };
        redraw.Tick += (_, _) =>
        {
            if (TopLevel.GetTopLevel(this) is { IsVisible: true })
                InvalidateVisual();
            else
                StopGlint(); // The popup rebuilds its rows when it opens again.
        };
        redraw.Start();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        StopGlint();
        base.OnDetachedFromVisualTree(e);
    }

    void StopGlint()
    {
        redraw?.Stop();
        redraw = null;
        InvalidateVisual();
    }
}
