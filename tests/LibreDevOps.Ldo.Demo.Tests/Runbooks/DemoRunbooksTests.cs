using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Demo.Runbooks;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.Kql;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.Demo.Tests.Runbooks;

[TestClass]
public sealed class DemoRunbooksTests
{
    [TestMethod]
    public void The_daily_checks_sign_in_then_activate_then_hunt_side_by_side_then_record()
    {
        Runbook runbook = DemoRunbooks.Windows11DailyChecks(new FakeTimeProvider());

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
        foreach (HuntStep hunt in DemoRunbooks.Windows11DailyChecks(new FakeTimeProvider()).Steps.OfType<HuntStep>())
        {
            Assert.IsEmpty(KqlLinter.Check(hunt.Query), hunt.Id);
        }
    }

    [TestMethod]
    public async Task The_record_step_fails_the_first_time_and_everything_before_it_stands()
    {
        FakeTimeProvider clock = new();

        IReadOnlyList<StepReport> reports = await Run(clock, DemoRunbooks.Windows11DailyChecks(clock), []);

        Assert.AreEqual("Succeeded Succeeded Succeeded Succeeded Succeeded Failed", string.Join(' ', reports.Select(report => report.State)));
        AuthException expired = Assert.IsInstanceOfType<AuthException>(reports[5].Error);
        Assert.AreEqual("demo.jira.expired", expired.Code);
        Assert.AreEqual("demo.jira.expired.hint", expired.Hint?.Code);
    }

    [TestMethod]
    public async Task Run_again_only_the_record_step_runs_and_it_counts_what_the_hunts_found()
    {
        FakeTimeProvider clock = new();
        Runbook runbook = DemoRunbooks.Windows11DailyChecks(clock);
        IReadOnlyList<StepReport> first = await Run(clock, runbook, []);
        List<string> ran = [];

        IReadOnlyList<StepReport> second = await Run(clock, runbook, first, report => ran.Add(report.StepId));

        Assert.IsTrue(second.All(report => report.State == StepState.Succeeded));
        Assert.AreEqual("jira jira", string.Join(' ', ran));
        StepOutcome recorded = second[5].Outcome!;
        Assert.AreEqual("demo.jira.done", recorded.Summary.Code);

        // Three devices behind, none unprotected, one new administrator.
        Assert.AreEqual(4, recorded.Summary.Values.Single(value => value.Name == "findings").Value);
        Assert.AreEqual(3, recorded.Summary.Values.Single(value => value.Name == "checks").Value);
        Assert.HasCount(2, recorded.Facts);
    }

    [TestMethod]
    public async Task The_whole_run_takes_as_long_as_its_slowest_path_not_the_sum_of_its_steps()
    {
        FakeTimeProvider clock = new();
        DateTimeOffset started = clock.GetUtcNow();

        await Run(clock, DemoRunbooks.Windows11DailyChecks(clock), []);

        // 0.3 to sign in, 0.9 for the role, 1.2 for the slowest hunt, 0.7 to record: 3.1, and
        // the two quicker hunts cost nothing more.
        Assert.IsLessThanOrEqualTo(3.2, (clock.GetUtcNow() - started).TotalSeconds);
    }

    private static Task<IReadOnlyList<StepReport>> Run(FakeTimeProvider clock, Runbook runbook, IReadOnlyList<StepReport> kept, Action<StepReport>? onChange = null)
    {
        Task<IReadOnlyList<StepReport>> run = new RunbookRunner(clock).RunAsync(runbook, kept, onChange ?? (_ => { }), CancellationToken.None);
        for (int tick = 0; tick < 200 && !run.IsCompleted; tick++)
        {
            clock.Advance(TimeSpan.FromSeconds(0.1));
        }

        return run;
    }
}
