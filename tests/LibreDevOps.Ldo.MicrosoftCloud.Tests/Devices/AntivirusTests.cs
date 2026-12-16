using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.MicrosoftCloud.Devices;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Devices;

[TestClass]
public sealed class AntivirusTests
{
    private static readonly string[] Columns = ["DeviceId", "DeviceName", "OSPlatform", "Reported", "AvSignatureVersion", "AvEngineVersion", "AvPlatformVersion", "AvMode", "SignatureUpToDate"];
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));

    [TestMethod]
    public void The_query_looks_for_each_name_and_its_short_name_once_and_asks_for_the_freshness_check()
    {
        string query = AntivirusReader.Query(["web01.contoso.example", "WEB01", "kiosk-07."]);

        Assert.Contains("let wanted = dynamic([\"WEB01.CONTOSO.EXAMPLE\",\"WEB01\",\"KIOSK-07\"]);", query);
        Assert.Contains("ConfigurationId == \"scid-2011\"", query);
        Assert.StartsWith("let wanted", query);
    }

    [TestMethod]
    [DataRow("web01\"; DeviceInfo")]
    [DataRow("web 01")]
    [DataRow("")]
    public void A_name_that_is_not_a_device_name_never_reaches_the_query(string name) =>
        Assert.ThrowsExactly<InputException>(() => AntivirusReader.Query([name]));

    [TestMethod]
    [DataRow("1.419.0.0", "1.419.0.0")]
    [DataRow(" 1.419 ", "1.419")]
    [DataRow("4", "4")]
    public void A_version_is_up_to_four_numbers_split_by_dots(string typed, string kept) =>
        Assert.AreEqual(kept, AntivirusVersions.Require(typed));

    [TestMethod]
    [DataRow("1.419.0.0.1")]
    [DataRow("v1.419")]
    [DataRow("1..419")]
    [DataRow("")]
    public void Anything_else_is_not_a_version(string typed)
    {
        InputException error = Assert.ThrowsExactly<InputException>(() => AntivirusVersions.Require(typed));

        Assert.Contains("such as 1.419.0.0", error.Message);
    }

    [TestMethod]
    [DataRow("1.419.123.0", "1.42.0.0", 1)]
    [DataRow("1.419", "1.419.0.0", 0)]
    [DataRow("1.405.12.0", "1.419.0.0", -1)]
    [DataRow("1.421.1530.0", "1.421.1530.0", 0)]
    public void Versions_compare_a_number_at_a_time(string left, string right, int sign) =>
        Assert.AreEqual(sign, Math.Sign(AntivirusVersions.Compare(left, right)));

    [TestMethod]
    public void Each_name_gets_its_newest_report_matched_on_the_fqdn_or_short_name()
    {
        HuntResult result = new(Columns,
        [
            ["a", "web01.contoso.example", "Linux", "2026-12-15T09:00:00Z", "1.421.1.0", "1.1.1.0", "101.1", "1", "null"],
            ["b", "WEB01.contoso.example", "Linux", "2026-12-16T09:00:00Z", "1.421.2.0", "1.1.2.0", "101.2", "0", "true"],
            ["c", "kiosk-07", "Windows11", "2026-12-14T09:00:00Z", "1.405.12.0", "1.1.0.0", "4.18.0.0", "4", "false"],
            ["d", "web010.contoso.example", "Linux", "2026-12-16T10:00:00Z", "9.9.9.9", "", "", "7", ""],
        ], TimeSpan.Zero);

        IReadOnlyList<AntivirusStatus> statuses = AntivirusReader.Statuses(["web01", "kiosk-07.contoso.example", "nope"], result);

        AntivirusStatus web = statuses[0];
        Assert.AreEqual(("web01", true, "WEB01.contoso.example", "1.421.2.0", "1.1.2.0", "101.2", "active", true), (web.Query, web.Found, web.DeviceName, web.Signature, web.Engine, web.Platform, web.Mode, web.UpToDate));
        Assert.AreEqual(new DateTimeOffset(2026, 12, 16, 9, 0, 0, TimeSpan.Zero), web.Reported);
        Assert.AreEqual(("EDR block", false), (statuses[1].Mode, statuses[1].UpToDate));
        Assert.AreEqual(("nope", false), (statuses[2].Query, statuses[2].Found));
        Assert.IsTrue(statuses[1].OlderThan("1.419.0.0"));
        Assert.IsFalse(web.OlderThan("1.421.2.0"));
        Assert.IsTrue(statuses[2].OlderThan("1.0"), "A signature not known is older than any.");
    }

    [TestMethod]
    [DataRow("0", "active")]
    [DataRow("1", "passive")]
    [DataRow("4", "EDR block")]
    [DataRow(" 2 ", "2")]
    [DataRow("", "")]
    public void A_mode_is_named_when_defender_documents_it(string number, string words) =>
        Assert.AreEqual(words, AntivirusReader.Mode(number));

    [TestMethod]
    public async Task The_made_up_tenant_answers_for_the_devices_the_query_names()
    {
        using DemoNetwork network = new(clock, strict: true);
        using ProfileSessions sessions = new(DemoTenant.Parts(clock, network));

        IReadOnlyList<AntivirusStatus> statuses = await sessions.For(DemoTenant.Profile).Antivirus.ReadAsync(["lt-con-0087", "web01", "lt-con-0200"], CancellationToken.None);

        Assert.AreEqual("1.419.402.0 False|1.421.1520.0 none|", string.Join('|', statuses.Select(status => status.Found ? $"{status.Signature} {status.UpToDate?.ToString() ?? "none"}" : string.Empty)));
        Assert.AreEqual("True True False", string.Join(' ', statuses.Select(status => status.Found)));
        Assert.HasCount(1, network.Asked);
    }
}
