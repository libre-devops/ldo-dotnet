using LibreDevOps.Ldo.App.Builder;
using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Tests.Shell;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Tests.Builder;

[TestClass]
public sealed class StepTrialViewModelTests : IDisposable
{
    private const string ManyRows = "DeviceProcessEvents\n| where InitiatingProcessFileName in~ (\"powershell.exe\", \"cmd.exe\")";

    private readonly TryTenant tenant = new();

    public void Dispose() => tenant.Dispose();

    // As the run page shows a step: its state, its summary and facts, and its rows, the first 20 of
    // them drawn, with how many there were in all.
    [TestMethod]
    public async Task A_hunt_run_on_its_own_shows_its_state_and_summary_and_the_first_twenty_of_all_its_rows()
    {
        BuilderPageViewModel page = Page(tenant);
        HuntStepViewModel hunt = Hunt(page, "Script hosts", ManyRows);

        page.TryStepCommand.Execute(hunt);
        StepTrialViewModel trial = hunt.Trial!;
        await tenant.Until(trial.StartCommand.ExecutionTask!);

        Assert.AreEqual(("Run step", TrialWay.Run, false, false), (trial.ActionText, trial.Way, trial.HasInputs, trial.HasNote));
        Assert.AreEqual((StepState.Succeeded, false, string.Empty), (trial.Shown!.State, trial.ShowsSignIn, trial.SignInName));
        Assert.AreEqual(("The query returned 2000 results, expected none.", true), (trial.Shown.Summary, trial.Shown.NeedsAttention));
        Assert.AreEqual((StepTrialViewModel.MostRowsShown, "Showing the first 20 of 2000 rows."), (trial.Grid!.Rows.Count, trial.RowsText));
        Assert.AreEqual(6, trial.Grid.Columns.Count);
        Assert.AreEqual((false, false, false, false), (trial.IsRunning, trial.HasHint, trial.HasProblem, trial.Shown.HasDraft));
    }

    // Fewer rows than are drawn are all drawn, and counted as the Hunting page counts them.
    [TestMethod]
    public async Task A_step_with_few_rows_draws_them_all_and_counts_them()
    {
        BuilderPageViewModel page = Page(tenant);
        HuntStepViewModel hunt = Hunt(page, "Behind on updates", "DeviceTvmSoftwareVulnerabilities\n| summarize Missing = dcount(CveId) by DeviceName");

        page.TryStepCommand.Execute(hunt);
        await tenant.Until(hunt.Trial!.StartCommand.ExecutionTask!);

        Assert.AreEqual((3, "3 rows"), (hunt.Trial.Grid!.Rows.Count, hunt.Trial.RowsText));
    }

    // What the runbook asks for at Run that the step uses is asked for first, each checked as the run
    // page checks it, and it starts only once each holds what it may start with.
    [TestMethod]
    public async Task A_step_that_uses_an_input_asks_for_it_first_and_runs_with_what_was_typed()
    {
        BuilderPageViewModel page = Page(tenant);
        page.AddInputCommand.Execute(null);
        HuntStepViewModel hunt = Hunt(page, "Processes on the device", "DeviceProcessEvents\n| where DeviceName =~ device");

        page.TryStepCommand.Execute(hunt);
        StepTrialViewModel trial = hunt.Trial!;

        Assert.AreEqual(("device", false, false, false), (string.Join(' ', trial.Inputs.Select(input => input.Name)), trial.IsReady, trial.StartCommand.CanExecute(null), trial.HasResult));
        trial.Inputs[0].Text = "not a device!";
        Assert.AreEqual((false, true), (trial.IsReady, trial.Inputs[0].HasProblem));
        trial.Inputs[0].Text = "LT-CON-0142";
        Assert.IsTrue(trial.StartCommand.CanExecute(null));

        // Pressed again with the panel open, the card's button starts it.
        page.TryStepCommand.Execute(hunt);
        await tenant.Until(trial.StartCommand.ExecutionTask!);

        Assert.AreEqual(StepState.Succeeded, trial.Shown!.State);
        Assert.IsTrue(trial.Shown.ResultFacts.Any(fact => fact.Value == "device: LT-CON-0142"), string.Join('|', trial.Shown.ResultFacts.Select(fact => fact.Value)));
        Assert.Contains("LT-CON-0142", trial.Shown.SentQuery!);
    }

