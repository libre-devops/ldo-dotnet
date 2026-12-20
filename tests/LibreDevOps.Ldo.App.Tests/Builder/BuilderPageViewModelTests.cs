using LibreDevOps.Ldo.App.Builder;
using LibreDevOps.Ldo.App.Hunt;
using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Tests.Runs;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Settings;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.Testing.Runbooks;

namespace LibreDevOps.Ldo.App.Tests.Builder;

[TestClass]
public sealed class BuilderPageViewModelTests
{
    private readonly OwnRunbooksInMemory own = new();
    private readonly Shelf shelf = new();
    private readonly List<string> copied = [];
    private readonly List<ToastEventArgs> toasts = [];
    private bool clipboardBusy;

    private static IReadOnlyList<RunbookSettings> Team => RunbookSettings.AllFrom(RunbookSettingsTests.File(RunbookSettingsTests.DailyChecks));

    // A team's runbook written by hand: each check waits for the one before it, and the record for the last alone.
    private const string Chained = /*lang=json,strict*/ """
        {
          "chained": {
            "name": "Chained checks",
            "steps": [
              { "id": "sign-in", "kind": "sign-in" },
              { "id": "alerts", "kind": "alerts", "after": ["sign-in"] },
              { "id": "incidents", "kind": "incidents", "after": ["alerts"] },
              { "id": "record", "kind": "jira", "after": ["incidents"], "issue": "OPS-123" }
            ]
          }
        }
        """;

    [TestMethod]
    public void A_daily_mde_check_is_built_from_blocks_and_saved_to_the_rail()
    {
        BuilderPageViewModel page = Page();
        Assert.AreEqual(("Name is required.", false, ""), (page.ProblemText, page.SaveCommand.CanExecute(null), page.StateText));

        page.DraftName = "Morning MDE check";
        Assert.AreEqual("Add at least one step.", page.ProblemText);
        page.AddCommand.Execute(Block("pim"));
        PimStepViewModel pim = (PimStepViewModel)page.Selected!;
        Assert.AreEqual(("Step 1: Role is required.", "No role set"), (page.ProblemText, pim.Summary));
        pim.Role = "Security Reader";
        page.AddCommand.Execute(Block("incidents"));
        page.Drop(Block("sign-in"), 2);

        // A step chosen takes the next one after it; with none chosen it goes at the end.
        page.ChooseCommand.Execute(page.Steps[0]);
        page.AddCommand.Execute(Block("hunt"));
        HuntStepViewModel hunt = (HuntStepViewModel)page.Selected!;
        Assert.AreEqual("Step 4: Name is required.", page.ProblemText);
        hunt.Name = "Defender switched off";
        hunt.Query = "DeviceTvmSecureConfigurationAssessment\n| where IsCompliant == 0";
        hunt.Expect.ChooseCommand.Execute(hunt.Expect.Choices[1]);
        page.AddCommand.Execute(Block("jira"));
        ((JiraRecordStepViewModel)page.Selected!).Issue = "ops-7";

        Assert.AreEqual(("", "Unsaved changes", true), (page.ProblemText, page.StateText, page.SaveCommand.CanExecute(null)));
        Assert.AreEqual("sign-in pim incidents hunt jira", string.Join(' ', page.Steps.Select(step => step.Id)));
        Assert.AreEqual("1 2 3 4 5", string.Join(' ', page.Steps.Select(step => step.Number)));
        Assert.AreEqual("Activates Security Reader in Entra roles", pim.Summary);
        Assert.AreEqual("Open incidents, high · last 24 hours · expects no results", page.Steps[2].Summary);
        Assert.AreEqual("DeviceTvmSecureConfigurationAssessment · last 24 hours · expects no results", hunt.Summary);
        Assert.Contains("\"morning-mde-check\": {", page.CodeText);
        Assert.Contains("\"after\": [\n            \"incidents\",\n            \"hunt\"\n          ],\n          \"issue\": \"OPS-7\"", page.CodeText.ReplaceLineEndings("\n"));

        page.SaveCommand.Execute(null);

        RunbookSettings saved = own.Read().Runbooks.Single();
        Assert.AreEqual(("morning-mde-check", 5), (saved.Id, saved.Steps.Count));
        Assert.AreSame(saved.Name, shelf.Put.Single().Name);
        Assert.AreEqual(("Saved", false, true), (page.StateText, page.IsDirty, page.IsSaved));
        Assert.AreEqual("Morning MDE check", page.Mine.Single().Name);
        Assert.IsTrue(page.Mine.Single().IsOpen);
        Assert.AreEqual(("Saved Morning MDE check to My runbooks.", "runs/morning-mde-check"), (toasts.Single().Text, toasts.Single().Opens));
        Assert.AreEqual(RunbookJson.Write([saved]), page.CodeText);
        SpokenLines.AssertEachSaysWhatItIs(page);
    }

    // A device asked for at Run: its kind chosen with a chip, its name following the kind until it
    // is typed over, saved in the file, and declared before each hunt's query when it is checked.
    [TestMethod]
    public void A_runbook_asks_for_a_device_at_run_saved_so_and_its_hunts_are_checked_with_it()
    {
        KqlChecks checks = new() { UsesMicrosoft = true };
        BuilderPageViewModel page = new(own, Team, shelf, Copy, checks: checks) { DraftName = "Look" };
        page.AddCommand.Execute(Block("hunt"));
        HuntStepViewModel hunt = (HuntStepViewModel)page.Selected!;
        hunt.Name = "Ran";
        hunt.Query = "DeviceProcessEvents\n| where DeviceName =~ device";
        Assert.AreEqual("kql.kusto", hunt.Findings.Single().Code, "No device yet.");
        Assert.AreEqual(("device", true, false), (page.InputName, page.AddInputCommand.CanExecute(null), page.HasInputs));
        Assert.AreEqual((false, true), (page.IsAsking, page.CanOpenAsk), "The form takes room above the steps: it opens when wanted.");
        page.OpenAskCommand.Execute(null);
        Assert.AreEqual((true, false), (page.IsAsking, page.CanOpenAsk));

        page.AddInputCommand.Execute(null);
        Assert.IsFalse(page.IsAsking, "Added, it closes.");
        page.OpenAskCommand.Execute(null);
        page.CloseAskCommand.Execute(null);
        Assert.IsFalse(page.IsAsking);

        Assert.IsEmpty(hunt.Findings);
        Assert.AreEqual(("device: Device", string.Empty, string.Empty), (page.Inputs.Single().Text, page.InputName, page.ProblemText));
        Assert.IsFalse(page.AddInputCommand.CanExecute(null), "device is taken.");
        Assert.Contains("\"inputs\": [\n        {\n          \"as\": \"device\",\n          \"kind\": \"device\"\n        }\n      ],", page.CodeText.ReplaceLineEndings("\n"));

        page.InputKinds.ChooseCommand.Execute(page.InputKinds.Choices.Single(choice => choice.Value == "ip"));
        Assert.AreEqual("ip", page.InputName);
        page.InputOptional = true;
        page.AddInputCommand.Execute(null);
        page.InputKinds.ChooseCommand.Execute(page.InputKinds.Choices.Single(choice => choice.Value == "hash"));
        page.InputName = "seen";
        page.InputKinds.ChooseCommand.Execute(page.InputKinds.Choices.Single(choice => choice.Value == "text"));
        Assert.AreEqual(("seen", false), (page.InputName, page.InputOptional), "A name typed over stays.");
        page.InputName = "where";
        Assert.IsFalse(page.AddInputCommand.CanExecute(null), "Not a name KQL takes.");

        page.SaveCommand.Execute(null);
        Assert.AreEqual("device:Device ip:Ip?", string.Join(' ', own.Read().Runbooks.Single().Inputs!.Select(input => $"{input.Name}:{input.Kind}{(input.Optional ? "?" : string.Empty)}")));

        page.InputName = string.Empty;
        page.InputKinds.ChooseCommand.Execute(page.InputKinds.Choices.Single(choice => choice.Value == "device"));
        Assert.AreEqual(string.Empty, page.InputName, "device is taken.");
        page.RemoveInputCommand.Execute(page.Inputs[0]);
        page.RemoveInputCommand.Execute(null);
        Assert.AreEqual(("ip: IP address, optional", true, "device"), (page.Inputs.Single().Text, page.IsDirty, page.InputName));
        Assert.AreEqual("kql.kusto", hunt.Findings.Single().Code, "device is no longer declared.");

        page.NewCommand.Execute(null);
        page.DiscardCommand.Execute(null);
        Assert.IsEmpty(page.Inputs);
        page.OpenCommand.Execute(page.Mine.Single());
        Assert.AreEqual(("device ip", string.Empty), (string.Join(' ', page.Inputs.Select(input => input.Input.Name)), page.InputName));
        Assert.IsEmpty(((HuntStepViewModel)page.Steps[0]).Findings);
    }

    // A list a hunt is given and what the runbook asks for both go before the query, so neither
    // takes a name the other has.
    [TestMethod]
    public void A_hunt_list_and_what_the_runbook_asks_for_never_share_a_name()
    {
        BuilderPageViewModel page = Page();
        page.DraftName = "Clash";
        page.AddCommand.Execute(Block("alerts"));
        page.AddCommand.Execute(Block("hunt"));
        HuntStepViewModel hunt = (HuntStepViewModel)page.Selected!;
        hunt.UseName = "x";
        hunt.AddUseCommand.Execute(null);

        page.InputName = "x";
        Assert.IsFalse(page.AddInputCommand.CanExecute(null));
        page.InputName = "y";
        page.AddInputCommand.Execute(null);
        hunt.UseColumns!.ChooseCommand.Execute(hunt.UseColumns.Choices.Single(choice => choice.Value == "Id"));
        hunt.UseName = "y";

        Assert.AreEqual(("y", false, "y is already used in this runbook."), (hunt.Asked.Single(), hunt.AddUseCommand.CanExecute(null), hunt.UseProblem));
        hunt.UseName = "z";
        Assert.IsTrue(hunt.AddUseCommand.CanExecute(null));
    }

    // A Jira step's text may name what the runbook asks for, and its summary is the runbook's name when none is written.
    [TestMethod]
    public void A_jira_step_knows_the_runbook_s_name_and_what_it_asks_for()
    {
        BuilderPageViewModel page = Page();
        page.DraftName = "Look into a device";
        page.AddCommand.Execute(Block("hunt"));
        page.AddCommand.Execute(Block("jira-issue"));
        JiraIssueStepViewModel raise = (JiraIssueStepViewModel)page.Selected!;
        page.AddCommand.Execute(Block("jira"));
        JiraRecordStepViewModel record = (JiraRecordStepViewModel)page.Selected!;

        page.InputName = "device";
        page.AddInputCommand.Execute(null);

        Assert.AreEqual(("Look into a device", "Placeholders: {device}, {date}, {runbook}"), (raise.SummaryHint, raise.PlaceholdersText));
        Assert.AreEqual(("Placeholders: {device}, {date}, {runbook}", true), (record.PlaceholdersText, record.HasPlaceholders));

        page.DraftName = "Device check";
        page.RemoveInputCommand.Execute(page.Inputs[0]);

        Assert.AreEqual(("Device check", false, false), (raise.SummaryHint, raise.HasPlaceholders, record.HasPlaceholders));
    }

    // A note is offered with the other kinds: a Jira step may name it, a hunt is never given it, and
    // a hunt that names it can't be saved.
    [TestMethod]
    public void A_note_is_offered_given_to_the_jira_steps_and_never_to_a_hunt()
    {
        BuilderPageViewModel page = Page();
        page.DraftName = "Handover";
        page.AddCommand.Execute(Block("hunt"));
        HuntStepViewModel hunt = (HuntStepViewModel)page.Selected!;
        hunt.Name = "Isolated";
        hunt.Query = "DeviceInfo | where DeviceName == device";
        page.AddCommand.Execute(Block("jira"));
        JiraRecordStepViewModel record = (JiraRecordStepViewModel)page.Selected!;
        record.Issue = "OPS-123";
        record.Comment = "Handover:\n{handover}";
        page.InputName = "device";
        page.AddInputCommand.Execute(null);

        page.InputKinds.ChooseCommand.Execute(page.InputKinds.Choices.Single(choice => choice.Value == "note"));
        Assert.AreEqual(("note", "Note"), (page.InputName, page.InputKinds.Choices.Single(choice => choice.Value == "note").Text));
        page.InputName = "handover";
        page.AddInputCommand.Execute(null);

        Assert.AreEqual(("handover: Note", "device"), (page.Inputs[1].Text, string.Join(' ', hunt.Asked)));
        Assert.AreEqual(("Placeholders: {device}, {handover}, {date}, {runbook}", string.Empty), (record.PlaceholdersText, page.ProblemText));
        StringAssert.Contains(page.CodeText.ReplaceLineEndings("\n"), "\"as\": \"handover\",\n          \"kind\": \"note\"", StringComparison.Ordinal);

        hunt.Query = "DeviceInfo | where DeviceName == handover";
        StringAssert.Contains(page.ProblemText, "query must be a query that doesn't use handover: a note input goes only in a Jira comment", StringComparison.Ordinal);
    }

    // Only if the alerts found some, hunt deeper: saved as only_if, and moved above the alerts it
    // asks about, the runbook says so until another is chosen.
    [TestMethod]
    public void A_step_set_to_run_only_if_an_earlier_one_is_saved_so_and_moved_above_it_says_so()
    {
        BuilderPageViewModel page = Page();
        page.DraftName = "Chain";
        page.AddCommand.Execute(Block("alerts"));
        page.AddCommand.Execute(Block("hunt"));
        HuntStepViewModel deep = (HuntStepViewModel)page.Selected!;
        deep.Name = "Deep";
        deep.Query = "AlertEvidence | take 10";
        Assert.AreEqual((false, true), (page.Steps[0].ShowsOnlyIf, deep.ShowsOnlyIf));

        deep.OnlyIfSteps.ChooseCommand.Execute(deep.OnlyIfSteps.Choices[1]);

        Assert.AreEqual(string.Empty, page.ProblemText);
        Assert.Contains("\"only_if\": {\n            \"step\": \"alerts\",\n            \"found\": \"some\"\n          }", page.CodeText.ReplaceLineEndings("\n"));
        page.SaveCommand.Execute(null);
        Assert.AreEqual(new StepCondition("alerts", StepTest.FoundSome), own.Read().Runbooks.Single().Steps[1].Basics.OnlyIf);

        page.UpCommand.Execute(deep);

        Assert.AreEqual("Step 1: the run condition refers to a step that's no longer before it. Choose another step, or Always.", page.ProblemText);
        Assert.IsTrue(deep.ShowsOnlyIf);
        deep.OnlyIfSteps.ChooseCommand.Execute(deep.OnlyIfSteps.Choices[0]);
        Assert.AreEqual((string.Empty, false), (page.ProblemText, deep.ShowsOnlyIf));
    }

    // Checks before it, on a step other than a record, asks about one check at least: moved above
    // every check, the runbook says so until another is chosen. Written, it names each check.
    [TestMethod]
    public void A_step_set_to_run_only_if_the_checks_before_it_is_saved_naming_them_and_moved_above_them_says_so()
    {
        BuilderPageViewModel page = Page();
        page.DraftName = "Chain";
        page.AddCommand.Execute(Block("alerts"));
        page.AddCommand.Execute(Block("incidents"));
        page.AddCommand.Execute(Block("approvals"));
        BuilderStepViewModel approvals = page.Selected!;

        approvals.OnlyIfSteps.ChooseCommand.Execute(approvals.OnlyIfSteps.Choices.Single(choice => choice.Text == "Checks before it"));

        Assert.AreEqual((string.Empty, "If a check has results"), (page.ProblemText, approvals.OnlyIfShort));
        Assert.Contains("\"only_if\": {\n            \"steps\": [\n              \"alerts\",\n              \"incidents\"\n            ],\n            \"found\": \"some\"\n          }", page.CodeText.ReplaceLineEndings("\n"));
        Assert.AreEqual("alerts incidents", Waits(page, "approvals"));

        page.UpCommand.Execute(approvals);
        page.UpCommand.Execute(approvals);

        Assert.AreEqual("Step 1: the run condition refers to a step that's no longer before it. Choose another step, or Always.", page.ProblemText);
        approvals.OnlyIfSteps.ChooseCommand.Execute(approvals.OnlyIfSteps.Choices[0]);
        Assert.AreEqual(string.Empty, page.ProblemText);
    }

