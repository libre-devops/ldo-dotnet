using LibreDevOps.Ldo.App.Builder;
using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Tests.Runs;
using LibreDevOps.Ldo.Core.Runbooks;

namespace LibreDevOps.Ldo.App.Tests.Builder;

[TestClass]
public sealed class BuilderStepViewModelTests
{
    // Only if the alerts found some, hunt deeper: chosen with chips, written to the file, waited for.
    [TestMethod]
    public void A_step_offers_the_steps_before_it_but_a_sign_in_and_runs_only_if_the_one_chosen()
    {
        PlainStepViewModel signIn = new(StepBlock.Of("sign-in"), "sign-in") { Number = 1 };
        AlertsStepViewModel alerts = new("alerts") { Number = 2 };
        PlainStepViewModel roles = new(StepBlock.Of("pim-read"), "roles") { Number = 3 };
        HuntStepViewModel deep = new("deep") { Name = "Deep", Number = 4 };
        int changed = 0;
        deep.Changed += (_, _) => changed++;
        Assert.IsFalse(deep.ShowsOnlyIf, "Nothing before it yet: nothing to ask about.");

        deep.Offer([signIn, alerts, roles]);

        Assert.IsTrue(deep.ShowsOnlyIf);
        Assert.AreEqual("Always|2. Check alerts|3. Read your PIM roles", string.Join('|', deep.OnlyIfSteps.Choices.Select(choice => choice.Text)));
        Assert.IsTrue(deep.OnlyIfSteps.Choices[0].IsChosen);
        Assert.AreEqual((null, string.Empty, false), (deep.Condition(), deep.OnlyIfSummary, deep.HasOnlyIf));

        deep.OnlyIfSteps.ChooseCommand.Execute(deep.OnlyIfSteps.Choices[1]);

        Assert.AreEqual((true, 1), (deep.HasOnlyIf, changed));
        Assert.AreEqual("Found some|Found none|Needs a look|Looks fine", string.Join('|', deep.OnlyIfTests.Choices.Select(choice => choice.Text)));
        Assert.AreEqual(new StepCondition("alerts", StepTest.FoundSome), deep.Condition());
        Assert.AreEqual("Runs only if Check alerts found some", deep.OnlyIfSummary);
        deep.OnlyIfTests.ChooseCommand.Execute(deep.OnlyIfTests.Choices[1]);
        Assert.AreEqual((new StepCondition("alerts", StepTest.FoundNone), 2), (deep.Condition(), changed));

        // A step that lists no rows is asked only whether it needs a look.
        deep.OnlyIfSteps.ChooseCommand.Execute(deep.OnlyIfSteps.Choices[2]);
        Assert.AreEqual("Needs a look|Looks fine", string.Join('|', deep.OnlyIfTests.Choices.Select(choice => choice.Text)));
        Assert.AreEqual(new StepCondition("roles", StepTest.NeedsLook), deep.Condition());
        Assert.AreEqual("Runs only if Read your PIM roles needs a look", deep.OnlyIfSummary);

        // The file has it wait for the step it asks about, once.
        StepSettings settings = deep.ToSettings(["sign-in"], "runbooks.d.steps[3]");
        Assert.AreEqual(("sign-in roles", deep.Condition()), (string.Join(' ', settings.Basics.After), settings.Basics.OnlyIf));
        Assert.AreEqual("roles", string.Join(' ', deep.ToSettings(["roles"], "runbooks.d.steps[3]").Basics.After));

        // Offered the same steps, its chips stay the same chips, so one clicked keeps its focus.
        ChoiceRow chips = deep.OnlyIfSteps;
        deep.Offer([signIn, alerts, roles]);
        Assert.AreSame(chips, deep.OnlyIfSteps);
        alerts.Name = "Alerts on web01";
        deep.Offer([signIn, alerts, roles]);
        Assert.AreNotSame(chips, deep.OnlyIfSteps);
        Assert.AreEqual(("2. Alerts on web01", true), (deep.OnlyIfSteps.Choices[1].Text, deep.OnlyIfSteps.Choices[2].IsChosen));

        deep.OnlyIfSteps.ChooseCommand.Execute(deep.OnlyIfSteps.Choices[0]);
        Assert.AreEqual((null, false, string.Empty), (deep.Condition(), deep.HasOnlyIf, deep.OnlyIfSummary));
        Assert.IsNull(deep.ToSettings([], "runbooks.d.steps[3]").Basics.OnlyIf);
    }

    [TestMethod]
    public void A_sign_in_never_runs_only_if_and_a_step_with_nothing_before_it_but_a_sign_in_shows_no_row()
    {
        PlainStepViewModel signIn = new(StepBlock.Of("sign-in"), "sign-in") { Number = 1 };
        AlertsStepViewModel alerts = new("alerts") { Number = 2 };

        signIn.Offer([alerts]);
        alerts.Offer([signIn]);

        Assert.IsFalse(signIn.ShowsOnlyIf);
        Assert.IsFalse(alerts.ShowsOnlyIf);
        Assert.AreEqual((true, false, false), (alerts.FindsRows, signIn.FindsRows, new PlainStepViewModel(StepBlock.Of("jira-check"), "token").FindsRows));
        Assert.IsTrue(new IngestionStepViewModel("tables").FindsRows && new DefenderForCloudStepViewModel("posture").FindsRows);
    }

    // As a team's file has it: the chips choose what it says once the steps before it are known.
    [TestMethod]
    public void A_step_read_from_a_file_keeps_what_it_runs_only_if()
    {
        RunbookSettings read = RunbookSettings.AllFrom(RunbookSettingsTests.File("""
            {"d":{"name":"D","steps":[
              {"id":"alerts","kind":"alerts"},
              {"id":"deep","kind":"hunt","query":"T","only_if":{"step":"alerts","found":"none"}},
              {"id":"waiting","kind":"approvals","only_if":{"step":"deep","needs_look":false}},
              {"id":"token","kind":"jira-check","only_if":{"step":"waiting","needs_look":true}}]}}
            """)).Single();
        List<BuilderStepViewModel> steps = [.. read.Steps.Select(BuilderStepViewModel.From)];
        Assert.IsTrue(steps[1].ShowsOnlyIf, "Its condition shows before the steps before it are known.");

        for (int place = 0; place < steps.Count; place++)
        {
            steps[place].Number = place + 1;
            steps[place].Offer([.. steps.Take(place)]);
        }

        Assert.AreEqual("|alerts:FoundNone|deep:LooksFine|waiting:NeedsLook", string.Join('|', steps.Select(step => step.Condition() is { } condition ? $"{condition.StepId}:{condition.Test}" : string.Empty)));
        Assert.IsTrue(steps[1].OnlyIfSteps.Choices[1].IsChosen);
        Assert.AreEqual(("Looks fine", 4), (steps[2].OnlyIfTests.Choices.Single(choice => choice.IsChosen).Text, steps[2].OnlyIfTests.Choices.Count));
        Assert.AreEqual(RunbookJson.Write([read]), RunbookJson.Write([new RunbookSettings("d", "D", null, [.. steps.Select((step, place) => step.ToSettings(read.Steps[place].Basics.After, read.Steps[place].Basics.Place))])]));
    }
}
