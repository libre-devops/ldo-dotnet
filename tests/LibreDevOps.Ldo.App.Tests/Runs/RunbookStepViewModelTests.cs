using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Settings;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Apis;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.MicrosoftCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Defender;
using LibreDevOps.Ldo.MicrosoftCloud.Detections;
using LibreDevOps.Ldo.MicrosoftCloud.Entra;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.Incidents;
using LibreDevOps.Ldo.MicrosoftCloud.LogAnalytics;
using LibreDevOps.Ldo.MicrosoftCloud.Pim;
using LibreDevOps.Ldo.MicrosoftCloud.Words;
using LibreDevOps.Ldo.Testing.Runbooks;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.App.Tests.Runs;

[TestClass]
public sealed class RunbookStepViewModelTests
{
    private static readonly TextEntry What = new("test.step.what", "The sign-in has expired.");
    private static readonly TextEntry Fix = new("test.step.fix", "Sign in again.");
    private static readonly TextEntry Label = new("test.step.label", "rows");
    private static readonly TextEntry Place = new("test.step.place", "Defender", kind: TextKind.Label);
    private static readonly TextEntry Mailbox = new("test.step.mailbox", "Phishing mailbox");

    [TestMethod]
    public void A_step_starts_out_waiting_and_knows_its_place_in_the_diagram()
    {
        RunbookStepViewModel step = new(FakeStep.Passing("b", "a"), stage: 1, lane: 2, lanesInStage: 3);

        Assert.AreEqual("b", step.Id);
        Assert.AreEqual("Step b", step.Name);
        Assert.AreEqual("Does what step b is for.", step.Purpose);
        Assert.AreEqual("a", string.Join(' ', step.DependsOn));
        Assert.AreEqual(1, step.Stage);
        Assert.AreEqual(2, step.Lane);
        Assert.AreEqual(3, step.LanesInStage);
        Assert.AreEqual(StepState.Waiting, step.State);
        Assert.AreEqual(AppTexts.RunsStateWaiting.Format(), step.StatusLine);
        Assert.AreEqual(AppTexts.RunsWhyWaiting.Format(), step.Summary);
        Assert.IsEmpty(step.PlanFacts);
        Assert.IsFalse(step.IsFailed || step.HasHint || step.HasTable);
    }

    [TestMethod]
    public void A_running_step_says_so()
    {
        RunbookStepViewModel step = Step();

        step.Apply(new StepReport("a", StepState.Running, null, null, TimeSpan.Zero));

        Assert.AreEqual(AppTexts.RunsStateRunning.Format(), step.StateText);
        Assert.AreEqual(AppTexts.RunsStateRunning.Format(), step.StatusLine);
        Assert.AreEqual(AppTexts.RunsWhyRunning.Format(), step.Summary);
    }

    [TestMethod]
    public void A_step_that_succeeded_shows_what_came_back_and_how_long_it_took()
    {
        RunbookStepViewModel step = Step();
        StepTable table = new(["Name"], [["web01"]]);
        StepOutcome outcome = new(What.With(), [new StepFact(Label.With(), "1")], table);

        step.Apply(new StepReport("a", StepState.Succeeded, outcome, null, TimeSpan.FromMilliseconds(840)));

        Assert.AreEqual(AppTexts.RunsStateSucceeded.Format(), step.StateText);
        Assert.AreEqual(AppTexts.RunsLineSucceeded.Format(new TextValue("seconds", 0.8)), step.StatusLine);
        Assert.AreEqual(What.Format(), step.Summary);
        Assert.AreEqual("rows", step.ResultFacts.Single().Label);
        Assert.AreSame(table, step.Table);
        Assert.IsTrue(step.HasTable);
        Assert.IsFalse(step.IsFailed);
        Assert.AreEqual(("web01", false, string.Empty), (step.Grid!.Rows.Single().Cells.Single().Text, step.HasMoreRows, step.Grid.MoreRowsText));
        Assert.IsFalse(step.Grid.HasLinks);
    }