    // Steps a team's file names together each have to be before the step: one taken out, the
    // runbook says so.
    [TestMethod]
    public void A_step_named_with_others_in_a_run_condition_and_taken_out_is_a_problem()
    {
        own.Keep(RunbookSettings.AllFrom(RunbookSettingsTests.File("""
            {"mine":{"name":"Mine","steps":[
              {"id":"alerts","kind":"alerts"},
              {"id":"queue","kind":"incidents"},
              {"id":"devices","kind":"devices"},
              {"id":"deep","kind":"hunt","name":"Deep","query":"T","only_if":{"steps":["alerts","devices"],"found":"some"}}]}}
            """)));
        BuilderPageViewModel page = Page();
        page.OpenCommand.Execute(page.Mine.Single());
        Assert.AreEqual((string.Empty, false), (page.ProblemText, page.IsDirty));

        page.RemoveCommand.Execute(page.Steps[2]);

        Assert.AreEqual("Step 3: the run condition refers to a step that's no longer before it. Choose another step, or Always.", page.ProblemText);
    }

    // The workflow is drawn from what a save writes, so it is the order the saved runbook runs in.
    [TestMethod]
    public void The_workflow_is_the_order_the_runbook_runs_in_once_saved()
    {
        BuilderPageViewModel page = Page();
        Assert.IsEmpty(page.Diagram);
        page.DraftName = "Morning";
        page.AddCommand.Execute(Block("sign-in"));
        page.AddCommand.Execute(Block("pim"));
        ((PimStepViewModel)page.Selected!).Role = "Security Reader";
        page.AddCommand.Execute(Block("incidents"));
        page.AddCommand.Execute(Block("alerts"));
        page.AddCommand.Execute(Block("jira"));
        ((JiraRecordStepViewModel)page.Selected!).Issue = "OPS-7";

        page.SaveCommand.Execute(null);

        Runbook saved = FakeStep.Book([.. own.Read().Runbooks.Single().Steps.Select(step => FakeStep.Passing(step.Basics.Id, [.. step.Basics.After]))]);
        Assert.AreEqual("sign-in | pim | incidents alerts | jira", Shape(page));
        Assert.AreEqual(string.Join(" | ", saved.Stages.Select(stage => string.Join(' ', stage.Select(step => step.Id)))), Shape(page));
        Assert.AreEqual("incidents alerts", Waits(page, "jira"));
        Assert.AreEqual("sign-in pim incidents alerts jira", string.Join(' ', page.Diagram.Select(box => box.Id)));
    }

    // Each change to the runbook draws it again; a runbook that can't be saved is drawn as far as it
    // can be. Typing a name changes no box's place: the boxes are kept.
    [TestMethod]
    public void The_workflow_follows_steps_added_moved_and_removed_and_draws_a_runbook_that_cannot_be_saved()
    {
        BuilderPageViewModel page = Page();
        page.DraftName = "Morning";
        page.AddCommand.Execute(Block("sign-in"));
        page.AddCommand.Execute(Block("incidents"));
        Assert.AreEqual("sign-in | incidents", Shape(page));
        page.AddCommand.Execute(Block("alerts"));
        page.AddCommand.Execute(Block("jira"));
        Assert.AreEqual(("sign-in | incidents alerts | jira", "incidents alerts"), (Shape(page), Waits(page, "jira")));

        IReadOnlyList<BuilderDiagramStep> drawn = page.Diagram;
        page.Steps[2].Name = "Alerts at noon";
        page.DraftName = "Morning check";
        Assert.AreSame(drawn, page.Diagram);

        page.UpCommand.Execute(page.Steps[3]);
        Assert.AreEqual(("sign-in | incidents alerts | jira", "incidents"), (Shape(page), Waits(page, "jira")));

        page.RemoveCommand.Execute(page.Steps[1]);
        Assert.AreEqual(("sign-in jira | alerts", ""), (Shape(page), Waits(page, "jira")));
        Assert.StartsWith("Step 2: ", page.ProblemText);

        page.RemoveCommand.Execute(page.Steps[1]);
        page.RemoveCommand.Execute(page.Steps[1]);
        page.RemoveCommand.Execute(page.Steps[0]);
        Assert.IsEmpty(page.Diagram);
    }

    // A step waits for the step it runs only if: set, it is drawn after it; moved above it, the
    // runbook can't be saved, and the step is drawn as if it waited only for the sign-in.
    [TestMethod]
    public void A_run_condition_set_or_left_behind_by_a_move_draws_the_workflow_again()
    {
        BuilderPageViewModel page = Page();
        page.DraftName = "Chain";
        page.AddCommand.Execute(Block("sign-in"));
        page.AddCommand.Execute(Block("alerts"));
        page.AddCommand.Execute(Block("approvals"));
        BuilderStepViewModel approvals = page.Selected!;
        Assert.AreEqual("sign-in | alerts approvals", Shape(page));

        approvals.OnlyIfSteps.ChooseCommand.Execute(approvals.OnlyIfSteps.Choices.Single(choice => choice.Value == "alerts"));
        Assert.AreEqual(("sign-in | alerts | approvals", "sign-in alerts"), (Shape(page), Waits(page, "approvals")));
        Assert.AreEqual("If step 2 has results", approvals.OnlyIfShort);

        page.UpCommand.Execute(approvals);
        Assert.StartsWith("Step 2: ", page.ProblemText);
        Assert.AreEqual(("sign-in | approvals alerts", "sign-in"), (Shape(page), Waits(page, "approvals")));
        Assert.AreEqual("If alerts has results", approvals.OnlyIfShort);

        approvals.OnlyIfSteps.ChooseCommand.Execute(approvals.OnlyIfSteps.Choices[0]);
        Assert.AreEqual(("", "sign-in | approvals alerts"), (page.ProblemText, Shape(page)));
    }

    // A box pressed in the workflow opens its step's card, and pressed again leaves it open.
    [TestMethod]
    public void A_steps_box_in_the_workflow_opens_its_card_and_leaves_it_open_when_pressed_again()
    {
        BuilderPageViewModel page = Page();
        page.AddCommand.Execute(Block("sign-in"));
        page.AddCommand.Execute(Block("alerts"));
        BuilderStepViewModel signIn = page.Steps[0];

        page.ShowStepCommand.Execute(signIn);
        Assert.AreEqual((true, false), (signIn.IsSelected, page.Steps[1].IsSelected));
        page.ShowStepCommand.Execute(signIn);
        Assert.AreSame(signIn, page.Selected);

        page.ShowStepCommand.Execute(BuilderStepViewModel.New(Block("devices"), "devices"));
        page.ShowStepCommand.Execute(null);
        Assert.AreSame(signIn, page.Selected);
    }

    // A runbook put in the builder is drawn as it is put in; a new one draws nothing.
    [TestMethod]
    public void A_team_runbook_copied_is_drawn_and_a_new_runbook_draws_nothing()
    {
        BuilderPageViewModel page = Page();

        page.CopyTeamCommand.Execute(page.Team[0]);

        Assert.AreEqual("sign-in | pim | updates | jira", Shape(page));
        Assert.IsTrue(page.Diagram.All(box => page.Steps.Contains(box.Step)));
        page.NewCommand.Execute(null);
        page.DiscardCommand.Execute(null);
        Assert.IsEmpty(page.Diagram);
    }

    [TestMethod]
    public void A_sign_in_is_always_first_and_only_once_and_steps_move_round_it()
    {
        BuilderPageViewModel page = Page();
        page.AddCommand.Execute(Block("hunt"));
        page.AddCommand.Execute(Block("incidents"));
        page.Drop(Block("sign-in"), 2);
        BuilderStepViewModel signIn = page.Steps[0];
        page.Drop(Block("sign-in"), 3);

        Assert.AreEqual("sign-in hunt incidents", Ids(page));
        Assert.AreSame(signIn, page.Selected);

        page.UpCommand.Execute(page.Steps[1]);
        page.Drop(signIn, 3);
        page.Drop(page.Steps[2], 0);
        Assert.AreEqual("sign-in incidents hunt", Ids(page));

        page.DownCommand.Execute(page.Steps[1]);
        page.DownCommand.Execute(page.Steps[2]);
        page.Drop(page.Steps[1], 3);
        Assert.AreEqual("sign-in incidents hunt", Ids(page));

        page.Drop(Block("hunt"), 1);
        Assert.AreEqual("sign-in hunt-2 incidents hunt", Ids(page));
        page.RemoveCommand.Execute(page.Steps[1]);
        page.RemoveCommand.Execute(page.Steps[1]);
        Assert.AreEqual(("sign-in hunt", null), (Ids(page), page.Selected));
    }

    [TestMethod]
    public void A_step_chosen_opens_and_a_new_one_goes_after_it()
    {
        BuilderPageViewModel page = Page();
        page.AddCommand.Execute(Block("pim"));
        page.AddCommand.Execute(Block("hunt"));
        page.ChooseCommand.Execute(page.Steps[0]);
        Assert.AreEqual((true, false), (page.Steps[0].IsSelected, page.Steps[1].IsSelected));

        page.AddCommand.Execute(Block("incidents"));
        Assert.AreEqual("pim incidents hunt", Ids(page));

        page.ChooseCommand.Execute(page.Steps[1]);
        Assert.IsNull(page.Selected);
        Assert.IsFalse(page.Steps[1].IsSelected);
    }

    [TestMethod]
    public void Where_a_dragged_step_would_go_is_shown_and_cleared_when_it_drops()
    {
        BuilderPageViewModel page = Page();
        page.AddCommand.Execute(Block("pim"));
        page.AddCommand.Execute(Block("hunt"));

        page.ShowDrop(1);
        Assert.AreEqual((false, true, false), (page.Steps[0].IsDropBefore, page.Steps[1].IsDropBefore, page.IsDropAtEnd));
        page.ShowDrop(2);
        Assert.AreEqual((false, true), (page.Steps[1].IsDropBefore, page.IsDropAtEnd));
        page.Drop("not a step", 0);
        Assert.AreEqual((false, false, "pim hunt"), (page.Steps[1].IsDropBefore, page.IsDropAtEnd, Ids(page)));
    }

    [TestMethod]
    public void A_pim_step_asks_for_a_reason_and_writes_the_scope_its_role_is_named_by()
    {
        BuilderPageViewModel page = Page();
        page.DraftName = "Roles";
        page.AddCommand.Execute(Block("pim"));
        PimStepViewModel pim = (PimStepViewModel)page.Selected!;
        pim.Role = "Reader";
        pim.Reason = " ";

        Assert.AreEqual("Step 1: Reason is required.", page.ProblemText);
        pim.Reason = "Checks";
        Assert.DoesNotContain("scope", page.CodeText);

        pim.Area.ChooseCommand.Execute(pim.Area.Choices[2]);
        pim.Scope = "/subscriptions/0000";
        pim.Duration.ChooseCommand.Execute(pim.Duration.Choices[2]);

        Assert.Contains("\"area\": \"azure\"", page.CodeText);
        Assert.Contains("\"scope\": \"/subscriptions/0000\"", page.CodeText);
        Assert.Contains("\"duration\": \"4h\"", page.CodeText);
        Assert.AreEqual("Activates Reader (/subscriptions/0000) in Azure roles", pim.Summary);
    }

    // Each step that picks from the profile is given its list as it goes in, added or copied, and
    // every step shares the one read.
    [TestMethod]
    public void Steps_added_or_copied_in_are_given_the_profiles_lists_and_share_one_read()
    {
        int reads = 0;
        BuilderLists lists = new(roles: _ =>
        {
            reads++;
            return Task.FromResult(new PickRead([]));
        });
        BuilderPageViewModel page = new(own, Team, shelf, Copy, lists: lists);

        page.CopyTeamCommand.Execute(page.Team[0]);
        page.AddCommand.Execute(Block("pim"));

        Assert.HasCount(2, page.Steps.OfType<PimStepViewModel>());
        Assert.IsTrue(page.Steps.OfType<PimStepViewModel>().All(pim => ReferenceEquals(pim.RoleField.List, lists.Roles)));
        Assert.AreEqual(1, reads);
        Assert.AreEqual("Security Reader", page.Steps.OfType<PimStepViewModel>().First().RoleField.Chosen!.Text);
        Assert.IsTrue(page.Steps.OfType<JiraRecordStepViewModel>().Single().IssueField.StatusText.StartsWith("Add a Jira site", StringComparison.Ordinal));
    }

    // Without a Jira site the Jira steps to add say where to add one; without lists, nothing is known.
    [TestMethod]
    public void On_a_profile_without_a_jira_site_the_jira_steps_to_add_say_so()
    {
        Assert.IsTrue(new BuilderPageViewModel(own, Team, shelf, Copy, lists: new BuilderLists(workspaces: _ => Task.FromResult(new PickRead([])))).LacksJira);
        Assert.IsFalse(new BuilderPageViewModel(own, Team, shelf, Copy, lists: new BuilderLists(issueTypes: (_, _) => Task.FromResult(new PickRead([])))).LacksJira);
        Assert.IsFalse(Page().LacksJira);
    }

    // What the sign-in can't reach is said, never a reason not to save: the service decides when it runs.
    [TestMethod]
    public void On_a_profile_that_signs_in_with_the_azure_cli_the_steps_say_what_it_cant_reach_and_save_is_never_stopped()
    {
        BuilderLists lists = new(profiles: BuilderReads.Profiles(DemoTenant.Profiles), openProfile: DemoTenant.CliProfile.Name);
        BuilderPageViewModel page = new(own, Team, shelf, Copy, lists: lists) { DraftName = "Morning queue" };
        List<string?> said = [];
        page.PropertyChanged += (_, e) => said.Add(e.PropertyName);
        Assert.IsTrue(page.SignsInWithAzureCli);

        page.AddCommand.Execute(Block("sign-in"));
        page.AddCommand.Execute(Block("incidents"));

        Assert.AreEqual((true, AppTexts.ReachCant.Format()), (page.Steps[1].CantRun, page.Steps[1].ReachNote));
        Assert.AreEqual((string.Empty, true), (page.ProblemText, page.SaveCommand.CanExecute(null)));
        page.SaveCommand.Execute(null);
        Assert.IsInstanceOfType<IncidentsStepSettings>(own.Read().Runbooks.Single().Steps[1]);

        // Set to the profile with browser sign-in, the steps to add and the card say nothing.
        ((SignInStepViewModel)page.Steps[0]).Profile = DemoTenant.Profile.Name;
        Assert.AreEqual((false, string.Empty), (page.SignsInWithAzureCli, page.Steps[1].ReachNote));
        Assert.Contains(nameof(BuilderPageViewModel.SignsInWithAzureCli), said);
        Assert.IsFalse(Page().SignsInWithAzureCli, "Without the app's profiles, nothing is known.");
    }

