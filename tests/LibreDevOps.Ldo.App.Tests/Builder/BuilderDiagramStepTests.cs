using LibreDevOps.Ldo.App.Builder;
using LibreDevOps.Ldo.Core.Runbooks;

namespace LibreDevOps.Ldo.App.Tests.Builder;

[TestClass]
public sealed class BuilderDiagramStepTests
{
    [TestMethod]
    public void A_box_takes_its_place_says_its_step_and_draws_its_lines_as_still_to_come()
    {
        BuilderStepViewModel alerts = Step("alerts");
        alerts.Number = 2;

        BuilderDiagramStep box = new(alerts, new StepPlace("alerts", 1, 0, 3, ["sign-in"], ["gone"], IsRepeat: false));

        Assert.AreSame(alerts, box.Step);
        Assert.AreEqual(("alerts", 1, 0, 3, "sign-in"), (box.Id, box.Stage, box.Lane, box.LanesInStage, string.Join(',', box.DependsOn)));
        Assert.AreEqual(StepState.Waiting, box.State);
        Assert.AreEqual(alerts.HeaderName, box.ToString());
        Assert.StartsWith("2. Check alerts, ", box.ToString());
    }

    [TestMethod]
    public void A_line_of_steps_is_a_column_each()
    {
        IReadOnlyList<BuilderDiagramStep> drawn = Drawn(Step("pim"), Step("hunt"), Step("jira"));

        Assert.AreEqual("pim | hunt | jira", Shape(drawn));
        Assert.AreEqual("|pim|hunt", Lines(drawn));
    }

    [TestMethod]
    public void Checks_after_a_sign_in_are_one_column_beside_each_other_and_a_jira_step_waits_for_every_check()
    {
        IReadOnlyList<BuilderDiagramStep> drawn = Drawn(Step("sign-in"), Step("incidents"), Step("alerts"), Step("hunt"), Step("jira"));

        Assert.AreEqual("sign-in | incidents alerts hunt | jira", Shape(drawn));
        Assert.AreEqual("0/1 0/3 1/3 2/3 0/1", string.Join(' ', drawn.Select(box => $"{box.Lane}/{box.LanesInStage}")));
        Assert.AreEqual("|sign-in|sign-in|sign-in|incidents alerts hunt", Lines(drawn));
    }

    // Listed column by column, each from the top, as the keyboard moves through them.
    [TestMethod]
    public void A_step_listed_after_one_in_a_later_column_is_drawn_and_listed_with_its_own_column()
    {
        IReadOnlyList<BuilderDiagramStep> drawn = Drawn(Step("alerts"), Step("jira"), Step("devices"));

        Assert.AreEqual("alerts devices | jira", Shape(drawn));
        Assert.AreEqual("alerts devices jira", string.Join(' ', drawn.Select(box => box.Id)));
    }

    // A step waits for the step it runs only if, as the file has it.
    [TestMethod]
    public void A_step_that_runs_only_if_a_check_found_something_is_drawn_after_that_check()
    {
        BuilderStepViewModel[] steps = [Step("sign-in"), Step("alerts"), Step("approvals")];
        steps[2].Offer([.. steps.Take(2)]);
        steps[2].OnlyIfSteps.ChooseCommand.Execute(steps[2].OnlyIfSteps.Choices.Single(choice => choice.Value == "alerts"));

        IReadOnlyList<BuilderDiagramStep> drawn = Drawn(steps);

        Assert.AreEqual("sign-in | alerts | approvals", Shape(drawn));
        Assert.AreEqual("|sign-in|sign-in alerts", Lines(drawn));
    }

    [TestMethod]
    public void Steps_and_what_is_written_that_do_not_match_draw_nothing()
    {
        BuilderStepViewModel[] steps = [Step("sign-in"), Step("alerts")];

        Assert.IsEmpty(BuilderDiagramStep.Of(steps, [steps[0].ToSettings([], "steps[0]")]));
    }

    [TestMethod]
    public void Two_lists_draw_the_same_only_with_the_same_steps_in_the_same_places_waiting_for_the_same()
    {
        BuilderStepViewModel[] steps = [Step("sign-in"), Step("alerts"), Step("devices")];
        IReadOnlyList<BuilderDiagramStep> drawn = Drawn(steps);

        Assert.IsTrue(BuilderDiagramStep.Same(drawn, Drawn(steps)));
        Assert.IsFalse(BuilderDiagramStep.Same(drawn, Drawn(steps[0], steps[2], steps[1])), "Moved.");
        Assert.IsFalse(BuilderDiagramStep.Same(drawn, Drawn(steps[0], steps[1])), "Removed.");
        Assert.IsFalse(BuilderDiagramStep.Same(drawn, Drawn(Step("sign-in"), Step("alerts"), Step("devices"))), "Other steps.");

        BuilderDiagramStep[] one = [Box(steps[1], lane: 0, "sign-in")];
        Assert.IsTrue(BuilderDiagramStep.Same(one, [Box(steps[1], lane: 0, "sign-in")]));
        Assert.IsFalse(BuilderDiagramStep.Same(one, [Box(steps[1], lane: 1, "sign-in")]), "In another place.");
        Assert.IsFalse(BuilderDiagramStep.Same(one, [Box(steps[1], lane: 0, "pim")]), "Waiting for another step.");
    }

    [TestMethod]
    public void It_asks_for_its_step_and_place()
    {
        StepPlace place = new("a", 0, 0, 1, [], [], IsRepeat: false);

        Assert.ThrowsExactly<ArgumentNullException>(() => new BuilderDiagramStep(null!, place));
        Assert.ThrowsExactly<ArgumentNullException>(() => new BuilderDiagramStep(Step("alerts"), null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => BuilderDiagramStep.Of(null!, []));
        Assert.ThrowsExactly<ArgumentNullException>(() => BuilderDiagramStep.Of([], null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => BuilderDiagramStep.Same(null!, []));
        Assert.ThrowsExactly<ArgumentNullException>(() => BuilderDiagramStep.Same([], null!));
    }

    private static BuilderStepViewModel Step(string kind) => BuilderStepViewModel.New(StepBlock.Of(kind), kind);

    private static BuilderDiagramStep Box(BuilderStepViewModel step, int lane, string waits) => new(step, new StepPlace(step.Id, 1, lane, 2, [waits], [], IsRepeat: false));

    // Drawn from the steps as the builder writes them: what each waits for, in the order given.
    private static IReadOnlyList<BuilderDiagramStep> Drawn(params BuilderStepViewModel[] steps)
    {
        IReadOnlyList<IReadOnlyList<string>> after = StepOrder.After(steps);
        return BuilderDiagramStep.Of(steps, [.. steps.Select((step, index) => step.ToSettings(after[index], $"steps[{index}]"))]);
    }

    private static string Shape(IReadOnlyList<BuilderDiagramStep> drawn) =>
        string.Join(" | ", drawn.GroupBy(box => box.Stage).OrderBy(stage => stage.Key).Select(stage => string.Join(' ', stage.OrderBy(box => box.Lane).Select(box => box.Id))));

    private static string Lines(IReadOnlyList<BuilderDiagramStep> drawn) => string.Join('|', drawn.Select(box => string.Join(' ', box.DependsOn)));
}
