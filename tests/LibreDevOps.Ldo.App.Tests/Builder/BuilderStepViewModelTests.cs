using LibreDevOps.Ldo.App.Builder;
using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Tests.Runs;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.App.Tests.Builder;

[TestClass]
public sealed class BuilderStepViewModelTests
{
    // A chip is a radio button: pressed, the view sets it chosen, which chooses it in its row.
    // Pressing the one chosen, or anything clearing it, leaves the row with its choice.
    [TestMethod]
    public void A_chip_set_chosen_is_chosen_in_its_row_and_clearing_one_does_nothing()
    {
        ChoiceRow row = new([new BuilderChoice("a", "A"), new BuilderChoice("b", "B")], "a", "Letter");
        int changed = 0;
        row.Changed += (_, _) => changed++;
        List<string?> said = [];
        row.Choices[0].PropertyChanged += (_, e) => said.Add(e.PropertyName);

        row.Choices[1].IsChosen = true;

        Assert.AreEqual(("b", 1, false, true), (row.Value, changed, row.Choices[0].IsChosen, row.Choices[1].IsChosen));
        Assert.Contains(nameof(BuilderChoice.IsChosen), said);

        row.Choices[1].IsChosen = true;
        row.Choices[1].IsChosen = false;
        row.Choices[0].IsChosen = false;

        Assert.AreEqual(("b", 1, false, true), (row.Value, changed, row.Choices[0].IsChosen, row.Choices[1].IsChosen));
        Assert.AreEqual(("Letter: A", "B", "B"), (row.Choices[0].Spoken, row.Choices[1].Text, row.Choices[1].ToString()));

        // A chip in no row has nothing to tell, and a value written by hand gets its own chip, in words.
        BuilderChoice alone = new("x", "X") { IsChosen = true };
        ChoiceRow hours = new([new BuilderChoice("6", "6 hours")], "200", null, value => $"{value} hours");

        Assert.AreEqual((false, "X", "200 hours", "200 hours"), (alone.IsChosen, alone.Spoken, hours.Choices[1].Text, hours.Choices[1].Spoken));
    }

    // Only if the alerts found some, hunt deeper: chosen with chips, written to the file, waited for.
    [TestMethod]
    public void A_step_offers_the_steps_before_it_but_a_sign_in_and_runs_only_if_the_one_chosen()
    {
        SignInStepViewModel signIn = new("sign-in") { Number = 1 };
        AlertsStepViewModel alerts = new("alerts") { Number = 2 };
        PlainStepViewModel roles = new(StepBlock.Of("pim-read"), "roles") { Number = 3 };
        HuntStepViewModel deep = new("deep") { Name = "Deep", Number = 4 };
        int changed = 0;
        deep.Changed += (_, _) => changed++;
        Assert.IsFalse(deep.ShowsOnlyIf, "Nothing before it yet: nothing to ask about.");

        deep.Offer([signIn, alerts, roles]);

        Assert.IsTrue(deep.ShowsOnlyIf);
        Assert.AreEqual("Always|2. Check alerts|3. List PIM roles", string.Join('|', deep.OnlyIfSteps.Choices.Select(choice => choice.Text)));
        Assert.IsTrue(deep.OnlyIfSteps.Choices[0].IsChosen);
        Assert.AreEqual((null, string.Empty, false), (deep.Condition(), deep.OnlyIfSummary, deep.HasOnlyIf));

        deep.OnlyIfSteps.ChooseCommand.Execute(deep.OnlyIfSteps.Choices[1]);

        Assert.AreEqual((true, 1), (deep.HasOnlyIf, changed));
        Assert.AreEqual("Has results|No results|Warning|Passed", string.Join('|', deep.OnlyIfTests.Choices.Select(choice => choice.Text)));
        Assert.AreEqual(new StepCondition("alerts", StepTest.FoundSome), deep.Condition());
        Assert.AreEqual(("Runs only if step 2 (Check alerts) has results", "If step 2 has results"), (deep.OnlyIfSummary, deep.OnlyIfShort));
        deep.OnlyIfTests.ChooseCommand.Execute(deep.OnlyIfTests.Choices[1]);
        Assert.AreEqual((new StepCondition("alerts", StepTest.FoundNone), 2), (deep.Condition(), changed));

        // A step that lists no rows is asked only whether it needs a look.
        deep.OnlyIfSteps.ChooseCommand.Execute(deep.OnlyIfSteps.Choices[2]);
        Assert.AreEqual("Warning|Passed", string.Join('|', deep.OnlyIfTests.Choices.Select(choice => choice.Text)));
        Assert.AreEqual(new StepCondition("roles", StepTest.NeedsLook), deep.Condition());
        Assert.AreEqual(("Runs only if step 3 (List PIM roles) has a warning", "If step 3 has a warning"), (deep.OnlyIfSummary, deep.OnlyIfShort));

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
        Assert.AreEqual((null, false, string.Empty, string.Empty), (deep.Condition(), deep.HasOnlyIf, deep.OnlyIfSummary, deep.OnlyIfShort));
        Assert.IsNull(deep.ToSettings([], "runbooks.d.steps[3]").Basics.OnlyIf);
    }