    [TestMethod]
    public void A_jira_record_needs_a_good_key_and_a_check_before_it()
    {
        BuilderPageViewModel page = Page();
        page.DraftName = "Record";
        page.AddCommand.Execute(Block("jira"));
        JiraRecordStepViewModel jira = (JiraRecordStepViewModel)page.Selected!;
        Assert.AreEqual(("Step 1: Issue is required.", "No issue set"), (page.ProblemText, jira.Summary));

        jira.Issue = "OPS-1";
        Assert.AreEqual(("Step 1: a Jira step needs an earlier hunt or check to report on, such as Check incidents.", "Comments on OPS-1"), (page.ProblemText, jira.Summary));

        page.Drop(Block("incidents"), 0);
        page.Steps[0].Name = "Queue";
        Assert.AreEqual(("", "Queue"), (page.ProblemText, page.Steps[0].Title));
    }

    [TestMethod]
    public void Opening_another_asks_before_changes_are_lost()
    {
        own.Keep([.. Team.Select(runbook => runbook with { Id = "mine", Name = "Mine" })]);
        BuilderPageViewModel page = Page();
        page.DraftName = "Half done";

        page.OpenCommand.Execute(page.Mine.Single());
        Assert.AreEqual(("Half done has unsaved changes.", "Half done"), (page.UnsavedText, page.DraftName));
        page.KeepEditingCommand.Execute(null);
        Assert.IsFalse(page.HasUnsaved);

        page.OpenCommand.Execute(page.Mine.Single());
        page.DiscardCommand.Execute(null);
        Assert.AreEqual(("Mine", "mine", false, "Saved"), (page.DraftName, page.EditingId, page.IsDirty, page.StateText));
        Assert.AreEqual("sign-in pim updates jira", Ids(page));
        Assert.AreEqual(("Devices behind on updates", "DeviceTvmSoftwareVulnerabilities · last 7 days · expects no results"), (page.Steps[2].Title, page.Steps[2].Summary));

        page.OpenCommand.Execute(page.Mine.Single());
        page.NewCommand.Execute(null);
        Assert.AreEqual(("", null, 0), (page.DraftName, page.EditingId, page.Steps.Count));
    }

