using LibreDevOps.Ldo.MicrosoftCloud.Kql;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Kql;

[TestClass]
public sealed class KqlLinterTests
{
    [TestMethod]
    public void A_sound_query_has_no_findings()
    {
        const string Query = """
            // Remote sign-ins by account over the last day
            let known = DeviceLogonEvents
                | where Timestamp between (ago(30d) .. ago(1d))
                | distinct AccountName;
            DeviceLogonEvents
            | where Timestamp > ago(1d) and LogonType == "RemoteInteractive"
            | where AccountName !in (known)
            | summarize Logons = count(), Devices = dcount(DeviceName) by AccountName
            | top 10 by Logons desc
            """;

        Assert.IsEmpty(KqlLinter.Check(Query));
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("   \n")]
    [DataRow("// only a comment")]
    public void A_query_with_nothing_in_it_is_empty(string query)
    {
        KqlFinding finding = KqlLinter.Check(query).Single();

        Assert.AreEqual("kql.empty", finding.Code);
        Assert.AreEqual(KqlSeverity.Error, finding.Severity);
    }

    [TestMethod]
    public void A_string_that_never_closes_is_found_where_it_starts()
    {
        KqlFinding finding = KqlLinter.Check("DeviceEvents\n| where ActionType == \"Antivirus").Single();

        Assert.AreEqual("kql.literal.open", finding.Code);
        Assert.AreEqual(2, finding.Line);
        Assert.AreEqual(23, finding.Column);
    }

    [TestMethod]
    public void A_bracket_that_never_closes_is_found_and_named()
    {
        KqlFinding finding = KqlLinter.Check("DeviceEvents | where Timestamp > ago(1d").Single();

        Assert.AreEqual("kql.bracket.open", finding.Code);
        Assert.AreEqual("This ( is never closed.", finding.What.ToString());
        Assert.AreEqual(37, finding.Column);
    }

    [TestMethod]
    [DataRow("DeviceEvents | take 5)")]
    [DataRow("DeviceEvents | where Name in (\"a\", \"b\"]")]
    public void A_bracket_that_closes_nothing_is_found(string query) =>
        Assert.Contains("kql.bracket.stray", KqlLinter.Check(query).Select(finding => finding.Code));

    [TestMethod]
    public void A_bracket_inside_a_string_or_a_comment_is_not_a_bracket() =>
        Assert.IsEmpty(KqlLinter.Check("DeviceEvents | where Name == \"(\" // )"));

    [TestMethod]
    [DataRow("DeviceEvents |")]
    [DataRow("DeviceEvents | | take 5")]
    [DataRow("let a = DeviceEvents | ; a")]
    public void A_pipe_with_nothing_after_it_is_found(string query) =>
        Assert.Contains("kql.pipe.empty", KqlLinter.Check(query).Select(finding => finding.Code));

    [TestMethod]
    public void A_query_that_starts_with_a_pipe_is_found() =>
        Assert.AreEqual("kql.pipe.first", KqlLinter.Check("| where Timestamp > ago(1d)").Single().Code);

    [TestMethod]
    public void Findings_come_in_the_order_they_appear()
    {
        IReadOnlyList<KqlFinding> findings = KqlLinter.Check("T | where A == (1\n| where B == \"x");

        CollectionAssert.AreEqual((string[])["kql.bracket.open", "kql.literal.open"], (string[])[.. findings.Select(finding => finding.Code)]);
    }
}
