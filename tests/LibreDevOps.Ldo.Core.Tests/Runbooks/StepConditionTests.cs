using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Testing.Runbooks;

namespace LibreDevOps.Ldo.Core.Tests.Runbooks;

[TestClass]
public sealed class StepConditionTests
{
    // Rows, no rows, no table at all (a step that finds nothing to list), and whether to look; then
    // a read that was incomplete, with no rows and with some.
    [TestMethod]
    [DataRow(StepTest.FoundSome, "True False False False False False True")]
    [DataRow(StepTest.FoundNone, "False True True True False False False")]
    [DataRow(StepTest.NeedsLook, "True False False True False True True")]
    [DataRow(StepTest.LooksFine, "False True True False False False False")]
    public void Each_test_reads_what_the_step_came_back_with_and_a_step_that_did_not_run_never_meets_it(StepTest test, string met)
    {
        StepCondition condition = new("alerts", test);
        StepOutcome?[] outcomes =
        [
            Outcome(new StepTable(["Id"], [["1"]]), look: true),
            Outcome(new StepTable(["Id"], []), look: false),
            Outcome(null, look: false),
            Outcome(null, look: true),
            null,
            Outcome(new StepTable(["Id"], []), look: false) with { Incomplete = true },
            Outcome(new StepTable(["Id"], [["1"]]), look: false) with { Incomplete = true },
        ];

        Assert.AreEqual(met, string.Join(' ', outcomes.Select(condition.MetBy)));
    }

    // An area that could not be read may hold what the step looks for: it never found none.
    [TestMethod]
    public void A_read_that_was_incomplete_or_saw_nothing_to_read_never_found_none()
    {
        StepCondition none = new("approvals", StepTest.FoundNone);

        Assert.IsFalse(none.MetBy(Outcome(new StepTable(["Id"], []), look: false) with { Incomplete = true }));
        Assert.IsFalse(none.MetBy(Outcome(null, look: false) with { Incomplete = true }));
        Assert.IsTrue(none.MetBy(Outcome(new StepTable(["Id"], []), look: false)));
    }

    private static StepOutcome Outcome(StepTable? table, bool look) => new(FakeStep.Outcome("alerts").Summary, [], table, NeedsAttention: look);
}
