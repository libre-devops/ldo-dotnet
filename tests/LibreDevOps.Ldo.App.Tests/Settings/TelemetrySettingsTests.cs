using LibreDevOps.Ldo.App.Settings;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Settings;

namespace LibreDevOps.Ldo.App.Tests.Settings;

[TestClass]
public sealed class TelemetrySettingsTests
{
    [TestMethod]
    [DataRow("""{}""", DisplayName = "no section")]
    [DataRow("""{"telemetry":{}}""", DisplayName = "an empty section")]
    public void Nothing_is_sent_unless_the_file_says(string json) =>
        Assert.AreSame(TelemetrySettings.Off, TelemetrySettings.From(Read(json)));

    [TestMethod]
    [DataRow("https://collector.example:4318", DisplayName = "https anywhere")]
    [DataRow("http://localhost:4318", DisplayName = "http to localhost")]
    [DataRow("http://127.0.0.1:4318/v1/traces", DisplayName = "http to 127.0.0.1")]
    [DataRow("http://[::1]:4318", DisplayName = "http to ::1")]
    [DataRow("  https://collector.example  ", DisplayName = "with spaces round it")]
    public void A_collector_is_https_or_http_to_this_computer(string written) =>
        Assert.AreEqual(new Uri(written.Trim()), TelemetrySettings.From(Otlp(written)).Otlp);

    [TestMethod]
    [DataRow("http://collector.example:4318", DisplayName = "http to another computer")]
    [DataRow("https://someone:secret@collector.example", DisplayName = "a name and password")]
    [DataRow("https://collector.example/v1/traces?key=abc", DisplayName = "a query")]
    [DataRow("https://collector.example/#here", DisplayName = "a fragment")]
    [DataRow("ftp://collector.example", DisplayName = "another scheme")]
    [DataRow("collector", DisplayName = "not an address")]
    public void Any_other_address_is_refused_naming_the_key(string written)
    {
        ConfigException error = Assert.ThrowsExactly<ConfigException>(() => TelemetrySettings.From(Otlp(written)));

        Assert.Contains("telemetry.otlp", error.What.ToString());
        Assert.DoesNotContain("secret", error.What.ToString());
    }

    [TestMethod]
    public void A_key_it_does_not_know_is_refused() =>
        _ = Assert.ThrowsExactly<ConfigException>(() => TelemetrySettings.From(Read("""{"telemetry":{"otlp":"http://localhost:4318","headers":"x"}}""")));

    [TestMethod]
    public void It_takes_no_null() =>
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => TelemetrySettings.From(null!));

    private static SettingsTable Read(string json) => SettingsFile.Parse(json, "settings.json");

    private static SettingsTable Otlp(string written) => Read("{\"telemetry\":{\"otlp\":\"" + written + "\"}}");
}
