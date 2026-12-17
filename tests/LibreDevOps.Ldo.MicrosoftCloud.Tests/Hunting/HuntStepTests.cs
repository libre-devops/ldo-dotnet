using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;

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
        Assert.AreEqual(("looks back over", "the last 30 days", false), (step.Plan[1].Label.ToString(), step.Plan[1].Value, step.Plan[1].IsCode));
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
    [DataRow(HuntExpect.NoRows, 0, false, "The query gave no rows.")]
    [DataRow(HuntExpect.NoRows, 1, true, "The query gave 1 row, where none were expected.")]
    [DataRow(HuntExpect.NoRows, 4, true, "The query gave 4 rows, where none were expected.")]
    [DataRow(HuntExpect.SomeRows, 0, true, "The query gave no rows, where some were expected.")]
    [DataRow(HuntExpect.SomeRows, 2, false, "The query gave 2 rows.")]
    [DataRow(HuntExpect.Anything, 2, false, "The query gave 2 rows.")]
    public async Task A_step_that_finds_what_it_did_not_expect_still_succeeds_but_needs_a_look(HuntExpect expect, int rows, bool look, string said)
    {
        HuntStep step = new("hunt", Name.With(), Name.With(), Query, new StubRunner(rows), [], expect: expect);

        StepOutcome outcome = await step.RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual((look, said), (outcome.NeedsAttention, outcome.Summary.ToString()));
        Assert.HasCount(expect == HuntExpect.Anything ? 2 : 3, step.Plan);
        Assert.AreEqual(rows, outcome.Table!.Rows.Count);
    }

    [TestMethod]
    public void Expectations_are_named_as_a_settings_file_gives_them_and_say_what_they_mean()
    {
        Assert.AreEqual((HuntExpect.Anything, HuntExpect.NoRows, HuntExpect.SomeRows), (HuntExpects.FromName(null), HuntExpects.FromName("none"), HuntExpects.FromName("some")));
        _ = Assert.ThrowsExactly<ArgumentException>(() => HuntExpects.FromName("few"));
        Assert.AreEqual("no rows: any row needs a look", HuntExpects.Words(HuntExpect.NoRows)?.ToString());
        Assert.AreEqual("at least one row: none needs a look", HuntExpects.Words(HuntExpect.SomeRows)?.ToString());
        Assert.IsNull(HuntExpects.Words(HuntExpect.Anything));
    }

    [TestMethod]
    [DataRow(0, "hunting.rows.none", "The query gave no rows.")]
    [DataRow(1, "hunting.rows.one", "The query gave 1 row.")]
    [DataRow(3, "hunting.rows.many", "The query gave 3 rows.")]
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

        Assert.AreEqual("query|workspace law-soc|looks back over", string.Join('|', step.Plan.Select(fact => fact.Label.Code == "logs.workspace" ? $"{fact.Label} {fact.Value}" : fact.Label.ToString())));
        Assert.AreEqual("law-soc", step.Workspace);
        Assert.IsNull(Step(new StubRunner(0)).Workspace);
    }

    private static HuntStep Step(StubRunner runner, params string[] dependsOn) => new("hunt", Name.With(), Name.With(), Query, runner, dependsOn);

    private sealed class StubRunner(int rows) : IHuntRunner
    {
        public HuntResult Answer { get; } = new(["Name"], [.. Enumerable.Range(1, rows).Select(number => new[] { $"web{number}" })], TimeSpan.Zero);

        public string? Asked { get; private set; }

        public HuntWindow? Window { get; private set; }

        public Task<HuntResult> RunAsync(string query, HuntWindow window, CancellationToken cancellationToken)
        {
            (Asked, Window) = (query, window);
            return Task.FromResult(Answer);
        }
    }
}
