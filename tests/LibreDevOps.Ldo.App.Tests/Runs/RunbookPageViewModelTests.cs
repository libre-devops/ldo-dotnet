using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.Testing.Runbooks;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.App.Tests.Runs;

[TestClass]
public sealed class RunbookPageViewModelTests
{
    [TestMethod]
    public void It_lays_the_steps_out_in_columns_and_opens_on_the_first()
    {
        RunbookPageViewModel page = Page(FakeStep.Passing("a"), FakeStep.Passing("b", "a"), FakeStep.Passing("c", "a"), FakeStep.Passing("d", "b", "c"));

        Assert.AreEqual("runs", page.Id);
        Assert.AreEqual(AppTexts.RunsName.Format(), page.Name);
        Assert.AreEqual("A runbook for tests", page.Title);
        Assert.AreEqual("A runbook for tests", page.Intro);
        Assert.AreEqual(AppTexts.RunsPrompt.Format(new TextValue("id", "book")), page.PromptText);
        Assert.AreEqual(AppTexts.RunsRun.Format(new TextValue("name", "A runbook for tests")), page.RunText);
        Assert.AreEqual("a:0:0/1 b:1:0/2 c:1:1/2 d:2:0/1", string.Join(' ', page.Steps.Select(step => $"{step.Id}:{step.Stage}:{step.Lane}/{step.LanesInStage}")));
        Assert.AreSame(page.Steps[0], page.SelectedStep);
        Assert.AreEqual(AppTexts.RunsSummaryIdle.Format(), page.SummaryText);
        Assert.IsTrue(page.RunCommand.CanExecute(null));
        Assert.IsFalse(page.RunAgainCommand.CanExecute(null));
    }

    [TestMethod]
    public async Task A_run_that_goes_well_marks_every_step_done_and_says_how_long_it_took()
    {
        RunbookPageViewModel page = Page(FakeStep.Passing("a"), FakeStep.Passing("b", "a"));

        await page.RunCommand.ExecuteAsync(null);

        Assert.IsTrue(page.Steps.All(step => step.State == StepState.Succeeded));
        Assert.AreEqual(AppTexts.RunsSummaryDone.Format(new TextValue("count", 2), new TextValue("seconds", 0.0)), page.SummaryText);
        Assert.IsFalse(page.IsRunning);
        Assert.IsFalse(page.RunAgainCommand.CanExecute(null));

        // Running and done, for each of two steps.
        Assert.AreEqual(4, page.Progress);
    }

    [TestMethod]
    public async Task While_a_run_is_under_way_it_says_how_far_it_has_got_and_cannot_be_started_again()
    {
        FakeTimeProvider clock = new();
        FakeStep slow = new("slow", ["quick"], async (_, stop) =>
        {
            await Task.Delay(TimeSpan.FromSeconds(2), clock, stop);
            return FakeStep.Outcome("slow");
        });
        RunbookPageViewModel page = new(FakeStep.Book(FakeStep.Passing("quick"), slow), new RunbookRunner(clock), clock);

        Task run = page.RunCommand.ExecuteAsync(null);

        Assert.IsTrue(page.IsRunning);
        Assert.IsFalse(page.RunCommand.CanExecute(null));
        Assert.IsFalse(page.RunAgainCommand.CanExecute(null));
        Assert.AreEqual(AppTexts.RunsSummaryRunning.Format(new TextValue("done", 1), new TextValue("count", 2)), page.SummaryText);
        Assert.AreEqual(StepState.Running, page.Steps[1].State);

        clock.Advance(TimeSpan.FromSeconds(2));
        await run;

        Assert.AreEqual(AppTexts.RunsSummaryDone.Format(new TextValue("count", 2), new TextValue("seconds", 2.0)), page.SummaryText);
        Assert.IsTrue(page.RunCommand.CanExecute(null));
    }

