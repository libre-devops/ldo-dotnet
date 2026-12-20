using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.Kql;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Hunting;

[TestClass]
public sealed class HuntStepTests
{
    private const string Query = "Devices | take 3";
    private static readonly TextEntry Name = new("test.hunt.name", "A hunt");

    [TestMethod]
    public void It_is_a_query_step_that_says_it_will_send_its_query_as_code()
    {
        HuntStep step = Step(new StubRunner(0), "pim");

        Assert.AreEqual("hunt", step.Id);
        Assert.AreEqual(StepKind.Query, step.Kind);
        Assert.AreEqual(Query, step.Query);
        Assert.AreEqual("pim", string.Join(' ', step.DependsOn));
        Assert.HasCount(2, step.Plan);
        Assert.AreEqual("hunting.query", step.Plan[0].Label.Code);
        Assert.AreEqual(Query, step.Plan[0].Value);
        Assert.IsTrue(step.Plan[0].IsCode);
        Assert.AreEqual(("time range", "the last 30 days", false), (step.Plan[1].Label.ToString(), step.Plan[1].Value, step.Plan[1].IsCode));
        Assert.AreEqual(HuntWindow.LastMonth, step.Window);
    }

    [TestMethod]
    public async Task A_step_given_a_window_says_so_and_runs_over_it()
    {
        StubRunner runner = new(1);
        HuntStep step = new("hunt", Name.With(), Name.With(), Query, runner, [], HuntWindow.LastHour);

        _ = await step.RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual(("the last hour", HuntWindow.LastHour), (step.Plan[1].Value, runner.Window));
    }

    [TestMethod]
    [DataRow(HuntExpect.NoRows, 0, false, "The query returned no results.")]
    [DataRow(HuntExpect.NoRows, 1, true, "The query returned 1 result, expected none.")]
    [DataRow(HuntExpect.NoRows, 4, true, "The query returned 4 results, expected none.")]
    [DataRow(HuntExpect.SomeRows, 0, true, "The query returned no results, expected at least one.")]
    [DataRow(HuntExpect.SomeRows, 2, false, "The query returned 2 results.")]
    [DataRow(HuntExpect.Anything, 2, false, "The query returned 2 results.")]
    public async Task A_step_that_finds_what_it_did_not_expect_still_succeeds_but_needs_a_look(HuntExpect expect, int rows, bool look, string said)
    {
        HuntStep step = new("hunt", Name.With(), Name.With(), Query, new StubRunner(rows), [], expect: expect);

        StepOutcome outcome = await step.RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual((look, said), (outcome.NeedsAttention, outcome.Summary.ToString()));
        Assert.HasCount(expect == HuntExpect.Anything ? 2 : 3, step.Plan);
        Assert.AreEqual(rows, outcome.Table!.Rows.Count);
    }