    [TestMethod]
    public void A_sign_in_never_runs_only_if_and_a_step_with_nothing_before_it_but_a_sign_in_shows_no_row()
    {
        SignInStepViewModel signIn = new("sign-in") { Number = 1 };
        AlertsStepViewModel alerts = new("alerts") { Number = 2 };

        signIn.Offer([alerts]);
        alerts.Offer([signIn]);

        Assert.IsFalse(signIn.ShowsOnlyIf);
        Assert.IsFalse(alerts.ShowsOnlyIf);
        Assert.AreEqual((true, false, false), (alerts.FindsRows, signIn.FindsRows, new PlainStepViewModel(StepBlock.Of("jira-check"), "token").FindsRows));
        Assert.IsTrue(new IngestionStepViewModel("tables").FindsRows && new DefenderForCloudStepViewModel("posture").FindsRows);
    }

    // On a profile that signs in with the Azure CLI, a card says what the sign-in can't reach, with
    // what to do, and changes as the step does: a hunt in a workspace, or a PIM step for an Azure
    // role, can run. It is judged by the profile the runbook's Sign in step names.
    [TestMethod]
    public void A_card_says_what_the_runbooks_sign_in_cant_reach_and_changes_with_the_step_and_the_profile()
    {
        BuilderLists lists = new(profiles: BuilderReads.Profiles(DemoTenant.Profiles), openProfile: DemoTenant.CliProfile.Name);
        HuntStepViewModel hunt = new("xdr") { Name = "Hunt", Number = 1 };
        PimStepViewModel pim = new("pim") { Number = 2 };
        PlainStepViewModel requests = new(StepBlock.Of("approvals"), "requests") { Number = 3 };
        AlertsStepViewModel alerts = new("alerts") { Number = 4 };
        foreach (BuilderStepViewModel step in new BuilderStepViewModel[] { hunt, pim, requests, alerts })
        {
            step.Use(lists);
        }

        Assert.AreEqual((AppTexts.ReachCantHunt.Format(), CloudTexts.HuntingHintScope.Format(), true, true), (hunt.ReachNote, hunt.ReachWhy, hunt.HasReachNote, hunt.CantRun));
        Assert.AreEqual((AppTexts.ReachCant.Format(), CloudTexts.PimHintScopes.Format(), true), (pim.ReachNote, pim.ReachWhy, pim.CantRun));
        Assert.AreEqual((AppTexts.ReachApprovals.Format(), true, false), (requests.ReachNote, requests.HasReachNote, requests.CantRun));
        Assert.AreEqual((string.Empty, string.Empty, false, false), (alerts.ReachNote, alerts.ReachWhy, alerts.HasReachNote, alerts.CantRun));

        List<string?> said = [];
        hunt.PropertyChanged += (_, e) => said.Add(e.PropertyName);
        hunt.Workspace = DemoTenant.WorkspaceId;
        pim.Area.ChooseCommand.Execute(pim.Area.Choices[2]);

        Assert.AreEqual((string.Empty, false, false), (hunt.ReachNote, hunt.HasReachNote, hunt.CantRun));
        Assert.Contains(nameof(BuilderStepViewModel.CantRun), said);
        Assert.AreEqual((string.Empty, false), (pim.ReachNote, pim.CantRun));

        // Set to the profile with browser sign-in, or one the app doesn't have, nothing is known.
        requests.RunsOn(DemoTenant.Profile.Name);
        Assert.AreEqual((string.Empty, false), (requests.ReachNote, requests.HasReachNote));
        requests.RunsOn(DemoTenant.CliProfile.Name);
        Assert.AreEqual(AppTexts.ReachApprovals.Format(), requests.ReachNote);
        requests.RunsOn("contoso-elsewhere");
        Assert.AreEqual(string.Empty, requests.ReachNote);
        Assert.AreEqual(string.Empty, new IncidentsStepViewModel("queue").ReachNote, "A step given no lists knows nothing of the sign-in.");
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
        Assert.AreEqual(("Passed", 4), (steps[2].OnlyIfTests.Choices.Single(choice => choice.IsChosen).Text, steps[2].OnlyIfTests.Choices.Count));
        Assert.AreEqual(RunbookJson.Write([read]), RunbookJson.Write([new RunbookSettings("d", "D", null, [.. steps.Select((step, place) => step.ToSettings(read.Steps[place].Basics.After, read.Steps[place].Basics.Place))])]));
    }
}
