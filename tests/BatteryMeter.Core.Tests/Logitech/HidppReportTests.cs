using BatteryMeter.Logitech;

namespace BatteryMeter.Tests.Logitech;

public class HidppReportTests
{
    [Test]
    public void Build_LongReport_LaysOutHeaderAndPadsParameters()
    {
        var report = HidppReport.Build(isLong: true, deviceIndex: 0x02, featureIndex: 0x05, function: 0x1, softwareId: 0xB, [0xAA, 0xBB]);

        Assert.That(report, Is.EqualTo(new byte[] { 0x11, 0x02, 0x05, 0x1B, 0xAA, 0xBB, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 }));
    }

    [Test]
    public void Build_ShortReport_IsSevenBytes()
    {
        var report = HidppReport.Build(isLong: false, 0xFF, 0x00, 0x1, 0xB, [0, 0, 0x5A]);

        Assert.That(report, Is.EqualTo(new byte[] { 0x10, 0xFF, 0x00, 0x1B, 0, 0, 0x5A }));
    }

    [Test]
    public void IsReplyTo_SameDeviceFeatureFunctionAndSoftwareId_IsAReply()
    {
        var request = HidppReport.Build(true, 0x01, 0x03, 0x1, 0xB, []);
        byte[] reply = [0x11, 0x01, 0x03, 0x1B, 50, 0, 0];

        Assert.That(HidppReport.IsReplyTo(reply, request), Is.True);
    }

    [TestCase(0x02, 0x03, 0x1B, TestName = "IsReplyTo_OtherDevice_IsNotAReply")]
    [TestCase(0x01, 0x04, 0x1B, TestName = "IsReplyTo_OtherFeature_IsNotAReply")]
    [TestCase(0x01, 0x03, 0x1A, TestName = "IsReplyTo_OtherSoftware_IsNotAReply")]
    public void IsReplyTo_DifferentHeader_IsNotAReply(int device, int feature, int functionAndSoftware)
    {
        var request = HidppReport.Build(true, 0x01, 0x03, 0x1, 0xB, []);
        byte[] reply = [0x11, (byte)device, (byte)feature, (byte)functionAndSoftware, 50, 0, 0];

        Assert.That(HidppReport.IsReplyTo(reply, request), Is.False);
    }

    [TestCase(0x8F, TestName = "IsErrorFor_Hidpp10Error_GivesCode")]
    [TestCase(0xFF, TestName = "IsErrorFor_Hidpp20Error_GivesCode")]
    public void IsErrorFor_ErrorAboutTheRequest_GivesCode(int errorMarker)
    {
        var request = HidppReport.Build(true, 0x03, 0x00, 0x1, 0xB, []);
        byte[] error = [0x10, 0x03, (byte)errorMarker, 0x00, 0x1B, 0x09, 0];

        Assert.Multiple(() =>
        {
            Assert.That(HidppReport.IsErrorFor(error, request, out var code), Is.True);
            Assert.That(code, Is.EqualTo(0x09));
        });
    }

    [Test]
    public void IsErrorFor_ErrorAboutAnotherDevice_IsNotOurs()
    {
        var request = HidppReport.Build(true, 0x03, 0x00, 0x1, 0xB, []);
        byte[] error = [0x10, 0x04, 0x8F, 0x00, 0x1B, 0x09, 0];

        Assert.That(HidppReport.IsErrorFor(error, request, out _), Is.False);
    }

    [Test]
    public void IsErrorFor_RegularReplyThatLooksLikeAnErrorBody_IsNotAnError()
    {
        var request = HidppReport.Build(true, 0x03, 0x1B, 0x1, 0xB, []);
        // Only the error marker in byte 2 tells these parameters from an error about the request.
        byte[] reply = [0x11, 0x03, 0x1B, 0x1B, 0x1B, 0x1B, 0x09];

        Assert.That(HidppReport.IsErrorFor(reply, request, out _), Is.False);
    }
}
