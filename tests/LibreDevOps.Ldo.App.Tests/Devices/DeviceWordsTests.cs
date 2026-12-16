using LibreDevOps.Ldo.App.Devices;

namespace LibreDevOps.Ldo.App.Tests.Devices;

[TestClass]
public sealed class DeviceWordsTests
{
    [TestMethod]
    [DataRow("Windows11", "24H2", "Windows 11 24H2")]
    [DataRow("WindowsServer2022", "21H2", "Windows Server 2022 21H2")]
    [DataRow("macOS", "15.2", "macOS 15.2")]
    [DataRow("Linux", "", "Linux")]
    [DataRow("iOS", "", "iOS")]
    public void An_operating_system_reads_as_words(string platform, string version, string words) =>
        Assert.AreEqual(words, DeviceWords.Os(platform, version));

    [TestMethod]
    [DataRow("Active", "Active", DeviceTone.Good)]
    [DataRow("Inactive", "Inactive", DeviceTone.Quiet)]
    [DataRow("Unknown", "Unknown", DeviceTone.Quiet)]
    [DataRow("ImpairedCommunication", "Impaired communication", DeviceTone.Warning)]
    [DataRow("NoSensorData", "No sensor data", DeviceTone.Warning)]
    public void A_health_reads_as_words_with_its_tone(string health, string words, DeviceTone tone) =>
        Assert.AreEqual((words, tone), (DeviceWords.Health(health), DeviceWords.Tone(health)));
}
