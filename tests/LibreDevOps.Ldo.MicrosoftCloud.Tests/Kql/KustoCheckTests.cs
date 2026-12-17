using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.Demo.Runbooks;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.Kql;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Kql;

[TestClass]
public sealed class KustoCheckTests
{
    [TestMethod]
    public void A_sound_defender_query_has_nothing_to_say()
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

        Assert.IsEmpty(KustoCheck.InDefender(Query));
    }

    // The app's own checks let this through: the pipe has an operator after it.
    [TestMethod]
    public void An_operator_with_nothing_after_it_is_an_error_where_it_ends()
    {
        KqlFinding finding = KustoCheck.InDefender("DeviceLogonEvents\n| where").Single();

        Assert.AreEqual((KqlSeverity.Error, "kql.kusto", 2), (finding.Severity, finding.Code, finding.Line));
        StringAssert.Contains(finding.What.ToString(), "(KS", StringComparison.Ordinal);
    }

    // The tables are the app's copy of Defender's, which Defender may have moved on from: it has the last word.
    [TestMethod]
    public void A_column_the_table_does_not_have_is_a_warning_naming_it()
    {
        KqlFinding finding = KustoCheck.InDefender("DeviceInfo\n| where Colour == 'red'").Single();

        Assert.AreEqual((KqlSeverity.Warning, "kql.kusto", 2, 9), (finding.Severity, finding.Code, finding.Line, finding.Column));
        StringAssert.Contains(finding.What.ToString(), "Colour", StringComparison.Ordinal);
    }

    [TestMethod]
    public void A_table_defender_does_not_have_is_a_warning()
    {
        KqlFinding finding = KustoCheck.InDefender("SigninLogs | take 10").Single();

        Assert.AreEqual(KqlSeverity.Warning, finding.Severity);
        StringAssert.Contains(finding.What.ToString(), "SigninLogs", StringComparison.Ordinal);
    }

    [TestMethod]
    public void Text_broken_says_so_and_nothing_about_the_tables()
    {
        IReadOnlyList<KqlFinding> found = KustoCheck.InDefender("NoSuchTable | where Name == \"web01");

        Assert.IsNotEmpty(found);
        Assert.IsTrue(found.All(finding => finding.Severity == KqlSeverity.Error), string.Join('\n', found));
        Assert.IsFalse(found.Any(finding => finding.What.ToString().Contains("NoSuchTable", StringComparison.Ordinal)));
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("   \n")]
    [DataRow("// only a comment")]
    public void A_query_with_nothing_in_it_is_empty(string query)
    {
        Assert.AreEqual("kql.empty", KustoCheck.InDefender(query).Single().Code);
        Assert.AreEqual("kql.empty", KustoCheck.Syntax(query).Single().Code);
    }

    // As each function's page in Defender's advanced hunting reference calls it.
    [TestMethod]
    [DataRow("AssignedIPAddresses('example-device-name', ago(1d)) | project Timestamp, IPAddress, ConnectedNetworks")]
    [DataRow("AssignedIPAddresses('example-device-name') | take 1")]
    [DataRow("DeviceNetworkEvents | project IP = LocalIP | invoke DeviceFromIP() | project IP, DeviceId")]
    [DataRow("DeviceFileEvents | take 10 | invoke FileProfile() | where GlobalPrevalence < 100 | project FileName, Signer")]
    [DataRow("DeviceFileEvents | take 10 | invoke FileProfile(\"SHA1\", 500) | project FileName, IsCertificateValid")]
    [DataRow("DeviceInfo | where OnboardingStatus <> \"Onboarded\" | limit 100 | invoke SeenBy() | project DeviceId")]
    public void Defenders_own_functions_are_known(string query) =>
        Assert.IsEmpty(KustoCheck.InDefender(query), string.Join('\n', KustoCheck.InDefender(query)));

    [TestMethod]
    public void Every_query_the_demo_runs_is_sound()
    {
        foreach (string query in DemoRunbooks.Hunts.Select(hunt => hunt.Query).Append(DemoTenant.SampleHunt))
        {
            IReadOnlyList<KqlFinding> found = KustoCheck.InDefender(query);
            Assert.IsEmpty(found, $"{query}\n{string.Join('\n', found)}");
        }
    }

    // The queries ldo-cli writes for a pivot, which the app writes the same.
    [TestMethod]
    [DataRow("hash")]
    [DataRow("ip")]
    [DataRow("user")]
    public void A_pivots_queries_are_sound(string kind)
    {
        using Stream stream = typeof(KustoCheckTests).Assembly.GetManifestResourceStream($"pivot-{kind}.kql")!;
        using StreamReader reader = new(stream);
        string query = reader.ReadToEnd();

        IReadOnlyList<KqlFinding> found = KustoCheck.InDefender(query);
        Assert.IsEmpty(found, string.Join('\n', found));
    }

    // A workspace's tables are not the app's to know: only the text is checked.
    [TestMethod]
    public void In_a_workspace_only_the_text_is_checked()
    {
        Assert.IsEmpty(KustoCheck.Syntax("SigninLogs | where ResultType == 0 | summarize count() by UserPrincipalName"));
        Assert.AreEqual(KqlSeverity.Error, KustoCheck.Syntax("SigninLogs | where").Single().Severity);
    }

    [TestMethod]
    public void Names_are_checked_against_the_tables_given_and_defenders_functions()
    {
        HuntingTable table = new("Events", [new TableColumn("Name", "string"), new TableColumn("Count", "long")]);
        Kusto.Language.GlobalState globals = KustoCheck.Globals([table]);

        Assert.IsNotNull(globals.Database.GetTable("Events"));
        Assert.IsNotNull(globals.Database.GetFunction("FileProfile"));
    }
}
