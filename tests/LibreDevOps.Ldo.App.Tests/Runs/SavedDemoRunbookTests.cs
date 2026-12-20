using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.Atlassian;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Settings;
using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.Demo.Jira;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.Demo.Runbooks;
using LibreDevOps.Ldo.MicrosoftCloud;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.App.Tests.Runs;

/// <summary>The demo's saved Windows 11 daily checks, built as the app builds any of the person's own runbooks, run on the made-up tenant and site.</summary>
[TestClass]
public sealed class SavedDemoRunbookTests : IDisposable
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 15, 9, 30, 0, TimeSpan.Zero));
    private readonly DemoNetwork network;
    private readonly ProfileSessions sessions;
    private readonly AtlassianSession jira;

    public SavedDemoRunbookTests()
    {
        network = new DemoNetwork(clock, strict: true);
        sessions = new ProfileSessions(DemoTenant.Parts(clock, network));
        jira = new AtlassianSession(DemoTenant.JiraProfile, DemoTenant.JiraParts(clock, network));
    }

    /// <summary>The demo's saved daily checks over a session and a site.</summary>
    /// <param name="session">The made-up tenant's session.</param>
    /// <param name="site">The made-up Jira site's session.</param>
    /// <param name="clock">The clock.</param>
    /// <returns>The runbook.</returns>
    internal static Runbook DailyChecks(ProfileSession session, AtlassianSession site, TimeProvider clock) =>
        new RunbookBuilder(session, site, clock).Build(RunbookSettings.AllFrom(SettingsFile.Parse(DemoRunbooks.SavedRunbooks(), "demo")).Single(runbook => runbook.Id == DemoRunbooks.DailyChecksId));

    private Runbook Saved => DailyChecks(sessions.For(DemoTenant.Profile), jira, clock);

    public void Dispose()
    {
        sessions.Dispose();
        network.Dispose();
    }

    [TestMethod]
    public void The_daily_checks_sign_in_then_activate_then_read_the_queue_and_hunt_side_by_side_then_record()
    {
        Runbook runbook = Saved;

        Assert.AreEqual(("windows-11-daily-checks", "Windows 11 daily checks"), (runbook.Id, runbook.Name.ToString()));
        Assert.AreEqual(
            "sign-in | pim | incidents updates protection admins | jira",
            string.Join(" | ", runbook.Stages.Select(stage => string.Join(' ', stage.Select(step => step.Id)))));
        Assert.AreEqual("SignIn Elevate Query Query Query Query Record", string.Join(' ', runbook.Steps.Select(step => step.Kind)));
        Assert.AreEqual(
            "Sign in to Azure|Activate Security Reader|Open High incidents|Devices missing security updates|Real-time protection off|New local administrators|Add Jira comment",
            string.Join('|', runbook.Steps.Select(step => step.Name.ToString())));
        Assert.IsTrue(runbook.Steps.All(step => step.Plan.Count > 0));
    }

    [TestMethod]
    public async Task The_steps_run_on_the_made_up_tenant_and_site_and_the_record_step_fails_the_first_time()
    {
        IReadOnlyList<StepReport> reports = await RunAsync(Saved, []);

        Assert.AreEqual("Succeeded Succeeded Succeeded Succeeded Succeeded Succeeded Failed", string.Join(' ', reports.Select(report => report.State)));
        Assert.AreEqual("Signed in as Avery Quinn.", reports[0].Outcome?.Summary.ToString());
        Assert.AreEqual("Security Reader is already active. No request sent.", reports[1].Outcome?.Summary.ToString());
        Assert.AreEqual("1 2 3 0 1", string.Join(' ', reports.Skip(1).Take(5).Select(report => report.Outcome?.Table?.Rows.Count ?? report.Outcome!.Facts.Count)));
        Assert.AreEqual("False True False False True", string.Join(' ', reports.Skip(1).Take(5).Select(report => report.Outcome!.NeedsAttention)));
        Assert.AreEqual("2 incidents found, expected none.", reports[2].Outcome?.Summary.ToString());
        Assert.AreEqual("The query returned 1 result, expected none.", reports[5].Outcome?.Summary.ToString());
        ApiException expired = Assert.IsInstanceOfType<ApiException>(reports[6].Error);
        Assert.AreEqual((401, "atlassian.hint.not.accepted"), (expired.Status, expired.Hint?.Code));
        Assert.IsEmpty(network.Jira.CommentsOn(DemoJiraSite.ChecksIssue));
    }

    [TestMethod]
    public async Task Run_again_only_the_record_step_runs_and_it_counts_what_the_checks_found()
    {
        Runbook runbook = Saved;
        IReadOnlyList<StepReport> first = await RunAsync(runbook, []);
        List<string> ran = [];

        IReadOnlyList<StepReport> second = await RunAsync(runbook, first, report => ran.Add(report.StepId));

        Assert.IsTrue(second.All(report => report.State == StepState.Succeeded));
        Assert.AreEqual("jira jira", string.Join(' ', ran));
        StepOutcome recorded = second[6].Outcome!;
        Assert.AreEqual("step.jira.recorded", recorded.Summary.Code);

        // Two open high incidents, three devices behind, none unprotected, one new administrator.
        Assert.AreEqual(6, recorded.Summary.Values.Single(value => value.Name == "findings").Value);
        Assert.AreEqual(4, recorded.Summary.Values.Single(value => value.Name == "checks").Value);
        Assert.AreEqual($"https://{DemoJiraSite.Host}/browse/{DemoJiraSite.ChecksIssue}", recorded.Facts[1].Value);
        Assert.HasCount(1, network.Jira.CommentsOn(DemoJiraSite.ChecksIssue));
    }

    // Each run is an event of its own: run again the same day, with the same findings, the runbook
    // adds its record again.
    [TestMethod]
    public async Task The_whole_runbook_run_again_the_same_day_adds_its_record_again()
    {
        Runbook runbook = Saved;
        IReadOnlyList<StepReport> first = await RunAsync(runbook, []);
        _ = await RunAsync(runbook, first);

        IReadOnlyList<StepReport> again = await RunAsync(runbook, []);

        Assert.AreEqual("step.jira.recorded", again[6].Outcome?.Summary.Code);
        IReadOnlyList<string> comments = network.Jira.CommentsOn(DemoJiraSite.ChecksIssue);
        Assert.AreEqual((2, comments[0]), (comments.Count, comments[1]));
    }

    // A preview makes every read a run makes, the record step's read of the issue's comments among
    // them, and sends nothing: a run after it makes the same requests and adds the comment, and only
    // that. Jira refuses the first reads in a preview as it does in a run.
    [TestMethod]
    public async Task A_preview_makes_the_reads_a_run_makes_and_sends_nothing()
    {
        Runbook runbook = Saved;
        IReadOnlyList<StepReport> refused = await PreviewAsync(runbook);
        int before = network.Asked.Count;
        IReadOnlyList<StepReport> preview = await PreviewAsync(runbook);
        string[] previewed = [.. network.Asked.Skip(before).Order(StringComparer.Ordinal)];
        before = network.Asked.Count;
        _ = await RunAsync(runbook, []);
        string[] ran = [.. network.Asked.Skip(before).Order(StringComparer.Ordinal)];

        Assert.AreEqual("Succeeded Succeeded Succeeded Succeeded Succeeded Succeeded Failed", string.Join(' ', refused.Select(report => report.State)));
        Assert.IsTrue(preview.All(report => report.State == StepState.Succeeded));
        Assert.AreEqual("False True False False False False True", string.Join(' ', preview.Select(report => report.Outcome!.Planned)));
        Assert.AreEqual(("step.pim.already", "step.jira.preview.comment"), (preview[1].Outcome!.Summary.Code, preview[6].Outcome!.Summary.Code));
        string[] sent = [.. ran.Except(previewed, StringComparer.Ordinal)];
        Assert.AreEqual($"POST {DemoJiraSite.Host}/rest/api/3/issue/{DemoJiraSite.ChecksIssue}/comment", string.Join(", ", sent));
        Assert.AreEqual(string.Join('\n', previewed), string.Join('\n', ran.Where(asked => !sent.Contains(asked, StringComparer.Ordinal))));
        Assert.HasCount(1, network.Jira.CommentsOn(DemoJiraSite.ChecksIssue), "Only the run added its comment.");
    }

    // The engine works on the thread pool, so the made-up clock moves a little at a time and waits
    // for the work to catch up.
    private async Task<IReadOnlyList<StepReport>> RunAsync(Runbook runbook, IReadOnlyList<StepReport> kept, Action<StepReport>? onChange = null)
    {
        Task<IReadOnlyList<StepReport>> run = new RunbookRunner(clock).RunAsync(runbook, kept, onChange ?? (_ => { }), CancellationToken.None);
        for (int tick = 0; tick < 2000 && !run.IsCompleted; tick++)
        {
            clock.Advance(TimeSpan.FromSeconds(0.1));
            await Task.Delay(2);
        }

        return await run;
    }

    // As RunAsync, a preview.
    private async Task<IReadOnlyList<StepReport>> PreviewAsync(Runbook runbook)
    {
        Task<IReadOnlyList<StepReport>> preview = new RunbookRunner(clock).PreviewAsync(runbook, _ => { }, new HashSet<string>(), CancellationToken.None);
        for (int tick = 0; tick < 2000 && !preview.IsCompleted; tick++)
        {
            clock.Advance(TimeSpan.FromSeconds(0.1));
            await Task.Delay(2);
        }

        return await preview;
    }
}
