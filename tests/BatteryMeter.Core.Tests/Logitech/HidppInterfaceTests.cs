using BatteryMeter.Logitech;
using HidSharp;

namespace BatteryMeter.Tests.Logitech;

public class HidppInterfaceTests
{
    /// <summary>Never opened: these tests are about which devices would be.</summary>
    sealed class FakeDevice(string path) : HidDevice
    {
        public override string DevicePath => path;
        public override int ProductID => 0xC548;
        public override int VendorID => HidSharpTransport.LogitechVendorId;
        public override int ReleaseNumberBcd => 0;
        public override string GetFileSystemName() => path;
        public override string GetManufacturer(GetStringFlags flags) => "Logitech";
        public override string GetProductName(GetStringFlags flags) => "USB Receiver";
        public override string GetSerialNumber(GetStringFlags flags) => "";
        public override int GetMaxInputReportLength() => 20;
        public override int GetMaxOutputReportLength() => 20;
        public override int GetMaxFeatureReportLength() => 0;
        public override bool HasImplementationDetail(Guid detail) => false;
        protected override DeviceStream OpenDeviceDirectly(OpenConfiguration openConfig) => throw new NotSupportedException();
    }

    [Test]
    public void Collections_WindowsSplitsShortAndLong_OpensBoth()
    {
        var shortCollection = new FakeDevice("col01");
        var longCollection = new FakeDevice("col02");

        var hidppInterface = new HidppInterface("key", "USB Receiver", shortCollection, longCollection);

        Assert.That(hidppInterface.Collections, Is.EqualTo(new[] { shortCollection, longCollection }));
    }

    [Test]
    public void Collections_MacOSHasBothReportsOnOneDevice_OpensItOnce()
    {
        var device = new FakeDevice("IOService:/AppleARMPE/arm-io/USB/receiver");

        var hidppInterface = new HidppInterface("key", "USB Receiver", device, device);

        Assert.That(hidppInterface.Collections, Is.EqualTo(new[] { device }));
    }

    [Test]
    public void InterfaceKey_MacOSPath_IsThePathItself()
    {
        Assert.That(HidSharpTransport.InterfaceKey("IOService:/AppleARMPE/arm-io/USB/Receiver@01"), Is.EqualTo("ioservice:/applearmpe/arm-io/usb/receiver@01"));
    }
}
