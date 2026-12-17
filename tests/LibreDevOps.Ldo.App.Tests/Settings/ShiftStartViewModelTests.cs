using LibreDevOps.Ldo.App.Builder;
using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Settings;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.Testing.Runbooks;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.App.Tests.Settings;

[TestClass]
public sealed class ShiftStartViewModelTests : IDisposable
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 17, 7, 0, 0, TimeSpan.Zero));
    private readonly RunHistory history = new(null);
    private readonly List<ShiftStart> kept = [];
    private readonly List<RunbookPageViewModel> pages = [];

    public void Dispose() => history.Dispose();

    [TestMethod]
    public void It_starts_off_offering_each_runbook_and_says_so()
    {
        pages.Add(Page("daily", "Daily checks", FakeStep.Passing("a")));
        pages.Add(Page("weekly", "Weekly", FakeStep.Passing("a")));
        using ShiftStartWatch watch = Watch(ShiftStart.Off);

        ShiftStartViewModel shift = new(watch, () => pages);

        Assert.AreEqual("Off Daily checks Weekly", string.Join(' ', shift.Runbooks.Choices.Select(choice => choice.Text)));
        Assert.AreEqual((ShiftStartViewModel.OffValue, "08:00", false), (shift.Runbooks.Value, shift.AtText, shift.HasProblem));
        Assert.AreEqual("Off. Choose a runbook to run, or to be offered, each day at the start of your shift.", shift.Explained);
        Assert.IsEmpty(kept);
    }

    [TestMethod]
    public void A_runbook_chosen_and_a_time_typed_are_kept_and_said()
    {
        pages.Add(Page("daily", "Daily checks", FakeStep.Passing("a")));
        using ShiftStartWatch watch = Watch(ShiftStart.Off);
        ShiftStartViewModel shift = new(watch, () => pages);
        List<string?> changed = [];
        shift.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        Choose(shift.Runbooks, "runs/daily");
        Assert.AreEqual("Daily checks only reads, so it runs by itself once a day from 08:00. Next: today at 08:00.", shift.Explained);
        shift.AtText = "6:45";

        Assert.AreEqual(new ShiftStart("runs/daily", new TimeOnly(6, 45), new DateOnly(2026, 12, 17)), watch.Current);
        Assert.AreEqual("Daily checks only reads, so it runs by itself once a day from 06:45. Next: tomorrow at 06:45.", shift.Explained);
        Assert.HasCount(2, kept);
        CollectionAssert.Contains(changed, nameof(ShiftStartViewModel.Explained));
    }

    [TestMethod]
    public void A_time_that_is_not_one_says_so_and_changes_nothing()
    {
        pages.Add(Page("daily", "Daily checks", FakeStep.Passing("a")));
        using ShiftStartWatch watch = Watch(new ShiftStart("runs/daily", ShiftStart.DefaultAt));
        ShiftStartViewModel shift = new(watch, () => pages) { AtText = "25:00" };

        Assert.AreEqual(("Give a time of day, such as 08:00.", true), (shift.Problem, shift.HasProblem));
        Assert.AreEqual(ShiftStart.DefaultAt, watch.Current.At);
        Assert.IsEmpty(kept);
    }

    [TestMethod]
    public void A_runbook_that_waits_for_a_person_is_said_to_be_offered()
    {
        pages.Add(Page("morning", "Morning", new Changing("pim")));
        using ShiftStartWatch watch = Watch(new ShiftStart("runs/morning", ShiftStart.DefaultAt));

        ShiftStartViewModel shift = new(watch, () => pages);

        Assert.AreEqual("runs/morning", shift.Runbooks.Value);
        Assert.AreEqual("Morning changes something (a PIM role, a Jira comment or issue), so from 08:00 a note offers it once a day, and it runs when you press Run. Next: today at 08:00.", shift.Explained);
    }

    [TestMethod]
    public void A_runbook_gone_is_said_and_one_new_is_offered_once_refreshed()
    {
        using ShiftStartWatch watch = Watch(new ShiftStart("runs/gone", ShiftStart.DefaultAt));
        ShiftStartViewModel shift = new(watch, () => pages);
        Assert.AreEqual("The runbook chosen is no longer here: choose another, or Off.", shift.Explained);

        pages.Add(Page("daily", "Daily checks", FakeStep.Passing("a")));
        shift.Refresh();
        Choose(shift.Runbooks, ShiftStartViewModel.OffValue);

        Assert.AreEqual("Off Daily checks runs/gone", string.Join(' ', shift.Runbooks.Choices.Select(choice => choice.Text)));
        Assert.IsFalse(watch.Current.IsOn);
    }

    [TestMethod]
    public void It_takes_no_nulls()
    {
        using ShiftStartWatch watch = Watch(ShiftStart.Off);
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new ShiftStartViewModel(null!, () => pages));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new ShiftStartViewModel(watch, null!));
    }

    private static void Choose(ChoiceRow row, string value) => row.ChooseCommand.Execute(row.Choices.Single(choice => choice.Value == value));

    private ShiftStartWatch Watch(ShiftStart shift) => new(clock, shift, kept.Add, _ => null, _ => { });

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
