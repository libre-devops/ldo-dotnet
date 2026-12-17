using LibreDevOps.Ldo.App.Hunt;
using LibreDevOps.Ldo.MicrosoftCloud.Kql;

namespace LibreDevOps.Ldo.App.Tests.Hunt;

[TestClass]
public sealed class KqlChecksTests
{
    // The app's own checks see a pipe with an operator after it; Microsoft's parser sees the operator wants more.
    private const string WhereAlone = "DeviceLogonEvents\n| where";

    [TestMethod]
    public void Off_until_turned_on_a_query_gets_the_apps_own_checks()
    {
        KqlChecks checks = new();

        Assert.IsFalse(checks.UsesMicrosoft);
        Assert.IsEmpty(checks.Check(WhereAlone, inWorkspace: false));
        Assert.AreEqual("kql.pipe.empty", checks.Check("DeviceInfo | ", inWorkspace: false).Single().Code);
    }

    [TestMethod]
    public void Turned_on_microsofts_parser_checks_defenders_tables_and_a_workspaces_text_only()
    {
        KqlChecks checks = new(usesMicrosoft: true);

        Assert.AreEqual((KqlSeverity.Error, "kql.kusto"), checks.Check(WhereAlone, inWorkspace: false).Select(finding => (finding.Severity, finding.Code)).Single());
        Assert.AreEqual(KqlSeverity.Warning, checks.Check("SigninLogs | take 5", inWorkspace: false).Single().Severity);
        Assert.IsEmpty(checks.Check("SigninLogs | take 5", inWorkspace: true));
    }

    [TestMethod]
    public void Each_change_is_kept_and_said()
    {
        List<bool> kept = [];
        KqlChecks checks = new(keep: kept.Add);
        List<string?> said = [];
        checks.PropertyChanged += (_, changed) => said.Add(changed.PropertyName);

        checks.UsesMicrosoft = true;
        checks.UsesMicrosoft = false;

        Assert.AreEqual("True False", string.Join(' ', kept));
        Assert.AreEqual("UsesMicrosoft UsesMicrosoft", string.Join(' ', said));
    }

    [TestMethod]
    public void Read_as_on_it_is_not_kept_again() =>
        Assert.IsTrue(new KqlChecks(usesMicrosoft: true, keep: _ => Assert.Fail("Kept when nothing changed.")).UsesMicrosoft);
}
