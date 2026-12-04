using BatteryMeter.Logitech;

namespace BatteryMeter.Tests.Logitech;

public class HidSharpTransportTests
{
    const string ShortCollection = @"\\?\hid#vid_046d&pid_c548&mi_02&col01#8&27d3c5f7&0&0000#{4d1e55b2-f16f-11cf-88cb-001111000030}";
    const string LongCollection = @"\\?\hid#vid_046d&pid_c548&mi_02&col02#8&27d3c5f7&0&0001#{4d1e55b2-f16f-11cf-88cb-001111000030}";
    const string OtherReceiver = @"\\?\hid#vid_046d&pid_c548&mi_02&col02#8&11111111&0&0001#{4d1e55b2-f16f-11cf-88cb-001111000030}";

    [Test]
    public void InterfaceKey_CollectionsOfOneInterface_Match()
    {
        Assert.That(HidSharpTransport.InterfaceKey(ShortCollection), Is.EqualTo(HidSharpTransport.InterfaceKey(LongCollection)));
    }

    [Test]
    public void InterfaceKey_SameModelOnAnotherPort_Differs()
    {
        Assert.That(HidSharpTransport.InterfaceKey(OtherReceiver), Is.Not.EqualTo(HidSharpTransport.InterfaceKey(LongCollection)));
    }

    [Test]
    public void InterfaceKey_DropsCollectionAndInstanceNumbers()
    {
        Assert.That(HidSharpTransport.InterfaceKey(LongCollection), Is.EqualTo("vid_046d&pid_c548&mi_02#8&27d3c5f7&0"));
    }
}
