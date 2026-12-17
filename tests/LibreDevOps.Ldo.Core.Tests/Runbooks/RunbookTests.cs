using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Testing.Runbooks;

namespace LibreDevOps.Ldo.Core.Tests.Runbooks;

[TestClass]
public sealed class RunbookTests
{
    [TestMethod]
    public void Steps_that_need_nothing_of_each_other_share_a_stage()
    {
        Runbook runbook = FakeStep.Book(FakeStep.Passing("a"), FakeStep.Passing("b", "a"), FakeStep.Passing("c", "a"), FakeStep.Passing("d", "b", "c"));

        Assert.AreEqual("a | b c | d", Shape(runbook));
        Assert.AreEqual("book", runbook.Id);
        Assert.AreEqual("test.book.name", runbook.Name.Code);
        Assert.AreEqual("test.book.name", runbook.Purpose.Code);
        Assert.HasCount(4, runbook.Steps);
    }

    [TestMethod]
    public void A_step_comes_one_stage_after_the_latest_step_it_needs() =>
        Assert.AreEqual("a | b | c", Shape(FakeStep.Book(FakeStep.Passing("a"), FakeStep.Passing("b", "a"), FakeStep.Passing("c", "a", "b"))));

    [TestMethod]
    public void Steps_that_need_nothing_all_start_together() =>
        Assert.AreEqual("a b", Shape(FakeStep.Book(FakeStep.Passing("a"), FakeStep.Passing("b"))));

    [TestMethod]
    public void Two_steps_with_one_id_are_refused()
    {
        ArgumentException error = Assert.ThrowsExactly<ArgumentException>(() => FakeStep.Book(FakeStep.Passing("same"), FakeStep.Passing("same")));

        StringAssert.Contains(error.Message, "same", StringComparison.Ordinal);
    }

    [TestMethod]
    [DataRow("later")]
    [DataRow("nowhere")]
    public void A_step_that_needs_one_not_listed_before_it_is_refused(string needs)
    {
        ArgumentException error = Assert.ThrowsExactly<ArgumentException>(() => FakeStep.Book(FakeStep.Passing("first", needs), FakeStep.Passing("later")));

        StringAssert.Contains(error.Message, needs, StringComparison.Ordinal);
    }

    [TestMethod]
    public void A_runbook_asks_for_what_it_is_given_and_for_nothing_when_it_is_given_nothing()
    {
        RunInputs inputs = new([new RunInput("device", RunInputKind.Device)]);
        Runbook book = new("b", FakeStep.Outcome("b").Summary, FakeStep.Outcome("b").Summary, [FakeStep.Passing("a")], inputs: inputs);

        Assert.AreSame(inputs, book.Inputs);
        Assert.IsEmpty(FakeStep.Book(FakeStep.Passing("a")).Inputs.Asked);
    }

    [TestMethod]
    public void A_step_may_run_only_if_a_step_it_waits_for_and_the_condition_is_found_by_its_id()
    {
        Runbook book = new("b", FakeStep.Outcome("b").Summary, FakeStep.Outcome("b").Summary, [FakeStep.Passing("alerts"), FakeStep.Passing("deep", "alerts")], new Dictionary<string, StepCondition> { ["deep"] = new("alerts", StepTest.NeedsLook) });

        Assert.AreEqual(new StepCondition("alerts", StepTest.NeedsLook), book.OnlyIf("deep"));
        Assert.IsNull(book.OnlyIf("alerts"));
        Assert.IsNull(FakeStep.Book(FakeStep.Passing("a")).OnlyIf("a"));
    }

    [TestMethod]
    [DataRow("deep", "other", DisplayName = "a step it does not wait for")]
    [DataRow("missing", "alerts", DisplayName = "a step that is not in the runbook")]
    public void A_condition_on_a_step_it_does_not_wait_for_is_refused(string step, string asks)
    {
        ArgumentException error = Assert.ThrowsExactly<ArgumentException>(() => new Runbook(
            "b",
            FakeStep.Outcome("b").Summary,
            FakeStep.Outcome("b").Summary,
            [FakeStep.Passing("alerts"), FakeStep.Passing("other"), FakeStep.Passing("deep", "alerts")],
            new Dictionary<string, StepCondition> { [step] = new(asks, StepTest.FoundSome) }));

        Assert.AreEqual("onlyIf", error.ParamName);
    }

    private static string Shape(Runbook runbook) =>
        string.Join(" | ", runbook.Stages.Select(stage => string.Join(' ', stage.Select(step => step.Id))));

    [TestMethod]
    public void A_step_changes_nothing_unless_it_says_it_does() =>
        Assert.IsFalse(FakeStep.Passing("a").Changes);
}
