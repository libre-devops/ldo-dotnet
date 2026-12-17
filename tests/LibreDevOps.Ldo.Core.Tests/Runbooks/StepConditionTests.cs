using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Testing.Runbooks;

namespace LibreDevOps.Ldo.Core.Tests.Runbooks;

[TestClass]
public sealed class StepConditionTests
{
    // Rows, no rows, no table at all (a step that finds nothing to list), and whether to look.
    [TestMethod]
    [DataRow(StepTest.FoundSome, "True False False False False")]
    [DataRow(StepTest.FoundNone, "False True True True False")]
    [DataRow(StepTest.NeedsLook, "True False False True False")]
    [DataRow(StepTest.LooksFine, "False True True False False")]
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
        ];

        Assert.AreEqual(met, string.Join(' ', outcomes.Select(condition.MetBy)));
    }

    private static StepOutcome Outcome(StepTable? table, bool look) => new(FakeStep.Outcome("alerts").Summary, [], table, NeedsAttention: look);
}