    // As Windows asks it: Save, Don't save, Cancel. The window waits for the answer.
    [TestMethod]
    public void Closing_the_window_with_changes_not_saved_asks_first_and_closes_only_once_they_are_let_go()
    {
        BuilderPageViewModel page = Page();
        int closed = 0;
        Assert.IsFalse(page.AsksBeforeClosing(() => closed++), "Nothing to lose: it closes at once.");

        page.DraftName = "Half done";
        Assert.IsTrue(page.AsksBeforeClosing(() => closed++));
        Assert.AreEqual(("Save changes to Half done before closing?", 0), (page.UnsavedText, closed));

        page.KeepEditingCommand.Execute(null);
        Assert.AreEqual((false, 0, "Half done"), (page.HasUnsaved, closed, page.DraftName));

        Assert.IsTrue(page.AsksBeforeClosing(() => closed++));
        page.DiscardCommand.Execute(null);
        Assert.AreEqual((1, false), (closed, page.HasUnsaved));
        Assert.IsFalse(page.AsksBeforeClosing(() => closed++), "Once let go, the window closing after it is not asked about again.");
        Assert.IsEmpty(own.Read().Runbooks);
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => page.AsksBeforeClosing(null!));
    }

    [TestMethod]
    public void Save_in_the_question_saves_then_goes_on_and_a_runbook_that_cant_be_saved_stays_with_the_question()
    {
        BuilderPageViewModel page = Page();
        int closed = 0;
        page.DraftName = "Nearly";
        Assert.IsTrue(page.AsksBeforeClosing(() => closed++));
        Assert.IsFalse(page.SaveAndGoOnCommand.CanExecute(null), "With no steps it can't be saved.");
        int told = 0;
        page.SaveAndGoOnCommand.CanExecuteChanged += (_, _) => told++;

        page.AddCommand.Execute(Block("sign-in"));
        Assert.IsGreaterThan(0, told, "Its button is told it can save now.");
        Assert.IsTrue(page.SaveAndGoOnCommand.CanExecute(null));
        own.Fails = true;
        page.SaveAndGoOnCommand.Execute(null);
        Assert.AreEqual((0, true, true), (closed, page.HasUnsaved, page.IsDirty));

        own.Fails = false;
        page.SaveAndGoOnCommand.Execute(null);
        Assert.AreEqual((1, false, false), (closed, page.HasUnsaved, page.IsDirty));
        Assert.AreEqual("Nearly", own.Read().Runbooks.Single().Name);

        // Leaving for another runbook asks the same way.
        page.DraftPurpose = "Changed";
        page.NewCommand.Execute(null);
        Assert.AreEqual("Nearly has unsaved changes.", page.UnsavedText);
        page.SaveAndGoOnCommand.Execute(null);
        Assert.AreEqual(("Changed", "", false), (own.Read().Runbooks.Single().Purpose, page.DraftName, page.HasUnsaved));
    }

    [TestMethod]
    public void A_team_runbook_is_copied_as_a_new_one_of_the_persons_own_never_over_the_teams()
    {
        BuilderPageViewModel page = Page();
        Assert.IsTrue(page.HasTeam);
        Assert.AreEqual(("Windows 11 daily checks", "4 steps"), (page.Team[0].Name, page.Team[0].StepsText));
        Assert.StartsWith("Copies Windows 11 daily checks to My runbooks to edit", page.Team[0].CopyTip);
        Assert.AreEqual("Copy Windows 11 daily checks", page.Team[0].CopyName);

        page.CopyTeamCommand.Execute(page.Team[0]);
        page.SaveCommand.Execute(null);
        page.CopyTeamCommand.Execute(page.Team[0]);
        page.DraftName = "Windows 11 daily checks";
        page.SaveCommand.Execute(null);

        Assert.AreEqual("windows-11-daily-checks-copy windows-11-daily-checks-2", string.Join(' ', own.Read().Runbooks.Select(runbook => runbook.Id)));
        Assert.AreEqual("Checks the Windows 11 estate and records what it found.", own.Read().Runbooks[0].Purpose);
        Assert.AreEqual("Keeps the day's record.", own.Read().Runbooks[0].Steps[3].Basics.Purpose);
    }

    // A copy keeps which team runbook it came from and a hash of it as read, which the code and an
    // export never show; saved again, whatever is typed, it keeps the link.
    [TestMethod]
    public void A_team_runbook_copied_keeps_which_it_was_and_its_hash_which_the_code_never_shows()
    {
        CopiedFrom link = CopiedFrom.Of(Team[0]);
        BuilderPageViewModel page = new(own, Team, shelf, Copy, copies: new CopiedRunbooks(own, Team));

        page.CopyTeamCommand.Execute(page.Team[0]);
        Assert.IsNull(page.CopyNote);
        page.SaveCommand.Execute(null);

        Assert.AreEqual(link, own.Read().Runbooks.Single().CopiedFrom);
        Assert.AreEqual(link, shelf.Put.Single().CopiedFrom);
        Assert.IsFalse(page.CopyNote!.IsShown);
        Assert.DoesNotContain("copied_from", page.CodeText, StringComparison.Ordinal);
        page.DraftName = "Morning checks";
        page.SaveCommand.Execute(null);
        Assert.AreEqual(link, own.Read().Runbooks.Single().CopiedFrom);

        page.CodeText = page.CodeText.Replace("Morning checks", "Evening checks", StringComparison.Ordinal);
        page.SaveCommand.Execute(null);
        Assert.AreEqual(("Evening checks", link), (own.Read().Runbooks.Single().Name, own.Read().Runbooks.Single().CopiedFrom));

        page.NewCommand.Execute(null);
        page.AddCommand.Execute(Block("alerts"));
        page.DraftName = "Alerts";
        page.SaveCommand.Execute(null);
        Assert.IsNull(own.Read().Runbooks[1].CopiedFrom);
    }

    // The builder with a copy open says what its run page says once the team's has changed: one
    // note, so dismissed on the run page it goes here too, and Save keeps it dismissed.
    [TestMethod]
    public void A_copy_open_says_its_team_runbook_has_changed_and_a_note_dismissed_stays_so_when_it_is_saved()
    {
        RunbookSettings team = Team[0];
        _ = own.Keep([team with { Id = "mine", Name = "Mine", CopiedFrom = CopiedFrom.Of(team) }]);
        RunbookSettings changed = team with { Steps = [.. team.Steps.Take(3)] };
        CopiedRunbooks copies = new(own, [changed]);
        BuilderPageViewModel page = new(own, [changed], shelf, Copy, copies: copies);
        CopyNoteViewModel runPage = copies.For(own.Read().Runbooks.Single());
        Assert.IsNull(page.CopyNote);

        page.OpenCommand.Execute(page.Mine[0]);

        Assert.AreSame(runPage, page.CopyNote);
        Assert.AreEqual(AppTexts.RunsCopiedChanged.Format(new TextValue("name", "Windows 11 daily checks")), runPage.Text);
        page.DraftName = "Mine, changed";
        runPage.DismissCommand.Execute(null);
        Assert.AreEqual(("Mine", false), (own.Read().Runbooks.Single().Name, page.CopyNote!.IsShown));
        page.SaveCommand.Execute(null);
        Assert.AreEqual(("Mine, changed", CopiedFrom.Of(changed)), (own.Read().Runbooks.Single().Name, own.Read().Runbooks.Single().CopiedFrom));
        Assert.IsFalse(runPage.IsShown);

        page.NewCommand.Execute(null);
        Assert.IsNull(page.CopyNote);
    }

    // A step's description is its purpose in the file, which the run page shows for it; left
    // empty, the run page describes it by its kind.
    [TestMethod]
    public void Each_step_takes_a_description_that_is_saved_as_its_purpose_and_an_empty_one_is_left_out()
    {
        BuilderPageViewModel page = Page();
        page.CopyTeamCommand.Execute(page.Team[0]);
        Assert.AreEqual("|||Keeps the day's record.", string.Join('|', page.Steps.Select(step => step.Purpose)));
        page.SaveCommand.Execute(null);

        page.Steps[2].Purpose = "  Finds devices more than 25 CVEs behind. ";
        Assert.IsTrue(page.IsDirty);
        page.Steps[3].Purpose = " ";
        page.Steps[0].Purpose = "Signs in to the SOC tenant.";
        page.SaveCommand.Execute(null);

        RunbookSettings saved = own.Read().Runbooks.Single();
        Assert.AreEqual("Signs in to the SOC tenant.||Finds devices more than 25 CVEs behind.|", string.Join('|', saved.Steps.Select(step => step.Basics.Purpose)));
        Assert.DoesNotContain("Keeps the day's record.", page.CodeText);
    }

    [TestMethod]
    public void Deleting_asks_first_then_takes_it_off_the_rail()
    {
        BuilderPageViewModel page = Saved("Gone soon");
        Assert.IsTrue(page.DeleteCommand.CanExecute(null));

        page.DeleteCommand.Execute(null);
        Assert.AreEqual("Delete Gone soon? Its run history is kept.", page.DeleteAskText);
        page.KeepItCommand.Execute(null);
        Assert.IsFalse(page.IsAskingDelete);

        page.DeleteCommand.Execute(null);
        page.DeleteForGoodCommand.Execute(null);

        Assert.IsEmpty(own.Read().Runbooks);
        Assert.AreEqual("gone-soon", shelf.Taken.Single());
        Assert.AreEqual((false, "", false), (page.HasMine, page.DraftName, page.DeleteCommand.CanExecute(null)));
        Assert.AreEqual("Deleted Gone soon.", toasts[^1].Text);
    }

    [TestMethod]
    public void The_rails_menu_opens_an_own_runbook_here_and_can_ask_to_delete_it_at_once()
    {
        own.Keep([.. Team.Select(runbook => runbook with { Id = "mine", Name = "Mine" })]);
        BuilderPageViewModel page = Page();

        Assert.IsFalse(page.Edit("runs/not-mine", askDelete: true));
        Assert.IsTrue(page.Edit("runs/mine", askDelete: false));
        Assert.AreEqual(("Mine", "mine", false), (page.DraftName, page.EditingId, page.IsAskingDelete));

        Assert.IsTrue(page.Edit("runs/mine", askDelete: true));
        Assert.IsTrue(page.IsAskingDelete);
        Assert.IsTrue(page.Edit("runs/mine", askDelete: false));
        Assert.IsTrue(page.IsAskingDelete);
        page.KeepItCommand.Execute(null);

        // Unsaved changes to another are only let go once the person says so.
        page.NewCommand.Execute(null);
        page.DraftName = "Half done";
        Assert.IsTrue(page.Edit("runs/mine", askDelete: true));
        Assert.AreEqual(("Half done", false), (page.DraftName, page.IsAskingDelete));
        page.DiscardCommand.Execute(null);
        Assert.AreEqual(("Mine", true), (page.DraftName, page.IsAskingDelete));
    }

    [TestMethod]
    public void A_runbook_running_is_left_alone_until_it_finishes()
    {
        BuilderPageViewModel page = Saved("Busy");
        shelf.Running.Add("busy");
        page.DraftPurpose = "Changed";

        page.SaveCommand.Execute(null);
        page.DeleteCommand.Execute(null);
        page.DeleteForGoodCommand.Execute(null);

        Assert.AreEqual("Busy is running. Save when the run finishes.", toasts[^1].Text);
        Assert.IsTrue(toasts[^2].IsFailure);
        Assert.IsNull(own.Read().Runbooks.Single().Purpose);
        Assert.HasCount(1, shelf.Put);
        Assert.IsEmpty(shelf.Taken);
    }

    [TestMethod]
    public void A_file_that_cannot_be_written_or_read_keeps_what_is_there()
    {
        BuilderPageViewModel page = Saved("Kept");
        own.Fails = true;
        page.DraftPurpose = "Changed";

        page.SaveCommand.Execute(null);
        page.DeleteCommand.Execute(null);
        page.DeleteForGoodCommand.Execute(null);

        Assert.AreEqual("Couldn't save Kept: the file couldn't be written. Try again.", toasts[^1].Text);
        Assert.IsTrue(page.IsDirty);

        BrokenFile broken = new();
        BuilderPageViewModel stuck = new(broken, Team, shelf, Copy) { DraftName = "Any" };
        stuck.AddCommand.Execute(Block("sign-in"));
        Assert.IsTrue(stuck.HasFileProblem);
        Assert.StartsWith("Couldn't read your runbooks file, so nothing will be saved over it: ", stuck.FileProblem);
        Assert.IsFalse(stuck.SaveCommand.CanExecute(null));
    }

    [TestMethod]
    public void The_code_is_copied_and_the_palette_starts_a_new_one()
    {
        BuilderPageViewModel page = Page();
        page.CopyCodeCommand.Execute(null);
        clipboardBusy = true;
        page.CopyCodeCommand.Execute(null);

        Assert.StartsWith("{\n  \"runbooks\": {\n    \"my-runbook\": {", copied.Single().ReplaceLineEndings("\n"));
        Assert.AreEqual(("Copied New runbook as JSON.", true), (toasts[0].Text, toasts[1].IsFailure));
        Assert.AreEqual("New runbook", page.PaletteActions.Single().Name);
        Assert.HasCount(21, page.Blocks);
    }

    [TestMethod]
    public void A_runbook_saved_elsewhere_is_listed_when_the_page_is_shown_again_and_one_with_a_teams_id_is_left_out()
    {
        BuilderPageViewModel page = Page();
        own.Keep([.. Team, .. Team.Select(runbook => runbook with { Id = "later", Name = "Later" })]);

        page.IsShown = true;

        Assert.AreEqual("Later", page.Mine.Single().Name);
    }

    [TestMethod]
    public void A_devices_check_expects_none_gone_quiet_for_a_month_and_a_record_takes_it_in()
    {
        BuilderPageViewModel page = Page();
        page.DraftName = "Sensors";
        page.AddCommand.Execute(Block("devices"));
        DevicesStepViewModel devices = (DevicesStepViewModel)page.Selected!;
        Assert.AreEqual("Not seen for 30 days · expects no results", devices.Summary);

        devices.Days.ChooseCommand.Execute(devices.Days.Choices[0]);
        page.AddCommand.Execute(Block("jira"));
        ((JiraRecordStepViewModel)page.Selected!).Issue = "OPS-2";

        Assert.AreEqual(("", "7 days"), (page.ProblemText, devices.Days.Choices[0].Text));
        Assert.Contains("\"older_than\": \"7d\"", page.CodeText);
        Assert.Contains("\"after\": [\n            \"devices\"\n          ]", page.CodeText.ReplaceLineEndings("\n"));
    }

    [TestMethod]
    public void An_ingestion_check_reads_the_profiles_workspace_unless_given_one_and_keeps_its_quiet_time_inside_its_window()
    {
        BuilderPageViewModel page = Page();
        page.DraftName = "Sentinel";
        page.AddCommand.Execute(Block("ingestion"));
        IngestionStepViewModel ingestion = (IngestionStepViewModel)page.Selected!;
        Assert.AreEqual("No data for 24 hours, last 30 days", ingestion.Summary);
        Assert.Contains("\"quiet_after\": \"24h\"", page.CodeText);
        Assert.DoesNotContain("\"workspace\"", page.CodeText);

        ingestion.Workspace = "law soc";
        Assert.AreEqual(("Step 1: Workspace isn't a valid workspace name, resource ID or workspace ID. Select one from the list.", false), (page.ProblemText, page.SaveCommand.CanExecute(null)));

        ingestion.Workspace = "law-soc";
        ingestion.Days.ChooseCommand.Execute(ingestion.Days.Choices[0]);
        ingestion.QuietAfter.ChooseCommand.Execute(ingestion.QuietAfter.Choices[2]);

        Assert.AreEqual(("", "No data for 48 hours, last 7 days · in law-soc"), (page.ProblemText, ingestion.Summary));
        Assert.Contains("\"workspace\": \"law-soc\"", page.CodeText);
        Assert.Contains("\"window\": \"7d\"", page.CodeText);
    }

    [TestMethod]
    public void A_defender_for_cloud_check_counts_high_alone_until_told_to_count_more()
    {
        BuilderPageViewModel page = Page();
        page.DraftName = "Posture";
        page.AddCommand.Execute(Block("defender-for-cloud"));
        DefenderForCloudStepViewModel cloud = (DefenderForCloudStepViewModel)page.Selected!;
        Assert.AreEqual(("Failing recommendations, high", "High Medium Any"), (cloud.Summary, string.Join(' ', cloud.Severity.Choices.Select(choice => choice.Text))));
        Assert.Contains("\"severity\": \"high\"", page.CodeText);

        cloud.Severity.ChooseCommand.Execute(cloud.Severity.Choices[1]);
        Assert.AreEqual("Failing recommendations, medium and above", cloud.Summary);
        cloud.Severity.ChooseCommand.Execute(cloud.Severity.Choices[2]);
        Assert.AreEqual("Failing recommendations, any severity", cloud.Summary);
        Assert.Contains("\"severity\": \"low\"", page.CodeText);

        RunbookSettings saved = RunbookSettings.AllFrom(RunbookSettingsTests.File("""{"d":{"name":"D","steps":[{"id":"posture","kind":"defender-for-cloud","severity":"medium"}]}}""")).Single();
        Assert.AreEqual("medium", ((DefenderForCloudStepViewModel)BuilderStepViewModel.From(saved.Steps.Single())).Severity.Value);
    }

    // The incident's ID is entered at Run. With no Incident input the card says so, the save is
    // stopped, and the card's Add input opens the form on the Incident type; added, it is chosen.
    [TestMethod]
    public void A_read_incident_step_needs_an_incident_input_and_its_card_opens_the_form_on_that_type()
    {
        BuilderPageViewModel page = Page();
        page.DraftName = "Triage";
        page.AddCommand.Execute(Block("incident"));
        IncidentReadStepViewModel read = (IncidentReadStepViewModel)page.Selected!;
        Assert.AreEqual((true, "No Incident input"), (read.NeedsInput, read.Summary));
        Assert.AreEqual(("Step 1: Incident input is required. Add an input of type Incident.", false), (page.ProblemText, page.SaveCommand.CanExecute(null)));

        page.AskForCommand.Execute("incident");
        Assert.AreEqual((true, "incident", "incident"), (page.IsAsking, page.InputKinds.Value, page.InputName));
        page.AddInputCommand.Execute(null);

        Assert.AreEqual((false, "incident", "Incident ID from {incident}"), (read.NeedsInput, read.Input, read.Summary));
        Assert.AreEqual(string.Empty, page.ProblemText);
        Assert.Contains("\"incident\": \"{incident}\"", page.CodeText);

        // An input of another type is not offered; a second Incident input is, and the first stays chosen.
        page.AskForCommand.Execute("device");
        page.AddInputCommand.Execute(null);
        page.AskForCommand.Execute("incident");
        page.InputName = "merged";
        page.AddInputCommand.Execute(null);
        Assert.AreEqual(("{incident} {merged}", "incident"), (string.Join(' ', read.IncidentInput.Choices.Select(choice => choice.Text)), read.Input));
        read.IncidentInput.ChooseCommand.Execute(read.IncidentInput.Choices[1]);
        Assert.Contains("\"incident\": \"{merged}\"", page.CodeText);

        page.SaveCommand.Execute(null);
        Assert.AreEqual("merged", ((IncidentReadStepSettings)own.Read().Runbooks.Single().Steps.Single()).Input);
        page.RemoveInputCommand.Execute(page.Inputs.Single(input => input.Input.Name == "merged"));
        Assert.AreEqual("incident", read.Input, "Its input removed, it takes the one left.");

        page.NewCommand.Execute(null);
        page.DiscardCommand.Execute(null);
        page.OpenCommand.Execute(page.Mine.Single());
        Assert.AreEqual(("merged", false), (((IncidentReadStepViewModel)page.Steps.Single()).Input, page.IsDirty));
        string kind = page.InputKinds.Value;
        page.AskForCommand.Execute("email");
        Assert.AreEqual((true, kind), (page.IsAsking, page.InputKinds.Value), "A type the form doesn't offer leaves the type as it was.");
    }

    [TestMethod]
    public void A_cases_check_shows_the_cases_overdue_or_due_within_a_day_until_told_to_show_others()
    {
        BuilderPageViewModel page = Page();
        page.DraftName = "Cases";
        page.AddCommand.Execute(Block("cases"));
        CasesStepViewModel cases = (CasesStepViewModel)page.Selected!;
        Assert.AreEqual(("Open cases overdue or due within a day", "Overdue or due within a day|Unassigned|All open"), (cases.Summary, string.Join('|', cases.Show.Choices.Select(choice => choice.Text))));
        Assert.Contains("\"show\": \"sla\"", page.CodeText);

        cases.Show.ChooseCommand.Execute(cases.Show.Choices[1]);
        Assert.AreEqual("Open cases with no owner", cases.Summary);
        cases.Show.ChooseCommand.Execute(cases.Show.Choices[2]);
        Assert.AreEqual(("All open cases", string.Empty), (cases.Summary, page.ProblemText));
        Assert.Contains("\"show\": \"open\"", page.CodeText);

        RunbookSettings saved = RunbookSettings.AllFrom(RunbookSettingsTests.File("""{"d":{"name":"D","steps":[{"id":"mine","kind":"cases","show":"unassigned"}]}}""")).Single();
        Assert.AreEqual("unassigned", ((CasesStepViewModel)BuilderStepViewModel.From(saved.Steps.Single())).Show.Value);
    }

    // What it searches is picked: one of the runbook's inputs of the type, and columns of earlier
    // steps, chosen as a hunt's are. A list's name is no input's, as a hunt's is not.
    [TestMethod]
    public void A_pivot_searches_an_input_of_its_type_and_earlier_columns_and_says_when_it_has_neither()
    {
        BuilderPageViewModel page = Page();
        page.DraftName = "Pivot";
        page.InputKinds.ChooseCommand.Execute(page.InputKinds.Choices.Single(choice => choice.Value == "ip"));
        page.AddInputCommand.Execute(null);
        page.AddCommand.Execute(Block("incidents"));
        page.AddCommand.Execute(Block("pivot"));
        PivotStepViewModel pivot = (PivotStepViewModel)page.Selected!;

        Assert.AreEqual(("ip", "None|ip, entered at Run"), (pivot.Indicators.Value, string.Join('|', pivot.Indicators.Choices.Select(choice => choice.Text))));
        Assert.AreEqual(("IP addresses · from {ip} · last 7 days", string.Empty), (pivot.Summary, page.ProblemText));
        Assert.Contains("\"type\": \"ip\",\n          \"indicators\": \"{ip}\",\n          \"window\": \"7d\"\n        }", page.CodeText.ReplaceLineEndings("\n"));

        pivot.Type.ChooseCommand.Execute(pivot.Type.Choices.Single(choice => choice.Value == "user"));
        Assert.AreEqual((string.Empty, "None", "Step 2: Indicators is required. Select an input, or add a column from an earlier step."), (pivot.Indicators.Value, string.Join('|', pivot.Indicators.Choices.Select(choice => choice.Text)), page.ProblemText));

        pivot.EarlierColumns.UseColumns!.ChooseCommand.Execute(pivot.EarlierColumns.UseColumns.Choices.Single(choice => choice.Value == "Users"));
        string list = pivot.EarlierColumns.UseName;
        pivot.EarlierColumns.AddUseCommand.Execute(null);
        Assert.AreEqual(("Users · from incidents_Users · last 7 days", string.Empty), (pivot.Summary, page.ProblemText));
        Assert.Contains($"\"type\": \"user\",\n          \"window\": \"7d\",\n          \"use\": [\n            {{\n              \"step\": \"{page.Steps[0].Id}\",\n              \"column\": \"Users\",\n              \"as\": \"{list}\"", page.CodeText.ReplaceLineEndings("\n"));
        page.InputName = list;
        Assert.IsFalse(page.AddInputCommand.CanExecute(null), "The list has the name.");

        pivot.Type.ChooseCommand.Execute(pivot.Type.Choices.Single(choice => choice.Value == "ip"));
        Assert.AreEqual("ip", pivot.Indicators.Value, "Back to IP addresses, it takes the runbook's IP address input again.");
        page.RemoveInputCommand.Execute(page.Inputs.Single());
        Assert.AreEqual(("ip, entered at Run", "Step 2: Indicators uses {ip}, which isn't an input of this type in this runbook. Select another, or add the input under Inputs."), (pivot.Indicators.Choices[^1].Text, page.ProblemText));

        RunbookSettings saved = RunbookSettings.AllFrom(RunbookSettingsTests.File("""
            {"d":{"name":"D","inputs":[{"as":"file_hash","kind":"hash"}],"steps":[{"id":"queue","kind":"incidents"},{"id":"files","kind":"pivot","type":"hash","indicators":"{file_hash}","window":"30d","use":[{"step":"queue","column":"Title","as":"titles"}]}]}}
            """)).Single();
        PivotStepViewModel read = (PivotStepViewModel)BuilderStepViewModel.From(saved.Steps[1]);
        read.Offer(saved.Inputs!);
        Assert.AreEqual(("hash", "file_hash", "30d", "titles"), (read.Type.Value, read.Indicators.Value, read.Window.Value, string.Join(' ', read.UseNames)));
    }

    // Devices are picked: the runbook's device inputs, and columns of earlier steps; the checks are
    // the Device checks page's, every one until some are chosen.
    [TestMethod]
    public void A_device_check_checks_the_runbooks_device_input_and_earlier_columns_and_every_check_until_some_are_chosen()
    {
        BuilderPageViewModel page = Page();
        page.DraftName = "Devices";
        page.AddInputCommand.Execute(null);
        page.AddCommand.Execute(Block("alerts"));
        page.AddCommand.Execute(Block("device-checks"));
        DeviceChecksStepViewModel check = (DeviceChecksStepViewModel)page.Selected!;

        Assert.AreEqual(("{device}", "None|device, entered at Run"), (string.Join(' ', check.Devices.Values), string.Join('|', check.Devices.Choices.Select(choice => choice.Text))));
        Assert.AreEqual("All|In Entra|Onboarded|Active|In Intune|Compliant|Antivirus up to date", string.Join('|', check.Checks.Choices.Select(choice => choice.Text)));
        Assert.AreEqual(("All checks · of {device}", string.Empty), (check.Summary, page.ProblemText));

        check.Checks.ToggleCommand.Execute(check.Checks.Choices.Single(choice => choice.Value == "compliant"));
        check.Checks.ToggleCommand.Execute(check.Checks.Choices.Single(choice => choice.Value == "entra"));
        Assert.AreEqual("In Entra, Compliant · of {device}", check.Summary);
        Assert.Contains("\"devices\": [\n            \"{device}\"\n          ],\n          \"checks\": [\n            \"entra\",\n            \"compliant\"\n          ]\n        }", page.CodeText.ReplaceLineEndings("\n"));

        check.Devices.ToggleCommand.Execute(check.Devices.Choices[1]);
        Assert.AreEqual("Step 2: Devices is required. Select an input, or add a column from an earlier step.", page.ProblemText);
        check.EarlierColumns.UseColumns!.ChooseCommand.Execute(check.EarlierColumns.UseColumns.Choices.Single(choice => choice.Value == "Device"));
        check.EarlierColumns.AddUseCommand.Execute(null);
        Assert.AreEqual(("In Entra, Compliant · of alerts_Device", string.Empty), (check.Summary, page.ProblemText));

        check.Devices.ToggleCommand.Execute(check.Devices.Choices[1]);
        page.RemoveInputCommand.Execute(page.Inputs.Single());
        Assert.AreEqual("Step 2: Devices uses {device}, which isn't a device input of this runbook. Turn it off, or add the input under Inputs.", page.ProblemText);

        RunbookSettings saved = RunbookSettings.AllFrom(RunbookSettingsTests.File("""
            {"d":{"name":"D","inputs":[{"as":"device","kind":"device"}],"steps":[{"id":"named","kind":"device-checks","devices":["web01","{device}"],"checks":["antivirus"]}]}}
            """)).Single();
        DeviceChecksStepViewModel read = (DeviceChecksStepViewModel)BuilderStepViewModel.From(saved.Steps.Single());
        read.Offer(saved.Inputs!);
        Assert.AreEqual(("web01 {device}", "None|web01|device, entered at Run", "antivirus"), (string.Join(' ', read.Devices.Values), string.Join('|', read.Devices.Choices.Select(choice => choice.Text)), string.Join(' ', read.Checks.Values)));
    }

    [TestMethod]
    public void A_quiet_time_written_by_hand_that_a_shorter_window_chosen_has_no_room_for_becomes_the_longest_chip_that_fits()
    {
        RunbookSettings saved = RunbookSettings.AllFrom(RunbookSettingsTests.File("""{"d":{"name":"D","steps":[{"id":"tables","kind":"ingestion","window":"30d","quiet_after":"200h"}]}}""")).Single();
        IngestionStepViewModel ingestion = (IngestionStepViewModel)BuilderStepViewModel.From(saved.Steps.Single());
        Assert.AreEqual("6 hours 24 hours 48 hours 200 hours", string.Join(' ', ingestion.QuietAfter.Choices.Select(choice => choice.Text)));
        Assert.AreEqual("Time range: 30 days|Stale after: 200 hours", $"{ingestion.Days.Choices[1].Spoken}|{ingestion.QuietAfter.Choices[3].Spoken}");

        // Seven days have no room for 200 hours without data: the card, the chips and the file all say 48.
        ingestion.Days.ChooseCommand.Execute(ingestion.Days.Choices[0]);
        IngestionStepSettings written = (IngestionStepSettings)ingestion.ToSettings([], "runbooks.d.steps[0]");

        Assert.AreEqual((7, 48, "48"), (written.Days, written.QuietHours, ingestion.QuietAfter.Value));
        StringAssert.Contains(ingestion.Summary, "48 hours", StringComparison.Ordinal);

        // With room again, what was written can be chosen again.
        ingestion.Days.ChooseCommand.Execute(ingestion.Days.Choices[1]);
        ingestion.QuietAfter.ChooseCommand.Execute(ingestion.QuietAfter.Choices[3]);
        written = (IngestionStepSettings)ingestion.ToSettings([], "runbooks.d.steps[0]");

        Assert.AreEqual((30, 200), (written.Days, written.QuietHours));
    }

    [TestMethod]
    public void The_settings_files_own_rules_have_the_last_word()
    {
        BuilderPageViewModel page = Page();
        page.DraftName = "Rules";
        page.AddCommand.Execute(Block("hunt"));
        HuntStepViewModel hunt = (HuntStepViewModel)page.Selected!;
        hunt.Name = "Hunt";
        hunt.Query = "DeviceInfo";
        hunt.Window.ChooseCommand.Execute(hunt.Window.Choices[0]);

        Assert.AreEqual(string.Empty, page.ProblemText);
        Assert.IsNotNull(SettingsFile.Parse(page.CodeText, "x").Table("runbooks"));
        Assert.Contains("\"window\": \"1h\"", page.CodeText);
    }

    // A team's runbook may wait otherwise than the builder's order gives. The order wins, as the
    // workflow draws it and Save writes it, and the page says which steps that changes.
    [TestMethod]
    public void A_runbook_whose_steps_wait_otherwise_than_their_order_says_which_steps_save_changes()
    {
        BuilderPageViewModel page = new(own, [RunbookSettings.AllFrom(RunbookSettingsTests.File(Chained)).Single()], shelf, Copy);

        page.CopyTeamCommand.Execute(page.Team[0]);

        Assert.AreEqual("Saving changes what steps 3 and 4 wait for, to follow the order of the steps.", page.WaitsChangedText);
        Assert.AreEqual("||Waits for step 1 once saved, not step 2.|Waits for steps 2 and 3 once saved, not step 3.", string.Join('|', page.Steps.Select(step => step.WaitsNote)));
        Assert.AreEqual(("sign-in", "alerts incidents"), (Waits(page, "incidents"), Waits(page, "record")), "The workflow draws what Save writes.");
        Assert.Contains("\"after\": [\n            \"alerts\",\n            \"incidents\"\n          ]", page.CodeText.ReplaceLineEndings("\n"));

        page.SaveCommand.Execute(null);

        RunbookSettings saved = own.Read().Runbooks.Single();
        Assert.AreEqual("sign-in|alerts incidents", $"{string.Join(' ', saved.Steps[2].Basics.After)}|{string.Join(' ', saved.Steps[3].Basics.After)}");
        Assert.AreEqual((false, false, false), (page.HasWaitsChanged, page.Steps[2].HasWaitsNote, page.Steps[3].HasWaitsNote));

        // Saved, the runbook waits as its order gives, so moving a step says nothing more.
        page.DownCommand.Execute(page.Steps[1]);
        Assert.IsFalse(page.HasWaitsChanged);
    }

    // A step waits for the step it runs only if, as the builder writes it: nothing to say there,
    // and nothing once Always is chosen in its place, as for any runbook the builder saved.
    [TestMethod]
    public void A_step_that_waits_for_the_step_it_runs_only_if_says_nothing_of_it()
    {
        own.Keep(RunbookSettings.AllFrom(RunbookSettingsTests.File("""
            {"mine":{"name":"Mine","steps":[
              {"id":"sign-in","kind":"sign-in"},
              {"id":"alerts","kind":"alerts","after":["sign-in"]},
              {"id":"incidents","kind":"incidents","after":["sign-in","alerts"],"only_if":{"step":"alerts","found":"some"}}]}}
            """)));
        BuilderPageViewModel page = Page();
        page.OpenCommand.Execute(page.Mine.Single());
        Assert.AreEqual(("", false), (page.WaitsChangedText, page.IsDirty));

        page.Steps[2].OnlyIfSteps.ChooseCommand.Execute(page.Steps[2].OnlyIfSteps.Choices[0]);

        Assert.AreEqual(("", "sign-in"), (page.WaitsChangedText, Waits(page, "incidents")));
    }

    [TestMethod]
    public void A_step_taken_out_is_not_waited_for_and_a_note_goes_once_save_would_write_what_the_runbook_had()
    {
        BuilderPageViewModel page = new(own, [RunbookSettings.AllFrom(RunbookSettingsTests.File(Chained)).Single()], shelf, Copy);
        page.CopyTeamCommand.Execute(page.Team[0]);

        page.RemoveCommand.Execute(page.Steps[1]);

        Assert.AreEqual(("", "||"), (page.WaitsChangedText, string.Join('|', page.Steps.Select(step => step.WaitsNote))));
    }

    [TestMethod]
    public void Json_typed_that_save_would_write_otherwise_says_so_and_can_show_what_save_writes()
    {
        BuilderPageViewModel page = Page();
        Assert.IsFalse(page.CodeDiffers);

        page.CodeText = /*lang=json,strict*/ """
            {"runbooks":{"typed":{"name":"Typed","steps":[
              {"id":"alerts","kind":"alerts"},
              {"id":"incidents","kind":"incidents","after":["alerts"]},
              {"id":"devices","kind":"devices"}]}}}
            """;

        Assert.IsTrue(page.CodeDiffers);
        Assert.AreEqual("Saving changes what step 2 waits for, to follow the order of the steps.", page.WaitsChangedText);
        Assert.AreEqual("|Doesn't wait for step 1 once saved.|", string.Join('|', page.Steps.Select(step => step.WaitsNote)));

        page.ShowWrittenCommand.Execute(null);
        Assert.IsFalse(page.CodeDiffers);
        Assert.DoesNotContain("\"after\"", page.CodeText);

        page.SaveCommand.Execute(null);
        Assert.AreEqual(RunbookJson.Write([own.Read().Runbooks.Single()]), page.CodeText, "The JSON shown is what Save wrote.");

        // JSON that Save writes as it is says nothing; JSON that can't be read says why instead.
        page.CodeText = page.CodeText.Replace("\"Typed\"", "\"Typed again\"", StringComparison.Ordinal);
        Assert.AreEqual((false, ""), (page.CodeDiffers, page.WaitsChangedText));
        page.CodeText = "{";
        Assert.AreEqual((false, true), (page.CodeDiffers, page.HasCodeProblem));
    }

    [TestMethod]
    public void A_step_that_waited_for_nothing_says_what_it_will_wait_for()
    {
        BuilderPageViewModel page = Page();

        page.CodeText = /*lang=json,strict*/ """
            {"runbooks":{"my-runbook":{"name":"Loose","steps":[
              {"id":"sign-in","kind":"sign-in"},
              {"id":"alerts","kind":"alerts"}]}}}
            """;

        Assert.AreEqual(("Saving changes what step 2 waits for, to follow the order of the steps.", "Waits for step 1 once saved."), (page.WaitsChangedText, page.Steps[1].WaitsNote));
        Assert.IsTrue(page.CodeDiffers);
    }

    [TestMethod]
    public void Json_typed_that_reads_as_one_runbook_becomes_the_blocks_and_the_text_stays_as_typed()
    {
        BuilderPageViewModel page = Page();
        string typed = RunbookJson.Write(Team).Replace("Windows 11 daily checks\",", "Typed by hand\",", StringComparison.Ordinal);

        page.CodeText = typed;

        Assert.AreEqual(("Typed by hand", "sign-in pim updates jira", ""), (page.DraftName, Ids(page), page.CodeProblem));
        Assert.AreSame(typed, page.CodeText);
        Assert.IsTrue(page.IsDirty);
        Assert.IsTrue(page.SaveCommand.CanExecute(null));
        Assert.IsTrue(page.CodeDiffers, "Save writes it under a key made from its name, not the team's.");
        Assert.IsFalse(page.HasWaitsChanged);

        page.SaveCommand.Execute(null);
        RunbookSettings saved = own.Read().Runbooks.Single();
        Assert.AreEqual(("typed-by-hand", "Typed by hand", 4), (saved.Id, saved.Name, saved.Steps.Count));
    }

    [TestMethod]
    public void Json_that_cannot_be_read_says_why_under_the_box_and_keeps_it_from_being_saved()
    {
        BuilderPageViewModel page = Saved("Mine");
        string before = Ids(page);

        page.CodeText = "{ \"runbooks\": { \"mine\": { \"name\": \"Mine\", ";

        Assert.Contains("the JSON editor", page.CodeProblem);
        Assert.AreEqual((before, true, false, false), (Ids(page), page.IsDirty, page.SaveCommand.CanExecute(null), page.ExportCommand.CanExecute(null)));

        page.CodeText = "{ \"runbooks\": { } }";
        Assert.AreEqual("The JSON must hold exactly one runbook. It holds 0.", page.CodeProblem);

        page.CodeText = RunbookJson.Write([.. Team, Team[0] with { Id = "again" }]);
        Assert.AreEqual("The JSON must hold exactly one runbook. It holds 2.", page.CodeProblem);

        page.CodeText = RunbookJson.Write(Team);
        Assert.AreEqual(("", "sign-in pim updates jira"), (page.CodeProblem, Ids(page)));
    }

    [TestMethod]
    public void A_runbook_typed_keeps_the_id_the_builder_gave_it()
    {
        BuilderPageViewModel page = Saved("Mine");

        page.CodeText = RunbookJson.Write(Team);
        page.SaveCommand.Execute(null);

        Assert.AreEqual("mine", own.Read().Runbooks.Single().Id);
        Assert.AreEqual("mine", page.EditingId);
    }

    [TestMethod]
    public void A_change_to_the_blocks_after_typing_writes_the_code_again_from_them()
    {
        BuilderPageViewModel page = Page();
        page.CodeText = "not json";
        Assert.IsTrue(page.HasCodeProblem);

        page.DraftName = "From the blocks";

        Assert.AreEqual("", page.CodeProblem);
        Assert.Contains("\"name\": \"From the blocks\"", page.CodeText);
    }

    [TestMethod]
    public void Export_saves_the_runbook_as_a_file_that_imports_as_it_is()
    {
        Files files = new() { Outcome = SaveOutcome.Saved };
        BuilderPageViewModel page = Page(files);
        page.CodeText = RunbookJson.Write(Team);

        page.ExportCommand.Execute(null);

        FileOffer offer = files.Offered.Single();
        // The team has one of that name, so this one, the person's own, takes the next id.
        Assert.AreEqual(("windows-11-daily-checks-2.json", "Runbook JSON", "json"), (offer.Name, offer.Kind, offer.Extension));
        Assert.Contains("\"version\": 1", offer.Text);
        Assert.AreEqual("Exported Windows 11 daily checks.", toasts.Single().Text);
        Assert.AreEqual(Team.Single().Steps.Count, RunbookSettings.AllFrom(SettingsFile.Parse(offer.Text, "x")).Single().Steps.Count);
    }

    [TestMethod]
    public void An_export_not_written_says_so_and_one_cancelled_says_nothing()
    {
        Files files = new() { Outcome = SaveOutcome.Failed };
        BuilderPageViewModel page = Page(files);
        page.CodeText = RunbookJson.Write(Team);

        page.ExportCommand.Execute(null);
        files.Outcome = SaveOutcome.Cancelled;
        page.ExportCommand.Execute(null);

        Assert.AreEqual("Couldn't export Windows 11 daily checks to that location. Choose another folder.", toasts.Single().Text);
        Assert.IsTrue(toasts.Single().IsFailure);
    }

    [TestMethod]
    public void A_runbook_imported_opens_not_saved_and_is_not_kept_or_put_on_the_rail_until_saved()
    {
        Files files = new();
        string path = files.Write("from-a-colleague.json", RunbookJson.Write(Team, version: true));
        BuilderPageViewModel page = Page(files);
        page.DraftName = "Mine";
        page.AddCommand.Execute(Block("sign-in"));
        page.SaveCommand.Execute(null);
        toasts.Clear();
        shelf.Put.Clear();
        files.Chosen = [path];

        page.ImportCommand.Execute(null);

        Assert.AreEqual(("Windows 11 daily checks", null, true), (page.DraftName, page.EditingId, page.IsDirty));
        Assert.AreEqual("Imported Windows 11 daily checks from from-a-colleague.json. Review it, then save.", toasts.Single().Text);
        Assert.AreEqual("mine", own.Read().Runbooks.Single().Id);
        Assert.IsEmpty(shelf.Put);

        page.SaveCommand.Execute(null);
        Assert.AreEqual("mine windows-11-daily-checks-2", string.Join(' ', own.Read().Runbooks.Select(runbook => runbook.Id)));
    }

    [TestMethod]
    public void Importing_over_changes_not_saved_asks_first()
    {
        Files files = new();
        files.Chosen = [files.Write("team.json", RunbookJson.Write(Team))];
        BuilderPageViewModel page = Page(files);
        page.DraftName = "Half done";

        page.ImportCommand.Execute(null);
        Assert.AreEqual(("Half done", true), (page.DraftName, page.HasUnsaved));

        page.DiscardCommand.Execute(null);
        Assert.AreEqual("Windows 11 daily checks", page.DraftName);
    }

    [TestMethod]
    public void A_file_that_is_not_one_runbook_is_refused_with_its_name_and_the_builder_is_left_alone()
    {
        Files files = new();
        files.Chosen = [files.Write("notes.json", "{ \"runbooks\": 7 }")];
        BuilderPageViewModel page = Page(files);

        page.ImportCommand.Execute(null);

        Assert.StartsWith("notes.json isn't a valid runbook: ", toasts.Single().Text);
        Assert.IsTrue(toasts.Single().IsFailure);
        Assert.AreEqual(("", false), (page.DraftName, page.IsDirty));
    }

    [TestMethod]
    public void Nothing_is_imported_when_the_dialog_is_closed_and_a_file_gone_says_it_could_not_be_read()
    {
        Files files = new();
        BuilderPageViewModel page = Page(files);

        page.ImportCommand.Execute(null);
        Assert.IsEmpty(toasts);

        files.Chosen = [Path.Join(files.Folder, "gone.json")];
        page.ImportCommand.Execute(null);
        Assert.StartsWith("Couldn't read gone.json: ", toasts.Single().Text);
    }

    [TestMethod]
    public void Without_the_dialogs_there_is_no_export_or_import()
    {
        BuilderPageViewModel page = Page();
        page.CodeText = RunbookJson.Write(Team);

        Assert.AreEqual((false, false, false), (page.HasFiles, page.ExportCommand.CanExecute(null), page.ImportCommand.CanExecute(null)));
    }

    [TestMethod]
    public void A_hunt_step_can_name_a_workspace_to_run_in_and_one_that_names_none_keeps_it_from_being_saved()
    {
        BuilderPageViewModel page = Page();
        page.DraftName = "Sentinel sign-ins";
        page.AddCommand.Execute(Block("hunt"));
        HuntStepViewModel hunt = (HuntStepViewModel)page.Selected!;
        hunt.Name = "Failed sign-ins";
        hunt.Query = "SigninLogs\n| where ResultType != 0";

        hunt.Workspace = "law soc";
        Assert.AreEqual(("Step 1: Workspace isn't a valid workspace name, resource ID or workspace ID. Select one from the list.", false), (page.ProblemText, page.SaveCommand.CanExecute(null)));

        hunt.Workspace = "law-soc";
        Assert.AreEqual(("", "SigninLogs · in law-soc · last 24 hours · expects no results"), (page.ProblemText, hunt.Summary));
        Assert.Contains("\"workspace\": \"law-soc\"", page.CodeText);

        page.SaveCommand.Execute(null);

        HuntStepSettings saved = (HuntStepSettings)own.Read().Runbooks.Single().Steps.Single();
        Assert.AreEqual("law-soc", new HuntStepViewModel("again", saved).Workspace);
    }

    // A query from Hunting goes at the end, whichever step is chosen, as the person cannot see that
    // from Hunting, and is chosen itself so its name is the next thing to fill in.
    [TestMethod]
    public void A_query_from_hunting_is_added_at_the_end_as_a_hunt_step_with_its_window_and_workspace()
    {
        BuilderPageViewModel page = Page();
        page.AddCommand.Execute(Block("sign-in"));
        page.AddCommand.Execute(Block("incidents"));
        page.ChooseCommand.Execute(page.Steps[0]);

        page.AddHunt("SigninLogs\n| take 5", HuntWindow.LastWeek, "law-soc");

        HuntStepViewModel hunt = (HuntStepViewModel)page.Selected!;
        Assert.AreSame(page.Steps[^1], hunt);
        Assert.AreEqual(("SigninLogs\n| take 5", HuntWindows.Name(HuntWindow.LastWeek), "law-soc"), (hunt.Query, hunt.Window.Value, hunt.Workspace));
        Assert.AreEqual("none", hunt.Expect.Value, "A hunt from Hunting expects no results, as a new one does.");

        page.AddHunt("DeviceInfo | take 1", HuntWindow.LastHour, null);
        Assert.AreEqual((HuntWindows.Name(HuntWindow.LastHour), string.Empty), (((HuntStepViewModel)page.Selected!).Window.Value, ((HuntStepViewModel)page.Selected!).Workspace));
        Assert.AreEqual((string.Empty, string.Empty), (page.Selected!.Name, page.Selected.Purpose), "A query typed on Hunting is named here.");

        // One from the library comes with its name and description.
        page.AddHunt("DeviceEvents | take 5", HuntWindow.LastMonth, null, "New local administrators", "Finds accounts added to a local Administrators group.");
        Assert.AreEqual(("New local administrators", "Finds accounts added to a local Administrators group."), (page.Selected!.Name, page.Selected.Purpose));
        Assert.AreEqual(5, page.Steps.Count);
        Assert.ThrowsExactly<ArgumentNullException>(() => page.AddHunt(null!, HuntWindow.LastDay, null));
    }

    // The login step: added, it is set to the profile that is open and the JSON says so; opened
    // again or typed as JSON, it is as written and never moved to the open profile.
    [TestMethod]
    public void A_sign_in_added_is_set_to_the_open_profile_and_a_runbook_opened_or_typed_keeps_the_one_it_has()
    {
        BuilderLists lists = new(profiles: [new PickOption("soc", "soc", "Azure CLI"), new PickOption("lab", "lab", "Interactive")], openProfile: "soc");
        BuilderPageViewModel page = new(own, Team, shelf, Copy, lists: lists) { DraftName = "Morning" };

        page.AddCommand.Execute(Block("sign-in"));

        SignInStepViewModel signIn = (SignInStepViewModel)page.Selected!;
        Assert.AreEqual(("soc", "", true), (signIn.Profile, page.ProblemText, page.SaveCommand.CanExecute(null)));
        Assert.Contains("\"kind\": \"sign-in\",\n          \"profile\": \"soc\"", page.CodeText.ReplaceLineEndings("\n"));

        signIn.ProfileField.Chosen = signIn.ProfileField.Choices[0];

        Assert.DoesNotContain("\"profile\"", page.CodeText);

        signIn.ProfileField.Chosen = signIn.ProfileField.Choices[2];
        page.SaveCommand.Execute(null);

        Assert.AreEqual("lab", ((SignInStepSettings)own.Read().Runbooks.Single().Steps[0]).Profile);

        page.NewCommand.Execute(null);
        page.OpenCommand.Execute(page.Mine.Single());

        SignInStepViewModel opened = (SignInStepViewModel)page.Steps[0];
        Assert.AreEqual(("lab", "Runs on lab only. Lists on this page are read from the open profile, soc.", false), (opened.Profile, opened.ProfileNote, page.IsDirty));

        page.CodeText = page.CodeText.Replace("\"profile\": \"lab\"", "\"profile\": \"elsewhere\"", StringComparison.Ordinal);

        SignInStepViewModel typed = (SignInStepViewModel)page.Steps[0];
        Assert.AreEqual(("elsewhere", "Not in the settings file", ""), (typed.Profile, typed.ProfileField.Chosen!.Detail, page.ProblemText));
        SpokenLines.AssertEachSaysWhatItIs(page);
    }

    // A button that does nothing when pressed should not look as if it would.
    [TestMethod]
    public void Move_up_and_move_down_are_off_where_a_step_has_nowhere_to_go()
    {
        BuilderPageViewModel page = Page();
        page.AddCommand.Execute(Block("sign-in"));
        page.AddCommand.Execute(Block("incidents"));
        page.AddCommand.Execute(Block("alerts"));
        (BuilderStepViewModel signIn, BuilderStepViewModel incidents, BuilderStepViewModel alerts) = (page.Steps[0], page.Steps[1], page.Steps[2]);

        Assert.AreEqual((false, false), (page.UpCommand.CanExecute(signIn), page.DownCommand.CanExecute(signIn)), "A sign-in stays first.");
        Assert.AreEqual((false, true), (page.UpCommand.CanExecute(incidents), page.DownCommand.CanExecute(incidents)), "Nothing goes above the sign-in.");
        Assert.AreEqual((true, false), (page.UpCommand.CanExecute(alerts), page.DownCommand.CanExecute(alerts)));
        Assert.AreEqual((false, false), (page.UpCommand.CanExecute(null), page.DownCommand.CanExecute(null)));
        Assert.AreEqual((false, false), (page.UpCommand.CanExecute(new PlainStepViewModel(Block("pim-read"), "elsewhere")), page.DownCommand.CanExecute(new PlainStepViewModel(Block("pim-read"), "elsewhere"))));

        int up = 0;
        int down = 0;
        page.UpCommand.CanExecuteChanged += (_, _) => up++;
        page.DownCommand.CanExecuteChanged += (_, _) => down++;
        page.DownCommand.Execute(incidents);

        Assert.AreEqual("sign-in alerts incidents", Ids(page));
        Assert.IsGreaterThan(0, up);
        Assert.IsGreaterThan(0, down);
        Assert.AreEqual((true, false), (page.UpCommand.CanExecute(incidents), page.DownCommand.CanExecute(incidents)));

        // Without a sign-in the first step is the top.
        page.RemoveCommand.Execute(signIn);

        Assert.AreEqual((false, true), (page.UpCommand.CanExecute(alerts), page.DownCommand.CanExecute(alerts)));
    }

    // A card's heading is a button: pressed, it opens its step and closes the one that was open; pressed again, it closes.
    [TestMethod]
    public void A_cards_heading_pressed_opens_its_step_and_pressed_again_closes_it()
    {
        BuilderPageViewModel page = Page();
        page.AddCommand.Execute(Block("incidents"));
        page.AddCommand.Execute(Block("alerts"));
        (BuilderStepViewModel incidents, BuilderStepViewModel alerts) = (page.Steps[0], page.Steps[1]);
        Assert.AreSame(alerts, page.Selected);

        incidents.IsSelected = true;

        Assert.AreSame(incidents, page.Selected);
        Assert.AreEqual((true, false), (incidents.IsSelected, alerts.IsSelected));

        incidents.IsSelected = false;

        Assert.IsNull(page.Selected);

        // A step taken out is no longer listened to.
        page.RemoveCommand.Execute(incidents);
        incidents.IsSelected = true;

        Assert.IsNull(page.Selected);
        Assert.AreEqual("1. Check alerts, Unresolved alerts, high · last 24 hours · expects no results", alerts.HeaderName);
    }

    // The reason is said where the button is: a greyed button alone leaves the person guessing.
    [TestMethod]
    public void Add_input_says_why_it_is_off()
    {
        BuilderPageViewModel page = Page();
        page.OpenAskCommand.Execute(null);
        List<string?> said = [];
        page.PropertyChanged += (_, e) => said.Add(e.PropertyName);
        Assert.AreEqual((string.Empty, false, true), (page.InputProblem, page.HasInputProblem, page.AddInputCommand.CanExecute(null)));

        page.InputName = "2nd device";

        Assert.AreEqual(("Use letters, digits and underscores, starting with a letter. KQL keywords can't be used.", true, false), (page.InputProblem, page.HasInputProblem, page.AddInputCommand.CanExecute(null)));
        Assert.Contains(nameof(BuilderPageViewModel.InputProblem), said);

        page.InputName = "where";

        Assert.AreEqual("Use letters, digits and underscores, starting with a letter. KQL keywords can't be used.", page.InputProblem);

        page.InputName = " ";

        Assert.AreEqual((string.Empty, false), (page.InputProblem, page.AddInputCommand.CanExecute(null)), "Nothing typed yet: the empty box says enough.");

        page.InputName = "device";
        page.AddInputCommand.Execute(null);
        page.OpenAskCommand.Execute(null);
        page.InputName = "device";

        Assert.AreEqual(("device is already used in this runbook.", false), (page.InputProblem, page.AddInputCommand.CanExecute(null)));
        Assert.AreEqual("Input type: Device", page.InputKinds.Choices[0].Spoken);
    }

    // The lists are the open profile's. A step is told which profile its runbook runs on before
    // it is given them, and again when the sign-in is set to another.
    [TestMethod]
    public void Each_step_is_told_the_profile_its_runbook_runs_on_and_a_step_taken_out_lets_go_of_the_lists()
    {
        int reads = 0;
        BuilderLists lists = new(
            workspaces: _ =>
            {
                reads++;
                return Task.FromResult(new PickRead([new PickOption("law-a", "law-a", "rg-soc")]));
            },
            profiles: [new PickOption("soc", "soc", "Azure CLI"), new PickOption("lab", "lab", "Interactive")],
            openProfile: "soc");
        BuilderPageViewModel page = new(own, Team, shelf, Copy, lists: lists) { DraftName = "Morning" };
        page.AddCommand.Execute(Block("sign-in"));
        page.AddCommand.Execute(Block("hunt"));
        SignInStepViewModel signIn = (SignInStepViewModel)page.Steps[0];
        HuntStepViewModel hunt = (HuntStepViewModel)page.Steps[1];
        hunt.Name = "Hunt";
        hunt.Query = "Heartbeat";

        Assert.AreEqual((string.Empty, string.Empty), (hunt.WorkspaceField.StatusText, signIn.Warning));

        signIn.ProfileField.Chosen = signIn.ProfileField.Choices.Single(choice => choice.Value == "lab");

        Assert.AreEqual("Read from soc. This runbook runs on lab.", hunt.WorkspaceField.StatusText);
        Assert.AreEqual(("Runs on lab only. Lists on this page are read from the open profile, soc.", true), (signIn.Warning, signIn.HasWarning));

        // A step added to it is told before it is given the lists.
        page.AddCommand.Execute(Block("ingestion"));
        IngestionStepViewModel tables = (IngestionStepViewModel)page.Steps[2];

        Assert.AreEqual((string.Empty, "Read from soc. This runbook runs on lab.", string.Empty), (tables.Workspace, tables.WorkspaceField.StatusText, page.ProblemText));

        signIn.ProfileField.Chosen = signIn.ProfileField.Choices[0];

        Assert.AreEqual((string.Empty, string.Empty), (hunt.WorkspaceField.StatusText, signIn.Warning));

        // Taken out, or put away when another runbook is opened, a step no longer hears the lists.
        page.RemoveCommand.Execute(hunt);
        page.NewCommand.Execute(null);
        page.DiscardCommand.Execute(null);

        Assert.AreEqual((false, false, 1), (hunt.WorkspaceField.HasList, tables.WorkspaceField.HasList, reads));
    }

    // A list read later can change what stops the save. The runbook itself has not changed.
    [TestMethod]
    public void A_list_read_after_a_runbook_is_opened_checks_it_again_without_marking_it_as_changed()
    {
        TaskCompletionSource<PickRead> types = new();
        BuilderLists lists = new(
            projects: _ => Task.FromResult(new PickRead([new PickOption("SOC", "SOC", "Security Operations")])),
            issues: _ => Task.FromResult(new PickRead([])),
            issueTypes: (_, _) => types.Task);
        RunbookSettings saved = RunbookSettings.AllFrom(RunbookSettingsTests.File("""{"d":{"name":"D","steps":[{"id":"alerts","kind":"alerts"},{"id":"raise","kind":"jira-issue","after":["alerts"],"project":"SOC","type":"Epic"}]}}""")).Single();
        own.Keep([saved]);
        BuilderPageViewModel page = new(own, Team, shelf, Copy, lists: lists);
        page.OpenCommand.Execute(page.Mine.Single());
        string code = page.CodeText;

        Assert.AreEqual((string.Empty, false), (page.ProblemText, page.IsDirty));

        types.SetResult(new PickRead([new PickOption("Task", "Task", string.Empty), new PickOption("Incident", "Incident", string.Empty)]));

        Assert.AreEqual(("Step 2: SOC has no issue type Epic. Select another issue type.", false, code), (page.ProblemText, page.IsDirty, page.CodeText));
        Assert.AreEqual("Epic", ((JiraIssueStepViewModel)page.Steps[1]).Type, "What the runbook says is kept until the person picks another.");
    }

    // A copy goes straight after its step: a new id, its settings, a copy's name, and the step it
    // runs only if, which is before both. A hunt keeps the columns it is given by a step before it.
    [TestMethod]
    public void A_step_duplicated_goes_after_it_with_a_new_id_its_settings_and_a_copys_name()
    {
        BuilderPageViewModel page = Page();
        page.DraftName = "Chain";
        page.AddCommand.Execute(Block("sign-in"));
        page.AddCommand.Execute(Block("alerts"));
        page.AddCommand.Execute(Block("hunt"));
        HuntStepViewModel deep = (HuntStepViewModel)page.Selected!;
        deep.Name = "Deep";
        deep.Purpose = "Looks deeper.";
        deep.UseName = "ids";
        deep.AddUseCommand.Execute(null);
        deep.Query = "AlertEvidence\n| where AlertId in (ids)";
        deep.Workspace = "law-soc";
        deep.Window.ChooseCommand.Execute(deep.Window.Choices.Single(choice => choice.Value == HuntWindows.Name(HuntWindow.LastWeek)));
        deep.OnlyIfSteps.ChooseCommand.Execute(deep.OnlyIfSteps.Choices.Single(choice => choice.Value == "alerts"));
        page.AddCommand.Execute(Block("jira"));
        ((JiraRecordStepViewModel)page.Selected!).Issue = "OPS-123";
        Assert.AreEqual((true, false, false), (page.DuplicateCommand.CanExecute(deep), page.DuplicateCommand.CanExecute(page.Steps[0]), page.DuplicateCommand.CanExecute(null)), "A runbook has one sign-in.");
        Assert.AreEqual("Duplicate Deep", deep.DuplicateName);

        page.DuplicateCommand.Execute(deep);

        HuntStepViewModel copy = (HuntStepViewModel)page.Selected!;
        Assert.AreEqual("sign-in alerts hunt hunt-2 jira", Ids(page));
        Assert.AreEqual(("Deep (copy)", "Looks deeper."), (copy.Name, copy.Purpose));
        Assert.AreEqual((deep.Query, deep.Workspace, deep.Window.Value, deep.Expect.Value), (copy.Query, copy.Workspace, copy.Window.Value, copy.Expect.Value));
        Assert.AreEqual(new StepCondition("alerts", StepTest.FoundSome), copy.Condition());
        Assert.AreEqual(new HuntUse("alerts", deep.Uses.Single().Use.Column, "ids"), copy.Uses.Single().Use);
        Assert.AreEqual((string.Empty, true), (page.ProblemText, page.IsDirty));
        Assert.AreEqual("alerts hunt hunt-2", Waits(page, "jira"), "The record waits for the copy too, as for any check before it.");

        // Moved above the step it asked about, a step's condition and columns no longer ask about a
        // step before it: its copy runs always, given nothing.
        page.UpCommand.Execute(deep);
        page.DuplicateCommand.Execute(deep);

        HuntStepViewModel moved = (HuntStepViewModel)page.Steps[2];
        Assert.AreEqual(("sign-in hunt hunt-3 alerts hunt-2 jira", "Deep (copy)"), (Ids(page), moved.Name));
        Assert.AreEqual((null, 0), (moved.Condition(), moved.Uses.Count));
        Assert.AreSame(moved, page.Selected);
        page.DuplicateCommand.Execute(new PlainStepViewModel(Block("pim-read"), "elsewhere"));
        Assert.HasCount(6, page.Steps, "A step not in the runbook is not copied.");
    }

    // One of the person's own runbooks copied opens as a team runbook's copy does: a copy's name,
    // not saved, and saved under an id of its own. Changes not saved are asked about first.
    [TestMethod]
    public void An_own_runbook_copied_opens_unsaved_under_a_copys_name_and_saves_as_a_new_one()
    {
        own.Keep([.. Team.Select(runbook => runbook with { Id = "mine", Name = "Mine" })]);
        BuilderPageViewModel page = Page();
        page.OpenCommand.Execute(page.Mine.Single());

        page.CopyMineCommand.Execute(page.Mine.Single());

        Assert.AreEqual(("Mine (copy)", null, true, false), (page.DraftName, page.EditingId, page.IsDirty, page.IsSaved));
        Assert.AreEqual(("sign-in pim updates jira", false), (Ids(page), page.Mine.Single().IsOpen));
        page.SaveCommand.Execute(null);
        Assert.AreEqual("mine mine-copy", string.Join(' ', own.Read().Runbooks.Select(runbook => runbook.Id)));
        Assert.AreEqual("Mine", own.Read().Runbooks[0].Name, "The runbook copied is left as it was.");

        // The rail's menu copies one here; changes not saved are asked about first.
        page.DraftPurpose = "Changed";
        Assert.IsTrue(page.Copy("runs/mine"));
        Assert.AreEqual(("Mine (copy) has unsaved changes.", "mine-copy"), (page.UnsavedText, page.EditingId));
        page.DiscardCommand.Execute(null);
        Assert.AreEqual(("Mine (copy)", null, true), (page.DraftName, page.EditingId, page.IsDirty));
        Assert.IsFalse(page.Copy("runs/not-mine"));
        page.CopyMineCommand.Execute(null);
        Assert.AreEqual("Mine (copy)", page.DraftName);
    }

    // Remove can be undone, once: the step goes back where it was with its settings, and a step that
    // runs only if it asks about it again. The page says so beside Undo, and so does a note.
    [TestMethod]
    public void A_step_removed_is_put_back_where_it_was_with_its_settings_and_the_conditions_that_ask_about_it()
    {
        BuilderPageViewModel page = Page();
        page.DraftName = "Chain";
        page.AddCommand.Execute(Block("sign-in"));
        page.AddCommand.Execute(Block("alerts"));
        AlertsStepViewModel alerts = (AlertsStepViewModel)page.Selected!;
        alerts.Name = "Queue";
        page.AddCommand.Execute(Block("approvals"));
        BuilderStepViewModel approvals = page.Selected!;
        approvals.OnlyIfSteps.ChooseCommand.Execute(approvals.OnlyIfSteps.Choices.Single(choice => choice.Value == "alerts"));
        string code = page.CodeText;
        Assert.AreEqual((false, false, string.Empty), (page.HasRemoved, page.UndoRemoveCommand.CanExecute(null), page.UndoName));

        page.RemoveCommand.Execute(alerts);

        Assert.AreEqual(("Removed Queue.", "Undo removing Queue", true), (page.RemovedText, page.UndoName, page.UndoRemoveCommand.CanExecute(null)));
        Assert.StartsWith("Step 2: ", page.ProblemText, "What runs only if it asks about a step that's gone.");
        ToastEventArgs note = toasts[^1];
        Assert.AreEqual(("Removed Queue.", true), (note.Text, note.Undo!.CanExecute(null)));

        page.UndoRemoveCommand.Execute(null);

        Assert.AreEqual("sign-in alerts approvals", Ids(page));
        Assert.AreSame(alerts, page.Steps[1]);
        Assert.AreSame(alerts, page.Selected);
        Assert.AreEqual(("Queue", string.Empty, code), (alerts.Name, page.ProblemText, page.CodeText));
        Assert.AreEqual(new StepCondition("alerts", StepTest.FoundSome), approvals.Condition());
        Assert.AreEqual((false, false, false), (page.HasRemoved, page.UndoRemoveCommand.CanExecute(null), note.Undo.CanExecute(null)));
        SpokenLines.AssertEachSaysWhatItIs(page);

        // One level: another remove takes the place of the first, whose note's Undo goes off. The id
        // of the step removed stays its own while it can be put back.
        page.RemoveCommand.Execute(alerts);
        ToastEventArgs first = toasts[^1];
        page.AddCommand.Execute(Block("alerts"));
        Assert.AreEqual("sign-in approvals alerts-2", Ids(page));
        page.RemoveCommand.Execute(page.Steps[2]);
        Assert.AreEqual((false, "Removed Check alerts."), (first.Undo!.CanExecute(null), page.RemovedText));
        toasts[^1].Undo!.Execute(null);
        Assert.AreEqual(("sign-in approvals alerts-2", false), (Ids(page), page.HasRemoved));

        // A sign-in goes back first; once another is added it can't go back, and Undo goes.
        page.RemoveCommand.Execute(page.Steps[0]);
        page.UndoRemoveCommand.Execute(null);
        Assert.AreEqual("sign-in approvals alerts-2", Ids(page));
        page.RemoveCommand.Execute(page.Steps[0]);
        page.AddCommand.Execute(Block("sign-in"));
        Assert.AreEqual(("sign-in approvals alerts-2", false, false), (Ids(page), page.HasRemoved, page.UndoRemoveCommand.CanExecute(null)));

        // Opening another runbook lets go of the step removed.
        page.RemoveCommand.Execute(page.Steps[1]);
        ToastEventArgs last = toasts[^1];
        page.NewCommand.Execute(null);
        page.DiscardCommand.Execute(null);
        Assert.AreEqual((false, false, 0), (page.HasRemoved, last.Undo!.CanExecute(null), page.Steps.Count));
        last.Undo.Execute(null);
        Assert.IsEmpty(page.Steps);
    }

    // A hunt from the library fills in its card: name, description, query, time range and
    // workspace, to change as any other. A query typed is asked about before it is replaced, and
    // kept if the person says so; one the library has, unchanged, is not asked about.
    [TestMethod]
    public void A_hunt_from_the_library_fills_in_its_card_and_asks_before_it_replaces_a_query_typed()
    {
        BuilderPageViewModel page = new(own, Team, shelf, Copy, library: Hunts) { DraftName = "Library" };
        page.AddCommand.Execute(Block("hunt"));
        HuntStepViewModel hunt = (HuntStepViewModel)page.Selected!;
        Assert.AreEqual((true, null, false), (hunt.HasLibrary, hunt.LibraryField.Chosen, hunt.IsAskingReplace));
        Assert.AreEqual(
            "New local administrators, Finds accounts added to a local Administrators group.|Devices behind on updates, Runbook: Windows 11 daily checks|Admins added, The daily checks' own.",
            string.Join('|', hunt.LibraryField.Choices));

        hunt.LibraryField.Chosen = hunt.LibraryField.Choices[1];

        Assert.AreEqual(("Devices behind on updates", string.Empty, Hunts.Entries[1].StepQuery, "law-soc"), (hunt.Name, hunt.Purpose, hunt.Query, hunt.Workspace));
        Assert.AreEqual((HuntWindows.Name(HuntWindow.LastWeek), "none"), (hunt.Window.Value, hunt.Expect.Value));
        Assert.AreSame(Hunts.Entries[1], hunt.LibraryField.Chosen!.Item);

        hunt.LibraryField.Chosen = hunt.LibraryField.Choices[0];
        Assert.AreEqual(("New local administrators", "Finds accounts added to a local Administrators group.", HuntWindows.Name(HuntWindow.LastDay), string.Empty, false), (hunt.Name, hunt.Purpose, hunt.Window.Value, hunt.Workspace, hunt.IsAskingReplace));

        hunt.Query += "\n| take 10";
        Assert.IsNull(hunt.LibraryField.Chosen, "The query is no longer the library's.");
        hunt.LibraryField.Chosen = hunt.LibraryField.Choices[1];

        Assert.AreEqual((true, "Replace the query in this step with Devices behind on updates?"), (hunt.IsAskingReplace, hunt.ReplaceText));
        Assert.AreEqual(("New local administrators", true), (hunt.Name, hunt.Query.EndsWith("| take 10", StringComparison.Ordinal)));
        Assert.AreSame(Hunts.Entries[1], hunt.LibraryField.Chosen!.Item, "The box shows the hunt picked while it asks.");
        hunt.KeepQueryCommand.Execute(null);
        Assert.AreEqual((false, string.Empty, null), (hunt.IsAskingReplace, hunt.ReplaceText, hunt.LibraryField.Chosen));
        Assert.IsTrue(hunt.Query.EndsWith("| take 10", StringComparison.Ordinal));
        hunt.ReplaceCommand.Execute(null);
        Assert.AreEqual("New local administrators", hunt.Name, "Nothing is asked, so nothing is replaced.");

        hunt.LibraryField.Chosen = hunt.LibraryField.Choices[1];
        hunt.ReplaceCommand.Execute(null);

        Assert.AreEqual((false, "Devices behind on updates", Hunts.Entries[1].StepQuery), (hunt.IsAskingReplace, hunt.Name, hunt.Query));
        Assert.AreEqual(string.Empty, page.ProblemText);
        SpokenLines.AssertEachSaysWhatItIs(page);
        page.SaveCommand.Execute(null);
        HuntStepSettings saved = (HuntStepSettings)own.Read().Runbooks.Single().Steps.Single();
        Assert.AreEqual(("Devices behind on updates", "law-soc", HuntWindow.LastWeek, Hunts.Entries[1].StepQuery), (saved.Basics.Name, saved.Workspace?.Value, saved.Window, saved.Query));
        BuilderPageViewModel plain = Page();
        plain.AddCommand.Execute(Block("hunt"));
        Assert.IsFalse(((HuntStepViewModel)plain.Selected!).HasLibrary, "Without a library, a hunt's card offers none.");
    }

    // Each runbook to start from opens as any runbook does, not saved, and waits as its order gives,
    // with nothing wrong but what is left to pick: a role, an issue, a project, and the query of a
    // hunt the library has none for. Its hunts are the library's where it has them, the team's first.
    [TestMethod]
    public void Each_runbook_to_start_from_opens_unsaved_with_nothing_left_to_do_but_its_picks()
    {
        BuilderPageViewModel page = new(own, Team, shelf, Copy, library: Hunts);
        List<string> left = [];
        Assert.AreEqual("Morning check|Device investigation|Weekly check|Shift handover", string.Join('|', page.Starts));
        Assert.AreEqual("Start from Morning check", page.Starts[0].StartName);

        foreach (StartingShape shape in page.Starts)
        {
            page.NewCommand.Execute(null);
            page.DiscardCommand.Execute(null);
            Assert.AreEqual((true, true), (page.ShowsStarts, page.StartFromCommand.CanExecute(shape)));

            page.StartFromCommand.Execute(shape);

            Assert.AreEqual((shape.Name, shape.Purpose, null, true, false), (page.DraftName, page.DraftPurpose, page.EditingId, page.IsDirty, page.ShowsStarts));
            Assert.AreEqual(string.Empty, page.WaitsChangedText, shape.Name);
            left.Add($"{shape.Name}: {FillPicks(page)}");
            Assert.AreEqual((string.Empty, true), (page.ProblemText, page.SaveCommand.CanExecute(null)), shape.Name);
        }

        Assert.AreEqual(
            "Morning check: Step 2: Role is required. Step 5: Query is required. Step 7: Issue is required.|"
            + "Device investigation: Step 2: Query is required. Step 3: Query is required. Step 4: Query is required. Step 5: Project is required.|"
            + "Weekly check: Step 6: Issue is required.|"
            + "Shift handover: ",
            string.Join('|', left));
    }

    // The morning check's hunts as the library has them: a team's own before a runbook's of one id,
    // and a runbook's as its step holds it, in its workspace.
    [TestMethod]
    public void A_runbook_started_from_takes_the_librarys_hunts_and_keeps_what_was_typed()
    {
        BuilderPageViewModel page = new(own, Team, shelf, Copy, library: Hunts) { DraftName = "Laptop look", InputName = "seen" };
        page.AddInputCommand.Execute(null);

        page.StartFromCommand.Execute(page.Starts[1]);

        Assert.AreEqual(("Laptop look", "Asks for a device at Run, runs three hunts on it and creates a Jira issue if it's missing security updates."), (page.DraftName, page.DraftPurpose));
        Assert.AreEqual("seen device", string.Join(' ', page.Inputs.Select(input => input.Input.Name)));
        Assert.AreEqual("sign-in fixes processes events raise", Ids(page));
        Assert.AreEqual(new StepCondition("fixes", StepTest.FoundSome), page.Steps[4].Condition());
        Assert.AreEqual((false, false), (page.ShowsStarts, page.StartFromCommand.CanExecute(page.Starts[0])));
        page.StartFromCommand.Execute(page.Starts[0]);
        page.StartFromCommand.Execute(null);
        Assert.AreEqual("sign-in fixes processes events raise", Ids(page), "Never over steps.");

        page.NewCommand.Execute(null);
        page.DiscardCommand.Execute(null);
        page.StartFromCommand.Execute(page.Starts[0]);
        HuntStepViewModel updates = (HuntStepViewModel)page.Steps[3];
        HuntStepViewModel admins = (HuntStepViewModel)page.Steps[5];
        Assert.AreEqual(("Devices behind on updates", Hunts.Entries[1].StepQuery, "law-soc", HuntWindows.Name(HuntWindow.LastWeek), "any"), (updates.Name, updates.Query, updates.Workspace, updates.Window.Value, updates.Expect.Value));
        Assert.AreEqual(("New local administrators", Hunts.Entries[0].Query, "none"), (admins.Name, admins.Query, admins.Expect.Value));
        Assert.AreEqual(("Real-time protection off", string.Empty), (page.Steps[4].Name, ((HuntStepViewModel)page.Steps[4]).Query));
        Assert.AreEqual((string.Empty, string.Empty), (((PimStepViewModel)page.Steps[1]).Role, ((SignInStepViewModel)page.Steps[0]).Profile), "Nothing of a tenant's is chosen.");

        // Once saved, a runbook is never started again, even with its steps taken out.
        ((PimStepViewModel)page.Steps[1]).Role = "Security Reader";
        ((HuntStepViewModel)page.Steps[4]).Query = "DeviceTvmSecureConfigurationAssessment\n| where IsCompliant == 0";
        ((JiraRecordStepViewModel)page.Steps[6]).Issue = "OPS-123";
        page.SaveCommand.Execute(null);
        while (page.Steps.Count > 0)
        {
            page.RemoveCommand.Execute(page.Steps[^1]);
        }

        Assert.AreEqual((false, false), (page.ShowsStarts, page.StartFromCommand.CanExecute(page.Starts[0])));
    }

    // By what each step does: Run step for one that only reads, Preview step for one that changes
    // something, and neither for the sign-in or a manual check. With no profile open, none.
    [TestMethod]
    public void Each_card_offers_run_step_or_preview_step_by_what_its_step_does()
    {
        using TryTenant tenant = new();
        BuilderPageViewModel page = Page(trials: tenant.Trials);
        string[] kinds = ["sign-in", "pim", "pim-read", "hunt", "incidents", "alerts", "devices", "expiry", "approvals", "ingestion", "defender-for-cloud", "manual", "jira-check", "jira", "jira-issue"];
        foreach (string kind in kinds)
        {
            page.AddCommand.Execute(Block(kind));
        }

        // The manual check and the Jira steps with no issue or project yet can't be built: until they
        // can, what they do isn't known, and nothing is offered.
        Assert.AreEqual(
            "sign-in:|pim:Preview step|pim-read:Run step|hunt:Run step|incidents:Run step|alerts:Run step|devices:Run step|expiry:Run step|approvals:Run step|ingestion:Run step|defender-for-cloud:Run step|manual:|jira-check:Run step|jira:|jira-issue:",
            Offered(page));
        ((ManualStepViewModel)page.Steps[11]).Instructions = "Open the SOC mailbox.";
        ((JiraRecordStepViewModel)page.Steps[13]).Issue = "OPS-123";
        ((JiraIssueStepViewModel)page.Steps[14]).Project = "SOC";
        ((HuntStepViewModel)page.Steps[3]).Name = "Devices behind on updates";

        Assert.AreEqual("manual:|jira-check:Run step|jira:Preview step|jira-issue:Preview step", string.Join('|', Offered(page).Split('|')[11..]));
        Assert.AreEqual(("Run step Devices behind on updates", $"Preview step {page.Steps[1].Title}"), (page.Steps[3].TrialName, page.Steps[1].TrialName));

        BuilderPageViewModel without = Page();
        without.AddCommand.Execute(Block("incidents"));
        Assert.AreEqual((false, false), (without.Steps[0].CanBeTried, without.TryStepCommand.CanExecute(without.Steps[0])));

        static string Offered(BuilderPageViewModel page) => string.Join('|', page.Steps.Select(step => $"{step.Kind}:{(step.CanBeTried ? step.TrialText : string.Empty)}"));
    }

    // The card's errors come first: while it has one, the button is off and says why.
    [TestMethod]
    public void Run_step_is_off_while_the_card_has_an_error_and_its_tooltip_says_which()
    {
        using TryTenant tenant = new();
        BuilderPageViewModel page = Page(trials: tenant.Trials);
        page.DraftName = "Look";
        page.AddCommand.Execute(Block("hunt"));
        HuntStepViewModel hunt = (HuntStepViewModel)page.Selected!;

        Assert.AreEqual((true, false, "Step 1: Name is required."), (hunt.CanBeTried, page.TryStepCommand.CanExecute(hunt), hunt.TrialTip));
        hunt.Name = "Quiet sensors";
        Assert.AreEqual("Step 1: Query is required.", hunt.TrialTip);
        hunt.Query = "DeviceInfo\n| take 5";

        Assert.AreEqual((true, AppTexts.BuilderTryRunTip.Format()), (page.TryStepCommand.CanExecute(hunt), hunt.TrialTip));
        page.AddCommand.Execute(Block("jira"));
        Assert.AreEqual("Step 2: Issue is required.", page.Selected!.TrialTip);
        ((JiraRecordStepViewModel)page.Selected!).Issue = "OPS-123";
        Assert.AreEqual(AppTexts.BuilderTryPreviewTip.Format(), page.Selected!.TrialTip);
    }

    // The panel's own Run step, under the inputs it asks for, follows the card's: off while the card has an error.
    [TestMethod]
    public void The_panels_own_run_step_is_off_while_the_card_has_an_error()
    {
        using TryTenant tenant = new();
        BuilderPageViewModel page = Page(trials: tenant.Trials);
        page.DraftName = "Look";
        page.AddInputCommand.Execute(null);
        page.AddCommand.Execute(Block("hunt"));
        HuntStepViewModel hunt = (HuntStepViewModel)page.Selected!;
        hunt.Name = "Processes on the device";
        hunt.Query = "DeviceProcessEvents\n| where DeviceName =~ device";
        page.TryStepCommand.Execute(hunt);
        StepTrialViewModel trial = hunt.Trial!;
        trial.Inputs[0].Text = "LT-CON-0142";
        Assert.IsTrue(trial.StartCommand.CanExecute(null));

        hunt.Name = string.Empty;

        Assert.AreEqual((false, "Step 1: Name is required."), (trial.StartCommand.CanExecute(null), hunt.TrialTip));
        hunt.Name = "Processes on the device";
        Assert.AreEqual((true, false), (trial.StartCommand.CanExecute(null), trial.HasResult));
    }

    // One step runs on its own at a time: the other cards' buttons say so until it ends.
    [TestMethod]
    public async Task One_step_runs_on_its_own_at_a_time_and_the_other_cards_say_so()
    {
        using TryTenant tenant = new(latency: TimeSpan.FromSeconds(30));
        BuilderPageViewModel page = Page(trials: tenant.Trials);
        page.AddCommand.Execute(Block("incidents"));
        page.AddCommand.Execute(Block("alerts"));
        BuilderStepViewModel queue = page.Steps[0];
        BuilderStepViewModel alerts = page.Steps[1];

        page.TryStepCommand.Execute(queue);
        StepTrialViewModel trial = queue.Trial!;
        Task running = trial.StartCommand.ExecutionTask!;

        Assert.AreEqual((true, true), (page.IsTrying, trial.IsRunning));
        Assert.AreEqual((false, AppTexts.BuilderTryBusy.Format()), (page.TryStepCommand.CanExecute(alerts), alerts.TrialTip));
        Assert.IsFalse(page.TryStepCommand.CanExecute(queue), "Running already.");
        trial.CancelCommand.Execute(null);
        await tenant.Until(running);

        Assert.AreEqual((false, true, AppTexts.BuilderTryRunTip.Format()), (page.IsTrying, page.TryStepCommand.CanExecute(alerts), alerts.TrialTip));

        // Another card's panel takes the place of the one open: one panel at a time.
        page.TryStepCommand.Execute(alerts);
        await tenant.Until(alerts.Trial!.StartCommand.ExecutionTask!);
        Assert.AreEqual((null, true), (queue.Trial, alerts.Trial?.HasResult));
    }

    // The runbook changes under a step running on its own: removed, its card's step is stopped and
    // its panel goes; another runbook opened, the same. Undo brings the card back without it.
    [TestMethod]
    public async Task A_card_removed_or_another_runbook_opened_while_its_step_runs_stops_it_and_its_panel_goes()
    {
        using TryTenant tenant = new(latency: TimeSpan.FromSeconds(30));
        BuilderPageViewModel page = Page(trials: tenant.Trials);
        page.DraftName = "Look";
        page.AddCommand.Execute(Block("incidents"));
        BuilderStepViewModel queue = page.Steps[0];

        page.TryStepCommand.Execute(queue);
        StepTrialViewModel trial = queue.Trial!;
        Task running = trial.StartCommand.ExecutionTask!;
        page.RemoveCommand.Execute(queue);

        Assert.IsNull(queue.Trial);
        Assert.IsTrue(page.IsTrying, "Until it has stopped, no other starts.");
        await tenant.Until(running);
        Assert.AreEqual((false, false), (page.IsTrying, trial.IsRunning));

        page.UndoRemoveCommand.Execute(null);
        Assert.AreEqual((queue, null, true), (page.Steps.Single(), queue.Trial, page.TryStepCommand.CanExecute(queue)));

        page.TryStepCommand.Execute(queue);
        running = queue.Trial!.StartCommand.ExecutionTask!;
        page.NewCommand.Execute(null);
        page.DiscardCommand.Execute(null);

        Assert.AreEqual((0, null), (page.Steps.Count, queue.Trial));
        await tenant.Until(running);
        Assert.IsFalse(page.IsTrying);
    }

    // A card changed while its step runs leaves the run as it started; the panel follows the card for the next.
    [TestMethod]
    public async Task A_card_changed_while_its_step_runs_leaves_the_run_as_it_started()
    {
        using TryTenant tenant = new(latency: TimeSpan.FromSeconds(1));
        BuilderPageViewModel page = Page(trials: tenant.Trials);
        page.AddCommand.Execute(Block("hunt"));
        HuntStepViewModel hunt = (HuntStepViewModel)page.Selected!;
        hunt.Name = "Before";
        hunt.Query = "DeviceInfo\n| take 5";

        page.TryStepCommand.Execute(hunt);
        StepTrialViewModel trial = hunt.Trial!;
        hunt.Name = "After";
        await tenant.Until(trial.StartCommand.ExecutionTask!);

        Assert.AreEqual((StepState.Succeeded, "Before"), (trial.Shown!.State, trial.Shown.Name));
        Assert.AreSame(trial, hunt.Trial);
    }

    // A step run on its own leaves nothing behind: nothing saved, nothing on the rail, the runbook as it was.
    [TestMethod]
    public async Task A_step_run_on_its_own_keeps_nothing_and_its_panel_closed_goes()
    {
        using TryTenant tenant = new();
        BuilderPageViewModel page = Page(trials: tenant.Trials);
        page.DraftName = "Look";
        page.AddCommand.Execute(Block("hunt"));
        HuntStepViewModel hunt = (HuntStepViewModel)page.Selected!;
        hunt.Name = "Quiet sensors";
        hunt.Query = "DeviceInfo\n| take 5";
        string code = page.CodeText;

        page.TryStepCommand.Execute(hunt);
        await tenant.Until(hunt.Trial!.StartCommand.ExecutionTask!);
        hunt.Trial.CloseCommand.Execute(null);

        Assert.AreEqual((null, false), (hunt.Trial, page.IsTrying));
        Assert.IsEmpty(own.Read().Runbooks);
        Assert.IsEmpty(shelf.Put);
        Assert.AreEqual((code, "Unsaved changes"), (page.CodeText, page.StateText));
    }

    // The team's hunts and their runbooks', as the settings file gives them: a runbook's hunt holds
    // its query as its step has it, and runs in a workspace.
    private static readonly HuntLibrary Hunts = new(
    [
        new HuntEntry("admins", "New local administrators", "Finds accounts added to a local Administrators group.", "DeviceEvents\n| where ActionType == \"UserAccountAddedToLocalGroup\"", null, HuntWindow.LastDay),
        new HuntEntry("updates", "Devices behind on updates", null, "let device = \"\";\nDeviceTvmSoftwareVulnerabilities\n| where DeviceName =~ device", "Windows 11 daily checks", HuntWindow.LastWeek, "law-soc", "DeviceTvmSoftwareVulnerabilities\n| where DeviceName =~ device"),
        new HuntEntry("admins", "Admins added", "The daily checks' own.", "DeviceEvents\n| take 5", "Windows 11 daily checks"),
    ]);

    // What each step of a runbook started from was left without, filled in as the person would pick it.
    private static string FillPicks(BuilderPageViewModel page)
    {
        List<string> left = [];
        foreach (BuilderStepViewModel step in page.Steps)
        {
            if (step.Problem() is not { } problem)
            {
                continue;
            }

            left.Add(problem);
            switch (step)
            {
                case PimStepViewModel pim:
                    pim.Role = "Security Reader";
                    break;
                case HuntStepViewModel hunt:
                    hunt.Query = "DeviceInfo\n| take 10";
                    break;
                case JiraRecordStepViewModel record:
                    record.Issue = "OPS-123";
                    break;
                case JiraIssueStepViewModel raise:
                    raise.Project = "SOC";
                    break;
                default:
                    Assert.Fail(problem);
                    break;
            }
        }

        return string.Join(' ', left);
    }

    private static StepBlock Block(string kind) => StepBlock.Of(kind);

    private static string Ids(BuilderPageViewModel page) => string.Join(' ', page.Steps.Select(step => step.Id));

    // The workflow's columns from the first, each its steps' ids from the top.
    private static string Shape(BuilderPageViewModel page) =>
        string.Join(" | ", page.Diagram.GroupBy(box => box.Stage).OrderBy(stage => stage.Key).Select(stage => string.Join(' ', stage.OrderBy(box => box.Lane).Select(box => box.Id))));

    // The steps a step's box has a line from.
    private static string Waits(BuilderPageViewModel page, string id) => string.Join(' ', page.Diagram.Single(box => box.Id == id).DependsOn);

    private BuilderPageViewModel Saved(string name)
    {
        BuilderPageViewModel page = Page();
        page.DraftName = name;
        page.AddCommand.Execute(Block("sign-in"));
        page.SaveCommand.Execute(null);
        return page;
    }

    // The builder checks a hunt's query as the Hunting page does, with the app's choice of checks.
    [TestMethod]
    public void Turning_microsofts_parser_on_checks_each_hunt_again_and_a_mistake_it_finds_stops_the_save_without_changing_the_runbook()
    {
        KqlChecks checks = new();
        BuilderPageViewModel page = new(own, Team, shelf, Copy, checks: checks) { DraftName = "Logons" };
        page.AddCommand.Execute(Block("hunt"));
        HuntStepViewModel hunt = (HuntStepViewModel)page.Selected!;
        hunt.Name = "Logons";
        hunt.Query = "DeviceLogonEvents\n| where";
        Assert.AreEqual("", page.ProblemText, "The app's own checks let it through.");
        page.SaveCommand.Execute(null);
        Assert.IsFalse(page.IsDirty);

        checks.UsesMicrosoft = true;

        Assert.AreSame(checks, hunt.Checks);
        Assert.AreEqual("kql.kusto", hunt.Findings.Single().Code);
        Assert.StartsWith("Step 1: Query has an error at 2:", page.ProblemText);
        Assert.IsFalse(page.IsDirty, "Only the checks changed, not the runbook.");

        hunt.Query = "DeviceLogonEvents\n| where ActionType == \"LogonFailed\"";
        Assert.AreEqual(("", true), (page.ProblemText, page.SaveCommand.CanExecute(null)));
    }

    private BuilderPageViewModel Page(Files? files = null, StepTrials? trials = null)
    {
        BuilderPageViewModel page = new(own, Team, shelf, Copy, files, files, trials: trials);
        page.Toasted += (_, note) => toasts.Add(note);
        return page;
    }

    private bool Copy(string text)
    {
        if (clipboardBusy)
        {
            return false;
        }

        copied.Add(text);
        return true;
    }

    private sealed class Shelf : IRunbookShelf
    {
        public List<RunbookSettings> Put { get; } = [];

        public List<string> Taken { get; } = [];

        public HashSet<string> Running { get; } = [];

        public bool IsRunning(string id) => Running.Contains(id);

        void IRunbookShelf.Put(RunbookSettings runbook) => Put.Add(runbook);

        public void Take(string id) => Taken.Add(id);
    }

    // The dialogs, answering as told, with a folder of real files for import to read.
    private sealed class Files : IFileSaver, IFilePicker
    {
        public List<FileOffer> Offered { get; } = [];

        public SaveOutcome Outcome { get; set; } = SaveOutcome.Saved;

        public IReadOnlyList<string> Chosen { get; set; } = [];

        public string Folder { get; } = Directory.CreateTempSubdirectory("ldo-import-").FullName;

        public string Write(string name, string text)
        {
            string path = Path.Join(Folder, name);
            File.WriteAllText(path, text);
            return path;
        }

        public SaveOutcome Save(FileOffer offer)
        {
            Offered.Add(offer);
            return Outcome;
        }

        public IReadOnlyList<string> PickToOpen(FilePick pick) => Chosen;

        public string? PickFolder(string title) => null;
    }

    private sealed class BrokenFile : IOwnRunbooks
    {
        public string Where => "my-runbooks.json";

        public OwnRunbooksRead Read() => new([], Problem.Of(new TextEntry("x", "Bad.").With()));

        public bool Keep(IReadOnlyList<RunbookSettings> runbooks) => throw new InvalidOperationException("A broken file is never written over.");
    }
}