    // The inputs follow the runbook and the card while the panel is open; what was typed stays with its name.
    [TestMethod]
    public void The_inputs_follow_the_card_and_keep_what_was_typed()
    {
        BuilderPageViewModel page = Page(tenant);
        page.AddInputCommand.Execute(null);
        page.InputKinds.ChooseCommand.Execute(page.InputKinds.Choices.Single(choice => choice.Value == "user"));
        page.AddInputCommand.Execute(null);
        HuntStepViewModel hunt = Hunt(page, "Processes on the device", "DeviceProcessEvents\n| where DeviceName =~ device");
        page.TryStepCommand.Execute(hunt);
        StepTrialViewModel trial = hunt.Trial!;
        trial.Inputs[0].Text = "LT-CON-0142";

        hunt.Query += " and AccountName =~ user";

        Assert.AreEqual("device:LT-CON-0142 user:", string.Join(' ', trial.Inputs.Select(input => $"{input.Name}:{input.Text}")));
        Assert.IsFalse(trial.StartCommand.CanExecute(null), "user is required.");
        trial.Inputs[1].Text = "avery.quinn@contoso.example";
        Assert.IsTrue(trial.StartCommand.CanExecute(null));

        hunt.Query = "DeviceProcessEvents\n| where AccountName =~ user";

        Assert.AreEqual("user:avery.quinn@contoso.example", string.Join(' ', trial.Inputs.Select(input => $"{input.Name}:{input.Text}")));
        Assert.IsFalse(trial.HasResult, "Nothing has run.");
    }

    // A hunt given lists by steps before it runs with them empty, as a run where those steps didn't
    // run, and the panel says so in one line.
    [TestMethod]
    public async Task A_hunt_given_lists_says_they_are_empty_and_runs_without_them()
    {
        OwnRunbooksInMemory own = new();
        own.Keep([TryTenant.Runbook(StepTrialsTests.Given)]);
        BuilderPageViewModel page = new(own, [], new NoShelf(), _ => true, trials: tenant.Trials);
        page.OpenCommand.Execute(page.Mine.Single());
        BuilderStepViewModel hunt = page.Steps[^1];

        page.TryStepCommand.Execute(hunt);
        StepTrialViewModel trial = hunt.Trial!;
        await tenant.Until(trial.StartCommand.ExecutionTask!);

        Assert.AreEqual("The lists flagged and seen are empty: steps before this one don't run with Run step.", trial.Note);
        Assert.AreEqual(StepState.Succeeded, trial.Shown!.State);
        Assert.IsTrue(trial.Shown.ResultFacts.Any(fact => fact.Value == "flagged: empty list (alerts didn't run)"));
    }

    // A Jira comment is previewed as the run page previews one: what it would add, the comment as it
    // would be sent, and nothing sent.
    [TestMethod]
    public async Task A_jira_comment_is_previewed_with_the_comment_it_would_add_and_nothing_is_added()
    {
        BuilderPageViewModel page = Page(tenant);
        page.AddCommand.Execute(StepBlock.Of("jira"));
        JiraRecordStepViewModel jira = (JiraRecordStepViewModel)page.Selected!;
        jira.Issue = "SOC-1051";
        jira.Comment = "Morning checks done for {runbook}.";

        page.TryStepCommand.Execute(jira);
        StepTrialViewModel trial = jira.Trial!;
        await tenant.Until(trial.StartCommand.ExecutionTask!);

        Assert.AreEqual(("Preview step", TrialWay.Preview), (trial.ActionText, trial.Way));
        Assert.AreEqual("No check results are included: steps before this one don't run with Preview step.", trial.Note);
        Assert.AreEqual((StepState.Succeeded, true, true), (trial.Shown!.State, trial.Shown.IsPlanned, trial.Shown.HasDraft));
        Assert.AreEqual(AppTexts.RunsLinePlanned.Format(), trial.Shown.StatusLine);
        Assert.Contains("Morning checks done for Device check.", trial.Shown.DraftText);
        Assert.IsEmpty(tenant.Network.Jira.CommentsOn("SOC-1051"));
        Assert.IsNull(trial.Grid);

        // Without the check results, there is nothing to say about them.
        jira.Results.ChooseCommand.Execute(jira.Results.Choices[1]);
        Assert.AreEqual(string.Empty, trial.Note);
    }

