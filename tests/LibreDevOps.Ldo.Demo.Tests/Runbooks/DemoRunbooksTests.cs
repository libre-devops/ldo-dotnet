using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.Demo.Runbooks;
using LibreDevOps.Ldo.MicrosoftCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.Kql;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.Demo.Tests.Runbooks;

[TestClass]
public sealed class DemoRunbooksTests : IDisposable
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 15, 9, 30, 0, TimeSpan.Zero));
    private readonly DemoNetwork network;
    private readonly ProfileSessions sessions;

    public DemoRunbooksTests()
    {
        network = new DemoNetwork(clock, strict: true);
        sessions = new ProfileSessions(DemoTenant.Parts(clock, network));
    }

    private Runbook DailyChecks => DemoRunbooks.Windows11DailyChecks(sessions.For(DemoTenant.Profile), clock);

    public void Dispose()
    {
        sessions.Dispose();
        network.Dispose();
    }

    [TestMethod]
    public void The_daily_checks_sign_in_then_activate_then_hunt_side_by_side_then_record()
    {
        Runbook runbook = DailyChecks;

        Assert.AreEqual("windows-11-daily-checks", runbook.Id);
        Assert.AreEqual(
            "sign-in | pim | updates protection admins | jira",
            string.Join(" | ", runbook.Stages.Select(stage => string.Join(' ', stage.Select(step => step.Id)))));
        Assert.AreEqual("SignIn Elevate Query Query Query Record", string.Join(' ', runbook.Steps.Select(step => step.Kind)));
        Assert.IsTrue(runbook.Steps.All(step => step.Plan.Count > 0));
    }

    [TestMethod]
    public void Every_hunt_in_it_passes_the_checks()
    {
        foreach (HuntStep hunt in DailyChecks.Steps.OfType<HuntStep>())
        {
            Assert.IsEmpty(KqlLinter.Check(hunt.Query), hunt.Id);
        }
    }

    [TestMethod]
    public async Task The_real_steps_run_on_the_made_up_tenant_and_the_record_step_fails_the_first_time()
    {
        IReadOnlyList<StepReport> reports = await RunAsync(DailyChecks, []);

        Assert.AreEqual("Succeeded Succeeded Succeeded Succeeded Succeeded Failed", string.Join(' ', reports.Select(report => report.State)));
        Assert.AreEqual("Signed in as Avery Quinn.", reports[0].Outcome?.Summary.ToString());
        Assert.AreEqual("Security Reader is active already, so nothing was sent.", reports[1].Outcome?.Summary.ToString());
        Assert.AreEqual("1 3 0 1", string.Join(' ', reports.Skip(1).Take(4).Select(report => report.Outcome?.Table?.Rows.Count ?? report.Outcome!.Facts.Count)));
        AuthException expired = Assert.IsInstanceOfType<AuthException>(reports[5].Error);
        Assert.AreEqual(("demo.jira.expired", "demo.jira.expired.hint"), (expired.Code, expired.Hint?.Code));
    }

    [TestMethod]
    public async Task Run_again_only_the_record_step_runs_and_it_counts_what_the_hunts_found()
    {
        Runbook runbook = DailyChecks;
        IReadOnlyList<StepReport> first = await RunAsync(runbook, []);
        List<string> ran = [];

        IReadOnlyList<StepReport> second = await RunAsync(runbook, first, report => ran.Add(report.StepId));

        Assert.IsTrue(second.All(report => report.State == StepState.Succeeded));
        Assert.AreEqual("jira jira", string.Join(' ', ran));
        StepOutcome recorded = second[5].Outcome!;
        Assert.AreEqual("demo.jira.done", recorded.Summary.Code);

        // Three devices behind, none unprotected, one new administrator.
        Assert.AreEqual(4, recorded.Summary.Values.Single(value => value.Name == "findings").Value);
        Assert.AreEqual(3, recorded.Summary.Values.Single(value => value.Name == "checks").Value);
        Assert.HasCount(2, recorded.Facts);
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
}
