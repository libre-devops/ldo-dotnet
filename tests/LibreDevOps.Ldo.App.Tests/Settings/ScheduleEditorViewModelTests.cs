using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Settings;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.Testing.Runbooks;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.App.Tests.Settings;

[TestClass]
public sealed class ScheduleEditorViewModelTests : IDisposable
{
    // Seven in the morning on a Thursday.
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 17, 7, 0, 0, TimeSpan.Zero));
    private readonly RunHistory history = new(null);
    private readonly List<RunbookPageViewModel> pages = [];
    private readonly List<ScheduleEditorViewModel> saved = [];
    private int cancelled;

    public ScheduleEditorViewModelTests()
    {
        pages.Add(Page("daily", "Daily checks", FakeStep.Passing("a")));
        pages.Add(Page("morning", "Morning", new Changing("pim")));
    }

    public void Dispose() => history.Dispose();

    [TestMethod]
    public void A_new_schedule_starts_with_no_runbook_at_eight_on_Monday_to_Friday()
    {
        using ScheduleWatch watch = Watch();

        ScheduleEditorViewModel form = Form(watch, null);

        Assert.AreEqual((true, "Add schedule", "Add", "Add schedule"), (form.IsNew, form.Heading, form.SaveText, form.ToString()));
        Assert.AreEqual((null, "08:00", ScheduleDays.Weekdays), (form.Runbook, form.AtText, form.ChosenDays));
        Assert.AreEqual("Daily checks Morning", string.Join(' ', form.Runbooks.Select(chip => chip.Text)));
        Assert.IsFalse(form.Runbooks.Any(chip => chip.IsChosen));
        Assert.AreEqual("Mon Tue Wed Thu Fri", string.Join(' ', form.Days.Where(day => day.IsOn).Select(day => day.Text)));
        Assert.AreEqual(("Select a runbook.", false, false), (form.Explained, form.HasTimeProblem, form.HasDaysProblem));
        Assert.IsFalse(form.SaveCommand.CanExecute(null));
    }

    [TestMethod]
    public void Choosing_a_runbook_marks_its_chip_and_says_what_will_happen()
    {
        using ScheduleWatch watch = Watch();
        ScheduleEditorViewModel form = Form(watch, null);
        List<string?> changed = [];
        form.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        Choose(form, "daily");
        Assert.AreEqual("Daily checks is read-only, so it runs automatically. Next run: today at 08:00.", form.Explained);
        Choose(form, "morning");

        Assert.AreEqual("morning", form.Runbook);
        Assert.AreEqual("Morning", form.Runbooks.Single(chip => chip.IsChosen).Text);
        Assert.AreEqual("Morning makes changes (PIM activation, Jira comment or issue), so a notification prompts you to run it. Next run: today at 08:00.", form.Explained);
        Assert.IsTrue(form.SaveCommand.CanExecute(null));
        CollectionAssert.Contains(changed, nameof(ScheduleEditorViewModel.Explained));
    }

    [TestMethod]
    public void A_time_already_past_today_starts_tomorrow()
    {
        using ScheduleWatch watch = Watch();
        ScheduleEditorViewModel form = Form(watch, null);
        Choose(form, "daily");

        form.AtText = "6:45";

        Assert.AreEqual(new TimeOnly(6, 45), form.At);
        Assert.AreEqual("Daily checks is read-only, so it runs automatically. Next run: tomorrow at 06:45.", form.Explained);
    }

    [TestMethod]
    public void A_time_that_is_not_one_says_so_and_cannot_be_saved()
    {
        using ScheduleWatch watch = Watch();
        ScheduleEditorViewModel form = Form(watch, null);
        Choose(form, "daily");

        form.AtText = "25:00";

        Assert.AreEqual(("Enter a time, such as 08:00.", true, string.Empty), (form.TimeProblem, form.HasTimeProblem, form.Explained));
        Assert.IsFalse(form.SaveCommand.CanExecute(null));
        form.SaveCommand.Execute(null);
        Assert.IsEmpty(saved);
    }

    [TestMethod]
    public void Days_are_turned_on_and_off_and_none_says_so()
    {
        using ScheduleWatch watch = Watch();
        ScheduleEditorViewModel form = Form(watch, null);
        Choose(form, "daily");

        foreach (ScheduleDayViewModel day in form.Days.Where(day => day.IsOn).ToList())
        {
            form.ToggleDayCommand.Execute(day);
        }

        Assert.AreEqual((ScheduleDays.None, "Select at least one day.", true, string.Empty), (form.ChosenDays, form.DaysProblem, form.HasDaysProblem, form.Explained));
        Assert.IsFalse(form.SaveCommand.CanExecute(null));
        form.ToggleDayCommand.Execute(form.Days.Single(day => day.Day == ScheduleDays.Saturday));
        form.ToggleDayCommand.Execute(null);

        Assert.AreEqual((ScheduleDays.Saturday, false), (form.ChosenDays, form.HasDaysProblem));
        Assert.AreEqual("Daily checks is read-only, so it runs automatically. Next run: Saturday at 08:00.", form.Explained);
        Assert.IsTrue(form.SaveCommand.CanExecute(null));
    }

    [TestMethod]
    public void Save_hands_the_form_over_and_cancel_closes_it()
    {
        using ScheduleWatch watch = Watch();
        ScheduleEditorViewModel form = Form(watch, null);
        form.SaveCommand.Execute(null);
        Assert.IsEmpty(saved, "No runbook yet.");
        Choose(form, "daily");
        form.ChooseRunbookCommand.Execute(null);

        form.SaveCommand.Execute(null);
        form.CancelCommand.Execute(null);

        Assert.AreSame(form, saved.Single());
        Assert.AreEqual(("daily", 1), (form.Runbook, cancelled));
    }

    [TestMethod]
    public void A_schedule_changed_fills_the_form_and_keeps_the_day_it_ran()
    {
        Schedule was = new("morning", new TimeOnly(9, 30), ScheduleDays.Monday | ScheduleDays.Thursday, new DateOnly(2026, 12, 17));
        using ScheduleWatch watch = Watch(was);

        ScheduleEditorViewModel form = Form(watch, was);

        Assert.AreEqual((false, "Edit schedule", "Save"), (form.IsNew, form.Heading, form.SaveText));
        Assert.AreEqual(("morning", "09:30", ScheduleDays.Monday | ScheduleDays.Thursday), (form.Runbook, form.AtText, form.ChosenDays));
        Assert.AreEqual("Morning", form.Runbooks.Single(chip => chip.IsChosen).Text);
        Assert.AreEqual("Morning makes changes (PIM activation, Jira comment or issue), so a notification prompts you to run it. Next run: Monday at 09:30.", form.Explained, "It ran today.");
    }

    [TestMethod]
    public void A_runbook_gone_has_a_chip_of_its_own_and_says_so_until_it_is_back()
    {
        Schedule was = new("renamed", new TimeOnly(8, 0), ScheduleDays.Weekdays);
        using ScheduleWatch watch = Watch(was);
        ScheduleEditorViewModel form = Form(watch, was);
        Assert.AreEqual("Daily checks Morning renamed", string.Join(' ', form.Runbooks.Select(chip => chip.Text)));
        Assert.AreEqual("Runbook not found: it was deleted or renamed. Select another runbook.", form.Explained);

        pages.Add(Page("renamed", "Renamed checks", FakeStep.Passing("a")));
        form.Offer(pages);

        Assert.AreEqual("Daily checks Morning Renamed checks", string.Join(' ', form.Runbooks.Select(chip => chip.Text)));
        Assert.AreEqual("Renamed checks", form.Runbooks.Single(chip => chip.IsChosen).Text);
        Assert.AreEqual("Renamed checks is read-only, so it runs automatically. Next run: today at 08:00.", form.Explained);
    }

    [TestMethod]
    public void A_runbook_chosen_that_goes_keeps_its_chip()
    {
        using ScheduleWatch watch = Watch();
        ScheduleEditorViewModel form = Form(watch, null);
        Choose(form, "daily");

        form.Offer([pages[1]]);

        Assert.AreEqual("Morning daily", string.Join(' ', form.Runbooks.Select(chip => chip.Text)));
        Assert.AreEqual("daily", form.Runbooks.Single(chip => chip.IsChosen).Value);
        Assert.AreEqual("Runbook not found: it was deleted or renamed. Select another runbook.", form.Explained);
    }

    [TestMethod]
    public void It_takes_no_nulls()
    {
        using ScheduleWatch watch = Watch();
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new ScheduleEditorViewModel(null!, pages, () => null, saved.Add, () => { }));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new ScheduleEditorViewModel(watch, null!, () => null, saved.Add, () => { }));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new ScheduleEditorViewModel(watch, pages, null!, saved.Add, () => { }));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new ScheduleEditorViewModel(watch, pages, () => null, null!, () => { }));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new ScheduleEditorViewModel(watch, pages, () => null, saved.Add, null!));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => Form(watch, null).Offer(null!));
    }

    private static void Choose(ScheduleEditorViewModel form, string runbook) =>
        form.ChooseRunbookCommand.Execute(form.Runbooks.Single(chip => chip.Value == runbook));

    private ScheduleEditorViewModel Form(ScheduleWatch watch, Schedule? was) => new(watch, pages, () => was, saved.Add, () => cancelled++);

    private ScheduleWatch Watch(params Schedule[] schedules) => new(clock, schedules, _ => { }, _ => null, _ => { });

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
