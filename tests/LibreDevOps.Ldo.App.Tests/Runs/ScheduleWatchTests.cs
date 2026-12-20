using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.Testing.Runbooks;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.App.Tests.Runs;

[TestClass]
public sealed class ScheduleWatchTests : IDisposable
{
    private static readonly TimeOnly Eight = new(8, 0);

    // A Thursday.
    private static readonly DateOnly Today = new(2026, 12, 17);

    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 17, 7, 0, 0, TimeSpan.Zero));
    private readonly RunHistory history = new(null);
    private readonly List<IReadOnlyList<Schedule>> kept = [];
    private readonly List<ToastEventArgs> said = [];
    private readonly List<RunbookPageViewModel> pages = [];

    public void Dispose() => history.Dispose();

    [TestMethod]
    public async Task A_runbook_that_only_reads_runs_by_itself_when_its_time_comes_and_a_note_says_so()
    {
        FakeStep step = FakeStep.Passing("a");
        RunbookPageViewModel page = Page("daily", step);
        using ScheduleWatch watch = Watch(new Schedule("daily", Eight, ScheduleDays.EveryDay));

        watch.Start();
        clock.Advance(TimeSpan.FromMinutes(59));
        Assert.AreEqual((0, 0), (step.Runs, said.Count), "Not before eight.");
        clock.Advance(TimeSpan.FromMinutes(1));
        await Ran(page);

        Assert.AreEqual(1, step.Runs);
        Assert.AreEqual(("Scheduled runbook: running Daily.", false, "runs/daily"), (said.Single().Text, said.Single().Stays, said.Single().Opens));
        Assert.AreEqual(Today, kept.Single().Single().Done);
    }

    [TestMethod]
    public async Task It_runs_once_a_day_on_its_days_only()
    {
        FakeStep step = FakeStep.Passing("a");
        RunbookPageViewModel page = Page("daily", step);
        clock.Advance(TimeSpan.FromHours(2));
        using ScheduleWatch watch = Watch(new Schedule("daily", Eight, ScheduleDays.Weekdays));

        watch.Start();
        await Ran(page);
        clock.Advance(TimeSpan.FromHours(12));
        Assert.AreEqual(1, step.Runs, "Opened at nine on Thursday, it ran at once, and not again that day.");
        clock.Advance(TimeSpan.FromHours(11));
        await Ran(page);
        Assert.AreEqual(2, step.Runs, "Friday.");
        clock.Advance(TimeSpan.FromHours(24));
        clock.Advance(TimeSpan.FromHours(24));
        Assert.AreEqual(2, step.Runs, "Not on Saturday or Sunday.");
        clock.Advance(TimeSpan.FromHours(24));
        await Ran(page);

        Assert.AreEqual(3, step.Runs, "Monday.");
        Assert.AreEqual(Today.AddDays(4), watch.Schedules.Single().Done);
    }

    [TestMethod]
    public void A_runbook_that_changes_something_is_offered_in_a_note_that_stays_and_never_run()
    {
        Changing step = new("pim");
        RunbookPageViewModel page = Page("morning", step);
        clock.Advance(TimeSpan.FromHours(1));
        using ScheduleWatch watch = Watch(new Schedule("morning", Eight, ScheduleDays.EveryDay));

        watch.Start();

        Assert.AreEqual((0, false), (step.Runs, page.IsRunning));
        Assert.AreEqual("Scheduled runbook: Morning is ready. It makes changes (PIM activation, Jira comment or issue), so select Run on its page to start it.", said.Single().Text);
        Assert.AreEqual((true, "runs/morning"), (said.Single().Stays, said.Single().Opens));
        Assert.AreEqual(Today, watch.Schedules.Single().Done);
    }

    [TestMethod]
    public async Task A_step_that_changes_something_turned_off_lets_the_rest_run_by_itself()
    {
        FakeStep read = FakeStep.Passing("read");
        Changing step = new("record");
        RunbookPageViewModel page = Add(new(new Runbook("morning", Words("Morning"), Words("Checks."), [read, step]), new RunbookRunner(clock), clock, history, new HashSet<string>(["record"], StringComparer.Ordinal)));
        clock.Advance(TimeSpan.FromHours(1));
        using ScheduleWatch watch = Watch(new Schedule("morning", Eight, ScheduleDays.EveryDay));

        watch.Start();
        await Ran(page);

        Assert.AreEqual((1, 0), (read.Runs, step.Runs));
        Assert.IsNull(page.WaitsForPerson);
    }

    [TestMethod]
    public void A_runbook_that_asks_for_something_is_offered()
    {
        _ = Add(new(new Runbook("look", Words("Look"), Words("Looks."), [FakeStep.Passing("a")], inputs: new RunInputs([new RunInput("device", RunInputKind.Device)])), new RunbookRunner(clock), clock, history));
        clock.Advance(TimeSpan.FromHours(1));
        using ScheduleWatch watch = Watch(new Schedule("look", Eight, ScheduleDays.EveryDay));

        watch.Start();

        Assert.AreEqual("Scheduled runbook: Look is ready. It requires inputs, so select Run on its page to start it.", said.Single().Text);
    }

    [TestMethod]
    public void A_day_done_already_is_not_done_again_when_the_app_opens_again()
    {
        FakeStep step = FakeStep.Passing("a");
        _ = Page("daily", step);
        clock.Advance(TimeSpan.FromHours(3));
        using ScheduleWatch watch = Watch(new Schedule("daily", Eight, ScheduleDays.EveryDay, Today));

        watch.Start();
        clock.Advance(TimeSpan.FromHours(1));

        Assert.AreEqual((0, 0, 0), (step.Runs, said.Count, kept.Count));
    }

    [TestMethod]
    public void A_time_of_day_and_a_day_of_the_week_are_this_computers_own()
    {
        clock.SetLocalTimeZone(TimeZoneInfo.CreateCustomTimeZone("ten-behind", TimeSpan.FromHours(-10), "ten-behind", "ten-behind"));
        _ = Page("morning", new Changing("pim"));
        using ScheduleWatch watch = Watch(new Schedule("morning", Eight, ScheduleDays.Thursday));

        watch.Start();
        clock.Advance(TimeSpan.FromHours(2));
        Assert.IsEmpty(said, "09:00 UTC on Thursday is 23:00 on Wednesday there.");
        clock.Advance(TimeSpan.FromHours(9));

        Assert.HasCount(1, said);
        Assert.AreEqual(Today, watch.Schedules.Single().Done);
        Assert.AreEqual((Today, Eight, "ten-behind"), (watch.Today, watch.Now, watch.Zone.Id));
    }

    [TestMethod]
    public async Task Adding_a_schedule_after_its_time_today_starts_it_tomorrow_and_before_it_today()
    {
        FakeStep step = FakeStep.Passing("a");
        RunbookPageViewModel page = Page("daily", step);
        clock.Advance(TimeSpan.FromHours(2));
        using ScheduleWatch watch = Watch();
        watch.Start();

        watch.Add("daily", Eight, ScheduleDays.EveryDay);
        clock.Advance(TimeSpan.FromMinutes(5));
        Assert.AreEqual((Today.AddDays(1), 0), (watch.Schedules.Single().Starts, step.Runs));
        watch.Add("daily", new TimeOnly(10, 0), ScheduleDays.EveryDay);
        Assert.IsNull(watch.Schedules[1].Starts);
        clock.Advance(TimeSpan.FromMinutes(55));
        await Ran(page);

        Assert.AreEqual(1, step.Runs);
        Assert.AreEqual(
            "daily 08:00 - 2026-12-18|daily 08:00 - 2026-12-18, daily 10:00 - -|daily 08:00 - 2026-12-18, daily 10:00 2026-12-17 -",
            string.Join('|', kept.Select(all => string.Join(", ", all.Select(Said)))));
    }

    [TestMethod]
    public async Task Changing_a_schedule_keeps_the_day_it_was_done_so_it_never_runs_twice_in_a_day()
    {
        FakeStep step = FakeStep.Passing("a");
        RunbookPageViewModel page = Page("daily", step);
        clock.Advance(TimeSpan.FromHours(2));
        using ScheduleWatch watch = Watch(new Schedule("daily", Eight, ScheduleDays.EveryDay));

        watch.Start();
        await Ran(page);
        watch.Change(0, "daily", new TimeOnly(10, 0), ScheduleDays.EveryDay);
        clock.Advance(TimeSpan.FromHours(2));

        Assert.AreEqual(1, step.Runs);
        Assert.AreEqual(new Schedule("daily", new TimeOnly(10, 0), ScheduleDays.EveryDay, Today), watch.Schedules.Single());
    }

    [TestMethod]
    public async Task One_set_after_its_time_and_changed_to_a_later_time_runs_today()
    {
        FakeStep step = FakeStep.Passing("a");
        RunbookPageViewModel page = Page("daily", step);
        clock.Advance(TimeSpan.FromHours(2));
        using ScheduleWatch watch = Watch();

        watch.Start();
        watch.Add("daily", Eight, ScheduleDays.EveryDay);
        watch.Change(0, "daily", new TimeOnly(10, 0), ScheduleDays.EveryDay);
        clock.Advance(TimeSpan.FromHours(1));
        await Ran(page);

        Assert.AreEqual(1, step.Runs);
    }

    [TestMethod]
    public void A_schedule_made_keeps_one_unchanged_as_it_is_and_starts_one_set_after_its_time_tomorrow()
    {
        clock.Advance(TimeSpan.FromHours(2));
        using ScheduleWatch watch = Watch();
        Schedule was = new("daily", Eight, ScheduleDays.Weekdays, Today);

        Assert.AreSame(was, watch.Made("daily", Eight, ScheduleDays.Weekdays, was));
        Assert.AreEqual(new Schedule("daily", new TimeOnly(10, 0), ScheduleDays.Weekdays, Today), watch.Made("daily", new TimeOnly(10, 0), ScheduleDays.Weekdays, was));
        Assert.AreEqual(new Schedule("daily", new TimeOnly(9, 0), ScheduleDays.Weekdays, Starts: Today.AddDays(1)), watch.Made("daily", new TimeOnly(9, 0), ScheduleDays.Weekdays));
        Assert.AreEqual(new Schedule("weekly", Eight, ScheduleDays.Weekdays, Today, Today.AddDays(1)), watch.Made("weekly", Eight, ScheduleDays.Weekdays, was));
    }

    [TestMethod]
    public void Changing_it_as_it_is_keeps_nothing()
    {
        using ScheduleWatch watch = Watch(new Schedule("daily", Eight, ScheduleDays.Weekdays));
        int changed = 0;
        watch.Changed += (_, _) => changed++;

        watch.Change(0, "daily", Eight, ScheduleDays.Weekdays);

        Assert.AreEqual((0, 0), (kept.Count, changed));
    }

    [TestMethod]
    public void Schedules_are_kept_in_the_order_of_their_times_and_each_change_is_said()
    {
        using ScheduleWatch watch = Watch(new Schedule("late", new TimeOnly(16, 0), ScheduleDays.Friday), new Schedule("early", new TimeOnly(7, 0), ScheduleDays.Weekdays));
        int changed = 0;
        watch.Changed += (_, _) => changed++;
        Assert.AreEqual("early late", Runbooks(watch));

        watch.Add("middle", new TimeOnly(12, 0), ScheduleDays.Monday);
        Assert.AreEqual("early middle late", Runbooks(watch));
        watch.Change(0, "early", new TimeOnly(18, 0), ScheduleDays.Weekdays);
        Assert.AreEqual("middle late early", Runbooks(watch));
        watch.Remove(1);

        Assert.AreEqual("middle early", Runbooks(watch));
        Assert.AreEqual((3, 3), (changed, kept.Count));
        Assert.AreEqual("middle early", string.Join(' ', kept[^1].Select(schedule => schedule.Runbook)));
    }

    [TestMethod]
    public void A_schedule_needs_a_runbook_and_a_day_and_one_that_is_there()
    {
        using ScheduleWatch watch = Watch(new Schedule("daily", Eight, ScheduleDays.Weekdays));

        _ = Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => watch.Add("daily", Eight, ScheduleDays.None));
        _ = Assert.ThrowsExactly<ArgumentException>(() => watch.Add(string.Empty, Eight, ScheduleDays.Weekdays));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => watch.Add(null!, Eight, ScheduleDays.Weekdays));
        _ = Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => watch.Change(0, "daily", Eight, ScheduleDays.None));
        _ = Assert.ThrowsExactly<ArgumentException>(() => watch.Change(0, string.Empty, Eight, ScheduleDays.Weekdays));
        _ = Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => watch.Change(1, "daily", Eight, ScheduleDays.Weekdays));
        _ = Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => watch.Change(-1, "daily", Eight, ScheduleDays.Weekdays));
        _ = Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => watch.Remove(1));
        _ = Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => watch.Remove(-1));

        Assert.IsEmpty(kept);
    }

    [TestMethod]
    public void A_runbook_no_longer_here_is_said_once_in_a_note_that_stays_and_never_runs()
    {
        clock.Advance(TimeSpan.FromHours(1));
        using ScheduleWatch watch = Watch(new Schedule("gone", Eight, ScheduleDays.EveryDay));

        watch.Start();
        clock.Advance(TimeSpan.FromHours(1));

        Assert.AreEqual(("Couldn't run scheduled runbook gone: it was deleted or renamed. Edit or remove its schedule in Settings.", true, null), (said.Single().Text, said.Single().Stays, said.Single().Opens));
        Assert.AreEqual(Today, watch.Schedules.Single().Done);
    }

    [TestMethod]
    public async Task A_runbook_running_already_is_left_to_run()
    {
        TaskCompletionSource<StepOutcome> release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        FakeStep step = new("a", [], (_, _) => release.Task);
        RunbookPageViewModel page = Page("daily", step);
        clock.Advance(TimeSpan.FromHours(1));
        page.RunCommand.Execute(null);
        using ScheduleWatch watch = Watch(new Schedule("daily", Eight, ScheduleDays.EveryDay));

        watch.Start();
        release.SetResult(FakeStep.Outcome("a"));
        await Ran(page);

        Assert.AreEqual((1, 0, Today), (step.Runs, said.Count, watch.Schedules.Single().Done));
    }

    // A preview sends nothing and is never the schedule's run: the run waits for it, then runs.
    [TestMethod]
    public async Task A_preview_under_way_is_not_the_schedules_run_which_runs_once_the_preview_ends()
    {
        TaskCompletionSource<StepOutcome> release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        FakeStep step = new("a", [], (_, _) => release.Task);
        RunbookPageViewModel page = Page("daily", step);
        clock.Advance(TimeSpan.FromHours(1));
        page.PreviewCommand.Execute(null);
        using ScheduleWatch watch = Watch(new Schedule("daily", Eight, ScheduleDays.EveryDay));

        watch.Start();
        Assert.AreEqual((null, 0), (watch.Schedules.Single().Done, said.Count), "Not while the preview is under way.");
        release.SetResult(FakeStep.Outcome("a"));
        await page.PreviewCommand.ExecutionTask!;
        clock.Advance(ScheduleWatch.Every);
        await Ran(page);

        Assert.AreEqual((2, Today, false), (step.Runs, watch.Schedules.Single().Done, page.IsPreview));
        Assert.AreEqual("Scheduled runbook: running Daily.", said.Single().Text);
    }

    // One waiting its turn that the person starts previewing waits on behind the rest, which go
    // ahead, and runs at a look after the preview ends.
    [TestMethod]
    public async Task A_runbook_waiting_its_turn_that_the_person_previews_runs_after_the_rest_once_the_preview_ends()
    {
        TaskCompletionSource<StepOutcome> releaseOne = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<StepOutcome> releaseTwo = new(TaskCreationOptions.RunContinuationsAsynchronously);
        FakeStep first = new("a", [], (_, _) => releaseOne.Task);
        FakeStep second = new("b", [], (_, _) => releaseTwo.Task);
        FakeStep third = FakeStep.Passing("c");
        RunbookPageViewModel one = Page("one", first);
        RunbookPageViewModel two = Page("two", second);
        RunbookPageViewModel three = Page("three", third);
        clock.Advance(TimeSpan.FromHours(2));
        using ScheduleWatch watch = Watch(new Schedule("one", Eight, ScheduleDays.EveryDay), new Schedule("two", Eight, ScheduleDays.EveryDay), new Schedule("three", Eight, ScheduleDays.EveryDay));

        watch.Start();
        two.PreviewCommand.Execute(null);
        releaseOne.SetResult(FakeStep.Outcome("a"));
        await Ran(one);
        await Ran(three);
        Assert.AreEqual((1, 1, 1, false), (first.Runs, second.Runs, third.Runs, two.RunCommand.ExecutionTask is not null), "Three goes ahead while two is previewed.");

        clock.Advance(ScheduleWatch.Every);
        Assert.IsNull(two.RunCommand.ExecutionTask, "Not while the preview is under way.");
        releaseTwo.SetResult(FakeStep.Outcome("b"));
        await two.PreviewCommand.ExecutionTask!;
        clock.Advance(ScheduleWatch.Every);
        await Ran(two);

        Assert.AreEqual((2, false), (second.Runs, two.IsPreview));
        Assert.AreEqual("Scheduled runbook: running One.|Scheduled runbook: running Three.|Scheduled runbook: running Two.", string.Join('|', said.Select(note => note.Text)));
    }

    [TestMethod]
    public async Task Two_schedules_due_at_once_run_one_after_the_other_in_the_order_of_their_times()
    {
        TaskCompletionSource<StepOutcome> release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        FakeStep first = new("a", [], (_, _) => release.Task);
        FakeStep second = FakeStep.Passing("b");
        RunbookPageViewModel one = Page("one", first);
        RunbookPageViewModel two = Page("two", second);
        clock.Advance(TimeSpan.FromHours(2));
        using ScheduleWatch watch = Watch(new Schedule("two", new TimeOnly(8, 30), ScheduleDays.EveryDay), new Schedule("one", Eight, ScheduleDays.EveryDay));

        watch.Start();
        Assert.AreEqual((true, false, 0), (one.IsRunning, two.IsRunning, second.Runs), "The earlier first; the other waits its turn.");
        release.SetResult(FakeStep.Outcome("a"));
        await Ran(one);
        await Ran(two);

        Assert.AreEqual((1, 1), (first.Runs, second.Runs));
        Assert.AreEqual("Scheduled runbook: running One.|Scheduled runbook: running Two.", string.Join('|', said.Select(note => note.Text)));
    }

    [TestMethod]
    public async Task The_same_runbook_due_twice_at_once_runs_once()
    {
        FakeStep step = FakeStep.Passing("a");
        RunbookPageViewModel page = Page("daily", step);
        clock.Advance(TimeSpan.FromHours(2));
        using ScheduleWatch watch = Watch(new Schedule("daily", Eight, ScheduleDays.EveryDay), new Schedule("daily", new TimeOnly(8, 30), ScheduleDays.Weekdays));

        watch.Start();
        await Ran(page);

        Assert.AreEqual((1, 1), (step.Runs, said.Count));
        Assert.IsTrue(watch.Schedules.All(schedule => schedule.Done == Today));
    }

    [TestMethod]
    public async Task A_runbook_waiting_its_turn_that_the_person_starts_is_not_run_again()
    {
        TaskCompletionSource<StepOutcome> releaseOne = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<StepOutcome> releaseTwo = new(TaskCreationOptions.RunContinuationsAsynchronously);
        FakeStep first = new("a", [], (_, _) => releaseOne.Task);
        FakeStep second = new("b", [], (_, _) => releaseTwo.Task);
        RunbookPageViewModel one = Page("one", first);
        RunbookPageViewModel two = Page("two", second);
        clock.Advance(TimeSpan.FromHours(2));
        using ScheduleWatch watch = Watch(new Schedule("one", Eight, ScheduleDays.EveryDay), new Schedule("two", Eight, ScheduleDays.EveryDay));

        watch.Start();
        two.RunCommand.Execute(null);
        Task byPerson = two.RunCommand.ExecutionTask!;
        releaseOne.SetResult(FakeStep.Outcome("a"));
        await Ran(one);
        releaseTwo.SetResult(FakeStep.Outcome("b"));
        await byPerson;

        Assert.AreEqual((1, 1), (first.Runs, second.Runs));
        Assert.AreEqual("Scheduled runbook: running One.", said.Single().Text);
    }

    [TestMethod]
    public async Task A_runbook_waiting_its_turn_that_now_changes_something_is_offered_instead()
    {
        TaskCompletionSource<StepOutcome> release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        FakeStep first = new("a", [], (_, _) => release.Task);
        Changing record = new("record");
        RunbookPageViewModel one = Page("one", first);
        RunbookPageViewModel two = Add(new(new Runbook("two", Words("Two"), Words("Checks."), [FakeStep.Passing("read"), record]), new RunbookRunner(clock), clock, history, new HashSet<string>(["record"], StringComparer.Ordinal)));
        clock.Advance(TimeSpan.FromHours(2));
        using ScheduleWatch watch = Watch(new Schedule("one", Eight, ScheduleDays.EveryDay), new Schedule("two", Eight, ScheduleDays.EveryDay));

        watch.Start();
        two.TurnCommand.Execute(two.Steps.Single(step => step.Id == "record"));
        release.SetResult(FakeStep.Outcome("a"));
        await Ran(one);

        Assert.AreEqual((false, 0), (two.IsRunning, record.Runs));
        Assert.AreEqual(("Scheduled runbook: Two is ready. It makes changes (PIM activation, Jira comment or issue), so select Run on its page to start it.", true), (said[^1].Text, said[^1].Stays));
    }

    [TestMethod]
    public async Task Stopping_lets_go_of_a_runbook_waiting_its_turn()
    {
        TaskCompletionSource<StepOutcome> release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        FakeStep first = new("a", [], (_, _) => release.Task);
        FakeStep second = FakeStep.Passing("b");
        RunbookPageViewModel one = Page("one", first);
        _ = Page("two", second);
        clock.Advance(TimeSpan.FromHours(2));
        // Stopped part way through; the using stops it again, which does nothing, should a line throw first.
        using ScheduleWatch watch = Watch(new Schedule("one", Eight, ScheduleDays.EveryDay), new Schedule("two", Eight, ScheduleDays.EveryDay));

        watch.Start();
        watch.Dispose();
        release.SetResult(FakeStep.Outcome("a"));
        await Ran(one);

        Assert.AreEqual((1, 0), (first.Runs, second.Runs));
    }

    [TestMethod]
    public void Nothing_runs_before_it_starts_or_once_it_is_stopped()
    {
        FakeStep step = FakeStep.Passing("a");
        _ = Page("daily", step);
        // Stopped part way through; the using stops it again, which does nothing, should a line throw first.
        using ScheduleWatch watch = Watch(new Schedule("daily", Eight, ScheduleDays.EveryDay));
        clock.Advance(TimeSpan.FromHours(2));
        Assert.IsFalse(watch.Started);

        watch.Dispose();
        watch.Start();
        clock.Advance(TimeSpan.FromHours(2));

        Assert.AreEqual((0, 0, false), (step.Runs, said.Count, watch.Started));
    }

    [TestMethod]
    public void Starting_twice_starts_once()
    {
        _ = Page("morning", new Changing("pim"));
        clock.Advance(TimeSpan.FromHours(1));
        using ScheduleWatch watch = Watch(new Schedule("morning", Eight, ScheduleDays.EveryDay));

        watch.Start();
        watch.Start();

        Assert.HasCount(1, said);
        Assert.IsTrue(watch.Started);
    }

    [TestMethod]
    public void It_takes_no_nulls()
    {
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new ScheduleWatch(null!, [], kept.Add, _ => null, said.Add));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new ScheduleWatch(clock, null!, kept.Add, _ => null, said.Add));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new ScheduleWatch(clock, [], null!, _ => null, said.Add));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new ScheduleWatch(clock, [], kept.Add, null!, said.Add));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new ScheduleWatch(clock, [], kept.Add, _ => null, null!));
    }

    private static async Task Ran(RunbookPageViewModel page)
    {
        if (page.RunCommand.ExecutionTask is { } running)
        {
            await running;
        }
    }

    private static string Runbooks(ScheduleWatch watch) => string.Join(' ', watch.Schedules.Select(schedule => schedule.Runbook));

    private static string Said(Schedule schedule) => $"{schedule.Runbook} {schedule.AtText} {Day(schedule.Done)} {Day(schedule.Starts)}";

    private static string Day(DateOnly? day) => day is { } some ? some.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) : "-";

    private static Phrase Words(string text) => new(new TextEntry("test.words", text), []);

    private ScheduleWatch Watch(params Schedule[] schedules) =>
        new(clock, schedules, kept.Add, id => pages.FirstOrDefault(page => page.Id == id), said.Add);

    private RunbookPageViewModel Page(string id, RunbookStep step) =>
        Add(new(new Runbook(id, Words(char.ToUpperInvariant(id[0]) + id[1..]), Words("Checks."), [step]), new RunbookRunner(clock), clock, history));

    private RunbookPageViewModel Add(RunbookPageViewModel page)
    {
        pages.Add(page);
        return page;
    }

    // A step that would change something, such as a PIM activation: never run by itself.
    private sealed class Changing(string id) : RunbookStep(id, StepKind.Elevate, Words(id), Words("Changes."), [])
    {
        public int Runs { get; private set; }

        public override bool Changes => true;

        public override Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken)
        {
            Runs++;
            return Task.FromResult(FakeStep.Outcome(Id));
        }
    }
}