    // The rows of an incidents check lead to their pages in the portal: the grid takes each row's
    // address as the step built it, and the name of where they lead for its button.
    [TestMethod]
    public void A_table_whose_rows_lead_to_pages_gives_the_grid_each_rows_address_and_where_they_lead()
    {
        RunbookStepViewModel step = Step();
        Uri page = new("https://security.microsoft.com/incidents/7");
        StepTable table = new(["Id"], [["7"], ["8"]]) { Links = [page, null], LinksTo = Place.With() };

        step.Apply(new StepReport("a", StepState.Succeeded, new StepOutcome(What.With(), [], table), null, TimeSpan.Zero));

        Assert.AreEqual((page, null), (step.Grid!.Rows[0].Link, step.Grid.Rows[1].Link));
        Assert.AreEqual(AppTexts.ResultsOpenIn.Format(new TextValue("place", "Defender")), step.Grid.OpenText);
        step.Apply(new StepReport("a", StepState.Running, null, null, TimeSpan.Zero));
        Assert.IsNull(step.Grid, "A step run again has no table until it ends.");
    }

    // Shown in the zone chosen for times when the table came back, as the Hunting page shows its
    // results; the table itself keeps the time as the step gave it.
    [TestMethod]
    public void A_time_in_its_table_is_shown_in_the_zone_chosen_for_times()
    {
        FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 0, 0, TimeSpan.Zero));
        clock.SetLocalTimeZone(TimeZoneInfo.CreateCustomTimeZone("two-ahead", TimeSpan.FromHours(2), "two-ahead", "two-ahead"));
        ShownClock shown = new(clock);
        RunbookStepViewModel step = new(FakeStep.Passing("a"), 0, 0, 1, clock: shown);
        StepTable table = new(["Device", "LastSeen"], [["web01", "2026-12-16T08:52:13Z"]]);

        step.Apply(new StepReport("a", StepState.Succeeded, new StepOutcome(What.With(), [], table), null, TimeSpan.Zero));

        Assert.AreEqual(("web01", "2026-12-16 10:52:13", "2026-12-16T08:52:13Z"), (step.Grid!.Rows[0].Cells[0].Shown, step.Grid.Rows[0].Cells[1].Shown, step.Grid.Rows[0].Cells[1].Text));
        shown.Times = TimesChoice.Utc;
        step.Apply(new StepReport("a", StepState.Succeeded, new StepOutcome(What.With(), [], new StepTable(["Device", "LastSeen"], [["web01", "2026-12-16T08:52:13Z"]])), null, TimeSpan.Zero));
        Assert.AreEqual("2026-12-16 08:52:13", step.Grid!.Rows[0].Cells[1].Shown, "The next table comes back in UTC.");
        Assert.AreEqual("2026-12-16T08:52:13Z", step.Table!.Rows[0][1]);
    }

    // A hunt can bring back thousands of rows: the panel draws the first ones, and says so.
    [TestMethod]
    public void A_table_with_more_rows_than_the_panel_shows_shows_the_first_and_says_how_many_there_are()
    {
        RunbookStepViewModel step = Step();
        StepTable table = new(["Name"], [.. Enumerable.Range(1, RunbookStepViewModel.MostRowsShown + 1).Select(number => new[] { $"web{number}" })]);
        Assert.IsNull(step.Grid);

        step.Apply(new StepReport("a", StepState.Succeeded, new StepOutcome(What.With(), [], table), null, TimeSpan.Zero));

        Assert.AreEqual((RunbookStepViewModel.MostRowsShown, 51), (step.Grid!.Rows.Count, step.Grid.ShownRows.Count));
        Assert.AreEqual("web50", step.Grid.Rows[^1].Cells[0].Text);
        Assert.IsTrue(step.HasMoreRows);
        Assert.AreEqual(AppTexts.ResultsFirst.Format(new TextValue("shown", 50), new TextValue("count", 51)), step.Grid.MoreRowsText);
    }

    [TestMethod]
    public void A_step_that_failed_with_one_of_the_apps_errors_shows_its_sentence_and_its_hint()
    {
        RunbookStepViewModel step = Step();

        step.Apply(new StepReport("a", StepState.Failed, null, new AuthException(What.With(), Fix.With()), TimeSpan.FromSeconds(2)));

        Assert.IsTrue(step.IsFailed);
        Assert.AreEqual(AppTexts.RunsLineFailed.Format(new TextValue("seconds", 2.0)), step.StatusLine);
        Assert.AreEqual(What.Format(), step.Summary);
        Assert.AreEqual(Fix.Format(), step.Hint);
        Assert.IsTrue(step.HasHint);
    }

    [TestMethod]
    public void A_failure_that_has_no_hint_shows_none()
    {
        RunbookStepViewModel step = Step();

        step.Apply(new StepReport("a", StepState.Failed, null, new AuthException(What.With()), TimeSpan.Zero));

        Assert.AreEqual(string.Empty, step.Hint);
        Assert.IsFalse(step.HasHint);
    }

    [TestMethod]
    public void A_step_that_stopped_with_any_other_error_names_it_and_says_the_rest_is_safe()
    {
        RunbookStepViewModel step = Step();

        step.Apply(new StepReport("a", StepState.Failed, null, new TimeoutException("slow"), TimeSpan.Zero));

        Assert.AreEqual(AppTexts.RunsCrashed.Format(new TextValue("error", nameof(TimeoutException))), step.Summary);
        Assert.AreEqual(AppTexts.RunsCrashedHint.Format(), step.Hint);
    }

    [TestMethod]
    public void A_skipped_step_says_that_nothing_was_sent()
    {
        RunbookStepViewModel step = Step();

        step.Apply(new StepReport("a", StepState.Skipped, null, null, TimeSpan.Zero));

        Assert.AreEqual(AppTexts.RunsStateSkipped.Format(), step.StatusLine);
        Assert.AreEqual(AppTexts.RunsWhySkipped.Format(), step.Summary);
    }

    [TestMethod]
    public void A_step_with_an_only_if_shows_it_first_in_what_it_sends_and_says_why_it_was_not_needed()
    {
        RunbookStepViewModel step = new(FakeStep.Passing("deep", "alerts"), stage: 1, lane: 0, lanesInStage: 1, onlyIf: "Read the alerts has results");
        Assert.AreEqual((true, "Read the alerts has results"), (step.HasOnlyIf, step.OnlyIfText));
        Assert.AreEqual(("run condition", "Read the alerts has results"), (step.PlanFacts[0].Label, step.PlanFacts[0].Value));

        step.Apply(new StepReport("deep", StepState.NotNeeded, null, null, TimeSpan.Zero));

        Assert.AreEqual((StepState.NotNeeded, AppTexts.RunsStateNotNeeded.Format()), (step.State, step.StatusLine));
        Assert.AreEqual(AppTexts.RunsWhyNotNeeded.Format(new TextValue("condition", "Read the alerts has results")), step.Summary);
        Assert.IsFalse(step.IsLeftOver || step.IsFailed);
        Assert.IsFalse(Step().HasOnlyIf);
    }

    [TestMethod]
    public void A_hunt_given_lists_keeps_the_query_it_sent_until_reset()
    {
        RunbookStepViewModel step = Step();
        Assert.IsNull(step.SentQuery);
        StepFact sent = new(CloudTexts.HuntingSent.With(), "let a = dynamic([]);\nT", IsCode: true);

        step.Apply(new StepReport("a", StepState.Succeeded, new StepOutcome(What.With(), [sent]), null, TimeSpan.Zero));
        Assert.AreEqual("let a = dynamic([]);\nT", step.SentQuery);

        step.Reset();
        Assert.IsNull(step.SentQuery);
    }

    [TestMethod]
    public void Resetting_a_step_clears_what_the_last_run_left()
    {
        RunbookStepViewModel step = Step();
        step.Apply(new StepReport("a", StepState.Failed, null, new AuthException(What.With(), Fix.With()), TimeSpan.Zero));

        step.Reset();

        Assert.AreEqual(StepState.Waiting, step.State);
        Assert.IsFalse(step.IsFailed || step.HasHint);
        Assert.IsEmpty(step.ResultFacts);
    }

    [TestMethod]
    public void Each_kind_of_step_has_its_word()
    {
        Assert.AreEqual(AppTexts.RunsKindQuery.Format(), Step().KindText);
        Assert.AreEqual(StepKind.Query, Step().Kind);
        Assert.AreEqual(AppTexts.RunsKindSignIn.Format(), Of(StepKind.SignIn).KindText);
        Assert.AreEqual(AppTexts.RunsKindElevate.Format(), Of(StepKind.Elevate).KindText);
        Assert.AreEqual(AppTexts.RunsKindRecord.Format(), Of(StepKind.Record).KindText);
        Assert.AreEqual(AppTexts.RunsKindNetwork.Format(), Of(StepKind.Network).KindText);
        Assert.AreEqual(AppTexts.RunsKindPosture.Format(), Of(StepKind.Posture).KindText);
        Assert.AreEqual(AppTexts.RunsKindManual.Format(), Of(StepKind.Manual).KindText);
        Assert.AreEqual("77", Of((StepKind)77).KindText);
    }

    [TestMethod]
    public void A_state_this_build_does_not_know_is_shown_as_it_came()
    {
        RunbookStepViewModel step = Step();

        step.Apply(new StepReport("a", (StepState)77, null, null, TimeSpan.Zero));

        Assert.AreEqual("77", step.StateText);
        Assert.AreEqual("77", step.StatusLine);
        Assert.AreEqual(string.Empty, step.Summary);
    }

    // Each check leads to the page that shows what it read and can act on it; a hunt has its own way
    // to Hunting, and the rest lead nowhere.
    [TestMethod]
    public void A_check_names_the_page_that_shows_what_it_read_and_the_rest_name_none()
    {
        FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
        using DemoNetwork network = new(clock, strict: true);
        using ProfileSessions sessions = new(DemoTenant.Parts(clock, network));
        ProfileSession session = sessions.For(DemoTenant.Profile);
        Phrase words = What.With();
        RunbookStep[] steps =
        [
            new IncidentsStep("i", words, words, session.Incidents, clock, []),
            new AlertsStep("a", words, words, session.Alerts, []),
            new DevicesStep("d", words, words, session.Machines, []),
            new ExpiryStep("e", words, words, session.AppCredentials, session.KeyVaults, [], clock, []),
            new ApprovalsStep("w", words, words, session.Pim, []),
            new PimReadStep("p", words, words, [], session),
            new DetectionsStep("t", words, words, session.DetectionRules, []),
            new ConditionalAccessStep("c", words, words, session.ConditionalAccess, clock, []),
            new IncidentReadStep("r", words, words, session.Incidents, [], "incident", new RunInputs([new RunInput("incident", RunInputKind.Incident)])),
            FakeStep.Passing("f"),

            // The Alerts page shows Defender for Endpoint's alone: every service's alerts lead nowhere.
            new AlertsStep("x", words, words, session.Alerts, [], everyService: session.SecurityAlerts),
        ];

        RunbookStepViewModel[] shown = [.. steps.Select(step => new RunbookStepViewModel(step, 0, 0, 1))];

        Assert.AreEqual(
            "incidents Open Incidents|alerts Open Alerts|devices Open Devices|expiry Open Expiry|approvals Open Approvals|pim Open PIM|detections Open Detections|conditional-access Open Conditional Access| | | ",
            string.Join('|', shown.Select(step => $"{step.PageId} {step.OpenPageText}")));
        Assert.AreEqual("True True True True True True True True False False False", string.Join(' ', shown.Select(step => step.HasPage)));
    }

    // The diagram draws each check's own icon, as the builder's blocks do; the rest go by their sort of work.
    [TestMethod]
    public void Each_check_names_its_kind_for_its_icon_and_the_rest_name_none()
    {
        FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
        using DemoNetwork network = new(clock, strict: true);
        using ProfileSessions sessions = new(DemoTenant.Parts(clock, network));
        ProfileSession session = sessions.For(DemoTenant.Profile);
        Phrase words = What.With();
        RunbookStep[] steps =
        [
            new IncidentsStep("i", words, words, session.Incidents, clock, []),
            new AlertsStep("a", words, words, session.Alerts, []),
            new DevicesStep("d", words, words, session.Machines, []),
            new ExpiryStep("e", words, words, session.AppCredentials, session.KeyVaults, [], clock, []),
            new ApprovalsStep("w", words, words, session.Pim, []),
            new IngestionStep("g", words, words, null, [], clock),
            new IncidentReadStep("r", words, words, session.Incidents, [], "incident", new RunInputs([new RunInput("incident", RunInputKind.Incident)])),
            new DetectionsStep("t", words, words, session.DetectionRules, []),
            new ConditionalAccessStep("c", words, words, session.ConditionalAccess, clock, []),
            new HttpStep("q", words, words, [], DemoTenant.Apis(clock, network), DemoTenant.ApiList[0], "v1/changes"),
            new NoApiStep("n", words, words, [], "itsm"),
            new HuntStep("h", words, words, "T", session.Hunts, []),
            new PimReadStep("p", words, words, [], session),
            FakeStep.Passing("f"),
        ];

        Assert.AreEqual(
            "incidents alerts devices expiry approvals ingestion incident detections conditional-access http http hunt - -",
            string.Join(' ', steps.Select(step => new RunbookStepViewModel(step, 0, 0, 1).Block is { Length: > 0 } block ? block : "-")));
    }

    // A change a preview planned says it is a preview, not a success, and shows what it would send.
    [TestMethod]
    [DataRow(false, "Preview, not sent")]
    [DataRow(true, "Preview, warning")]
    public void A_change_a_preview_planned_says_so_and_shows_what_it_would_send(bool warns, string line)
    {
        RunbookStepViewModel step = Step();

        step.Apply(new StepReport("a", StepState.Succeeded, new StepOutcome(What.With(), [], NeedsAttention: warns) { Planned = true, Draft = new StepDraft(Place.With(), "POST /requests") }, null, TimeSpan.FromSeconds(1)));

        Assert.AreEqual((true, warns, line, AppTexts.RunsStatePlanned.Format()), (step.IsPlanned, step.NeedsAttention, step.StatusLine, step.StateText));
        Assert.AreEqual(("Defender (not sent)", "POST /requests", true), (step.DraftHeading, step.DraftText, step.HasDraft));

        step.Reset();

        Assert.AreEqual((false, string.Empty, string.Empty, false), (step.IsPlanned, step.DraftHeading, step.DraftText, step.HasDraft));
    }

    // Only a change a preview planned shows what it would send: a run's step shows no draft.
    [TestMethod]
    public void A_step_that_ran_shows_no_draft()
    {
        RunbookStepViewModel step = Step();

        step.Apply(new StepReport("a", StepState.Succeeded, new StepOutcome(What.With(), []) { Draft = new StepDraft(Place.With(), "POST /requests") }, null, TimeSpan.Zero));

        Assert.AreEqual((false, false, AppTexts.RunsStateSucceeded.Format()), (step.IsPlanned, step.HasDraft, step.StateText));
    }

    // A preview offers no run again: a step that failed or was cancelled in one isn't left over, and
    // advice to select Re-run failed steps says to preview again instead.
    [TestMethod]
    public void In_a_preview_nothing_is_left_over_and_advice_says_to_preview_again()
    {
        RunbookStepViewModel step = Step();
        List<string?> changed = [];
        step.PropertyChanged += (_, e) => changed.Add(e.PropertyName);
        step.InPreview = true;
        Assert.Contains(nameof(RunbookStepViewModel.IsLeftOver), changed);

        step.Apply(new StepReport("a", StepState.Stopped, null, null, TimeSpan.Zero));
        Assert.AreEqual((false, AppTexts.RunsWhyStoppedPreview.Format()), (step.IsLeftOver, step.Summary));
        step.Apply(new StepReport("a", StepState.Failed, null, new AuthException(What.With(), Atlassian.Words.AtlassianTexts.StepTokenHint.With()), TimeSpan.Zero));
        Assert.AreEqual((false, AppTexts.RunsPreviewTokenHint.Format()), (step.IsLeftOver, step.Hint));
        step.Apply(new StepReport("a", StepState.Failed, null, new AuthException(What.With(), Fix.With()), TimeSpan.Zero));
        Assert.AreEqual(Fix.Format(), step.Hint, "Advice that doesn't name Re-run is the step's own.");

        step.InPreview = false;
        Assert.IsTrue(step.IsLeftOver);
    }

    // Its panel shows the team's instructions and a way to the page that helps; another step has neither.
    [TestMethod]
    public void A_manual_check_shows_its_instructions_and_its_link_as_open_link()
    {
        RunbookStepViewModel step = Manual(new Uri("https://contoso.sharepoint.com/sites/soc"));

        Assert.AreEqual((true, "Open the SOC mailbox.\nReview new reports."), (step.IsManual, step.Instructions));
        StepFactViewModel link = step.LinkFacts.Single();
        Assert.AreEqual(("Open link", "https://contoso.sharepoint.com/sites/soc", "link"), (link.LinkText, link.Link?.AbsoluteUri, link.LinkTarget));
        Assert.IsEmpty(Manual(null).LinkFacts);
        Assert.AreEqual((false, string.Empty, 0), (Step().IsManual, Step().Instructions, Step().LinkFacts.Count));
        Assert.AreEqual(("Manual", false), (step.KindText, step.IsAsking));
    }

    // Asked, it says what it waits for, everywhere a step's state is said; the answers are there only then.
    [TestMethod]
    public void A_manual_check_asked_says_action_required_and_offers_the_answers()
    {
        RunbookStepViewModel step = Manual(null);
        TaskCompletionSource<ManualAnswer> answer = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Assert.IsFalse(step.DoneCommand.CanExecute(null) || step.FoundCommand.CanExecute(null) || step.SkipCommand.CanExecute(null));

        step.Apply(new StepReport("mailbox", StepState.Running, null, null, TimeSpan.Zero));
        step.Ask(answer);

        Assert.AreEqual((true, StepState.Running), (step.IsAsking, step.State));
        Assert.AreEqual(("Action required", "Action required"), (step.StateText, step.StatusLine));
        Assert.AreEqual("Follow the instructions, then select Done, Found something or Skip.", step.Summary);
        Assert.AreEqual("Phishing mailbox, Action required", step.ToString());
        Assert.AreEqual((true, false, true), (step.DoneCommand.CanExecute(null), step.FoundCommand.CanExecute(null), step.SkipCommand.CanExecute(null)), "Found something requires a note.");

        step.Note = "  \n ";
        Assert.IsFalse(step.FoundCommand.CanExecute(null), "A note of spaces is no note.");
        step.Note = new string('x', ManualAnswer.LongestNote + 1);
        Assert.IsFalse(step.DoneCommand.CanExecute(null) || step.FoundCommand.CanExecute(null), "A note too long is refused.");
        Assert.IsTrue(step.SkipCommand.CanExecute(null), "Skip takes no note.");
        step.Note = "2 reports, both spam.";
        Assert.IsTrue(step.FoundCommand.CanExecute(null));
    }

    [TestMethod]
    [DataRow("Done", "", ManualVerdict.Done, "")]
    [DataRow("Done", " Read 4 reports. ", ManualVerdict.Done, "Read 4 reports.")]
    [DataRow("Found", "Report from the CFO\nneeds follow-up.", ManualVerdict.Found, "Report from the CFO\nneeds follow-up.")]
    [DataRow("Skip", "Not read.", ManualVerdict.Skipped, "")]
    public async Task An_answer_goes_to_the_check_with_the_note_and_the_note_starts_empty_next_time(string button, string note, ManualVerdict verdict, string sent)
    {
        RunbookStepViewModel step = Manual(null);
        TaskCompletionSource<ManualAnswer> answer = new(TaskCreationOptions.RunContinuationsAsynchronously);
        step.Apply(new StepReport("mailbox", StepState.Running, null, null, TimeSpan.Zero));
        step.Ask(answer);
        step.Note = note;

        (button switch
        {
            "Done" => step.DoneCommand,
            "Found" => step.FoundCommand,
            _ => step.SkipCommand,
        }).Execute(null);

        Assert.AreEqual(new ManualAnswer(verdict, sent), await answer.Task);
        Assert.AreEqual((false, string.Empty), (step.IsAsking, step.Note));
        Assert.IsFalse(step.DoneCommand.CanExecute(null) || step.SkipCommand.CanExecute(null), "Answered, it asks no more.");
    }

    // Its line under its name says the answer, and a check skipped says Skipped, not a condition not met.
    [TestMethod]
    public void A_manual_check_answered_says_done_found_something_or_skipped()
    {
        RunbookStepViewModel step = Manual(null);

        step.Apply(new StepReport("mailbox", StepState.Succeeded, ManualStep.Outcome(new ManualAnswer(ManualVerdict.Done)), null, TimeSpan.FromMinutes(4)));
        Assert.AreEqual(("Succeeded", "Done", "Done.", false), (step.StateText, step.StatusLine, step.Summary, step.NeedsAttention));

        step.Apply(new StepReport("mailbox", StepState.Succeeded, ManualStep.Outcome(new ManualAnswer(ManualVerdict.Found, "Report from the CFO.")), null, TimeSpan.FromMinutes(4)));
        Assert.AreEqual(("Succeeded", "Found something", "Report from the CFO.", true), (step.StateText, step.StatusLine, step.Summary, step.NeedsAttention));

        step.Apply(new StepReport("mailbox", StepState.NotNeeded, ManualStep.Outcome(new ManualAnswer(ManualVerdict.Skipped)), null, TimeSpan.FromMinutes(4)));
        Assert.AreEqual(("Skipped", "Skipped", "Skipped.", false), (step.StateText, step.StatusLine, step.Summary, step.NeedsAttention));
        Assert.IsFalse(step.IsLeftOver, "A check skipped is not run again.");
    }

    // In a preview a manual check asks nothing, and its line says so.
    [TestMethod]
    public void A_manual_check_in_a_preview_says_it_was_not_asked()
    {
        RunbookStepViewModel step = Manual(null);
        step.InPreview = true;

        step.Apply(new StepReport("mailbox", StepState.Succeeded, new StepOutcome(What.With(), []) { Planned = true }, null, TimeSpan.Zero));

        Assert.AreEqual(("Preview", "Preview, not asked", false, false), (step.StateText, step.StatusLine, step.IsAsking, step.HasDraft));
    }

    // A stop ends the asking: the answer can no longer be given, and the note typed is kept for the run again.
    [TestMethod]
    public void A_manual_check_stopped_asks_no_more_and_keeps_the_note_typed()
    {
        RunbookStepViewModel step = Manual(null);
        TaskCompletionSource<ManualAnswer> answer = new(TaskCreationOptions.RunContinuationsAsynchronously);
        step.Apply(new StepReport("mailbox", StepState.Running, null, null, TimeSpan.Zero));
        step.Ask(answer);
        step.Note = "Half read.";

        step.Apply(new StepReport("mailbox", StepState.Stopped, null, null, TimeSpan.FromSeconds(30)));

        Assert.AreEqual((false, "Half read.", true), (step.IsAsking, step.Note, step.IsLeftOver));
        Assert.IsFalse(step.DoneCommand.CanExecute(null));
        Assert.AreEqual(AppTexts.RunsStateStopped.Format(), step.StatusLine);

        TaskCompletionSource<ManualAnswer> ended = new();
        ended.SetCanceled();
        step.Ask(ended);
        Assert.IsFalse(step.IsAsking, "A question already ended by a stop isn't asked.");
    }

    private static RunbookStepViewModel Manual(Uri? link) =>
        new(new ManualStep("mailbox", Mailbox.With(), What.With(), [], "Open the SOC mailbox.\nReview new reports.", link), 0, 0, 1);

    private static RunbookStepViewModel Step() => new(FakeStep.Passing("a"), 0, 0, 1);

    private static RunbookStepViewModel Of(StepKind kind) => new(new KindStep(kind), 0, 0, 1);

    private sealed class KindStep(StepKind kind) : RunbookStep("k", kind, What.With(), What.With(), [])
    {
        public override IReadOnlyList<StepFact> Plan => [new StepFact(Label.With(), "x")];

        public override Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken) =>
            Task.FromResult(FakeStep.Outcome("k"));
    }
}
