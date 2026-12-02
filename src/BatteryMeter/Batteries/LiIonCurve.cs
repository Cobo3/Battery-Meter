namespace BatteryMeter.Batteries;

/// <summary>Charge left in a single-cell lithium battery, estimated from its voltage.</summary>
internal static class LiIonCurve
{
    // A typical discharge curve: flat in the middle, steep at both ends.
    static readonly (int Millivolts, int Percent)[] points =
    [
        (3500, 0), (3600, 5), (3680, 10), (3740, 20), (3770, 30), (3800, 40),
        (3840, 50), (3880, 60), (3930, 70), (3990, 80), (4070, 90), (4170, 100),
    ];

    public static int PercentFor(int millivolts)
    {
        if (millivolts <= points[0].Millivolts)
            return points[0].Percent;

        for (var i = 1; i < points.Length; i++)
        {
            var (highVolts, highPercent) = points[i];
            if (millivolts > highVolts)
                continue;

            var (lowVolts, lowPercent) = points[i - 1];
            var fraction = (double)(millivolts - lowVolts) / (highVolts - lowVolts);
            return (int)Math.Round(lowPercent + fraction * (highPercent - lowPercent));
        }

        return points[^1].Percent;
    }
}
