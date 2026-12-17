using LibreDevOps.Ldo.App.Indicators;
using LibreDevOps.Ldo.MicrosoftCloud.Defender;

namespace LibreDevOps.Ldo.App.Tests.Indicators;

[TestClass]
public sealed class IndicatorRowViewModelTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 9, 30, 0, TimeSpan.Zero);

    [TestMethod]
    [DataRow(-30.0, "Expired 30 min ago", "EXPIRED")]
    [DataRow(5.0 * 60, "In 5 h", "SOON")]
    [DataRow(10.0, "In 1 h", "SOON")]
    [DataRow(3.0 * 24 * 60, "In 3 d", "SOON")]
    [DataRow(8.0 * 24 * 60, "In 8 d", "")]
    public void An_expiry_says_how_long_is_left_and_is_flagged_within_a_week(double minutes, string said, string key)
    {
        IndicatorRowViewModel row = Row(Now.AddMinutes(minutes));

        Assert.AreEqual((said, key), (row.ExpiresText, row.ExpiryKey));
        Assert.AreEqual(key == "SOON", row.ExpiresSoon);
        Assert.AreEqual(key == "EXPIRED", row.IsExpired);
    }

    [TestMethod]
    [DataRow("FileSha1", "SHA-1", 1)]
    [DataRow("FileMd5", "MD5", 1)]
    [DataRow("IpAddress", "IP address", 2)]
    [DataRow("Url", "URL", 4)]
    [DataRow("CertificateThumbprint", "Certificate", 5)]
    [DataRow("SomethingNew", "SomethingNew", 0)]
    public void A_type_is_said_in_words_and_falls_under_its_chip(string type, string said, int kind)
    {
        IndicatorRowViewModel row = Row(null, type: type);

        Assert.AreEqual((said, kind), (row.TypeText, row.Kind));
    }

    [TestMethod]
    [DataRow("Block", "Block", "BLOCK")]
    [DataRow("BlockAndRemediate", "Block and remediate", "BLOCK")]
    [DataRow("AlertAndBlock", "Alert and block (legacy)", "BLOCK")]
    [DataRow("Alert", "Alert (legacy)", "WATCH")]
    [DataRow("Audit", "Audit", "WATCH")]
    [DataRow("Warn", "Warn", "WATCH")]
    [DataRow("Allowed", "Allow", "ALLOW")]
    [DataRow("Quarantine", "Quarantine", "WATCH")]
    public void An_action_is_said_in_words_and_coloured_by_what_it_does(string action, string said, string key)
    {
        IndicatorRowViewModel row = Row(null, action: action);

        Assert.AreEqual((said, key), (row.ActionText, row.ActionKey));
    }

    [TestMethod]
    public void Missing_values_are_dashes_and_no_expiry_is_never()
    {
        IndicatorRowViewModel row = new(new Indicator("7", "example.org", "DomainName", "Warn", string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, false, [], string.Empty, null, string.Empty, null, null), Now, TimeZoneInfo.Utc);

        Assert.AreEqual(("-", string.Empty, "Never"), (row.Title, row.Caption, row.ExpiresText));
        Assert.AreEqual(
            "Type Domain|Action Warn|Severity -|Generate alert No|Device groups All devices|Application -|Description -|Recommended actions -|Created -|Last updated -|Expires Never|Indicator ID 7",
            string.Join('|', row.Facts.Select(fact => $"{fact.Label} {fact.Value}")));
    }

    private static IndicatorRowViewModel Row(DateTimeOffset? expires, string type = "DomainName", string action = "Warn") =>
        new(new Indicator("1", "example.org", type, action, "Low", "t", string.Empty, string.Empty, string.Empty, false, [], "Avery Quinn", Now.AddDays(-1), "Avery Quinn", Now.AddDays(-1), expires), Now, TimeZoneInfo.Utc);
}