    // The sign-in kept the step from running: it is what is shown, named, with what to do, naming this
    // panel's button in place of the run page's.
    [TestMethod]
    public async Task A_sign_in_that_fails_is_shown_with_what_to_do_naming_the_panels_button()
    {
        using TryTenant signedOut = new(TokenAnswer.NeedsPerson);
        BuilderPageViewModel page = Page(signedOut);
        page.AddCommand.Execute(StepBlock.Of("incidents"));
        BuilderStepViewModel queue = page.Selected!;

        page.TryStepCommand.Execute(queue);
        StepTrialViewModel trial = queue.Trial!;
        await signedOut.Until(trial.StartCommand.ExecutionTask!);

        Assert.AreEqual((true, "Sign in to Azure", StepState.Failed), (trial.ShowsSignIn, trial.SignInName, trial.Shown!.State));
        StringAssert.StartsWith(trial.Shown.Summary, "Not signed in", StringComparison.Ordinal);
        Assert.AreEqual(AppTexts.BuilderTrySignInHint.Format(new TextValue("action", "Run step")), trial.Hint);
        Assert.AreEqual("Sign in from the header, then select Run step again.", trial.Hint);

        // Signed in, it runs.
        signedOut.Credentials.Answer = TokenAnswer.Fine;
        page.TryStepCommand.Execute(queue);
        await signedOut.Until(trial.StartCommand.ExecutionTask!);

        Assert.AreEqual((false, StepState.Succeeded, string.Empty), (trial.ShowsSignIn, trial.Shown!.State, trial.Hint));
    }

    // A failure shows its message and hint as the run page shows them.
    [TestMethod]
    public async Task A_query_the_service_refuses_shows_its_message_and_hint_as_the_run_page_does()
    {
        using TryTenant refusing = new(refusesHunts: true);
        BuilderPageViewModel page = Page(refusing);
        HuntStepViewModel hunt = Hunt(page, "Typo", "DeviceProcessEvents\n| whre DeviceName =~ \"lt-con-0142\"");

        page.TryStepCommand.Execute(hunt);
        StepTrialViewModel trial = hunt.Trial!;
        await refusing.Until(trial.StartCommand.ExecutionTask!);

        Assert.AreEqual((StepState.Failed, false), (trial.Shown!.State, trial.ShowsSignIn));
        Assert.AreEqual($"Microsoft Graph: POST /v1.0/security/runHuntingQuery failed with HTTP 400 (BadRequest): {TryTenant.Unparsed}", trial.Shown.Summary);
        Assert.AreEqual((trial.Shown.Hint, trial.Shown.HasHint), (trial.Hint, trial.HasHint), "The run page's hint, which has nothing to add here.");
        Assert.AreEqual((null, string.Empty), (trial.Grid, trial.RowsText));
    }

    // A Jira site without its API token: the hint names the panel's button.
    [TestMethod]
    public async Task A_jira_site_without_its_token_says_to_add_one_naming_the_panels_button()
    {
        using TryTenant noToken = new(jiraToken: false);
        BuilderPageViewModel page = Page(noToken);
        page.AddCommand.Execute(StepBlock.Of("jira-check"));
        BuilderStepViewModel check = page.Selected!;

        page.TryStepCommand.Execute(check);
        StepTrialViewModel trial = check.Trial!;
        await noToken.Until(trial.StartCommand.ExecutionTask!);

        Assert.AreEqual(StepState.Failed, trial.Shown!.State);
        Assert.AreEqual("Add an API token on the Jira page, then select Run step again.", trial.Hint);
    }