    [TestMethod]
    public async Task When_a_step_fails_the_rest_stands_and_the_failed_step_is_opened()
    {
        RunbookPageViewModel page = Page(FakeStep.Passing("a"), FakeStep.Failing("broken", new TimeoutException(), "a"), FakeStep.Passing("after", "broken"), FakeStep.Passing("apart", "a"));

        await page.RunCommand.ExecuteAsync(null);

        Assert.AreEqual("Succeeded Failed Succeeded Skipped", string.Join(' ', page.Steps.Select(step => step.State)));
        Assert.AreEqual("broken", page.SelectedStep.Id);
        Assert.AreEqual(AppTexts.RunsSummaryStopped.Format(new TextValue("done", 2), new TextValue("count", 4)), page.SummaryText);
        Assert.IsTrue(page.RunAgainCommand.CanExecute(null));
    }

    [TestMethod]
    public async Task Running_again_does_only_what_did_not_finish_and_adds_to_the_time()
    {
        FakeTimeProvider clock = new();
        int tries = 0;
        FakeStep fine = new("fine", [], async (_, stop) =>
        {
            await Task.Delay(TimeSpan.FromSeconds(1), clock, stop);
            return FakeStep.Outcome("fine");
        });
        FakeStep flaky = new("flaky", ["fine"], async (_, stop) =>
        {
            await Task.Delay(TimeSpan.FromSeconds(2), clock, stop);
            return ++tries == 1 ? throw new TimeoutException() : FakeStep.Outcome("flaky");
        });
        RunbookPageViewModel page = new(FakeStep.Book(fine, flaky), new RunbookRunner(clock), clock);

        Task first = page.RunCommand.ExecuteAsync(null);
        clock.Advance(TimeSpan.FromSeconds(1));
        clock.Advance(TimeSpan.FromSeconds(2));
        await first;
        Task second = page.RunAgainCommand.ExecuteAsync(null);

        // What succeeded keeps its result while the rest runs again.
        Assert.AreEqual("Succeeded Running", string.Join(' ', page.Steps.Select(step => step.State)));
        clock.Advance(TimeSpan.FromSeconds(2));
        await second;

        Assert.AreEqual(1, fine.Runs);
        Assert.AreEqual(2, flaky.Runs);
        Assert.IsTrue(page.Steps.All(step => step.State == StepState.Succeeded));
        Assert.AreEqual(AppTexts.RunsSummaryDone.Format(new TextValue("count", 2), new TextValue("seconds", 5.0)), page.SummaryText);
        Assert.IsFalse(page.RunAgainCommand.CanExecute(null));
    }

    [TestMethod]
    public async Task A_fresh_run_starts_every_step_again()
    {
        FakeStep a = FakeStep.Passing("a");
        RunbookPageViewModel page = Page(a);

        await page.RunCommand.ExecuteAsync(null);
        await page.RunCommand.ExecuteAsync(null);

        Assert.AreEqual(2, a.Runs);
    }

    [TestMethod]
    public async Task Changes_that_happen_on_another_thread_are_brought_back_to_the_pages_own()
    {
        RunbookPageViewModel page = Page(FakeStep.Passing("a"));
        CountingContext home = new();
        SynchronizationContext? before = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(home);
        try
        {
            await page.RunCommand.ExecuteAsync(null);
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(before);
        }

        // Running and done were both posted, not applied where they happened.
        Assert.IsGreaterThanOrEqualTo(2, home.Posts);
        Assert.AreEqual(StepState.Succeeded, page.Steps[0].State);
    }

    private static RunbookPageViewModel Page(params RunbookStep[] steps)
    {
        FakeTimeProvider clock = new();
        return new RunbookPageViewModel(FakeStep.Book(steps), new RunbookRunner(clock), clock);
    }

    // Stands in for a UI thread's context: counts what is posted to it, and runs it at once.
    private sealed class CountingContext : SynchronizationContext
    {
        public int Posts { get; private set; }

        public override void Post(SendOrPostCallback d, object? state)
        {
            Posts++;
            d(state);
        }
    }
}
