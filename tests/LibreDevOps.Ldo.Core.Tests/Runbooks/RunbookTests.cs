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

    private static string Shape(Runbook runbook) =>
        string.Join(" | ", runbook.Stages.Select(stage => string.Join(' ', stage.Select(step => step.Id))));
}
