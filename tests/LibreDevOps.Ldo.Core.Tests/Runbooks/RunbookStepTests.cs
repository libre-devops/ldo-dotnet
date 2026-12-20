using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.Testing.Runbooks;

namespace LibreDevOps.Ldo.Core.Tests.Runbooks;

[TestClass]
public sealed class RunbookStepTests
{
    [TestMethod]
    public async Task A_step_that_changes_nothing_previews_by_running_as_it_always_does()
    {
        FakeStep read = FakeStep.Passing("read");
        Dictionary<string, StepOutcome> earlier = new() { ["before"] = FakeStep.Outcome("before") };

        StepOutcome outcome = await read.PreviewAsync(earlier, CancellationToken.None);

        Assert.AreEqual((1, false), (read.Runs, outcome.Planned));
        Assert.AreSame(earlier, read.Given);
    }

    // A step that changes something and has no preview of its own is never run in a preview: it
    // says nothing was sent, as a warning, and the steps after it go on.
    [TestMethod]
    public async Task A_step_that_changes_something_with_no_preview_of_its_own_is_never_run_and_says_nothing_was_sent()
    {
        Unpreviewed step = new();

        StepOutcome outcome = await step.PreviewAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);
        StepOutcome recorded = await step.PreviewRecordAsync([new StepReport("check", StepState.Succeeded, FakeStep.Outcome("check"), null, TimeSpan.Zero)], CancellationToken.None);

        Assert.AreEqual((CoreTexts.StepNotPreviewed.Id, true, true), (outcome.Summary.Code, outcome.Planned, outcome.NeedsAttention));
        Assert.AreEqual(CoreTexts.StepNotPreviewed.Id, recorded.Summary.Code);
        Assert.AreEqual(0, step.Runs);
    }

    // A record that changes nothing records in a preview as it always does: unless it says
    // otherwise, with what the steps that succeeded gave.
    [TestMethod]
    public async Task A_record_that_changes_nothing_previews_as_it_records()
    {
        FakeStep record = FakeStep.Passing("record", "fixes", "broken");
        StepReport fixes = new("fixes", StepState.Succeeded, FakeStep.Outcome("fixes"), null, TimeSpan.Zero);
        StepReport broken = new("broken", StepState.Failed, null, new FormatException("bad"), TimeSpan.Zero);

        StepOutcome outcome = await record.PreviewRecordAsync([fixes, broken], CancellationToken.None);

        Assert.AreEqual((1, false), (record.Runs, outcome.Planned));
        Assert.AreEqual("fixes", string.Join(' ', record.Given!.Keys));
        Assert.AreSame(fixes.Outcome, record.Given["fixes"]);
        await Assert.ThrowsExactlyAsync<ArgumentNullException>(() => record.PreviewRecordAsync(null!, CancellationToken.None));
    }

    // A step that changes something, and has no preview: running it would fail the test.
    private sealed class Unpreviewed()
        : RunbookStep("write", StepKind.Record, FakeStep.Outcome("write").Summary, FakeStep.Outcome("write").Summary, ["check"])
    {
        public int Runs { get; private set; }

        public override bool Changes => true;

        public override bool Records => true;

        public override Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken)
        {
            Runs++;
            throw new AssertFailedException("A preview ran a step that changes something.");
        }
    }
}
