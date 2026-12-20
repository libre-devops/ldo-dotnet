using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Settings;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.Testing.Runbooks;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.App.Tests.Settings;

[TestClass]
public sealed class ScheduleRowViewModelTests : IDisposable
{
    // A Thursday.
    private static readonly DateOnly Today = new(2026, 12, 17);

    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 17, 7, 0, 0, TimeSpan.Zero));
    private readonly RunHistory history = new(null);

    public void Dispose() => history.Dispose();

    [TestMethod]
    public void A_line_shows_the_time_the_runbook_the_days_and_when_it_runs_next()
    {
        ScheduleRowViewModel row = new(new Schedule("daily", new TimeOnly(7, 30), ScheduleDays.Weekdays, Today), Page("daily", "Daily checks", FakeStep.Passing("a")), Today);

        Assert.AreEqual(("07:30", "Daily checks", "Mon to Fri", false), (row.AtText, row.Name, row.DaysText, row.IsGone));
        Assert.AreEqual("It's read-only, so it runs automatically. Next run: tomorrow at 07:30.", row.Said);
        Assert.AreEqual("Daily checks, 07:30, Mon to Fri", row.ToString());
        Assert.AreEqual("Edit schedule: Daily checks, 07:30, Mon to Fri", row.EditSpoken);
        Assert.AreEqual("Remove schedule: Daily checks, 07:30, Mon to Fri", row.RemoveSpoken);
        Assert.AreEqual((false, true, null), (row.IsEditing, row.IsShowing, row.Editor));
    }

    [TestMethod]
    public void A_runbook_that_waits_for_the_person_is_said_to_be_offered()
    {
        ScheduleRowViewModel row = new(new Schedule("morning", new TimeOnly(8, 0), ScheduleDays.Monday), Page("morning", "Morning", new Changing("pim")), Today);

        Assert.AreEqual("It makes changes (PIM activation, Jira comment or issue), so a notification prompts you to run it. Next run: Monday at 08:00.", row.Said);
    }

    [TestMethod]
    public void A_runbook_gone_is_named_by_its_id_and_said_to_be_gone()
    {
        ScheduleRowViewModel row = new(new Schedule("renamed", new TimeOnly(8, 0), ScheduleDays.EveryDay), null, Today);

        Assert.AreEqual(("renamed", "Every day", true), (row.Name, row.DaysText, row.IsGone));
        Assert.AreEqual("Runbook not found: it was deleted or renamed, so this schedule doesn't run. Edit it to select another runbook, or remove it.", row.Said);
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new ScheduleRowViewModel(null!, null, Today));
    }

    private RunbookPageViewModel Page(string id, string title, RunbookStep step) =>
        new(new Runbook(id, Words(title), Words("Checks."), [step]), new RunbookRunner(clock), clock, history);

    private static Phrase Words(string text) => new(new TextEntry("test.words", text), []);

    private sealed class Changing(string id) : RunbookStep(id, StepKind.Elevate, Words(id), Words("Changes."), [])
    {
        public override bool Changes => true;

        public override Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken) =>
            Task.FromResult(FakeStep.Outcome(Id));
    }
}
