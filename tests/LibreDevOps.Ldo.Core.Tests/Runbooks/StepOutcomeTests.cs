using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Testing.Runbooks;

namespace LibreDevOps.Ldo.Core.Tests.Runbooks;

[TestClass]
public sealed class StepOutcomeTests
{
    // What could not be read may hold what the step looks for, so someone should look, however the step set it.
    [TestMethod]
    public void An_incomplete_read_always_needs_attention()
    {
        StepOutcome clean = FakeStep.Outcome("approvals");

        Assert.AreEqual((false, false), (clean.Incomplete, clean.NeedsAttention));
        Assert.IsTrue((clean with { Incomplete = true }).NeedsAttention);
        Assert.IsTrue(new StepOutcome(clean.Summary, [], null, NeedsAttention: false, Incomplete: true).NeedsAttention);
        Assert.IsTrue((clean with { NeedsAttention = true }).NeedsAttention);
    }

    [TestMethod]
    public void Two_outcomes_alike_are_equal_and_one_incomplete_is_not()
    {
        StepOutcome clean = FakeStep.Outcome("approvals");

        Assert.AreEqual(clean, clean with { });
        Assert.AreNotEqual(clean, clean with { Incomplete = true });
    }
}
