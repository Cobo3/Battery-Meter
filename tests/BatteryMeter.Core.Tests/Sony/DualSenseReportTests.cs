using BatteryMeter.Batteries;
using BatteryMeter.Sony;

namespace BatteryMeter.Tests.Sony;

public class DualSenseReportTests
{
    const int UsbLength = 64;
    const int BluetoothLength = 78;

    // Laid out as Linux's hid-playstation.c reads them: the status byte is 52 bytes into the common
    // part, which starts after the report id over USB and after the id and one more byte over Bluetooth.
    static byte[] UsbReport(byte status)
    {
        var report = new byte[UsbLength];
        report[0] = 0x01;
        report[53] = status;
        return report;
    }

    static byte[] BluetoothFullReport(byte status)
    {
        var report = new byte[BluetoothLength];
        report[0] = 0x31;
        report[54] = status;
        return report;
    }

    [TestCase(0x00, 5, TestName = "Battery_EmptiestStep_IsFivePercent")]
    [TestCase(0x05, 55, TestName = "Battery_MiddleStep_IsItsMiddle")]
    [TestCase(0x0A, 100, TestName = "Battery_TopStep_IsCappedAt100")]
    public void Battery_Discharging(byte status, int expectedPercent)
    {
        var reading = DualSenseReport.Battery(UsbReport(status), UsbLength);

        Assert.That(reading, Is.EqualTo(new BatteryReading(expectedPercent, ChargeState.Discharging, BatteryAccuracy.Coarse)));
    }

    [Test]
    public void Battery_Charging_KeepsItsLevel()
    {
        var reading = DualSenseReport.Battery(UsbReport(0x13), UsbLength);

        Assert.That(reading, Is.EqualTo(new BatteryReading(35, ChargeState.Charging, BatteryAccuracy.Coarse)));
    }

    [Test]
    public void Battery_Full_Is100()
    {
        var reading = DualSenseReport.Battery(UsbReport(0x28), UsbLength);

        Assert.That(reading, Is.EqualTo(new BatteryReading(100, ChargeState.Full, BatteryAccuracy.Coarse)));
    }

    [TestCase(0xA3, TestName = "Battery_VoltageOrTemperatureOutOfRange_IsNoReading")]
    [TestCase(0xB3, TestName = "Battery_TemperatureError_IsNoReading")]
    [TestCase(0xF3, TestName = "Battery_ChargingError_IsNoReading")]
    public void Battery_Error(byte status)
    {
        Assert.That(DualSenseReport.Battery(UsbReport(status), UsbLength), Is.Null);
    }

    [Test]
    public void Battery_BluetoothFullReport_ReadsItsStatus()
    {
        var reading = DualSenseReport.Battery(BluetoothFullReport(0x07), BluetoothLength);

        Assert.That(reading, Is.EqualTo(new BatteryReading(75, ChargeState.Discharging, BatteryAccuracy.Coarse)));
    }

    [Test]
    public void Battery_BluetoothSimpleReport_IsNoReading()
    {
        // Until something switches it to full reports, a Bluetooth DualSense sends a short report 0x01
        // with no battery in it. Windows pads it to the longest input report.
        var report = new byte[BluetoothLength];
        report[0] = 0x01;
        report[53] = 0x05;

        Assert.That(DualSenseReport.Battery(report, BluetoothLength), Is.Null);
    }

    [Test]
    public void Battery_OtherReport_IsNoReading()
    {
        var report = UsbReport(0x05);
        report[0] = 0x02;

        Assert.That(DualSenseReport.Battery(report, UsbLength), Is.Null);
    }

    [Test]
    public void Battery_TruncatedReport_IsNoReading()
    {
        Assert.That(DualSenseReport.Battery(BluetoothFullReport(0x05).AsSpan(0, 40), BluetoothLength), Is.Null);
    }
}
