using BatteryMeter.Batteries;

namespace BatteryMeter.Tests.Batteries;

public class LiIonCurveTests
{
    [TestCase(4200, 100, TestName = "PercentFor_AboveFullyCharged_Is100")]
    [TestCase(4170, 100, TestName = "PercentFor_FullyCharged_Is100")]
    [TestCase(3500, 0, TestName = "PercentFor_Empty_Is0")]
    [TestCase(3000, 0, TestName = "PercentFor_BelowEmpty_Is0")]
    [TestCase(3840, 50, TestName = "PercentFor_OnACurvePoint_IsThatPoint")]
    [TestCase(3820, 45, TestName = "PercentFor_BetweenPoints_Interpolates")]
    public void PercentFor(int millivolts, int expected)
    {
        Assert.That(LiIonCurve.PercentFor(millivolts), Is.EqualTo(expected));
    }

    [Test]
    public void PercentFor_NeverDropsAsVoltageRises()
    {
        var percents = Enumerable.Range(3400, 900).Select(LiIonCurve.PercentFor).ToList();

        Assert.That(percents, Is.Ordered);
    }
}