    // Partial results may leave out the rows it looks for: a Jira record carries the summary alone,
    // so the summary says so, and a step that runs only when it found none does not run.
    [TestMethod]
    public async Task A_partial_result_says_what_the_service_said_and_never_found_none()
    {
        StubRunner runner = new(0) { Warnings = ["Query exceeded the row limit."] };
        HuntStep step = new("hunt", Name.With(), Name.With(), Query, runner, [], expect: HuntExpect.NoRows);

        StepOutcome outcome = await step.RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual(("logs.partial.found", "The query returned no results. Query exceeded the row limit."), (outcome.Summary.Code, outcome.Summary.ToString()));
        Assert.AreEqual((true, true), (outcome.Incomplete, outcome.NeedsAttention));
        Assert.IsFalse(new StepCondition("hunt", StepTest.FoundNone).MetBy(outcome));
        Assert.IsTrue(new StepCondition("hunt", StepTest.NeedsLook).MetBy(outcome));

        StepOutcome whole = await new HuntStep("hunt", Name.With(), Name.With(), Query, new StubRunner(0), [], expect: HuntExpect.NoRows).RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);
        Assert.AreEqual(("hunting.rows.none", false), (whole.Summary.Code, whole.Incomplete));
    }

    [TestMethod]
    public void Expectations_are_named_as_a_settings_file_gives_them_and_say_what_they_mean()
    {
        Assert.AreEqual((HuntExpect.Anything, HuntExpect.NoRows, HuntExpect.SomeRows), (HuntExpects.FromName(null), HuntExpects.FromName("none"), HuntExpects.FromName("some")));
        _ = Assert.ThrowsExactly<ArgumentException>(() => HuntExpects.FromName("few"));
        Assert.AreEqual("no results (warning if any found)", HuntExpects.Words(HuntExpect.NoRows)?.ToString());
        Assert.AreEqual("at least one result (warning if none found)", HuntExpects.Words(HuntExpect.SomeRows)?.ToString());
        Assert.IsNull(HuntExpects.Words(HuntExpect.Anything));
    }

    [TestMethod]
    [DataRow(0, "hunting.rows.none", "The query returned no results.")]
    [DataRow(1, "hunting.rows.one", "The query returned 1 result.")]
    [DataRow(3, "hunting.rows.many", "The query returned 3 results.")]
    public async Task It_runs_its_query_and_says_how_many_rows_came_back(int rows, string code, string sentence)
    {
        StubRunner runner = new(rows);

        StepOutcome outcome = await Step(runner).RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual(Query, runner.Asked);
        Assert.AreEqual(code, outcome.Summary.Code);
        Assert.AreEqual(sentence, outcome.Summary.ToString());
        Assert.IsNotNull(outcome.Table);
        Assert.AreSame(runner.Answer.Columns, outcome.Table.Columns);
        Assert.HasCount(rows, outcome.Table.Rows);
        Assert.IsEmpty(outcome.Facts);
    }

    [TestMethod]
    public void A_step_run_in_a_workspace_names_it_in_its_plan_after_the_query()
    {
        HuntStep step = new("hunt", Name.With(), Name.With(), Query, new StubRunner(0), [], workspace: "law-soc");

        Assert.AreEqual("query|workspace law-soc|time range", string.Join('|', step.Plan.Select(fact => fact.Label.Code == "logs.workspace" ? $"{fact.Label} {fact.Value}" : fact.Label.ToString())));
        Assert.AreEqual("law-soc", step.Workspace);
        Assert.IsNull(Step(new StubRunner(0)).Workspace);
    }

    // The devices an alerts check found, given to the hunt as a list before its query: once each,
    // empty ones left out, each escaped, and one no KQL string can hold left out and said.
    [TestMethod]
    public async Task A_hunt_given_a_column_of_an_earlier_step_sends_it_as_a_list_before_its_query()
    {
        StubRunner runner = new(1);
        HuntStep step = Given(runner, "Device");
        StepTable alerts = new(["Id", "Device"], [["a1", "web01"], ["a2", "web\"02"], ["a3", "web01"], ["a4", ""], ["a5", "bad\u0001"], ["a6"]]);

        StepOutcome outcome = await step.RunAsync(new Dictionary<string, StepOutcome> { ["alerts"] = Outcome(alerts) }, CancellationToken.None);

        string lists = "let alerts_Device = dynamic([\"web01\", \"web\\\"02\"]);\n";
        Assert.AreEqual(lists + DeviceQuery, runner.Asked);
        Assert.AreEqual(("input", "alerts_Device: 2 values from Check alerts 1 skipped: they contain characters that can't be used in a query."), (outcome.Facts[0].Label.ToString(), outcome.Facts[0].Value));
        Assert.AreEqual(("query sent", lists + DeviceQuery, true), (outcome.Facts[1].Label.ToString(), outcome.Facts[1].Value, outcome.Facts[1].IsCode));
        Assert.AreEqual(("uses", "alerts_Device: Device column from Check alerts"), (step.Plan[0].Label.ToString(), step.Plan[0].Value));
        Assert.AreEqual(lists.Replace("\"web01\", \"web\\\"02\"", string.Empty, StringComparison.Ordinal) + DeviceQuery, step.Standalone);
        Assert.AreEqual(Query, Step(runner).Standalone);

        // What is sent is a query Microsoft's parser reads with no mistake.
        Assert.IsFalse(KustoCheck.InDefender(runner.Asked!).Any(finding => finding.Severity == KqlSeverity.Error), string.Join('\n', KustoCheck.InDefender(runner.Asked!)));
    }

    // An incidents check's users are a list in each cell: the hunt is given each user as a value of
    // its own, never one string of them all, once each, and one with a comma or a quote in it stays
    // one value, escaped.
    [TestMethod]
    public async Task A_column_of_lists_gives_each_item_as_a_value_of_its_own_and_one_with_a_comma_stays_whole()
    {
        StubRunner runner = new(0);
        StepTable incidents = new(["Id", "Users"], [["41", "avery.quinn, o\"brien"], ["42", "Quinn, Avery, avery.quinn"], ["43", ""]])
        {
            Lists = new Dictionary<string, IReadOnlyList<IReadOnlyList<string>>> { ["Users"] = [["avery.quinn", "o\"brien"], ["Quinn, Avery", "avery.quinn"], []] },
        };
        HuntStep step = new("deep", Name.With(), Name.With(), UsersQuery, runner, ["incidents"], uses: [new HuntInput("incidents_Users", "incidents", "Users", "Check incidents")]);

        StepOutcome outcome = await step.RunAsync(new Dictionary<string, StepOutcome> { ["incidents"] = Outcome(incidents) }, CancellationToken.None);

        Assert.AreEqual("let incidents_Users = dynamic([\"avery.quinn\", \"o\\\"brien\", \"Quinn, Avery\"]);\n" + UsersQuery, runner.Asked);
        Assert.AreEqual("incidents_Users: 3 values from Check incidents", outcome.Facts[0].Value);
        Assert.IsFalse(KustoCheck.InDefender(runner.Asked!).Any(finding => finding.Severity == KqlSeverity.Error), string.Join('\n', KustoCheck.InDefender(runner.Asked!)));
    }

    [TestMethod]
    public async Task A_column_is_found_whatever_its_case_and_one_of_one_value_says_so()
    {
        StubRunner runner = new(0);

        StepOutcome outcome = await Given(runner, "device").RunAsync(new Dictionary<string, StepOutcome> { ["alerts"] = Outcome(new StepTable(["Id", "Device"], [["a1", "web01"]])) }, CancellationToken.None);

        Assert.StartsWith("let alerts_Device = dynamic([\"web01\"]);\n", runner.Asked!);
        Assert.AreEqual("alerts_Device: 1 value from Check alerts", outcome.Facts[0].Value);
    }

    // Not needed or turned off, the step gave nothing; run with no table, it found nothing.
    [TestMethod]
    public async Task A_step_that_did_not_run_or_listed_nothing_gives_an_empty_list()
    {
        StubRunner runner = new(0);
        HuntStep step = Given(runner, "Device");

        StepOutcome missing = await step.RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);
        Assert.StartsWith("let alerts_Device = dynamic([]);\n", runner.Asked!);
        Assert.AreEqual("alerts_Device: empty list (Check alerts didn't run)", missing.Facts[0].Value);

        StepOutcome bare = await step.RunAsync(new Dictionary<string, StepOutcome> { ["alerts"] = new(Name.With(), []) }, CancellationToken.None);
        Assert.AreEqual("alerts_Device: 0 values from Check alerts", bare.Facts[0].Value);
    }

    [TestMethod]
    public async Task A_list_holds_the_first_thousand_values_and_says_how_many_there_were()
    {
        StubRunner runner = new(0);
        StepTable many = new(["Device"], [.. Enumerable.Range(1, 1234).Select(number => new[] { $"web{number}" })]);

        StepOutcome outcome = await Given(runner, "Device").RunAsync(new Dictionary<string, StepOutcome> { ["alerts"] = Outcome(many) }, CancellationToken.None);

        Assert.AreEqual("alerts_Device: first 1000 of 1234 values from Check alerts", outcome.Facts[0].Value);
        Assert.Contains("\"web1000\"]);", runner.Asked!);
        Assert.DoesNotContain("\"web1001\"", runner.Asked!);
    }

    [TestMethod]
    public async Task A_column_the_table_does_not_have_is_the_runbooks_mistake_and_names_those_it_has()
    {
        StubRunner runner = new(0);

        ConfigException error = await Assert.ThrowsExactlyAsync<ConfigException>(() => Given(runner, "Host").RunAsync(new Dictionary<string, StepOutcome> { ["alerts"] = Outcome(new StepTable(["Id", "Device"], [])) }, CancellationToken.None));

        Assert.AreEqual(("hunting.used.no.column", "hunting.used.no.column.hint"), (error.What.Code, error.Hint?.Code));
        Assert.AreEqual("Check alerts has no Host column. Available columns: Id, Device.", error.What.ToString());
        Assert.IsNull(runner.Asked);
    }

    // What its runbook asked for at Run goes before the lists, as a string by name, and each is
    // said: one optional and not given is empty text.
    [TestMethod]
    public async Task A_hunt_is_given_what_its_runbook_asked_for_at_run_as_strings_before_its_query()
    {
        RunInputs inputs = new([new RunInput("device", RunInputKind.Device), new RunInput("ip", RunInputKind.Ip, Optional: true)]);
        inputs.Give(new Dictionary<string, string> { ["device"] = "lt-con-0142" });
        StubRunner runner = new(1);
        HuntStep step = new("hunt", Name.With(), Name.With(), DeviceQuery, runner, ["alerts"], uses: [new HuntInput("alerts_Device", "alerts", "Device", "Check alerts")], inputs: inputs);

        StepOutcome outcome = await step.RunAsync(new Dictionary<string, StepOutcome> { ["alerts"] = Outcome(new StepTable(["Device"], [["web01"]])) }, CancellationToken.None);

        string lets = "let device = \"lt-con-0142\";\nlet ip = \"\";\nlet alerts_Device = dynamic([\"web01\"]);\n";
        Assert.AreEqual(lets + DeviceQuery, runner.Asked);
        Assert.AreEqual(
            "input device: lt-con-0142|input ip: empty (no value entered)|input alerts_Device: 1 value from Check alerts|query sent",
            string.Join('|', outcome.Facts.Select(fact => fact.IsCode ? fact.Label.ToString() : $"{fact.Label} {fact.Value}")));
        Assert.AreEqual("let device = \"\";\nlet ip = \"\";\nlet alerts_Device = dynamic([]);\n" + DeviceQuery, step.Standalone);
        Assert.AreSame(inputs, step.Inputs);
        Assert.IsEmpty(Step(runner).Inputs.Asked);
        Assert.IsFalse(KustoCheck.InDefender(runner.Asked!).Any(finding => finding.Severity == KqlSeverity.Error), string.Join('\n', KustoCheck.InDefender(runner.Asked!)));
    }

    // A note is the person's own words: never sent in a query, nor said in what the step sent.
    [TestMethod]
    public async Task A_hunt_is_never_given_a_note_its_runbook_asked_for()
    {
        RunInputs inputs = new([new RunInput("handover", RunInputKind.Note), new RunInput("device", RunInputKind.Device)]);
        inputs.Give(new Dictionary<string, string> { ["handover"] = "Host isolated.\nWaiting on OPS-123.", ["device"] = "lt-con-0142" });
        StubRunner runner = new(0);
        HuntStep step = new("hunt", Name.With(), Name.With(), Query, runner, [], inputs: inputs);

        StepOutcome outcome = await step.RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual("let device = \"lt-con-0142\";\n" + Query, runner.Asked);
        Assert.AreEqual("let device = \"\";\n" + Query, step.Standalone);
        Assert.IsFalse(outcome.Facts.Any(fact => fact.Value.Contains("OPS-123", StringComparison.Ordinal) || fact.Value.Contains("handover", StringComparison.Ordinal)));

        RunInputs only = new([new RunInput("handover", RunInputKind.Note)]);
        only.Give(new Dictionary<string, string> { ["handover"] = "Host isolated." });
        StubRunner alone = new(0);
        StepOutcome said = await new HuntStep("hunt", Name.With(), Name.With(), Query, alone, [], inputs: only).RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);
        Assert.AreEqual((Query, 0), (alone.Asked, said.Facts.Count));
    }

    private const string DeviceQuery = "DeviceInfo | where DeviceName in (alerts_Device)";

    private const string UsersQuery = "DeviceLogonEvents | where AccountName in~ (incidents_Users)";

    private static HuntStep Given(StubRunner runner, string column) =>
        new("deep", Name.With(), Name.With(), DeviceQuery, runner, ["alerts"], uses: [new HuntInput("alerts_Device", "alerts", column, "Check alerts")]);

    private static StepOutcome Outcome(StepTable table) => new(Name.With(), [], table);

    private static HuntStep Step(StubRunner runner, params string[] dependsOn) => new("hunt", Name.With(), Name.With(), Query, runner, dependsOn);

    private sealed class StubRunner(int rows) : IHuntRunner
    {
        public IReadOnlyList<string> Warnings { get; init; } = [];

        public HuntResult Answer => field ??= new HuntResult(["Name"], [.. Enumerable.Range(1, rows).Select(number => new[] { $"web{number}" })], TimeSpan.Zero) { Warnings = Warnings };

        public string? Asked { get; private set; }

        public HuntWindow? Window { get; private set; }

        public Task<HuntResult> RunAsync(string query, HuntWindow window, CancellationToken cancellationToken)
        {
            (Asked, Window) = (query, window);
            return Task.FromResult(Answer);
        }
    }
}
