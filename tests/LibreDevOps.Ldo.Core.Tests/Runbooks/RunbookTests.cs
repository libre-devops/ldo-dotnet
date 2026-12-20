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
        Assert.AreEqual(("alerts", string.Empty), (string.Join(' ', book.Asked(book.Steps[1])), string.Join(' ', book.Asked(book.Steps[0]))));
    }

    // Several steps, named or not: one that names none asks about every step it waits for, in order.
    [TestMethod]
    public void A_condition_may_ask_about_several_steps_it_waits_for_or_about_every_one()
    {
        RunbookStep[] steps = [FakeStep.Passing("incidents"), FakeStep.Passing("alerts"), FakeStep.Passing("deep", "incidents", "alerts"), FakeStep.Passing("raise", "alerts", "incidents", "deep")];
        Runbook book = new("b", FakeStep.Outcome("b").Summary, FakeStep.Outcome("b").Summary, steps, new Dictionary<string, StepCondition>
        {
            ["deep"] = new(["alerts", "incidents"], StepTest.FoundSome),
            ["raise"] = new([], StepTest.NeedsLook),
        });

        Assert.AreEqual("alerts incidents", string.Join(' ', book.Asked(steps[2])));
        Assert.AreEqual("alerts incidents deep", string.Join(' ', book.Asked(steps[3])));
        Assert.AreEqual((false, true), (book.OnlyIf("deep")!.AsksWaits, book.OnlyIf("raise")!.AsksWaits));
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
        StringAssert.Contains(error.Message, step == "deep" ? asks : step, StringComparison.Ordinal);
    }

    // One of several it does not wait for; every step it waits for when it waits for none.
    [TestMethod]
    [DataRow("alerts other", DisplayName = "one of several it does not wait for")]
    [DataRow("", DisplayName = "every step it waits for, when it waits for none")]
    public void A_condition_on_several_steps_one_not_waited_for_or_on_the_waits_of_a_step_with_none_is_refused(string asks)
    {
        ArgumentException error = Assert.ThrowsExactly<ArgumentException>(() => new Runbook(
            "b",
            FakeStep.Outcome("b").Summary,
            FakeStep.Outcome("b").Summary,
            [FakeStep.Passing("alerts"), FakeStep.Passing("other"), FakeStep.Passing("deep", "alerts"), FakeStep.Passing("lone")],
            new Dictionary<string, StepCondition> { [asks.Length == 0 ? "lone" : "deep"] = new(asks.Split(' ', StringSplitOptions.RemoveEmptyEntries), StepTest.NeedsLook) }));

        Assert.AreEqual("onlyIf", error.ParamName);
    }

    private static string Shape(Runbook runbook) =>
        string.Join(" | ", runbook.Stages.Select(stage => string.Join(' ', stage.Select(step => step.Id))));

    [TestMethod]
    public void A_step_changes_nothing_unless_it_says_it_does() =>
        Assert.IsFalse(FakeStep.Passing("a").Changes);

    [TestMethod]
    public void A_step_records_nothing_unless_it_says_it_does() =>
        Assert.IsFalse(FakeStep.Passing("a").Records);

    // Unless a step says otherwise, a record is given what the steps that succeeded gave, as a run is.
    [TestMethod]
    public async Task A_step_told_what_became_of_its_waits_is_given_what_those_that_succeeded_gave()
    {
        FakeStep step = FakeStep.Passing("record", "a", "b", "c");
        StepReport[] waited =
        [
            new("a", StepState.Succeeded, FakeStep.Outcome("a"), null, TimeSpan.Zero),
            new("b", StepState.Failed, null, new InvalidOperationException("Boom"), TimeSpan.Zero),
            new("c", StepState.TurnedOff, null, null, TimeSpan.Zero),
        ];

        StepOutcome outcome = await step.RecordAsync(waited, CancellationToken.None);

        Assert.AreEqual(("test.step.done", "a"), (outcome.Summary.Code, string.Join(' ', step.Given!.Keys)));
        _ = await Assert.ThrowsExactlyAsync<ArgumentNullException>(() => step.RecordAsync(null!, CancellationToken.None));
    }
}
