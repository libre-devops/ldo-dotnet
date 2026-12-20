using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Testing.Runbooks;

namespace LibreDevOps.Ldo.Core.Tests.Runbooks;

[TestClass]
public sealed class StepReportTests
{
    // What a run again keeps: a step that succeeded, or one that said itself it was not needed, as a
    // manual check skipped; never one whose condition was not met, which says nothing of its own.
    [TestMethod]
    [DataRow(StepState.Succeeded, true, true)]
    [DataRow(StepState.NotNeeded, true, true)]
    [DataRow(StepState.NotNeeded, false, false)]
    [DataRow(StepState.Failed, false, false)]
    [DataRow(StepState.Stopped, false, false)]
    [DataRow(StepState.Skipped, false, false)]
    [DataRow(StepState.TurnedOff, false, false)]
    [DataRow(StepState.Waiting, false, false)]
    public void A_step_that_succeeded_or_said_itself_it_was_not_needed_is_settled(StepState state, bool outcome, bool settled) =>
        Assert.AreEqual(settled, new StepReport("mailbox", state, outcome ? FakeStep.Outcome("mailbox") : null, null, TimeSpan.Zero).IsSettled);
}
