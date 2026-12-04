using BatteryMeter.Mac.Updates;

namespace BatteryMeter.Mac.Tests.Updates;

public class BundleUpdateInstallerTests
{
    [Test]
    public void FindBundle_InsideABundle_TheAppFolder() =>
        Assert.That(BundleUpdateInstaller.FindBundle("/Applications/Battery Meter.app/Contents/MacOS/"), Is.EqualTo("/Applications/Battery Meter.app"));

    [Test]
    public void FindBundle_BuildOutput_None() =>
        Assert.That(BundleUpdateInstaller.FindBundle("/Users/someone/Battery Meter/src/BatteryMeter.Mac/bin/Debug/net10.0/"), Is.Null);
}
