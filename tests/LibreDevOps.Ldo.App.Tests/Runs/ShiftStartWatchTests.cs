using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.Testing.Runbooks;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.App.Tests.Runs;

[TestClass]
public sealed class ShiftStartWatchTests : IDisposable
{
    private static readonly TimeOnly Eight = new(8, 0);
    private static readonly DateOnly Today = new(2026, 12, 17);

    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 17, 7, 0, 0, TimeSpan.Zero));
    private readonly RunHistory history = new(null);
    private readonly List<ShiftStart> kept = [];
    private readonly List<ToastEventArgs> said = [];

    public void Dispose() => history.Dispose();

    [TestMethod]
    public async Task A_runbook_that_only_reads_runs_by_itself_when_its_time_comes_and_a_note_says_so()
    {
        FakeStep step = FakeStep.Passing("a");
        RunbookPageViewModel page = Page("daily", step);
        using ShiftStartWatch watch = Watch(new ShiftStart(page.Id, Eight), page);

        watch.Start();
        clock.Advance(TimeSpan.FromMinutes(59));
        Assert.AreEqual((0, 0), (step.Runs, said.Count), "Not before eight.");
        clock.Advance(TimeSpan.FromMinutes(1));
        await Ran(page);

        Assert.AreEqual(1, step.Runs);
        Assert.AreEqual(("Shift start: running Daily.", false, "runs/daily"), (said.Single().Text, said.Single().Stays, said.Single().Opens));
        Assert.AreEqual(Today, kept.Single().Done);
    }

    [TestMethod]
    public async Task It_runs_once_a_day_and_again_the_next()
    {
        FakeStep step = FakeStep.Passing("a");
        RunbookPageViewModel page = Page("daily", step);
        clock.Advance(TimeSpan.FromHours(2));
        using ShiftStartWatch watch = Watch(new ShiftStart(page.Id, Eight), page);

        watch.Start();
        await Ran(page);
        clock.Advance(TimeSpan.FromHours(12));
        Assert.AreEqual(1, step.Runs, "Opened at nine, it ran at once, and not again that day.");
        clock.Advance(TimeSpan.FromHours(11));
        await Ran(page);

        Assert.AreEqual(2, step.Runs);
        Assert.AreEqual(Today.AddDays(1), watch.Current.Done);
    }

    [TestMethod]
    public void A_runbook_that_changes_something_is_offered_in_a_note_that_stays_and_never_run()
    {
        Changing step = new("pim");
        RunbookPageViewModel page = Page("morning", step);
        clock.Advance(TimeSpan.FromHours(1));
        using ShiftStartWatch watch = Watch(new ShiftStart(page.Id, Eight), page);

        watch.Start();

        Assert.AreEqual((0, false), (step.Runs, page.IsRunning));
        Assert.AreEqual("Shift start: Morning is ready. It makes changes (PIM activation, Jira comment or issue), so select Run on its page to start it.", said.Single().Text);
        Assert.AreEqual((true, "runs/morning"), (said.Single().Stays, said.Single().Opens));
    }

    [TestMethod]
    public async Task A_step_that_changes_something_turned_off_lets_the_rest_run_by_itself()
    {
        FakeStep read = FakeStep.Passing("read");
        Changing step = new("record");
        RunbookPageViewModel page = new(new Runbook("morning", Words("Morning"), Words("Checks."), [read, step]), new RunbookRunner(clock), clock, history, new HashSet<string>(["record"], StringComparer.Ordinal));
        clock.Advance(TimeSpan.FromHours(1));
        using ShiftStartWatch watch = Watch(new ShiftStart(page.Id, Eight), page);

        watch.Start();
        await Ran(page);

        Assert.AreEqual((1, 0), (read.Runs, step.Runs));
        Assert.IsNull(page.WaitsForPerson);
    }

    [TestMethod]
    public void A_runbook_that_asks_for_something_is_offered()
    {
        RunbookPageViewModel page = new(new Runbook("look", Words("Look"), Words("Looks."), [FakeStep.Passing("a")], inputs: new RunInputs([new RunInput("device", RunInputKind.Device)])), new RunbookRunner(clock), clock, history);
        clock.Advance(TimeSpan.FromHours(1));
        using ShiftStartWatch watch = Watch(new ShiftStart(page.Id, Eight), page);

        watch.Start();

        Assert.AreEqual("Shift start: Look is ready. It requires inputs, so select Run on its page to start it.", said.Single().Text);
    }

    [TestMethod]
    public void A_day_done_already_is_not_done_again_when_the_app_opens_again()
    {
        FakeStep step = FakeStep.Passing("a");
        RunbookPageViewModel page = Page("daily", step);
        clock.Advance(TimeSpan.FromHours(3));
        using ShiftStartWatch watch = Watch(new ShiftStart(page.Id, Eight, Today), page);

        watch.Start();
        clock.Advance(TimeSpan.FromHours(1));

        Assert.AreEqual((0, 0, 0), (step.Runs, said.Count, kept.Count));
    }

    [TestMethod]
    public void A_time_of_day_is_the_persons_own()
    {
        clock.SetLocalTimeZone(TimeZoneInfo.CreateCustomTimeZone("two-ahead", TimeSpan.FromHours(2), "two-ahead", "two-ahead"));
        RunbookPageViewModel page = Page("morning", new Changing("pim"));
        using ShiftStartWatch watch = Watch(new ShiftStart(page.Id, new TimeOnly(9, 30)), page);

        watch.Start();
        Assert.IsEmpty(said, "07:00 UTC is 09:00 there.");
        clock.Advance(TimeSpan.FromMinutes(30));

        Assert.HasCount(1, said);
    }

    [TestMethod]
    public async Task Choosing_a_runbook_after_its_time_today_starts_it_tomorrow_and_before_it_today()
    {
        FakeStep step = FakeStep.Passing("a");
        RunbookPageViewModel page = Page("daily", step);
        clock.Advance(TimeSpan.FromHours(2));
        using ShiftStartWatch watch = Watch(ShiftStart.Off, page);
        watch.Start();

        watch.Set(page.Id, Eight);
        clock.Advance(TimeSpan.FromMinutes(5));
        Assert.AreEqual((Today, 0), (watch.Current.Done, step.Runs));
        watch.Set(page.Id, new TimeOnly(10, 0));
        Assert.IsNull(watch.Current.Done);
        clock.Advance(TimeSpan.FromMinutes(55));
        await Ran(page);

        Assert.AreEqual(1, step.Runs);
        Assert.AreEqual("runs/daily 08:00 2026-12-17|runs/daily 10:00 |runs/daily 10:00 2026-12-17", string.Join('|', kept.Select(shift => $"{shift.Page} {shift.AtText} {shift.Done:yyyy-MM-dd}")));
    }

    [TestMethod]
    public void Setting_it_as_it_is_keeps_nothing_and_off_does_nothing()
    {
        RunbookPageViewModel page = Page("daily", FakeStep.Passing("a"));
        clock.Advance(TimeSpan.FromHours(2));
        using ShiftStartWatch watch = Watch(ShiftStart.Off, page);

        watch.Start();
        watch.Set(null, Eight);

        Assert.AreEqual((0, 0, false), (kept.Count, said.Count, watch.Current.IsOn));
    }

    [TestMethod]
    public void A_runbook_no_longer_here_is_said_once_in_a_note_that_stays()
    {
        clock.Advance(TimeSpan.FromHours(1));
        using ShiftStartWatch watch = new(clock, new ShiftStart("runs/gone", Eight), kept.Add, _ => null, said.Add);

        watch.Start();
        clock.Advance(TimeSpan.FromHours(1));

        Assert.AreEqual(("Shift start: the selected runbook no longer exists. Choose another in Settings.", true, null), (said.Single().Text, said.Single().Stays, said.Single().Opens));
    }

    [TestMethod]
    public async Task A_runbook_running_already_is_left_to_run()
    {
        TaskCompletionSource<StepOutcome> release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        FakeStep step = new("a", [], (_, _) => release.Task);
        RunbookPageViewModel page = Page("daily", step);
        clock.Advance(TimeSpan.FromHours(1));
        page.RunCommand.Execute(null);
        using ShiftStartWatch watch = Watch(new ShiftStart(page.Id, Eight), page);

        watch.Start();
        release.SetResult(FakeStep.Outcome("a"));
        await Ran(page);

        Assert.AreEqual((1, 0, Today), (step.Runs, said.Count, watch.Current.Done));
    }

    // A preview sends nothing and is never the shift's run: the run waits for it, then runs.
    [TestMethod]
    public async Task A_preview_under_way_is_not_the_shifts_run_which_runs_once_the_preview_ends()
    {
        TaskCompletionSource<StepOutcome> release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        FakeStep step = new("a", [], (_, _) => release.Task);
        RunbookPageViewModel page = Page("daily", step);
        clock.Advance(TimeSpan.FromHours(1));
        page.PreviewCommand.Execute(null);
        using ShiftStartWatch watch = Watch(new ShiftStart(page.Id, Eight), page);

        watch.Start();
        Assert.AreEqual((null, 0), (watch.Current.Done, said.Count), "Not while the preview is under way.");
        release.SetResult(FakeStep.Outcome("a"));
        await page.PreviewCommand.ExecutionTask!;
        clock.Advance(ShiftStartWatch.Every);
        await Ran(page);

        Assert.AreEqual((2, Today, false), (step.Runs, watch.Current.Done, page.IsPreview));
        Assert.AreEqual("Shift start: running Daily.", said.Single().Text);
    }

    [TestMethod]
    public void Nothing_runs_before_it_starts_or_once_it_is_stopped()
    {
        FakeStep step = FakeStep.Passing("a");
        RunbookPageViewModel page = Page("daily", step);
        // Stopped part way through; the using stops it again, which does nothing, should a line throw first.
        using ShiftStartWatch watch = Watch(new ShiftStart(page.Id, Eight), page);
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
        RunbookPageViewModel page = Page("morning", new Changing("pim"));
        clock.Advance(TimeSpan.FromHours(1));
        using ShiftStartWatch watch = Watch(new ShiftStart(page.Id, Eight), page);

        watch.Start();
        watch.Start();

        Assert.HasCount(1, said);
        Assert.IsTrue(watch.Started);
    }

    [TestMethod]
    public void It_takes_no_nulls()
    {
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new ShiftStartWatch(null!, ShiftStart.Off, kept.Add, _ => null, said.Add));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new ShiftStartWatch(clock, null!, kept.Add, _ => null, said.Add));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new ShiftStartWatch(clock, ShiftStart.Off, null!, _ => null, said.Add));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new ShiftStartWatch(clock, ShiftStart.Off, kept.Add, null!, said.Add));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new ShiftStartWatch(clock, ShiftStart.Off, kept.Add, _ => null, null!));
    }

    private static async Task Ran(RunbookPageViewModel page)
    {
        if (page.RunCommand.ExecutionTask is { } running)
        {
            await running;
        }
    }

    private ShiftStartWatch Watch(ShiftStart shift, RunbookPageViewModel page) =>
        new(clock, shift, kept.Add, id => id == page.Id ? page : null, said.Add);

    private RunbookPageViewModel Page(string id, RunbookStep step) =>
        new(new Runbook(id, Words(char.ToUpperInvariant(id[0]) + id[1..]), Words("Checks."), [step]), new RunbookRunner(clock), clock, history);

    private static Phrase Words(string text) => new(new TextEntry("test.words", text), []);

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
