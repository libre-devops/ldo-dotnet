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

    // Over several steps: any of those that ran found some or needs a look; none found any, or none
    // needs a look, only when every one counted gave an answer. Each line is two steps (the last none):
    // rows and clean, clean twice, then clean beside one that failed, was cancelled, was skipped, read
    // in part, was turned off, was not needed; then two left out, rows beside a failure, and nothing.
    [TestMethod]
    [DataRow(StepTest.FoundSome, "True False False False False False False False False True False")]
    [DataRow(StepTest.FoundNone, "False True False False False False True True False False False")]
    [DataRow(StepTest.NeedsLook, "True False False False False True False False False True False")]
    [DataRow(StepTest.LooksFine, "False True False False False False True True False False False")]
    public void Over_several_steps_any_that_ran_meets_found_some_and_a_warning_and_every_one_counted_must_answer_none_and_passed(StepTest test, string met)
    {
        StepCondition condition = new(["incidents", "alerts"], test);
        StepReport rows = Ran("incidents", Outcome(new StepTable(["Id"], [["1"]]), look: true));
        StepReport clean = Ran("incidents", Outcome(new StepTable(["Id"], []), look: false));
        StepReport[][] cases =
        [
            [rows, Ran("alerts", Outcome(new StepTable(["Id"], []), look: false))],
            [clean, Ran("alerts", Outcome(null, look: false))],
            [clean, Ended("alerts", StepState.Failed)],
            [clean, Ended("alerts", StepState.Stopped)],
            [clean, Ended("alerts", StepState.Skipped)],
            [clean, Ran("alerts", Outcome(new StepTable(["Id"], []), look: false) with { Incomplete = true })],
            [clean, Ended("alerts", StepState.TurnedOff)],
            [clean, Ended("alerts", StepState.NotNeeded)],
            [Ended("incidents", StepState.TurnedOff), Ended("alerts", StepState.NotNeeded)],
            [rows, Ended("alerts", StepState.Failed)],
            [],
        ];

        Assert.AreEqual(met, string.Join(' ', cases.Select(condition.MetBy)));
    }

    // One step asked about through what became of it reads as what it gave; one turned off or not
    // needed, as one that did not run.
    [TestMethod]
    [DataRow(StepTest.FoundSome)]
    [DataRow(StepTest.FoundNone)]
    [DataRow(StepTest.NeedsLook)]
    [DataRow(StepTest.LooksFine)]
    public void Of_one_step_what_became_of_it_meets_a_test_as_what_it_gave_does(StepTest test)
    {
        StepCondition condition = new("alerts", test);
        StepOutcome[] outcomes =
        [
            Outcome(new StepTable(["Id"], [["1"]]), look: true),
            Outcome(new StepTable(["Id"], []), look: false),
            Outcome(null, look: true),
            Outcome(new StepTable(["Id"], []), look: false) with { Incomplete = true },
        ];

        foreach (StepOutcome outcome in outcomes)
        {
            Assert.AreEqual(condition.MetBy(outcome), condition.MetBy([Ran("alerts", outcome)]));
        }

        Assert.IsFalse(condition.MetBy([Ended("alerts", StepState.TurnedOff)]));
        Assert.IsFalse(condition.MetBy([Ended("alerts", StepState.NotNeeded)]));
    }

    // Two conditions are the same when they ask the same of the same steps in the same order; one
    // that names none asks about what its step waits for.
    [TestMethod]
    public void A_condition_is_known_by_its_steps_in_order_and_its_test()
    {
        StepCondition both = new(["incidents", "alerts"], StepTest.NeedsLook);

        Assert.AreEqual(both, new StepCondition(["incidents", "alerts"], StepTest.NeedsLook));
        Assert.AreEqual(both.GetHashCode(), new StepCondition(["incidents", "alerts"], StepTest.NeedsLook).GetHashCode());
        Assert.AreNotEqual(both, new StepCondition(["alerts", "incidents"], StepTest.NeedsLook));
        Assert.AreNotEqual(both, new StepCondition(["incidents", "alerts"], StepTest.FoundSome));
        Assert.AreEqual(new StepCondition("alerts", StepTest.FoundSome), new StepCondition(["alerts"], StepTest.FoundSome));
        StepCondition?[] nothing = [null];
        Assert.IsFalse(both.Equals(nothing[0]));
        Assert.AreEqual(("incidents alerts", false), (string.Join(' ', both.Asks(["sign-in"])), both.AsksWaits));
        StepCondition waits = new([], StepTest.NeedsLook);
        Assert.AreEqual(("sign-in alerts", true), (string.Join(' ', waits.Asks(["sign-in", "alerts"])), waits.AsksWaits));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new StepCondition((IReadOnlyList<string>)null!, StepTest.NeedsLook));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => both.MetBy((IEnumerable<StepReport>)null!));
    }

    private static StepOutcome Outcome(StepTable? table, bool look) => new(FakeStep.Outcome("alerts").Summary, [], table, NeedsAttention: look);

    private static StepReport Ran(string id, StepOutcome outcome) => new(id, StepState.Succeeded, outcome, null, TimeSpan.Zero);

    private static StepReport Ended(string id, StepState state) => new(id, state, null, state == StepState.Failed ? new InvalidOperationException("Boom") : null, TimeSpan.Zero);
}
