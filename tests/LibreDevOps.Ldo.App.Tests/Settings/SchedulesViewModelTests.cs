using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Settings;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.Testing.Runbooks;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.App.Tests.Settings;

[TestClass]
public sealed class SchedulesViewModelTests : IDisposable
{
    private static readonly TimeOnly Eight = new(8, 0);

    // Seven in the morning on a Thursday.
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 17, 7, 0, 0, TimeSpan.Zero));
    private readonly RunHistory history = new(null);
    private readonly List<RunbookPageViewModel> pages = [];
    private readonly List<IReadOnlyList<Schedule>> kept = [];

    public SchedulesViewModelTests()
    {
        pages.Add(Page("daily", "Daily checks", FakeStep.Passing("a")));
        pages.Add(Page("morning", "Morning", new Changing("pim")));
    }

    public void Dispose() => history.Dispose();

    [TestMethod]
    public void With_none_it_says_so_and_add_opens_a_form_for_a_new_one()
    {
        using ScheduleWatch watch = Watch();
        SchedulesViewModel schedules = new(watch, () => pages);
        Assert.AreEqual((true, false, false, true, false), (schedules.HasNone, schedules.HasRows, schedules.IsAdding, schedules.ShowsAdd, schedules.IsEditing));

        schedules.AddCommand.Execute(null);

        Assert.IsNotNull(schedules.Adding);
        Assert.IsTrue(schedules.Adding.IsNew);
        Assert.AreEqual((false, true, false, true), (schedules.HasNone, schedules.IsAdding, schedules.ShowsAdd, schedules.IsEditing));
        Assert.IsFalse(schedules.AddCommand.CanExecute(null));
        Assert.IsEmpty(kept);
    }

    [TestMethod]
    public void A_schedule_added_shows_in_its_line_and_the_form_closes()
    {
        using ScheduleWatch watch = Watch();
        SchedulesViewModel schedules = new(watch, () => pages);
        schedules.AddCommand.Execute(null);
        ScheduleEditorViewModel form = schedules.Adding!;
        form.ChooseRunbookCommand.Execute(form.Runbooks.Single(chip => chip.Value == "daily"));
        form.AtText = "9:15";

        form.SaveCommand.Execute(null);

        ScheduleRowViewModel row = schedules.Rows.Single();
        Assert.AreEqual(("09:15", "Daily checks", "Mon to Fri"), (row.AtText, row.Name, row.DaysText));
        Assert.AreEqual("It's read-only, so it runs automatically. Next run: today at 09:15.", row.Said);
        Assert.AreEqual(new Schedule("daily", new TimeOnly(9, 15), ScheduleDays.Weekdays), kept.Single().Single());
        Assert.AreEqual((null, false, false, true, true), (schedules.Adding, schedules.IsEditing, schedules.HasNone, schedules.HasRows, schedules.ShowsAdd));
    }

    [TestMethod]
    public void Cancel_closes_the_form_and_keeps_nothing()
    {
        using ScheduleWatch watch = Watch();
        SchedulesViewModel schedules = new(watch, () => pages);
        schedules.AddCommand.Execute(null);

        schedules.Adding!.CancelCommand.Execute(null);

        Assert.AreEqual((null, true, true), (schedules.Adding, schedules.HasNone, schedules.AddCommand.CanExecute(null)));
        Assert.IsEmpty(kept);
    }

    [TestMethod]
    public void Edit_opens_the_form_in_the_lines_place_and_save_changes_the_schedule_there()
    {
        using ScheduleWatch watch = Watch(new Schedule("daily", Eight, ScheduleDays.Weekdays), new Schedule("morning", new TimeOnly(9, 0), ScheduleDays.EveryDay));
        SchedulesViewModel schedules = new(watch, () => pages);
        ScheduleRowViewModel first = schedules.Rows[0];
        ScheduleRowViewModel second = schedules.Rows[1];

        schedules.EditCommand.Execute(second);
        Assert.AreEqual((true, false, false), (second.IsEditing, second.IsShowing, second.Editor!.IsNew));
        Assert.AreEqual((true, false, false, false), (schedules.IsEditing, schedules.AddCommand.CanExecute(null), schedules.EditCommand.CanExecute(first), schedules.RemoveCommand.CanExecute(first)));
        Assert.AreEqual(("morning", "09:00"), (second.Editor.Runbook, second.Editor.AtText));
        second.Editor.AtText = "7:30";
        second.Editor.SaveCommand.Execute(null);

        Assert.AreEqual("morning daily", string.Join(' ', watch.Schedules.Select(schedule => schedule.Runbook)), "In the order of their times.");
        Assert.AreEqual(("Morning", "07:30", "Every day"), (first.Name, first.AtText, first.DaysText), "Each line shows the schedule in its place.");
        Assert.AreEqual(("Daily checks", "08:00"), (second.Name, second.AtText));
        Assert.AreEqual((false, false, true), (second.IsEditing, schedules.IsEditing, schedules.EditCommand.CanExecute(first)));
        Assert.HasCount(1, kept);
    }

    [TestMethod]
    public void A_form_open_stays_open_while_a_schedule_is_done_for_the_day()
    {
        clock.Advance(TimeSpan.FromHours(2));
        using ScheduleWatch watch = Watch(new Schedule("morning", Eight, ScheduleDays.EveryDay));
        SchedulesViewModel schedules = new(watch, () => pages);
        ScheduleRowViewModel row = schedules.Rows.Single();
        schedules.EditCommand.Execute(row);

        watch.Start();

        Assert.AreSame(row, schedules.Rows.Single());
        Assert.IsTrue(row.IsEditing);
        Assert.AreEqual("It makes changes (PIM activation, Jira comment or issue), so a notification prompts you to run it. Next run: tomorrow at 08:00.", row.Said);
    }

    [TestMethod]
    public void Remove_removes_the_schedule_and_its_line()
    {
        using ScheduleWatch watch = Watch(new Schedule("daily", Eight, ScheduleDays.Weekdays), new Schedule("morning", new TimeOnly(9, 0), ScheduleDays.EveryDay));
        SchedulesViewModel schedules = new(watch, () => pages);

        schedules.RemoveCommand.Execute(schedules.Rows[0]);

        Assert.AreEqual("Morning", schedules.Rows.Single().Name);
        Assert.AreEqual("morning", kept.Single().Single().Runbook);
        schedules.RemoveCommand.Execute(schedules.Rows[0]);
        Assert.IsTrue(schedules.HasNone);
    }

    [TestMethod]
    public void Nothing_else_opens_or_goes_while_a_form_is_open()
    {
        using ScheduleWatch watch = Watch(new Schedule("daily", Eight, ScheduleDays.Weekdays));
        SchedulesViewModel schedules = new(watch, () => pages);
        ScheduleRowViewModel row = schedules.Rows.Single();
        schedules.AddCommand.Execute(null);
        ScheduleEditorViewModel form = schedules.Adding!;

        schedules.AddCommand.Execute(null);
        schedules.EditCommand.Execute(row);
        schedules.RemoveCommand.Execute(row);
        schedules.EditCommand.Execute(null);
        schedules.RemoveCommand.Execute(null);

        Assert.AreSame(form, schedules.Adding);
        Assert.AreEqual((false, 1), (row.IsEditing, schedules.Rows.Count));
        Assert.IsEmpty(kept);
    }

    [TestMethod]
    public void A_schedule_whose_runbook_has_gone_says_so_and_one_back_is_shown_once_refreshed()
    {
        using ScheduleWatch watch = Watch(new Schedule("later", Eight, ScheduleDays.Weekdays));
        SchedulesViewModel schedules = new(watch, () => pages);
        ScheduleRowViewModel row = schedules.Rows.Single();
        Assert.AreEqual(("later", true), (row.Name, row.IsGone));
        schedules.EditCommand.Execute(row);

        pages.Add(Page("later", "Later checks", FakeStep.Passing("a")));
        schedules.Refresh();

        Assert.AreEqual(("Later checks", false), (row.Name, row.IsGone));
        Assert.AreEqual("Daily checks Morning Later checks", string.Join(' ', row.Editor!.Runbooks.Select(chip => chip.Text)));
    }

    [TestMethod]
    public void The_form_for_a_new_schedule_is_offered_the_runbooks_there_are_once_refreshed()
    {
        using ScheduleWatch watch = Watch();
        SchedulesViewModel schedules = new(watch, () => pages);
        schedules.AddCommand.Execute(null);

        pages.Add(Page("later", "Later checks", FakeStep.Passing("a")));
        schedules.Refresh();

        Assert.AreEqual("Daily checks Morning Later checks", string.Join(' ', schedules.Adding!.Runbooks.Select(chip => chip.Text)));
    }

    [TestMethod]
    public void It_names_this_computers_time_zone()
    {
        clock.SetLocalTimeZone(TimeZoneInfo.CreateCustomTimeZone("test-zone", TimeSpan.FromHours(1), "Test zone", "Test zone"));
        using ScheduleWatch watch = Watch();

        Assert.AreEqual("Schedules use this device's time zone: Test zone.", new SchedulesViewModel(watch, () => pages).ZoneText);
    }

    [TestMethod]
    public void It_takes_no_nulls()
    {
        using ScheduleWatch watch = Watch();
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new SchedulesViewModel(null!, () => pages));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new SchedulesViewModel(watch, null!));
    }

    private ScheduleWatch Watch(params Schedule[] schedules) =>
        new(clock, schedules, kept.Add, id => pages.FirstOrDefault(page => page.Id == id), _ => { });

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
