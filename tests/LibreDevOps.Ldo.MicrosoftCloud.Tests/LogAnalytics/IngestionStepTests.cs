using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.LogAnalytics;
using LibreDevOps.Ldo.MicrosoftCloud.Words;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.LogAnalytics;

[TestClass]
public sealed class IngestionStepTests
{
    private static readonly string[] Columns = ["DataType", "LastData", "Megabytes", "BillableMegabytes", "Solutions"];

    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));

    [TestMethod]
    public async Task It_reads_usage_over_its_days_and_puts_the_tables_gone_quiet_first()
    {
        Workspace workspace = new(
            Row("SecurityEvent", "2026-12-16T09:00:00Z", 4126.4, 4126.4, "Security, SecurityCenterFree"),
            Row("CommonSecurityLog", "2026-12-13T05:00:00Z", 1513.7, 1513.7, "Security"),
            Row("Heartbeat", "2026-12-16T09:00:00Z", 52.4, 0, "LogManagement"));
        IngestionStep step = Step(workspace, days: 7, quietHours: 24);

        StepOutcome outcome = await step.RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.Contains("ago(168h)", workspace.Asked!);
        Assert.AreEqual(TimeSpan.FromDays(7), workspace.Span);
        Assert.AreEqual(("1 of 3 tables has had no data for over 24 hours.", true), (outcome.Summary.ToString(), outcome.NeedsAttention));
        Assert.AreEqual("Table LastData QuietFor GB BillableGB Solutions", string.Join(' ', outcome.Table!.Columns));
        Assert.AreEqual("CommonSecurityLog|2026-12-13T05:00:00Z|3d 04h|1.514|1.514|Security", string.Join('|', outcome.Table.Rows[0]));
        Assert.AreEqual("SecurityEvent|2026-12-16T09:00:00Z|30m|4.126|4.126|Security, SecurityCenterFree", string.Join('|', outcome.Table.Rows[1]));
        Assert.AreEqual("0.000", outcome.Table.Rows[2][4]);
        Assert.AreEqual(
            "workspace: law-soc|time range: last 7 days|stale after: 24 hours",
            string.Join('|', step.Plan.Select(fact => $"{fact.Label}: {fact.Value}")));
    }

    [TestMethod]
    public async Task Every_table_with_data_lately_passes_and_says_how_much_arrived()
    {
        Workspace workspace = new(
            Row("SecurityEvent", "2026-12-16T09:00:00Z", 1500, 1500, "Security"),
            Row("Heartbeat", "2026-12-16T08:00:00Z", 10, 0, "LogManagement"));

        StepOutcome outcome = await Step(workspace).RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual(
            ("All 2 tables with data in the last 30 days received data in the last 24 hours (1.51 GB, 1.50 GB billable).", false),
            (outcome.Summary.ToString(), outcome.NeedsAttention));
    }

    [TestMethod]
    public async Task Many_tables_gone_quiet_are_counted_and_a_partial_result_says_what_the_service_said()
    {
        Workspace workspace = new(
            Row("A", "2026-12-10T00:00:00Z", 1, 1, ""),
            Row("B", "2026-12-11T00:00:00Z", 1, 1, ""))
        {
            Warnings = ["Part of the result is missing: the query ran out of time."],
        };

        StepOutcome outcome = await Step(workspace).RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual("2 of 2 tables have had no data for over 24 hours. Part of the result is missing: the query ran out of time.", outcome.Summary.ToString());
        Assert.AreEqual("service warning: Part of the result is missing: the query ran out of time.", string.Join('|', outcome.Facts.Select(fact => $"{fact.Label}: {fact.Value}")));
        Assert.IsTrue(outcome.Incomplete);
    }

    [TestMethod]
    public async Task A_workspace_where_nothing_arrived_needs_a_look()
    {
        StepOutcome outcome = await Step(new Workspace()).RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual(("No tables received data in the last 30 days. Check the workspace is correct.", true), (outcome.Summary.ToString(), outcome.NeedsAttention));
        Assert.IsEmpty(outcome.Table!.Rows);
    }

    [TestMethod]
    public async Task With_no_workspace_from_the_step_or_the_profile_it_cannot_run_and_says_where_to_give_one()
    {
        IngestionStep step = new("quiet", CoreTexts.Written.With(new TextValue("text", "Quiet")), CoreTexts.Written.With(new TextValue("text", "Why")), null, [], clock);

        ConfigException error = await Assert.ThrowsExactlyAsync<ConfigException>(() => step.RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None));

        Assert.AreEqual(CloudTexts.IngestionNoWorkspace.Id, error.Code);
        Assert.AreEqual(CloudTexts.IngestionNoWorkspaceHint.Id, error.Hint!.Code);
        Assert.AreEqual("time range: last 30 days|stale after: 24 hours", string.Join('|', step.Plan.Select(fact => $"{fact.Label}: {fact.Value}")));
    }

    [TestMethod]
    [DataRow(0.25, "15m")]
    [DataRow(3.1, "3h 06m")]
    [DataRow(50, "2d 02h")]
    public void A_silence_is_written_as_ldo_writes_it(double hours, string written) =>
        Assert.AreEqual(written, IngestionStep.Compact(TimeSpan.FromHours(hours)));

    private static IReadOnlyList<string> Row(string table, string lastData, double megabytes, double billable, string solutions) =>
        [table, lastData, megabytes.ToString(System.Globalization.CultureInfo.InvariantCulture), billable.ToString(System.Globalization.CultureInfo.InvariantCulture), solutions];

    private IngestionStep Step(Workspace workspace, int days = 30, int quietHours = 24) =>
        new("quiet", CoreTexts.Written.With(new TextValue("text", "Quiet")), CoreTexts.Written.With(new TextValue("text", "Why")), workspace, [], clock, days, quietHours);

    private sealed class Workspace(params IReadOnlyList<string>[] rows) : IWorkspaceQuery
    {
        public IReadOnlyList<string> Warnings { get; init; } = [];

        public string? Asked { get; private set; }

        public TimeSpan Span { get; private set; }

        WorkspaceRef IWorkspaceQuery.Workspace => WorkspaceRef.Parse("law-soc");

        public Task<HuntResult> QueryAsync(string query, TimeSpan span, CancellationToken cancellationToken)
        {
            Asked = query;
            Span = span;
            return Task.FromResult(new HuntResult(Columns, rows, TimeSpan.Zero) { Warnings = Warnings });
        }
    }
}
