using LibreDevOps.Ldo.App.Hunt;
using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Tests.Runs;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Settings;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;

namespace LibreDevOps.Ldo.App.Tests.Hunt;

[TestClass]
public sealed class HuntSettingsTests
{
    private const string Hunts = /*lang=json,strict*/ """
        {
          "risky-sign-ins": {
            "name": "Risky sign-ins",
            "purpose": "Sign-ins Entra rated high risk in the last day.",
            "window": "24h",
            "query": ["AADSignInEventsBeta", "| where Timestamp > ago(1d)", "| where RiskLevelDuringSignIn >= 100"]
          },
          "alerts": { "name": "Alerts", "query": "AlertInfo | take 10" }
        }
        """;

    [TestMethod]
    public void Each_hunt_is_read_in_the_order_written_with_a_query_of_lines_or_one_string()
    {
        IReadOnlyList<HuntEntry> hunts = HuntSettings.AllFrom(File(Hunts));

        Assert.AreEqual(new HuntEntry("risky-sign-ins", "Risky sign-ins", "Sign-ins Entra rated high risk in the last day.", "AADSignInEventsBeta\n| where Timestamp > ago(1d)\n| where RiskLevelDuringSignIn >= 100", Window: HuntWindow.LastDay), hunts[0]);
        Assert.AreEqual(new HuntEntry("alerts", "Alerts", null, "AlertInfo | take 10"), hunts[1]);
    }

    [TestMethod]
    public void A_file_with_no_hunts_has_none() =>
        Assert.IsEmpty(HuntSettings.AllFrom(SettingsFile.Parse("{}", "settings.json")));

    [TestMethod]
    [DataRow("""{"Risky":{"name":"R","query":"T"}}""", "Hunt ID Risky isn't valid.", DisplayName = "an id")]
    [DataRow("""{"r":{"query":"T"}}""", "Settings file: hunts.r is missing name.", DisplayName = "no name")]
    [DataRow("""{"r":{"name":"R"}}""", "hunts.r is missing query.", DisplayName = "no query")]
    [DataRow("""{"r":{"name":"R","query":["  "]}}""", "hunts.r.query must be a KQL query.", DisplayName = "an empty query")]
    [DataRow("""{"r":{"name":"R","query":"T","owner":"x"}}""", "hunts.r.owner.", DisplayName = "a key it does not know")]
    [DataRow("""{"r":{"name":"R","query":"T","window":"2d"}}""", "hunts.r.window must be 30d, 7d, 24h or 1h.", DisplayName = "a window it does not know")]
    public void A_hunt_that_cannot_be_used_is_refused_naming_the_key_in_full(string hunts, string said) =>
        Assert.Contains(said, Assert.ThrowsExactly<ConfigException>(() => HuntSettings.AllFrom(File(hunts))).Message);

    [TestMethod]
    public void The_library_holds_the_teams_hunts_then_each_runbooks_hunts_named_for_their_runbook()
    {
        IReadOnlyList<HuntEntry> team = HuntSettings.AllFrom(File(Hunts));
        IReadOnlyList<RunbookSettings> runbooks = RunbookSettings.AllFrom(RunbookSettingsTests.File(RunbookSettingsTests.DailyChecks));
        Problem problem = Problem.Of(new Core.Words.TextEntry("t", "broken").With(), null, ProblemKind.Input);

        HuntLibrary library = HuntLibrary.From(team, runbooks, problem);

        Assert.AreEqual("risky-sign-ins alerts updates", string.Join(' ', library.Entries.Select(entry => entry.Id)));
        Assert.AreEqual(("Devices behind on updates", "Windows 11 daily checks", HuntWindow.LastWeek), (library.Entries[2].Name, library.Entries[2].Runbook, library.Entries[2].Window));
        Assert.AreSame(problem, library.Problem);
        Assert.IsEmpty(HuntLibrary.Empty.Entries);
    }

    // A runbook's hunt given lists runs on its own on the Hunting page, with what its runbook asks
    // for at Run as empty text and each list empty, to fill in there.
    [TestMethod]
    public void A_runbooks_hunt_given_lists_and_values_is_offered_with_them_declared_empty()
    {
        IReadOnlyList<RunbookSettings> runbooks = RunbookSettings.AllFrom(RunbookSettingsTests.File("""
            {"d":{"name":"D","inputs":[{"as":"device","kind":"device"}],"steps":[{"id":"alerts","kind":"alerts"},{"id":"deep","kind":"hunt","query":"T | where D in (a_D)","use":[{"step":"alerts","column":"Device","as":"a_D"}]}]}}
            """));

        Assert.AreEqual("let device = \"\";\nlet a_D = dynamic([]);\nT | where D in (a_D)", HuntLibrary.From([], runbooks).Entries.Single().Query);
    }

    // A runbook step made from the library holds the hunt as its runbook's step does: its own query,
    // given what its new runbook gives, and the workspace it runs in.
    [TestMethod]
    public void A_runbooks_hunt_keeps_its_own_query_and_workspace_for_a_runbook_step()
    {
        IReadOnlyList<RunbookSettings> runbooks = RunbookSettings.AllFrom(RunbookSettingsTests.File("""
            {"d":{"name":"D","inputs":[{"as":"device","kind":"device"}],"steps":[{"id":"seen","kind":"hunt","query":"T | where D == device","workspace":"law-soc"},{"id":"plain","kind":"hunt","query":"T"}]}}
            """));

        IReadOnlyList<HuntEntry> entries = HuntLibrary.From([new HuntEntry("own", "Own", null, "U")], runbooks).Entries;

        Assert.AreEqual(("T | where D == device", "law-soc"), (entries[1].ForStep, entries[1].Workspace));
        Assert.AreEqual("let device = \"\";\nT | where D == device", entries[1].Query);
        Assert.AreEqual(("let device = \"\";\nT", "T"), (entries[2].Query, entries[2].ForStep));
        Assert.AreEqual(("U", null, null), (entries[0].ForStep, entries[0].StepQuery, entries[0].Workspace));
    }

    private static SettingsTable File(string hunts) => SettingsFile.Parse($$"""{"hunts":{{hunts}}}""", "settings.json");
}