    // Cancel stops the step where it is; the run page's words for it name no button of its own.
    [TestMethod]
    public async Task Cancel_stops_the_step_while_it_runs()
    {
        using TryTenant slow = new(latency: TimeSpan.FromSeconds(30));
        BuilderPageViewModel page = Page(slow);
        page.AddCommand.Execute(StepBlock.Of("incidents"));
        BuilderStepViewModel queue = page.Selected!;

        page.TryStepCommand.Execute(queue);
        StepTrialViewModel trial = queue.Trial!;

        Assert.AreEqual((true, true, false), (trial.IsRunning, trial.CancelCommand.CanExecute(null), trial.StartCommand.CanExecute(null)));

        // Signed in at once, it waits on the made-up tenant's answer, which the clock holds back.
        for (int wait = 0; wait < 1000 && slow.Network.Asked.Count == 0; wait++)
        {
            await Task.Delay(2);
        }

        Assert.AreEqual((StepTrials.StepId, StepState.Running), (trial.Shown!.Id, trial.Shown.State));
        trial.CancelCommand.Execute(null);
        await slow.Until(trial.StartCommand.ExecutionTask!);

        Assert.AreEqual((false, StepState.Stopped), (trial.IsRunning, trial.Shown!.State));
        Assert.AreEqual(AppTexts.RunsWhyStoppedPreview.Format(), trial.Shown.Summary);
        Assert.IsTrue(trial.StartCommand.CanExecute(null), "It can start again.");
    }

    // Its card's settings can't be built as they are: it says so, and runs nothing.
    [TestMethod]
    public async Task A_step_whose_settings_cant_be_built_says_why_and_runs_nothing()
    {
        BuilderPageViewModel page = Page(tenant);
        page.AddCommand.Execute(StepBlock.Of("incidents"));
        BuilderStepViewModel card = page.Selected!;
        RunbookSettings draft = TryTenant.Runbook("""{"d":{"name":"D","steps":[{"id":"queue","kind":"incidents"}]}}""");
        JiraIssueStepSettings nowhere = new(new StepBasics("raise", null, null, [], string.Empty), string.Empty);
        ManualStepSettings blank = new(new StepBasics("look", null, null, [], string.Empty), string.Empty);
        StepSettings now = nowhere;
        StepTrialViewModel trial = new(tenant.Trials, card, () => (draft, now), _ => true, _ => { }, _ => { });

        await trial.StartCommand.ExecuteAsync(null);
        Assert.AreEqual((false, false), (trial.HasResult, trial.IsRunning));
        StringAssert.StartsWith(trial.ProblemText, "Couldn't start the step: ", StringComparison.Ordinal);
        Assert.AreNotEqual(AppTexts.BuilderTryUnbuiltSettings.Format(), trial.ProblemText);

        now = blank;
        await trial.StartCommand.ExecuteAsync(null);
        Assert.AreEqual(AppTexts.BuilderTryUnbuiltSettings.Format(), trial.ProblemText);

        // Once it starts, the problem goes.
        now = draft.Steps[0];
        await tenant.Until(trial.StartCommand.ExecuteAsync(null));
        Assert.AreEqual((false, StepState.Succeeded), (trial.HasProblem, trial.Shown!.State));
    }

    // Its card gone, it starts nothing; and it starts only when it may.
    [TestMethod]
    public async Task It_starts_only_while_its_card_is_there_and_it_may()
    {
        BuilderPageViewModel page = Page(tenant);
        page.AddCommand.Execute(StepBlock.Of("incidents"));
        bool may = false;
        int moved = 0;
        int closed = 0;
        StepTrialViewModel trial = new(tenant.Trials, page.Selected!, () => null, _ => may, _ => moved++, _ => closed++);

        Assert.IsFalse(trial.StartCommand.CanExecute(null));
        may = true;
        Assert.IsTrue(trial.StartCommand.CanExecute(null));
        await trial.StartCommand.ExecuteAsync(null);
        trial.CloseCommand.Execute(null);

        Assert.AreEqual((false, 0, 1), (trial.HasResult, moved, closed));
    }

    private static BuilderPageViewModel Page(TryTenant on) =>
        new(new OwnRunbooksInMemory(), [], new NoShelf(), _ => true, trials: on.Trials) { DraftName = "Device check" };

    private static HuntStepViewModel Hunt(BuilderPageViewModel page, string name, string query)
    {
        page.AddCommand.Execute(StepBlock.Of("hunt"));
        HuntStepViewModel hunt = (HuntStepViewModel)page.Selected!;
        hunt.Name = name;
        hunt.Query = query;
        return hunt;
    }

    private sealed class NoShelf : IRunbookShelf
    {
        public bool IsRunning(string id) => false;

        public void Put(RunbookSettings runbook)
        {
        }

        public void Take(string id)
        {
        }
    }
}
