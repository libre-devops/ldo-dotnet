using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;
using LibreDevOps.Ldo.App.Alerts;
using LibreDevOps.Ldo.App.Analyzer;
using LibreDevOps.Ldo.App.Approvals;
using LibreDevOps.Ldo.App.Builder;
using LibreDevOps.Ldo.App.Cases;
using LibreDevOps.Ldo.App.ConditionalAccess;
using LibreDevOps.Ldo.App.Detections;
using LibreDevOps.Ldo.App.Devices;
using LibreDevOps.Ldo.App.Diagnostics;
using LibreDevOps.Ldo.App.Expiry;
using LibreDevOps.Ldo.App.Hunt;
using LibreDevOps.Ldo.App.Incidents;
using LibreDevOps.Ldo.App.Indicators;
using LibreDevOps.Ldo.App.Jira;
using LibreDevOps.Ldo.App.Pim;
using LibreDevOps.Ldo.App.Pivot;
using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Settings;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Timeline;
using LibreDevOps.Ldo.App.Users;
using LibreDevOps.Ldo.App.Welcome;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Atlassian.SignIn;
using LibreDevOps.Ldo.Core.Apis;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Secrets;
using LibreDevOps.Ldo.Core.Settings;
using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.Demo.Runbooks;
using LibreDevOps.Ldo.Desktop.Builder;
using LibreDevOps.Ldo.Desktop.Hunt;
using LibreDevOps.Ldo.Desktop.Markup;
using LibreDevOps.Ldo.Desktop.Parts;
using LibreDevOps.Ldo.Desktop.Runs;
using LibreDevOps.Ldo.Desktop.Shell;
using LibreDevOps.Ldo.Desktop.Tests.Harness;
using LibreDevOps.Ldo.Desktop.Themes;
using LibreDevOps.Ldo.MicrosoftCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.Pim;
using LibreDevOps.Ldo.MicrosoftCloud.SignIn;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.Desktop.Tests.Screens;

/// <summary>
/// Draws each page over the made-up tenant, off screen, and keeps the pictures in a screens folder
/// beside the tests. They are how a change to the look is seen without opening the app.
/// </summary>
[TestClass]
public sealed class ScreenTests
{
    private const int Width = 1280;
    private const int Height = 800;

    // Tall enough to show a step's panel under a runbook's diagram, at a text size of 100% and of 150%.
    private const int TallHeight = 1040;
    private const int LargerTextHeight = 1900;

    // Inside the page's right edge, clear of a scroll bar when the page is long.
    private const int PageEdge = Width - 24;
    private const string RailColour = "#161b22";
    private const string PageColour = "#0d1117";

    // The page as it shows behind a request, dimmed.
    private const string DimmedPageColour = "#050609";

    [TestMethod]
    public void The_hunting_page_draws_its_editor_and_the_table_a_run_gives() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        ShellViewModel shell = app.Shell;
        HuntPageViewModel hunt = shell.Pages.OfType<HuntPageViewModel>().Single();
        shell.CurrentPage = hunt;
        hunt.RunCommand.Execute(null);

        // The real Graph runner asks the made-up tenant's network on the thread pool.
        UiThreadHost.Until(() => hunt.Result is not null && !hunt.IsRunning);

        Picture picture = Draw(shell, "hunt");

        Assert.IsNotNull(hunt.Result);
        AssertDrawn(picture);
    });

    [TestMethod]
    public void The_hunting_page_draws_what_the_checks_found() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        ShellViewModel shell = app.Shell;
        HuntPageViewModel hunt = shell.Pages.OfType<HuntPageViewModel>().Single();
        shell.CurrentPage = hunt;
        hunt.Query = "DeviceLogonEvents\n| where AccountName == \"a.fraser\n| summarize Logons = count( by DeviceName\n| ";

        Picture picture = Draw(shell, "hunt-problems");

        Assert.IsTrue(hunt.HasProblems);
        Assert.IsFalse(hunt.RunCommand.CanExecute(null));
        AssertDrawn(picture);
    });

    // With Microsoft's parser on, a column the app's copy of the tables does not have is a warning: the query can still run.
    [TestMethod]
    public void The_hunting_page_draws_microsofts_parsers_warnings_apart_from_errors() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        ShellViewModel shell = app.Shell;
        app.Settings.Kql.Checks.UsesMicrosoft = true;
        HuntPageViewModel hunt = shell.Pages.OfType<HuntPageViewModel>().Single();
        shell.CurrentPage = hunt;
        hunt.Query = "DeviceInfo\n| where OSPlatform == \"Windows11\" and Colour == \"red\"\n| summarize Devices = dcount(DeviceId) by OSPlatfrom";

        Picture picture = Draw(shell, "hunt-kusto");

        Assert.AreEqual(2, hunt.Findings.Count);
        Assert.IsFalse(hunt.HasErrors);
        Assert.IsTrue(hunt.RunCommand.CanExecute(null));
        AssertDrawn(picture);
    });

    [TestMethod]
    public void The_pim_page_draws_the_roles_the_real_reader_read() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        using PimPageViewModel pim = Loaded(app);

        Picture picture = Draw(app.Shell, "pim");

        // The Eligible tab: the 8 roles to activate, the 1 waiting for approval and the 3 activated.
        Assert.HasCount(12, pim.Rows);
        AssertDrawn(picture);

        pim.ChooseTabCommand.Execute(PimTab.Active);
        pim.PermanentOnly = true;
        Picture active = Draw(app.Shell, "pim-active");
        Assert.IsTrue(pim.IsFiltered);
        AssertDrawn(active);
    });

    [TestMethod]
    public void The_pim_page_draws_a_reviewed_request_with_what_microsoft_will_check() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        using PimPageViewModel pim = Loaded(app);
        PimRequestViewModel request = Reviewed(pim, "Security Administrator", "Incident 4471: suspicious sign-ins", string.Empty);

        Picture picture = Draw(app.Shell, "pim-request");

        Assert.IsTrue(request.SendCommand.CanExecute(null));
        Assert.HasCount(2, request.Lines[0].Notes);
        AssertDrawnUnderRequest(picture);
    });

    [TestMethod]
    public void The_pim_page_draws_ticked_roles_the_selection_bar_and_a_plan_with_one_left_out() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        using PimPageViewModel pim = Loaded(app);
        string[] roles = ["Contributor", "Global Reader", "Security Administrator"];
        foreach (string role in roles)
        {
            pim.Rows.First(row => row.Role == role).IsTicked = true;
        }

        Picture ticked = Draw(app.Shell, "pim-ticked");
        Assert.AreEqual("Activate 3 roles...", pim.TickedActionText);
        AssertDrawn(ticked);

        pim.ActOnTickedCommand.Execute(null);
        PimRequestViewModel request = pim.Request!;
        request.Reason = "Incident 4471: suspicious sign-ins";
        request.ReviewCommand.Execute(null);
        UiThreadHost.Until(() => request.Stage == RequestStage.Planned);
        request.LeaveOutCommand.Execute(request.Lines.Single(line => line.Name == "Contributor"));

        Picture planned = Draw(app.Shell, "pim-request-many");
        Assert.AreEqual(("Activate 2 roles", true), (request.SendText, request.SendCommand.CanExecute(null)));
        AssertDrawnUnderRequest(planned);
    });

    [TestMethod]
    public void The_pim_page_draws_a_chosen_roles_details_beside_the_table() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        using PimPageViewModel pim = Loaded(app);
        pim.ChooseCommand.Execute(pim.Rows.First(row => row.Role == "Security Administrator"));
        PimDetailsViewModel details = pim.Details!;
        UiThreadHost.Until(() => details.Settings.Count > 0);

        Picture picture = Draw(app.Shell, "pim-details");

        Assert.HasCount(2, details.Notes);
        AssertDrawn(picture);

        details.ShowRaw = true;
        AssertDrawn(Draw(app.Shell, "pim-details-raw"));
    });

    [TestMethod]
    public void The_pim_page_draws_what_a_send_did_and_reads_the_roles_again() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        using PimPageViewModel pim = Loaded(app);
        PimRequestViewModel request = Reviewed(pim, "Global Reader", "Morning checks", "2h");

        request.SendCommand.Execute(null);
        UiThreadHost.Until(() => request.Stage == RequestStage.Sent && !pim.IsLoading);
        Picture picture = Draw(app.Shell, "pim-sent");

        Assert.AreEqual(LineTone.Done, request.Lines[0].Tone);
        Assert.AreEqual(PimRowState.Active, pim.Rows.Single(row => row.Role == "Global Reader").State);
        AssertDrawnUnderRequest(picture);
    });

    [TestMethod]
    public void The_runbook_page_draws_its_steps_as_a_diagram() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose(Clock());
        ShellViewModel shell = app.Shell;
        RunbookPageViewModel runs = shell.Pages.OfType<RunbookPageViewModel>().First();
        shell.CurrentPage = runs;

        Picture picture = Draw(shell, "runs");

        Assert.HasCount(7, runs.Steps);
        Assert.IsTrue(runs.Steps.All(step => step.State == StepState.Waiting));
        AssertDrawn(picture);
    });

    [TestMethod]
    public void The_approvals_page_lists_who_waits_on_you_and_what_the_one_chosen_asked_for() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        ApprovalsPageViewModel approvals = app.Shell.Pages.OfType<ApprovalsPageViewModel>().Single();
        app.Start();
        UiThreadHost.Until(() => approvals.HasRows && !approvals.IsLoading);
        app.Shell.CurrentPage = approvals;
        approvals.ChooseCommand.Execute(approvals.Rows[1]);

        Picture picture = Draw(app.Shell, "approvals");

        Assert.AreEqual(PageMark.Attention, approvals.Mark);
        AssertDrawn(picture);
    });

    [TestMethod]
    public void The_incidents_page_lists_the_queue_most_severe_first_and_the_one_chosen_with_its_alerts() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        IncidentsPageViewModel incidents = app.Shell.Pages.OfType<IncidentsPageViewModel>().Single();
        app.Start();
        UiThreadHost.Until(() => incidents.HasRows && !incidents.IsLoading);
        app.Shell.CurrentPage = incidents;
        incidents.ChooseCommand.Execute(incidents.Rows[0]);

        Picture picture = Draw(app.Shell, "incidents");

        Assert.AreEqual((PageMark.Attention, "2 open high-severity incidents"), (incidents.Mark, incidents.MarkText));
        AssertDrawn(picture);
    });

    [TestMethod]
    public void The_builder_draws_a_runbook_built_from_blocks_its_code_and_its_page_once_saved() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        BuilderPageViewModel builder = app.Shell.Pages.OfType<BuilderPageViewModel>().Single();
        app.Shell.CurrentPage = builder;
        builder.DraftName = "Morning MDE check";
        builder.DraftPurpose = "Takes the reader role, then looks at the queue and the sensors.";
        builder.AddCommand.Execute(StepBlock.Of("sign-in"));
        builder.AddCommand.Execute(StepBlock.Of("pim"));
        ((PimStepViewModel)builder.Selected!).Role = "Security Reader";
        builder.AddCommand.Execute(StepBlock.Of("incidents"));
        builder.AddCommand.Execute(StepBlock.Of("hunt"));
        HuntStepViewModel hunt = (HuntStepViewModel)builder.Selected!;
        hunt.Name = "Sensors gone quiet";
        hunt.Query = "DeviceInfo\n| summarize arg_max(Timestamp, *) by DeviceId\n| where Timestamp < ago(7d)";
        hunt.Expect.ChooseCommand.Execute(hunt.Expect.Choices[1]);
        builder.AddCommand.Execute(StepBlock.Of("jira"));
        ((JiraRecordStepViewModel)builder.Selected!).Issue = "SOC-1042";
        builder.ChooseCommand.Execute(builder.Steps[1]);
        builder.ShowDrop(3);

        // The role is picked from the made-up tenant's eligible roles, read as the step went in.
        PimStepViewModel pim = (PimStepViewModel)builder.Steps[1];
        UiThreadHost.Until(() => pim.RoleField.List is { IsRead: true });
        Assert.AreEqual("Security Reader", pim.RoleField.Chosen!.Text);
        Picture building = Draw(app.Shell, "builder");

        builder.ShowDrop(null);
        builder.ChooseCommand.Execute(builder.Steps[3]);
        builder.ShowsCode = true;
        ShellView shown = new() { DataContext = app.Shell };
        Picture code = Picture.Of(shown, Width, Height, "builder-code");

        // The runbook stays beside its code, with the way back to the blocks: the code once took its
        // row. The workflow is put away to give them the room.
        ScrollViewer editor = Descendants(shown).OfType<ScrollViewer>().Single(scroller => scroller.Name == "Editor");
        Assert.IsGreaterThan(Height / 2, editor.ActualHeight, "The runbook went from beside its code.");
        Assert.AreEqual(Visibility.Collapsed, Find<Border>(shown, box => box.Name == "Workflow").Visibility);

        builder.SaveCommand.Execute(null);
        app.Shell.CurrentPage = app.Shell.Pages.Single(page => page.Id == "runs/morning-mde-check");
        Picture saved = Draw(app.Shell, "builder-saved");

        Assert.AreEqual("", builder.ProblemText);
        AssertDrawn(building);
        AssertDrawn(code);
        AssertDrawn(saved);
    });

    // The PIM step's card once its role's policy is read: what a run does at a role that requires
    // approval, the ticket number it requires, and Maximum saying how long, with a longer duration
    // that can't be chosen and says why. Drawn dark, then light.
    [TestMethod]
    public void A_pim_step_in_the_builder_says_what_its_roles_policy_asks_of_a_run() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        BuilderPageViewModel builder = app.Shell.Pages.OfType<BuilderPageViewModel>().Single();
        app.Shell.CurrentPage = builder;
        builder.DraftName = "Mailbox check";
        builder.AddCommand.Execute(StepBlock.Of("sign-in"));
        builder.AddCommand.Execute(StepBlock.Of("pim"));
        PimStepViewModel pim = (PimStepViewModel)builder.Selected!;
        UiThreadHost.Until(() => pim.RoleField.List is { IsRead: true });
        pim.RoleField.Chosen = pim.RoleField.Choices.Single(choice => choice.Text == "Exchange Administrator");
        pim.DurationChips[1].IsChosen = true;
        UiThreadHost.Until(() => pim.Policy is not null);

        Assert.AreEqual("Step 2: Exchange Administrator requires a ticket number.", builder.ProblemText);
        pim.Ticket = "OPS-123";

        ShellView view = Card(app.Shell);
        Picture dark = Picture.Of(view, Width, Height, "builder-pim");
        RadioButton longest = Find<RadioButton>(view, chip => AutomationProperties.GetName(chip) == "Duration: Maximum (4 hours)");
        RadioButton eight = Find<RadioButton>(view, chip => AutomationProperties.GetName(chip) == "Duration: 8 hours");
        TextBox ticket = Find<TextBox>(view, box => AutomationProperties.GetAutomationId(box) == "BuilderPimTicket");
        ItemsControl notes = Find<ItemsControl>(view, list => AutomationProperties.GetAutomationId(list) == "BuilderPimNotes");

        Assert.AreEqual((true, false), (longest.IsEnabled, eight.IsEnabled));
        Assert.AreEqual(("Exchange Administrator allows at most 4 hours.", true), (eight.ToolTip, ToolTipService.GetShowOnDisabled(eight)));
        Assert.AreEqual((Visibility.Visible, "OPS-123", "Ticket number"), (((FrameworkElement)ticket.Parent).Visibility, ticket.Text, AutomationProperties.GetName(ticket)));
        Assert.AreEqual(Visibility.Visible, notes.Visibility);
        StringAssert.StartsWith(pim.Notes[0], "Exchange Administrator requires approval from ", StringComparison.Ordinal);
        Assert.AreEqual("", builder.ProblemText);
        AssertDrawn(dark);

        using Appearance appearance = new(Application.Current.Resources, new LightWindows());
        try
        {
            appearance.Follow(app.Settings.Appearance);
            AssertLight(Picture.Of(Card(app.Shell), Width, Height, "light-builder-pim"));
        }
        finally
        {
            Appearance.Paint(Application.Current.Resources, Palettes.For(Theme.Dark, CodeColours.App));
        }

        // The page scrolled to the card, from the role and its notes down to the durations.
        static ShellView Card(ShellViewModel shell)
        {
            ShellView shown = new() { DataContext = shell };
            shown.Measure(new Size(Width, Height));
            shown.Arrange(new Rect(0, 0, Width, Height));
            shown.UpdateLayout();
            RadioButton last = Find<RadioButton>(shown, chip => AutomationProperties.GetName(chip) == "Duration: 8 hours");
            last.BringIntoView(new Rect(0, -400, last.ActualWidth, 440));
            return shown;
        }
    });

    // A hunt run on its own from its card, before the runbook is saved: the panel under the card
    // says how it stands and what it found, with the first 20 of its rows and how many there were.
    // Drawn dark, then light.
    [TestMethod]
    public void A_hunt_run_on_its_own_in_the_builder_shows_its_first_rows_under_its_card() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        BuilderPageViewModel builder = app.Shell.Pages.OfType<BuilderPageViewModel>().Single();
        app.Shell.CurrentPage = builder;
        builder.DraftName = "Script hosts";
        builder.AddCommand.Execute(StepBlock.Of("sign-in"));
        HuntStepViewModel hunt = Hunt(builder, "Shells started by scripts", "DeviceProcessEvents\n| where Timestamp > ago(1d)\n| where InitiatingProcessFileName in~ (\"powershell.exe\", \"cmd.exe\", \"wscript.exe\", \"mshta.exe\")\n| project Timestamp, DeviceName, AccountName, FileName, InitiatingProcessFileName, ProcessCommandLine");
        hunt.Expect.ChooseCommand.Execute(hunt.Expect.Choices[0]);

        StepTrialViewModel trial = Tried(builder, hunt);
        (Picture dark, ShellView view) = TrialInSight(app.Shell, hunt, TallHeight, "builder-try-rows");

        Assert.AreEqual((StepState.Succeeded, "Showing the first 20 of 2000 rows."), (trial.Shown!.State, trial.RowsText));
        Assert.AreEqual("The query returned 2000 results.", Said(view, "BuilderTrySummary"));
        Assert.AreEqual("Showing the first 20 of 2000 rows.", Said(view, "BuilderTryRows"));
        Assert.AreEqual(Visibility.Visible, Find<ResultGrid>(view, grid => grid.Table == trial.Grid).Visibility);
        Assert.AreEqual(("Run step Shells started by scripts", true), Trying(view, hunt));
        AssertDrawn(dark);
        AssertLight(Light(app, () => TrialInSight(app.Shell, hunt, TallHeight, "builder-try-rows-light").Picture));
    });

    // A hunt whose query the service refuses, run on its own: the panel says why, in the service's
    // words, as a runbook's page says it. The page is drawn alone, over the made-up tenant with
    // Graph refusing every hunt. Drawn dark, then light.
    [TestMethod]
    public void A_hunt_whose_query_the_service_refuses_says_why_under_its_card() => UiThreadHost.Run(() =>
    {
        FakeTimeProvider clock = Clock();
        using DemoNetwork network = new(clock, strict: true);
        using RefusesHunts refusing = new(network);
        using ProfileSessions sessions = new(DemoTenant.Parts(clock, network) with { Transport = refusing });
        BuilderPageViewModel builder = new(new OwnRunbooksInMemory(), [], new NoShelf(), _ => true, trials: new StepTrials(sessions.For(DemoTenant.Profile), null, clock)) { DraftName = "Device check" };
        builder.AddCommand.Execute(StepBlock.Of("sign-in"));
        HuntStepViewModel hunt = Hunt(builder, "Processes on the device", "DeviceProcessEvents\n| whre DeviceName =~ \"lt-con-0142\"");

        StepTrialViewModel trial = Tried(builder, hunt);
        Border framed = Framed(builder);
        Picture dark = TrialInSight(framed, hunt, Width - 216, Height, "builder-try-failed");

        Assert.AreEqual(StepState.Failed, trial.Shown!.State);
        Assert.AreEqual($"Microsoft Graph: POST /v1.0/security/runHuntingQuery failed with HTTP 400 (BadRequest): {RefusesHunts.Unparsed}", Said(framed, "BuilderTrySummary"));
        Assert.AreEqual(Visibility.Collapsed, Find<TextBlock>(framed, text => AutomationProperties.GetAutomationId(text) == "BuilderTryRows").Visibility);
        Assert.IsTrue(File.Exists(dark.Path));
        Assert.IsGreaterThan(200, dark.Colours);

        // A view takes a new theme's colours only once it is made in it.
        using ComposedApp app = Compose();
        Picture light = Light(app, () => TrialInSight(Framed(builder), hunt, Width - 216, Height, "builder-try-failed-light"));
        Assert.IsTrue(File.Exists(light.Path));
        Assert.AreEqual(Palettes.For(Theme.Light, CodeColours.App)["Bg.Base"], light.ColourAt(8, 8), "The page.");

        static Border Framed(BuilderPageViewModel builder)
        {
            Border framed = new() { Child = new BuilderView { DataContext = builder } };
            framed.SetResourceReference(Border.BackgroundProperty, "Bg.Base");
            return framed;
        }
    });

    // A step that uses what the runbook asks for at Run asks for it under its card first, each box
    // checked as it is typed, as on a runbook's page. Drawn dark, then light.
    [TestMethod]
    public void A_step_run_on_its_own_asks_for_the_inputs_it_uses_first() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        BuilderPageViewModel builder = app.Shell.Pages.OfType<BuilderPageViewModel>().Single();
        app.Shell.CurrentPage = builder;
        builder.DraftName = "Look into a device";
        builder.AddInputCommand.Execute(null);
        builder.InputKinds.ChooseCommand.Execute(builder.InputKinds.Choices.Single(choice => choice.Value == "user"));
        builder.InputOptional = true;
        builder.AddInputCommand.Execute(null);
        builder.AddCommand.Execute(StepBlock.Of("sign-in"));
        HuntStepViewModel hunt = Hunt(builder, "Processes on the device", "DeviceProcessEvents\n| where DeviceName =~ device\n| where isempty(user) or AccountName =~ user");
        hunt.Expect.ChooseCommand.Execute(hunt.Expect.Choices[0]);

        builder.TryStepCommand.Execute(hunt);
        StepTrialViewModel trial = hunt.Trial!;
        trial.Inputs[0].Text = "LT-CON-0142";
        builder.ChooseCommand.Execute(hunt);
        (Picture dark, ShellView view) = TrialInSight(app.Shell, hunt, Height, "builder-try-inputs");

        Assert.AreEqual(("device user", true, false), (string.Join(' ', trial.Inputs.Select(input => input.Name)), trial.IsReady, trial.HasResult));
        Assert.AreEqual("LT-CON-0142", Find<TextBox>(view, box => AutomationProperties.GetAutomationId(box) == "BuilderTryInput_device").Text);
        Assert.IsTrue(Find<Button>(view, button => AutomationProperties.GetAutomationId(button) == "BuilderTryStart").IsEnabled);
        AssertDrawn(dark);
        AssertLight(Light(app, () => TrialInSight(app.Shell, hunt, Height, "builder-try-inputs-light").Picture));
    });

    // A Jira comment previewed from its card: the comment as it would be added, word for word, and
    // nothing sent. Drawn dark, then light.
    [TestMethod]
    public void A_jira_comment_previewed_on_its_own_shows_the_comment_it_would_add() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        BuilderPageViewModel builder = app.Shell.Pages.OfType<BuilderPageViewModel>().Single();
        app.Shell.CurrentPage = builder;
        builder.DraftName = "Morning MDE check";
        builder.AddCommand.Execute(StepBlock.Of("sign-in"));
        builder.AddCommand.Execute(StepBlock.Of("incidents"));
        builder.AddCommand.Execute(StepBlock.Of("jira"));
        JiraRecordStepViewModel jira = (JiraRecordStepViewModel)builder.Selected!;
        jira.Issue = "SOC-1051";
        jira.Comment = "Morning checks for the phishing campaign, {date}.";

        StepTrialViewModel trial = Tried(builder, jira);
        (Picture dark, ShellView view) = TrialInSight(app.Shell, jira, TallHeight, "builder-try-jira");

        Assert.AreEqual((StepState.Succeeded, true, "Preview step"), (trial.Shown!.State, trial.Shown.IsPlanned, trial.ActionText));
        StringAssert.Contains(Find<TextBox>(view, box => AutomationProperties.GetAutomationId(box) == "BuilderTryDraft").Text, "Morning checks for the phishing campaign, 2026-01-12.", StringComparison.Ordinal);
        Assert.AreEqual(("Preview step Add Jira comment", true), Trying(view, jira));
        AssertDrawn(dark);
        AssertLight(Light(app, () => TrialInSight(app.Shell, jira, TallHeight, "builder-try-jira-light").Picture));
    });

    // The sign-in's card: one setting, its profile, picked from the app's own and already set to
    // the one that is open. No box to type in, and no refresh: the list is the settings file's.
    [TestMethod]
    public void A_sign_in_step_in_the_builder_picks_its_profile_set_to_the_open_one_and_says_when_another_is_picked() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        BuilderPageViewModel builder = app.Shell.Pages.OfType<BuilderPageViewModel>().Single();
        app.Shell.CurrentPage = builder;
        builder.DraftName = "Morning MDE check";
        builder.AddCommand.Execute(StepBlock.Of("sign-in"));
        SignInStepViewModel signIn = (SignInStepViewModel)builder.Selected!;

        ShellView view = new() { DataContext = app.Shell };
        Picture open = Picture.Of(view, Width, Height, "builder-sign-in");
        BuilderView page = Find<BuilderView>(view);
        ComboBox profile = Find<ComboBox>(page, box => AutomationProperties.GetAutomationId(box) == "BuilderSignInProfile");
        TextBlock note = Find<TextBlock>(page, text => AutomationProperties.GetAutomationId(text) == "BuilderStepWarning");

        Assert.AreEqual("Any profile|contoso-demo|contoso-demo-cli", string.Join('|', profile.Items.Cast<PickOption>().Select(option => option.Text)));
        Assert.AreEqual(("contoso-demo", "Profile"), (((PickOption)profile.SelectedItem).Text, AutomationProperties.GetName(profile)));
        Assert.AreEqual(Visibility.Collapsed, Find<Button>(page, button => AutomationProperties.GetAutomationId(button) == "BuilderSignInProfileRefresh").Visibility);
        Assert.AreEqual(Visibility.Collapsed, note.Visibility);
        Assert.IsFalse(
            Descendants(page).OfType<TextBox>().Any(box => AutomationProperties.GetName(box) == AppTexts.BuilderStepName.Format()),
            "A sign-in's card has no name box, which would read as asking for a user name.");
        Assert.IsTrue(ClosedPick.GetOpensList(profile), "A closed pick box opens its list at a key rather than change its value.");

        signIn.ProfileField.Chosen = signIn.ProfileField.Choices[2];
        ShellView again = new() { DataContext = app.Shell };
        Picture other = Picture.Of(again, Width, Height, "builder-sign-in-other");
        TextBlock said = Find<TextBlock>(again, text => AutomationProperties.GetAutomationId(text) == "BuilderStepWarning");

        Assert.AreEqual((Visibility.Visible, "Runs on contoso-demo-cli only. Lists on this page are read from the open profile, contoso-demo."), (said.Visibility, said.Text));
        Assert.AreEqual("", builder.ProblemText);
        AssertDrawn(open);
        AssertDrawn(other);
    });

    // On a profile that signs in with the Azure CLI, each card says what its sign-in can't reach and
    // what to do, a box in the workflow it can't run is marked, and the steps to add say so too.
    // Save is never stopped. Drawn dark, then light.
    [TestMethod]
    public void On_an_azure_cli_profile_the_builder_says_what_its_sign_in_cant_reach() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        Assert.IsNull(app.SwitchTo(DemoTenant.CliProfile.Name));
        BuilderPageViewModel builder = app.Shell.Pages.OfType<BuilderPageViewModel>().Single();
        app.Shell.CurrentPage = builder;
        builder.DraftName = "Morning queue";
        builder.AddCommand.Execute(StepBlock.Of("sign-in"));
        builder.AddCommand.Execute(StepBlock.Of("incidents"));
        builder.AddCommand.Execute(StepBlock.Of("approvals"));
        builder.AddCommand.Execute(StepBlock.Of("hunt"));
        HuntStepViewModel hunt = (HuntStepViewModel)builder.Selected!;
        hunt.Name = "Failed sign-ins";
        hunt.Query = "DeviceLogonEvents\n| where ActionType == \"LogonFailed\"";

        ShellView view = Cards(app.Shell);
        Picture dark = Picture.Of(view, Width, Height, "builder-reach");
        BuilderView page = Find<BuilderView>(view);

        Assert.AreEqual(
            $"{AppTexts.ReachCant.Format()}|{AppTexts.ReachApprovals.Format()}|{AppTexts.ReachCantHunt.Format()}",
            string.Join('|', Descendants(page).OfType<TextBlock>().Where(text => AutomationProperties.GetAutomationId(text) == "BuilderStepReach" && text.Visibility == Visibility.Visible).Select(text => text.Text)));
        Assert.AreEqual(2, Descendants(page).OfType<System.Windows.Shapes.Path>().Count(mark => AutomationProperties.GetAutomationId(mark) == "BuilderWorkflowReach" && mark.Visibility == Visibility.Visible));
        Assert.AreEqual(
            "pim incidents approvals hunt cases pivot device-checks incident detections conditional-access pim-read",
            string.Join(' ', Descendants(page).OfType<TextBlock>().Where(text => AutomationProperties.GetAutomationId(text) == "BuilderBlockAzureCli" && text.Visibility == Visibility.Visible).Select(text => ((StepBlock)text.DataContext).Kind)));
        Assert.AreEqual((string.Empty, true), (builder.ProblemText, builder.SaveCommand.CanExecute(null)));
        AssertDrawn(dark);
        Assert.IsTrue(File.Exists(Picture.Of(new ShellView { DataContext = app.Shell }, 960, Height, "builder-reach-960").Path), "The narrowest the window may be.");

        using Appearance appearance = new(Application.Current.Resources, new LightWindows());
        try
        {
            appearance.Follow(app.Settings.Appearance);
            AssertLight(Picture.Of(Cards(app.Shell), Width, Height, "light-builder-reach"));
        }
        finally
        {
            Appearance.Paint(Application.Current.Resources, Palettes.For(Theme.Dark, CodeColours.App));
        }

        // The steps scrolled to the incidents card, so its note and the cards after it are in sight.
        static ShellView Cards(ShellViewModel shell)
        {
            ShellView shown = new() { DataContext = shell };
            shown.Measure(new Size(Width, Height));
            shown.Arrange(new Rect(0, 0, Width, Height));
            shown.UpdateLayout();
            TextBlock first = Find<TextBlock>(shown, text => AutomationProperties.GetAutomationId(text) == "BuilderStepReach" && text.Visibility == Visibility.Visible);
            first.BringIntoView(new Rect(0, -40, first.ActualWidth, 300));
            return shown;
        }
    });

    // The daily checks on a profile that signs in with the Azure CLI: before a run, the page names
    // the steps its sign-in can't run and what to do, their boxes are marked, and the hunt chosen
    // says why in its panel. Nothing is stopped. Drawn dark, then light.
    [TestMethod]
    public void On_an_azure_cli_profile_a_runbooks_page_names_the_steps_its_sign_in_cant_run() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        Assert.IsNull(app.SwitchTo(DemoTenant.CliProfile.Name));
        RunbookPageViewModel runs = app.Shell.Pages.OfType<RunbookPageViewModel>().Single(page => page.Id == RunbookPageViewModel.IdFor(DemoRunbooks.DailyChecksId));
        app.Shell.CurrentPage = runs;
        runs.SelectedStep = runs.Steps.Single(step => step.Id == "updates");

        ShellView view = new() { DataContext = app.Shell };
        Picture dark = Picture.Of(view, Width, Height, "runs-reach");
        TextBlock line = Find<TextBlock>(view, text => AutomationProperties.GetAutomationId(text) == "RunReach");
        TextBlock note = Find<TextBlock>(view, text => AutomationProperties.GetAutomationId(text) == "RunStepReach");

        Assert.AreEqual("pim incidents updates protection admins", string.Join(' ', runs.Steps.Where(step => step.CantRun).Select(step => step.Id)));
        Assert.AreEqual((runs.ReachText, true), (line.Text, Shown(line)));
        Assert.AreEqual((AppTexts.ReachBlockCant.Format(), true), (note.Text, Shown(note)));
        Assert.IsTrue(runs.RunCommand.CanExecute(null));
        AssertDrawn(dark);
        AssertRunPageFits(view, narrow: false, "At 1280 by 800");
        ShellView narrowest = new() { DataContext = app.Shell };
        Assert.IsTrue(File.Exists(Picture.Of(narrowest, 960, Height, "runs-reach-960").Path), "The narrowest the window may be.");
        AssertRunPageFits(narrowest, narrow: true, "At 960 by 800");

        // Scrolled down to the hunt's panel: why, as its reader says when the Azure CLI's token is refused.
        note.BringIntoView(new Rect(0, -120, note.ActualWidth, 260));
        AssertDrawn(Picture.Of(view, Width, Height, "runs-reach-step"));

        // The Sign in step's plan: how the profile signs in, and each service it asks a token for as a run starts.
        runs.SelectedStep = runs.Steps[0];
        Assert.AreEqual(
            $"profile {DemoTenant.CliProfile.Name}|tenant {DemoTenant.TenantId}|sign-in Azure CLI|services Azure Resource Manager, Microsoft Graph",
            string.Join('|', runs.Steps[0].PlanFacts.Select(fact => $"{fact.Label} {fact.Value}")));
        ShellView signIn = new() { DataContext = app.Shell };
        signIn.Measure(new Size(Width, Height));
        signIn.Arrange(new Rect(0, 0, Width, Height));
        signIn.UpdateLayout();
        Find<ScrollViewer>(signIn, scroller => scroller.Name == "Page").ScrollToEnd();
        AssertDrawn(Picture.Of(signIn, Width, Height, "runs-reach-sign-in"));

        using Appearance appearance = new(Application.Current.Resources, new LightWindows());
        try
        {
            appearance.Follow(app.Settings.Appearance);
            AssertLight(Draw(app.Shell, "light-runs-reach"));
        }
        finally
        {
            Appearance.Paint(Application.Current.Resources, Palettes.For(Theme.Dark, CodeColours.App));
        }

        // Shown when it and everything it is in are: drawn off screen, nothing is IsVisible.
        static bool Shown(DependencyObject element) =>
            element is not UIElement { Visibility: not Visibility.Visible } && (VisualTreeHelper.GetParent(element) is not { } parent || Shown(parent));
    });

    // The builder is worked with the keyboard and a screen reader as well as the mouse. A card's
    // heading and a runbook on the left are buttons; a chip is a radio button that says its row's
    // label and stays chosen when pressed again; a button that would do nothing is disabled.
    [TestMethod]
    public void The_builders_cards_rows_and_chips_are_buttons_that_say_what_they_are() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        BuilderPageViewModel builder = app.Shell.Pages.OfType<BuilderPageViewModel>().Single();
        app.Shell.CurrentPage = builder;
        ShellView bare = new() { DataContext = app.Shell };
        Picture none = Picture.Of(bare, Width, Height, "builder-no-steps");

        // With no steps the page says so, draws no workflow, and each runbook on the left is a button of its name.
        Assert.AreEqual(Visibility.Visible, Find<Border>(bare, box => box.Name == "NoSteps").Visibility);
        Assert.AreEqual(Visibility.Collapsed, Find<Border>(bare, box => box.Name == "Workflow").Visibility);
        Assert.AreEqual(
            string.Join('|', builder.Mine.Select(runbook => runbook.Name)),
            string.Join('|', Descendants(bare).OfType<Button>().Where(row => AutomationProperties.GetAutomationId(row) == "BuilderMine").Select(AutomationProperties.GetName)));
        Assert.AreEqual(
            string.Join('|', builder.Team.Select(runbook => $"Copy {runbook.Name}")),
            string.Join('|', Descendants(bare).OfType<Button>().Where(row => AutomationProperties.GetAutomationId(row) == "BuilderTeam").Select(AutomationProperties.GetName)));
        Assert.IsNotEmpty(builder.Mine);

        builder.DraftName = "Morning";
        builder.AddCommand.Execute(StepBlock.Of("sign-in"));
        builder.AddCommand.Execute(StepBlock.Of("incidents"));
        builder.AddCommand.Execute(StepBlock.Of("alerts"));
        AlertsStepViewModel alerts = (AlertsStepViewModel)builder.Selected!;
        ShellView view = new() { DataContext = app.Shell };
        Picture cards = Picture.Of(view, Width, Height, "builder-cards");
        BuilderView page = Find<BuilderView>(view);

        // The box that says there are no steps is gone once there are, and the workflow is drawn.
        Assert.AreEqual(Visibility.Collapsed, Find<Border>(page, box => box.Name == "NoSteps").Visibility);
        Assert.AreEqual(Visibility.Visible, Find<Border>(page, box => box.Name == "Workflow").Visibility);

        // Each card's heading is a button the keyboard stops on, pressed while its step is open.
        List<ToggleButton> headings = [.. Descendants(page).OfType<ToggleButton>().Where(heading => AutomationProperties.GetAutomationId(heading) == "BuilderStepHeader")];
        Assert.AreEqual(
            string.Join('|', builder.Steps.Select(step => step.HeaderName)),
            string.Join('|', headings.Select(AutomationProperties.GetName)));
        Assert.StartsWith("3. Check alerts, ", alerts.HeaderName);
        Assert.AreEqual("False|False|True", string.Join('|', headings.Select(heading => heading.IsChecked)));
        Assert.IsTrue(headings.TrueForAll(heading => heading.Focusable && heading.IsTabStop && heading.IsEnabled));

        // A screen reader presses it as a toggle, which raises no click: the step opens all the same.
        ((IToggleProvider)new ToggleButtonAutomationPeer(headings[1])).Toggle();

        Assert.AreSame(builder.Steps[1], builder.Selected);
        Assert.AreEqual("False|True|False", string.Join('|', headings.Select(heading => heading.IsChecked)));

        ((IToggleProvider)new ToggleButtonAutomationPeer(headings[1])).Toggle();

        Assert.IsNull(builder.Selected);
        builder.ChooseCommand.Execute(alerts);
        Assert.AreEqual("False|False|True", string.Join('|', headings.Select(heading => heading.IsChecked)));

        // Move up and Move down are off where the step has nowhere to go.
        Assert.AreEqual(
            "Move up Sign in:False|Move down Sign in:False|Move up Check incidents:False|Move down Check incidents:True|Move up Check alerts:True|Move down Check alerts:False",
            string.Join('|', Descendants(page).OfType<Button>().Where(button => AutomationProperties.GetName(button).StartsWith("Move ", StringComparison.Ordinal)).Select(button => $"{AutomationProperties.GetName(button)}:{button.IsEnabled}")));

        // A chip is a radio button named with its row's label.
        UiThreadHost.Until(() => Descendants(page).OfType<RadioButton>().Any());
        RadioButton Chip(string value) => Descendants(page).OfType<RadioButton>().Single(chip => ReferenceEquals(chip.DataContext, alerts.Severity.Choices.Single(choice => choice.Value == value)));
        RadioButton high = Chip("high");
        RadioButton medium = Chip("medium");
        Assert.IsEmpty(Descendants(page).OfType<ToggleButton>().Where(chip => chip is not RadioButton && chip.Content is "High"));
        Assert.AreEqual(("Minimum severity: High", "Minimum severity: Medium"), (AutomationProperties.GetName(high), AutomationProperties.GetName(medium)));
        Assert.AreEqual((true, false, "High"), (high.IsChecked, medium.IsChecked, high.Content));

        // Pressed again, the chosen chip stays chosen, by the mouse and by a screen reader.
        Press(high);
        ((ISelectionItemProvider)new RadioButtonAutomationPeer(high)).Select();

        Assert.AreEqual((true, false, "high"), (high.IsChecked, medium.IsChecked, alerts.Severity.Value));

        Press(medium);

        Assert.AreEqual((false, true, "medium"), (high.IsChecked, medium.IsChecked, alerts.Severity.Value));

        ((ISelectionItemProvider)new RadioButtonAutomationPeer(high)).Select();

        Assert.AreEqual((true, false, "high"), (high.IsChecked, medium.IsChecked, alerts.Severity.Value));
        AssertDrawn(none);
        AssertDrawn(cards);
    });

    // A new runbook with no steps says to drag one in and offers the app's runbooks to start from,
    // each a button named for what it starts. Pressed, one puts its steps in, not saved.
    [TestMethod]
    public void An_empty_new_runbook_offers_runbooks_to_start_from_and_one_pressed_puts_its_steps_in() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        BuilderPageViewModel builder = app.Shell.Pages.OfType<BuilderPageViewModel>().Single();
        app.Shell.CurrentPage = builder;
        List<Button> starts = [];

        foreach (int width in new[] { Width, 960 })
        {
            ShellView view = new() { DataContext = app.Shell };
            Picture picture = Picture.Of(view, width, Height, width == Width ? "builder-start" : $"builder-start-{width}");
            starts = [.. Descendants(view).OfType<Button>().Where(button => AutomationProperties.GetAutomationId(button) == "BuilderStart")];

            Assert.AreEqual(
                "Start from Morning check|Start from Device investigation|Start from Weekly check|Start from Shift handover",
                string.Join('|', starts.Select(AutomationProperties.GetName)),
                $"At {width}");
            Assert.IsTrue(starts.TrueForAll(button => button.IsEnabled && button.Focusable && button.ActualWidth > 150), $"At {width}");
            Assert.AreEqual(builder.Starts[1].Purpose, AutomationProperties.GetHelpText(starts[1]));
            AssertDrawnAt(picture, width);
        }

        AssertLight(Light(app, () => Draw(app.Shell, "builder-start-light")));
        Press(starts[0]);

        ShellView started = new() { DataContext = app.Shell };
        Picture picked = Picture.Of(started, Width, Height, "builder-started");
        Assert.AreEqual(("Morning check", 7, true, null), (builder.DraftName, builder.Steps.Count, builder.IsDirty, builder.EditingId));
        Assert.AreEqual(Visibility.Collapsed, Find<Border>(started, box => box.Name == "NoSteps").Visibility);
        Assert.IsFalse(builder.ShowsStarts, "Never offered over steps.");
        AssertDrawn(picked);
    });

    // Each step's card has Duplicate beside Remove, named for its step, and off on the sign-in, of
    // which a runbook has one. A step removed is offered back above the steps with Undo, and in a
    // note in the corner with an Undo of its own: either puts it back, and the other goes off.
    [TestMethod]
    public void A_steps_card_duplicates_it_and_a_step_removed_is_offered_back_with_undo() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        BuilderPageViewModel builder = app.Shell.Pages.OfType<BuilderPageViewModel>().Single();
        app.Shell.CurrentPage = builder;
        builder.DraftName = "Morning triage";
        builder.AddCommand.Execute(StepBlock.Of("sign-in"));
        builder.AddCommand.Execute(StepBlock.Of("incidents"));
        builder.AddCommand.Execute(StepBlock.Of("alerts"));
        builder.AddCommand.Execute(StepBlock.Of("approvals"));
        builder.DuplicateCommand.Execute(builder.Steps[2]);
        builder.RemoveCommand.Execute(builder.Steps[4]);
        Assert.AreSame(builder.Steps[3], builder.Selected, "The copy is open.");

        // The note says it too, with Undo, until it goes.
        ShellView noted = new() { DataContext = app.Shell };
        Picture undoing = Picture.Of(noted, Width, Height, "builder-undo");
        Button note = Find<Button>(noted, button => AutomationProperties.GetAutomationId(button) == "NoteUndo");
        Assert.AreEqual(("Undo for notification: Removed Check approvals.", true, Visibility.Visible), (AutomationProperties.GetName(note), note.IsEnabled, note.Visibility));
        AssertDrawn(undoing);
        app.Shell.Toasts.Items.Single().CloseCommand.Execute(null);

        foreach (int width in new[] { Width, 960 })
        {
            (Picture picture, ShellView view) = StepsInSight(app.Shell, width, width == Width ? "builder-duplicate" : $"builder-duplicate-{width}");
            List<Button> copies = [.. Descendants(view).OfType<Button>().Where(button => AutomationProperties.GetAutomationId(button) == "BuilderDuplicate")];
            TextBlock removed = Find<TextBlock>(view, text => AutomationProperties.GetAutomationId(text) == "BuilderRemoved");
            Button undo = Find<Button>(view, button => AutomationProperties.GetAutomationId(button) == "BuilderUndo");

            Assert.AreEqual(
                "Duplicate Sign in:False|Duplicate Check incidents:True|Duplicate Check alerts:True|Duplicate Check alerts (copy):True",
                string.Join('|', copies.Select(button => $"{AutomationProperties.GetName(button)}:{button.IsEnabled}")),
                $"At {width}");
            Assert.IsTrue(copies.TrueForAll(button => button.Focusable && button.ToolTip is "Adds a copy of this step after it."));
            Assert.AreEqual(("Removed Check approvals.", "Undo removing Check approvals", true), (removed.Text, AutomationProperties.GetName(undo), undo.IsEnabled));
            AssertDrawnAt(picture, width);
        }

        AssertLight(Light(app, () => StepsInSight(app.Shell, Width, "builder-duplicate-light").Picture));

        // Undo on the page puts the step back where it was, open, and the bar above the steps goes.
        (_, ShellView shown) = StepsInSight(app.Shell, Width, "builder-undone");
        Press(Find<Button>(shown, button => AutomationProperties.GetAutomationId(button) == "BuilderUndo"));

        Assert.AreEqual("sign-in incidents alerts alerts-2 approvals", string.Join(' ', builder.Steps.Select(step => step.Id)));
        Assert.AreSame(builder.Steps[4], builder.Selected);
        Assert.AreEqual(Visibility.Collapsed, Find<Border>(shown, box => box.Name == "Removed").Visibility);
    });

    // A hunt's card fills in from the library: its pick lists the hunts by name with what each is
    // for, drawn open as a click opens it. Over a query typed, the card asks before it replaces it.
    [TestMethod]
    public void A_hunts_card_picks_from_the_library_and_asks_before_it_replaces_a_query_typed() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        BuilderPageViewModel builder = app.Shell.Pages.OfType<BuilderPageViewModel>().Single();
        app.Shell.CurrentPage = builder;
        builder.DraftName = "Morning triage";
        builder.AddCommand.Execute(StepBlock.Of("sign-in"));
        builder.AddCommand.Execute(StepBlock.Of("hunt"));
        HuntStepViewModel hunt = (HuntStepViewModel)builder.Selected!;

        foreach (int width in new[] { Width, 960 })
        {
            (Picture picture, ComboBox box, FrameworkElement list) = WithListOpen(app.Shell, "BuilderHuntLibrary", width, width == Width ? "builder-library" : $"builder-library-{width}");

            Assert.AreEqual(("From library", AppTexts.BuilderHuntLibraryTip.Format(), false), (AutomationProperties.GetName(box), AutomationProperties.GetHelpText(box), box.IsDropDownOpen));
            Assert.AreEqual(Visibility.Visible, Find<TextBlock>(VisualTreeHelper.GetParent(box), text => text.Text == "Select a hunt").Visibility, "An empty box says what to pick.");
            Assert.AreEqual(string.Join('|', DemoRunbooks.Hunts.Select(entry => entry.Name)), string.Join('|', box.Items.Cast<PickOption>().Select(option => option.Text)));
            Assert.HasCount(DemoRunbooks.Hunts.Count, Descendants(list).OfType<ComboBoxItem>().ToList(), $"Every hunt is drawn in the list at {width}.");
            AssertDrawnAt(picture, width);
        }

        // Picked, a hunt fills in the card; then over a query typed, another asks first.
        hunt.LibraryField.Chosen = hunt.LibraryField.Choices[0];
        Assert.AreEqual((DemoRunbooks.Hunts[0].Name, DemoRunbooks.Hunts[0].Query), (hunt.Name, hunt.Query));
        hunt.Query += "\n| take 10";
        hunt.LibraryField.Chosen = hunt.LibraryField.Choices[1];

        ShellView asking = new() { DataContext = app.Shell };
        Picture asked = Picture.Of(asking, Width, Height, "builder-library-replace");
        TextBlock question = Find<TextBlock>(asking, text => AutomationProperties.GetAutomationId(text) == "BuilderHuntReplaceAsk");
        List<Button> answers = [.. Descendants(asking).OfType<Button>().Where(button => AutomationProperties.GetAutomationId(button) is "BuilderHuntReplace" or "BuilderHuntKeep")];

        Assert.AreEqual($"Replace the query in this step with {DemoRunbooks.Hunts[1].Name}?", question.Text);
        Assert.AreEqual("Replace:True|Cancel:True", string.Join('|', answers.Select(button => $"{button.Content}:{button.IsEnabled}")));
        Assert.AreEqual(AutomationLiveSetting.Polite, AutomationProperties.GetLiveSetting(question));
        AssertDrawn(asked);

        Press(answers[0]);
        Assert.AreEqual((DemoRunbooks.Hunts[1].Name, DemoRunbooks.Hunts[1].Query, false), (hunt.Name, hunt.Query, hunt.IsAskingReplace));

        AssertLight(Light(app, () => WithListOpen(app.Shell, "BuilderHuntLibrary", Width, "builder-library-light").Picture));
    });

    // Each of the person's runbooks on the left has a menu, by a right-click, Shift+F10 or the menu
    // key, that makes a copy of it, opened not saved. The menu is never opened, which would put a
    // window on the desktop: it is given its row as its target and laid out, as WPF does.
    [TestMethod]
    public void Each_of_your_runbooks_on_the_left_has_a_menu_that_makes_a_copy_of_it() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        BuilderPageViewModel builder = app.Shell.Pages.OfType<BuilderPageViewModel>().Single();
        app.Shell.CurrentPage = builder;
        ShellView view = new() { DataContext = app.Shell };
        view.Measure(new Size(Width, Height));
        view.Arrange(new Rect(0, 0, Width, Height));
        view.UpdateLayout();
        Button row = Find<Button>(view, button => AutomationProperties.GetAutomationId(button) == "BuilderMine");
        ContextMenu menu = row.ContextMenu!;
        menu.PlacementTarget = row;
        menu.Measure(new Size(400, 300));
        menu.Arrange(new Rect(0, 0, 400, 300));
        menu.UpdateLayout();
        MenuItem item = menu.Items.OfType<MenuItem>().Single();

        Assert.IsFalse(menu.IsOpen);
        Assert.AreSame(builder, menu.DataContext);
        Assert.AreSame(builder.CopyMineCommand, item.Command);
        Assert.AreEqual(("Make a copy", builder.Mine[0], "BuilderCopyMine"), (item.Header, item.CommandParameter, AutomationProperties.GetAutomationId(item)));

        item.Command.Execute(item.CommandParameter);

        Assert.AreEqual(($"{builder.Mine[0].Name} (copy)", null, true), (builder.DraftName, builder.EditingId, builder.IsDirty));
    });

    // One of the person's own runbooks copied from a team runbook that has changed since: its run
    // page and the builder with it open say so, each with Dismiss, dark and light. One note: dismissed
    // on the run page, it goes from the builder too, and the copy keeps the team runbook's new hash.
    [TestMethod]
    public void A_copy_of_a_team_runbook_that_has_changed_says_so_on_its_page_and_in_the_builder() => UiThreadHost.Run(() =>
    {
        FakeTimeProvider clock = Clock();
        using ProfileSessions sessions = new(DemoTenant.Parts(clock, new DemoNetwork(clock, strict: false)));
        RunbookSettings team = RunbookSettings.AllFrom(SettingsFile.Parse(DemoRunbooks.SavedRunbooks(), "settings.json")).Single(runbook => runbook.Id == DemoRunbooks.DailyChecksId);
        RunbookSettings copy = team with { Id = "my-daily-checks", Name = $"{team.Name} (copy)", CopiedFrom = CopiedFrom.Of(team) };
        RunbookSettings changed = team with { Steps = [.. team.Steps.SkipLast(1)] };
        OwnRunbooksInMemory own = new();
        _ = own.Keep([copy]);
        CopiedRunbooks copies = new(own, [changed]);
        RunbookPageViewModel page = new(new RunbookBuilder(sessions.For(DemoTenant.Profile), null, clock).Build(copy), new RunbookRunner(clock), clock, new RunHistory(null), place: RailPlace.OwnRunbook) { CopyNote = copies.For(copy) };
        BuilderPageViewModel builder = new(own, [changed], new NoShelf(), _ => true, copies: copies);
        ShellViewModel shell = new([page, builder], null, isDemo: true, "0.1.0", clock: clock);
        builder.OpenCommand.Execute(builder.Mine.Single());

        Picture run = Draw(shell, "copied-changed");
        shell.CurrentPage = builder;
        Picture building = Draw(shell, "builder-copied-changed");
        ShellView view = new() { DataContext = shell };
        view.Measure(new Size(Width, Height));
        view.Arrange(new Rect(0, 0, Width, Height));
        view.UpdateLayout();

        string said = AppTexts.RunsCopiedChanged.Format(new Core.Words.TextValue("name", team.Name));
        Assert.AreEqual(said, Find<TextBlock>(view, text => AutomationProperties.GetAutomationId(text) == "BuilderCopied").Text);
        Assert.AreSame(page.CopyNote, builder.CopyNote);
        Assert.AreEqual(AppTexts.RunsCopiedDismissTip.Format(), Find<Button>(view, button => AutomationProperties.GetAutomationId(button) == "BuilderCopiedDismiss").ToolTip);
        AssertDrawn(run);
        AssertDrawn(building);
        Appearance.Paint(Application.Current.Resources, Palettes.For(Theme.Light, CodeColours.App));
        try
        {
            AssertLight(Draw(shell, "light-builder-copied-changed"));
            shell.CurrentPage = page;
            AssertLight(Draw(shell, "light-copied-changed"));
        }
        finally
        {
            // Every other picture is of the app's own dark.
            Appearance.Paint(Application.Current.Resources, Palettes.For(Theme.Dark, CodeColours.App));
        }

        page.CopyNote!.DismissCommand.Execute(null);

        Assert.IsFalse(builder.CopyNote!.IsShown);
        Assert.AreEqual(CopiedFrom.Of(changed), own.Read().Runbooks.Single().CopiedFrom);
    });

    // The runbook being built is drawn as a runbook's page draws one: a box for each step, in the
    // column of the stage it will run in, with lines from the steps it waits for. Each box is a
    // button named as its card's heading is; pressed, it opens that card, and it is ringed while
    // the card is open. It is drawn across the page above the editor, and scrolls sideways when wider.
    [TestMethod]
    public void The_builders_workflow_draws_a_box_for_each_step_and_a_box_pressed_opens_its_card() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        BuilderPageViewModel builder = app.Shell.Pages.OfType<BuilderPageViewModel>().Single();
        app.Shell.CurrentPage = builder;
        builder.DraftName = "Morning triage";
        builder.AddCommand.Execute(StepBlock.Of("sign-in"));
        builder.AddCommand.Execute(StepBlock.Of("incidents"));
        builder.AddCommand.Execute(StepBlock.Of("alerts"));
        builder.AddCommand.Execute(StepBlock.Of("approvals"));
        BuilderStepViewModel approvals = builder.Selected!;
        approvals.OnlyIfSteps.ChooseCommand.Execute(approvals.OnlyIfSteps.Choices.Single(choice => choice.Value == "alerts"));
        builder.AddCommand.Execute(StepBlock.Of("jira"));
        ((JiraRecordStepViewModel)builder.Selected!).Issue = "SOC-1042";
        builder.ChooseCommand.Execute(builder.Steps[2]);

        foreach (int width in new[] { Width, 960 })
        {
            ShellView view = new() { DataContext = app.Shell };
            Picture picture = Picture.Of(view, width, Height, width == Width ? "builder-workflow" : $"builder-workflow-{width}");
            BuilderView page = Find<BuilderView>(view);
            Border workflow = Find<Border>(page, box => box.Name == "Workflow");
            ScrollViewer sideways = Find<ScrollViewer>(workflow);
            ScrollViewer editor = (ScrollViewer)page.FindName("Editor");
            List<Button> boxes = [.. Descendants(page).OfType<Button>().Where(box => AutomationProperties.GetAutomationId(box) == "BuilderWorkflowStep")];
            Button Box(int number) => boxes.Single(box => ReferenceEquals(box.DataContext, builder.Steps[number - 1]));
            Point At(int number) => Box(number).TranslatePoint(new Point(0, 0), workflow);

            // A box for each step, column by column, each a button the keyboard stops on.
            Assert.AreEqual(
                string.Join('|', builder.Diagram.Select(box => box.Step.HeaderName)),
                string.Join('|', boxes.Select(AutomationProperties.GetName)),
                $"At {width}");
            Assert.HasCount(5, boxes);
            Assert.StartsWith("1. Sign in, ", AutomationProperties.GetName(boxes[0]));
            Assert.IsTrue(boxes.TrueForAll(box => box.Focusable && box.IsTabStop && box.IsEnabled && box.Visibility == Visibility.Visible));
            Assert.AreEqual(approvals.OnlyIfSummary, AutomationProperties.GetHelpText(Box(4)));

            // The checks side by side after the sign-in, the step run only if after the check it asks
            // about, and the Jira step after every check.
            Assert.IsLessThan(At(2).X, At(1).X);
            Assert.AreEqual((At(2).X, true), (At(3).X, At(2).Y < At(3).Y));
            Assert.IsGreaterThan(At(3).X, At(4).X);
            Assert.IsGreaterThan(At(4).X, At(5).X);

            // Across the page, above the editor: four stages fit at 1280, and at 960 it scrolls sideways.
            Assert.IsTrue(Wheel.GetPassOn(sideways));
            Assert.IsLessThan(editor.TranslatePoint(new Point(0, 0), page).Y, workflow.TranslatePoint(new Point(0, 0), page).Y);
            Assert.AreEqual(page.ActualWidth - 64, workflow.ActualWidth, 1, $"At {width}");
            Assert.AreEqual(width == 960, sideways.ScrollableWidth > 0, $"At {width}");

            // The box of the open card is ringed; another pressed opens its card in its place.
            Assert.AreEqual("Collapsed|Collapsed|Visible|Collapsed|Collapsed", Rings(boxes));
            Press(Box(1));
            Assert.AreSame(builder.Steps[0], builder.Selected);
            Assert.AreEqual("Visible|Collapsed|Collapsed|Collapsed|Collapsed", Rings(boxes));
            Assert.IsTrue(Descendants(page).OfType<ToggleButton>().First(heading => AutomationProperties.GetAutomationId(heading) == "BuilderStepHeader").IsChecked);
            Press(Box(1));
            Assert.AreSame(builder.Steps[0], builder.Selected, "Pressed again, its card stays open.");
            builder.ChooseCommand.Execute(builder.Steps[2]);
            if (width == Width)
            {
                AssertDrawn(picture);
            }
        }

        static string Rings(List<Button> boxes) => string.Join('|', boxes.Select(box => ((Border)box.Template.FindName("Ring", box)).Visibility));
    });

    // A runbook of four checks side by side draws a tall workflow. On a short page, as on a laptop
    // or CI's screen, it is put away so the runbook's steps and the steps to add keep their room;
    // on a taller page it takes no more than its share of the height, and scrolls in it.
    [TestMethod]
    public void The_builders_workflow_gives_way_to_the_steps_on_a_short_page_and_keeps_to_its_share_on_a_tall_one() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        BuilderPageViewModel builder = app.Shell.Pages.OfType<BuilderPageViewModel>().Single();
        app.Shell.CurrentPage = builder;
        builder.DraftName = "Morning triage";
        builder.AddCommand.Execute(StepBlock.Of("sign-in"));
        builder.AddCommand.Execute(StepBlock.Of("pim"));
        builder.AddCommand.Execute(StepBlock.Of("incidents"));
        builder.AddCommand.Execute(StepBlock.Of("alerts"));
        builder.AddCommand.Execute(StepBlock.Of("devices"));
        builder.AddCommand.Execute(StepBlock.Of("approvals"));
        builder.ChooseCommand.Execute(builder.Steps[0]);
        foreach ((int width, int height, string name) in new[] { (1040, 700, "builder-short"), (Width, 1000, "builder-tall") })
        {
            ShellView view = new() { DataContext = app.Shell };
            Picture picture = Picture.Of(view, width, height, name);
            BuilderView page = Find<BuilderView>(view);
            Border workflow = Find<Border>(page, box => box.Name == "Workflow");
            ScrollViewer editor = (ScrollViewer)page.FindName("Editor");
            Button block = Descendants(page).OfType<Button>().First(button => AutomationProperties.GetAutomationId(button) == "BuilderBlock");
            ScrollViewer blocks = Ancestor<ScrollViewer>(block);
            if (page.ActualHeight < BuilderView.ShortBelow)
            {
                Assert.AreEqual(Visibility.Collapsed, workflow.Visibility, $"At {width} by {height}");
            }
            else
            {
                Assert.AreEqual(Visibility.Visible, workflow.Visibility, $"At {width} by {height}");
                // A pixel over at most, as layout rounds to whole pixels.
                Assert.IsLessThanOrEqualTo((page.ActualHeight * BuilderView.WorkflowShare) + 1, workflow.ActualHeight, $"At {width} by {height}");
                Assert.IsGreaterThan(0, Find<ScrollViewer>(workflow).ScrollableHeight, "Four checks side by side scroll in the workflow's share.");
            }

            // Room to work in, and a whole step to add in sight, as a person (and the UI tests) need.
            Assert.IsGreaterThan(300, editor.ViewportHeight, $"At {width} by {height}");
            Assert.IsGreaterThan(block.ActualHeight, blocks.ViewportHeight, $"At {width} by {height}");
            AssertDrawn(picture);
        }
    });

    // An empty pick box says what to pick, its Refresh button names its list, and what a step
    // holds that the profile doesn't have is said on its card whether the card is open or not.
    [TestMethod]
    public void A_pick_box_in_the_builder_says_what_to_pick_and_a_card_says_what_its_profile_lacks() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        BuilderPageViewModel builder = app.Shell.Pages.OfType<BuilderPageViewModel>().Single();
        app.Shell.CurrentPage = builder;
        builder.DraftName = "Roles";
        builder.AddCommand.Execute(StepBlock.Of("pim"));
        PimStepViewModel pim = (PimStepViewModel)builder.Selected!;
        UiThreadHost.Until(() => pim.RoleField.List is { IsRead: true });
        ShellView view = new() { DataContext = app.Shell };
        Picture empty = Picture.Of(view, Width, Height, "builder-pick-empty");
        BuilderView page = Find<BuilderView>(view);
        ComboBox role = Find<ComboBox>(page, box => AutomationProperties.GetAutomationId(box) == "BuilderPimRole");
        TextBlock prompt = Find<TextBlock>(page, text => text.Text == "Select a role");

        Assert.AreEqual((Visibility.Visible, "Select a role", null), (prompt.Visibility, AutomationProperties.GetHelpText(role), role.SelectedItem));
        Assert.AreEqual("Refresh Role", AutomationProperties.GetName(Find<Button>(page, button => AutomationProperties.GetAutomationId(button) == "BuilderPimRoleRefresh")));
        Assert.AreEqual("Step 1: Role is required.", Find<TextBlock>(page, text => AutomationProperties.GetAutomationId(text) == "BuilderProblem").Text);
        Assert.AreEqual("Step 1: Role is required.", AutomationProperties.GetHelpText(Find<Button>(page, button => button.Content is "Save")));

        // A role the profile isn't eligible for, kept from a runbook made elsewhere.
        pim.Role = "Global Administrator";
        UiThreadHost.Until(() => pim.HasWarning);
        builder.ChooseCommand.Execute(pim);
        ShellView closed = new() { DataContext = app.Shell };
        Picture kept = Picture.Of(closed, Width, Height, "builder-pick-missing");
        TextBlock warning = Find<TextBlock>(closed, text => AutomationProperties.GetAutomationId(text) == "BuilderStepWarning");

        Assert.IsNull(builder.Selected, "The card is closed.");
        Assert.AreEqual((Visibility.Visible, "Role: Not eligible on this profile"), (warning.Visibility, warning.Text));
        AssertDrawn(empty);
        AssertDrawn(kept);
    });

    // A hunt step's query gets the Hunting page's checks: a mistake is listed under it and stops the save.
    [TestMethod]
    public void A_hunt_step_in_the_builder_lists_what_the_checks_found_in_its_query() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        BuilderPageViewModel builder = app.Shell.Pages.OfType<BuilderPageViewModel>().Single();
        app.Shell.CurrentPage = builder;
        builder.DraftName = "Failed logons";
        builder.AddCommand.Execute(StepBlock.Of("sign-in"));
        builder.AddCommand.Execute(StepBlock.Of("hunt"));
        HuntStepViewModel hunt = (HuntStepViewModel)builder.Selected!;
        hunt.Name = "Failed logons";
        hunt.Query = "DeviceLogonEvents\n| where ActionType == \"LogonFailed\n| summarize count( by AccountName";

        Picture picture = Draw(app.Shell, "builder-hunt-problems");

        Assert.AreEqual(2, hunt.Findings.Count);
        Assert.IsFalse(builder.SaveCommand.CanExecute(null));
        AssertDrawn(picture);
    });

    [TestMethod]
    public void A_defender_for_cloud_step_is_set_up_in_the_builder_and_lists_what_fails_once_run() => UiThreadHost.Run(() =>
    {
        FakeTimeProvider clock = Clock();
        using ComposedApp app = Compose(clock, TimeSpan.FromSeconds(1));
        BuilderPageViewModel builder = app.Shell.Pages.OfType<BuilderPageViewModel>().Single();
        app.Shell.CurrentPage = builder;
        builder.DraftName = "Cloud posture";
        builder.AddCommand.Execute(StepBlock.Of("sign-in"));
        builder.AddCommand.Execute(StepBlock.Of("defender-for-cloud"));
        DefenderForCloudStepViewModel cloud = (DefenderForCloudStepViewModel)builder.Selected!;
        cloud.Severity.ChooseCommand.Execute(cloud.Severity.Choices[1]);
        Picture building = Draw(app.Shell, "builder-defender-for-cloud");

        builder.SaveCommand.Execute(null);
        RunbookPageViewModel posture = app.Shell.Pages.OfType<RunbookPageViewModel>().Single(page => page.Id == "runs/cloud-posture");
        app.Shell.CurrentPage = posture;
        posture.RunCommand.Execute(null);
        PassUntil(clock, posture, "Succeeded Succeeded");
        UiThreadHost.Until(() => posture.History.Count == 1);
        posture.SelectedStep = posture.Steps[1];
        Picture run = Draw(app.Shell, "defender-for-cloud-step");

        Assert.AreEqual(PageMark.Attention, posture.Mark);
        AssertDrawn(building);
        AssertDrawn(run);
    });

    // A cases check, set up in the builder to show the open cases overdue or due within a day; run on
    // the made-up tenant, it lists them most urgent first, with a link to each incident. Dark and light.
    [TestMethod]
    public void A_cases_step_is_set_up_in_the_builder_and_lists_the_cases_due_once_run() => UiThreadHost.Run(() =>
    {
        FakeTimeProvider clock = Clock();
        using ComposedApp app = Compose(clock, TimeSpan.FromSeconds(1));
        BuilderPageViewModel builder = app.Shell.Pages.OfType<BuilderPageViewModel>().Single();
        app.Shell.CurrentPage = builder;
        builder.DraftName = "Case SLAs";
        builder.AddCommand.Execute(StepBlock.Of("sign-in"));
        builder.AddCommand.Execute(StepBlock.Of("cases"));
        CasesStepViewModel cases = (CasesStepViewModel)builder.Selected!;
        Picture building = EditorEnd(app.Shell, "builder-cases");
        Picture buildingLight = Light(app, () => EditorEnd(app.Shell, "light-builder-cases"));

        Assert.AreEqual(("sla", "Open cases overdue or due within a day", string.Empty), (cases.Show.Value, cases.Summary, builder.ProblemText));
        builder.SaveCommand.Execute(null);
        app.Shell.Toasts.Items.Single().CloseCommand.Execute(null);
        RunbookPageViewModel due = app.Shell.Pages.OfType<RunbookPageViewModel>().Single(page => page.Id == "runs/case-slas");
        app.Shell.CurrentPage = due;
        due.RunCommand.Execute(null);
        PassUntil(clock, due, "Succeeded Succeeded");
        UiThreadHost.Until(() => due.History.Count == 1);
        due.SelectedStep = due.Steps[1];
        Picture run = Picture.Of(new ShellView { DataContext = app.Shell }, Width, TallHeight, "cases-step");
        Picture runLight = Light(app, () => Picture.Of(new ShellView { DataContext = app.Shell }, Width, TallHeight, "light-cases-step"));

        Assert.AreEqual(PageMark.Attention, due.Mark, "The made-up tenant has open cases past or near their SLA.");
        Assert.AreEqual("4 open cases are overdue or due within a day.", due.SelectedStep.Summary);
        Assert.AreEqual("4126 4127 4124", string.Join(' ', due.SelectedStep.Grid!.ShownRows.Select(row => row[6]).Where(incident => incident.Length > 0)));
        AssertDrawn(building);
        AssertLight(buildingLight);
        AssertDrawn(run);
        AssertLight(runLight);
    });

    // A pivot on an IP address entered at Run, set up in the builder with a check before it whose
    // columns it could take; run on the made-up tenant, each table the address was seen in is a row.
    [TestMethod]
    public void A_pivot_step_is_set_up_in_the_builder_and_lists_where_the_indicator_was_seen_once_run() => UiThreadHost.Run(() =>
    {
        FakeTimeProvider clock = Clock();
        using ComposedApp app = Compose(clock, TimeSpan.FromSeconds(1));
        BuilderPageViewModel builder = app.Shell.Pages.OfType<BuilderPageViewModel>().Single();
        app.Shell.CurrentPage = builder;
        builder.DraftName = "Address sweep";
        builder.InputKinds.ChooseCommand.Execute(builder.InputKinds.Choices.Single(choice => choice.Value == "ip"));
        builder.AddInputCommand.Execute(null);
        builder.AddCommand.Execute(StepBlock.Of("sign-in"));
        builder.AddCommand.Execute(StepBlock.Of("incidents"));
        builder.AddCommand.Execute(StepBlock.Of("pivot"));
        PivotStepViewModel pivot = (PivotStepViewModel)builder.Selected!;
        Picture building = EditorEnd(app.Shell, "builder-pivot");
        Picture buildingLight = Light(app, () => EditorEnd(app.Shell, "light-builder-pivot"));

        Assert.AreEqual(("ip", "IP addresses · from {ip} · last 7 days", string.Empty), (pivot.Indicators.Value, pivot.Summary, builder.ProblemText));
        builder.SaveCommand.Execute(null);
        app.Shell.Toasts.Items.Single().CloseCommand.Execute(null);
        RunbookPageViewModel sweep = app.Shell.Pages.OfType<RunbookPageViewModel>().Single(page => page.Id == "runs/address-sweep");
        app.Shell.CurrentPage = sweep;
        sweep.Inputs[0].Text = "203.0.113.66";
        sweep.RunCommand.Execute(null);
        PassUntil(clock, sweep, "Succeeded Succeeded Succeeded");
        UiThreadHost.Until(() => sweep.History.Count == 1);
        sweep.SelectedStep = sweep.Steps[2];
        Picture run = Picture.Of(new ShellView { DataContext = app.Shell }, Width, TallHeight, "pivot-step");
        Picture runLight = Light(app, () => Picture.Of(new ShellView { DataContext = app.Shell }, Width, TallHeight, "light-pivot-step"));

        Assert.AreEqual(PageMark.Attention, sweep.Mark, "The address was seen in the made-up tenant.");
        Assert.AreEqual("DeviceNetworkEvents AlertEvidence", string.Join(' ', sweep.SelectedStep.Grid!.ShownRows.Select(row => row[1])));
        AssertDrawn(building);
        AssertLight(buildingLight);
        AssertDrawn(run);
        AssertLight(runLight);
    });

    // A device check of the device entered at Run and of the devices the alerts check found, every
    // check made; run on the made-up tenant, each check a device failed is a row.
    [TestMethod]
    public void A_device_checks_step_is_set_up_in_the_builder_and_lists_each_failed_check_once_run() => UiThreadHost.Run(() =>
    {
        FakeTimeProvider clock = Clock();
        using ComposedApp app = Compose(clock, TimeSpan.FromSeconds(1));
        BuilderPageViewModel builder = app.Shell.Pages.OfType<BuilderPageViewModel>().Single();
        app.Shell.CurrentPage = builder;
        builder.DraftName = "Alerted devices";
        builder.AddInputCommand.Execute(null);
        builder.AddCommand.Execute(StepBlock.Of("sign-in"));
        builder.AddCommand.Execute(StepBlock.Of("alerts"));
        AlertsStepViewModel alerts = (AlertsStepViewModel)builder.Selected!;
        alerts.Window.ChooseCommand.Execute(alerts.Window.Choices.Single(choice => choice.Value == "7d"));
        alerts.Severity.ChooseCommand.Execute(alerts.Severity.Choices.Single(choice => choice.Value.Length == 0));
        builder.AddCommand.Execute(StepBlock.Of("device-checks"));
        DeviceChecksStepViewModel check = (DeviceChecksStepViewModel)builder.Selected!;
        check.EarlierColumns.UseColumns!.ChooseCommand.Execute(check.EarlierColumns.UseColumns.Choices.Single(choice => choice.Value == "Device"));
        check.EarlierColumns.AddUseCommand.Execute(null);
        Picture building = EditorEnd(app.Shell, "builder-device-checks");
        Picture buildingLight = Light(app, () => EditorEnd(app.Shell, "light-builder-device-checks"));

        Assert.AreEqual(("All checks · of {device}, alerts_Device", string.Empty), (check.Summary, builder.ProblemText));
        builder.SaveCommand.Execute(null);
        app.Shell.Toasts.Items.Single().CloseCommand.Execute(null);
        RunbookPageViewModel alerted = app.Shell.Pages.OfType<RunbookPageViewModel>().Single(page => page.Id == "runs/alerted-devices");
        app.Shell.CurrentPage = alerted;
        alerted.Inputs[0].Text = "lt-con-0087.contoso.example";
        alerted.RunCommand.Execute(null);
        PassUntil(clock, alerted, "Succeeded Succeeded Succeeded");
        UiThreadHost.Until(() => alerted.History.Count == 1);
        alerted.SelectedStep = alerted.Steps[2];
        Picture run = Picture.Of(new ShellView { DataContext = app.Shell }, Width, TallHeight, "device-checks-step");
        Picture runLight = Light(app, () => Picture.Of(new ShellView { DataContext = app.Shell }, Width, TallHeight, "light-device-checks-step"));

        Assert.AreEqual(PageMark.Attention, alerted.Mark, "Devices in the made-up tenant fail checks.");
        Assert.AreEqual("Devices that passed all checks: 1 of 3.", alerted.SelectedStep.Summary);
        Assert.AreEqual(
            "lt-con-0087.contoso.example|Compliant;lt-con-0087.contoso.example|Antivirus up to date;ws-con-0019.contoso.example|In Intune;ws-con-0019.contoso.example|Compliant",
            string.Join(';', alerted.SelectedStep.Grid!.ShownRows.Select(row => $"{row[0]}|{row[1]}")));
        AssertDrawn(building);
        AssertLight(buildingLight);
        AssertDrawn(run);
        AssertLight(runLight);
    });

    // With no Incident input the card says so and offers to add one, which opens the form on the
    // Incident type above the steps. Run on incident 4127, each alert is a row with its devices and
    // users, and the incident's own details are its facts, in dark and light.
    [TestMethod]
    public void A_read_incident_step_offers_to_add_an_incident_input_and_lists_the_incidents_alerts_once_run() => UiThreadHost.Run(() =>
    {
        FakeTimeProvider clock = Clock();
        using ComposedApp app = Compose(clock, TimeSpan.FromSeconds(1));
        BuilderPageViewModel builder = app.Shell.Pages.OfType<BuilderPageViewModel>().Single();
        app.Shell.CurrentPage = builder;
        builder.DraftName = "Incident triage";
        builder.AddCommand.Execute(StepBlock.Of("sign-in"));
        builder.AddCommand.Execute(StepBlock.Of("incident"));
        IncidentReadStepViewModel read = (IncidentReadStepViewModel)builder.Selected!;
        (Picture none, ShellView noneView) = OpenCard(app, Width, "builder-incident-no-input");
        Assert.IsTrue(IsShown(Find<Button>(noneView, button => AutomationProperties.GetAutomationId(button) == "BuilderIncidentAsk")));

        builder.AskForCommand.Execute("incident");
        Assert.AreEqual(("incident", "incident"), (builder.InputKinds.Value, builder.InputName));
        builder.AddInputCommand.Execute(null);
        Assert.AreEqual(("incident", string.Empty), (read.Input, builder.ProblemText));
        (Picture building, ShellView shown) = OpenCard(app, Width, "builder-incident");
        Assert.IsFalse(IsShown(Find<Button>(shown, button => AutomationProperties.GetAutomationId(button) == "BuilderIncidentAsk")), "With an Incident input, the card offers its chips.");
        AssertLight(Light(app, () => OpenCard(app, Width, "light-builder-incident").Picture));

        builder.SaveCommand.Execute(null);
        RunbookPageViewModel triage = app.Shell.Pages.OfType<RunbookPageViewModel>().Single(page => page.Id == "runs/incident-triage");
        app.Shell.CurrentPage = triage;
        triage.Inputs[0].Text = "4127";
        triage.RunCommand.Execute(null);
        PassUntil(clock, triage, "Succeeded Succeeded");
        UiThreadHost.Until(() => triage.History.Count == 1);
        triage.SelectedStep = triage.Steps[1];
        Picture run = Picture.Of(new ShellView { DataContext = app.Shell }, Width, TallHeight, "incident-step");
        AssertLight(Light(app, () => Picture.Of(new ShellView { DataContext = app.Shell }, Width, TallHeight, "light-runs-incident")));

        Assert.AreEqual(PageMark.Attention, triage.Mark, "Incident 4127 is still open.");
        Assert.AreEqual("da4127-1 da4127-2", string.Join(' ', triage.SelectedStep.Grid!.ShownRows.Select(row => row[0])));
        AssertDrawn(none);
        AssertDrawn(building);
        AssertDrawn(run);
    });

    [TestMethod]
    public void A_detection_rules_check_is_set_up_in_the_builder_and_lists_the_rules_that_are_off_once_run() => UiThreadHost.Run(() =>
    {
        FakeTimeProvider clock = Clock();
        using ComposedApp app = Compose(clock, TimeSpan.FromSeconds(1));
        BuilderPageViewModel builder = app.Shell.Pages.OfType<BuilderPageViewModel>().Single();
        app.Shell.CurrentPage = builder;
        builder.DraftName = "Detection health";
        builder.AddCommand.Execute(StepBlock.Of("sign-in"));
        builder.AddCommand.Execute(StepBlock.Of("detections"));
        DetectionsStepViewModel rules = (DetectionsStepViewModel)builder.Selected!;
        rules.Status.ChooseCommand.Execute(rules.Status.Choices.Single(choice => choice.Value == "any"));
        Picture building = OpenCard(app, Width, "builder-detections").Picture;
        AssertLight(Light(app, () => OpenCard(app, Width, "light-builder-detections").Picture));

        builder.SaveCommand.Execute(null);
        RunbookPageViewModel health = app.Shell.Pages.OfType<RunbookPageViewModel>().Single(page => page.Id == "runs/detection-health");
        app.Shell.CurrentPage = health;
        health.RunCommand.Execute(null);
        PassUntil(clock, health, "Succeeded Succeeded");
        UiThreadHost.Until(() => health.History.Count == 1);
        health.SelectedStep = health.Steps[1];
        Picture run = Picture.Of(new ShellView { DataContext = app.Shell }, Width, TallHeight, "detections-step");
        AssertLight(Light(app, () => Picture.Of(new ShellView { DataContext = app.Shell }, Width, TallHeight, "light-runs-detections")));

        Assert.AreEqual(PageMark.Attention, health.Mark, "The made-up tenant has a rule Defender turned off, and one turned off by hand.");
        Assert.AreEqual("Encoded command from an Office app|RDP from outside the estate", string.Join('|', health.SelectedStep.Grid!.ShownRows.Select(row => row[0])));
        AssertDrawn(building);
        AssertDrawn(run);

        // The Detections page, to turn a rule on again once its query is fixed.
        Assert.AreEqual("Open Detections", health.SelectedStep.OpenPageText);
        health.OpenPageCommand.Execute(null);
        Assert.AreEqual("detections", app.Shell.CurrentPage?.Id);
    });

    [TestMethod]
    public void A_conditional_access_check_is_set_up_in_the_builder_and_lists_the_policies_changed_once_run() => UiThreadHost.Run(() =>
    {
        FakeTimeProvider clock = Clock();
        using ComposedApp app = Compose(clock, TimeSpan.FromSeconds(1));
        BuilderPageViewModel builder = app.Shell.Pages.OfType<BuilderPageViewModel>().Single();
        app.Shell.CurrentPage = builder;
        builder.DraftName = "Access changes";
        builder.AddCommand.Execute(StepBlock.Of("sign-in"));
        builder.AddCommand.Execute(StepBlock.Of("conditional-access"));
        ConditionalAccessStepViewModel access = (ConditionalAccessStepViewModel)builder.Selected!;
        access.Window.ChooseCommand.Execute(access.Window.Choices.Single(choice => choice.Value == "30d"));
        Picture building = OpenCard(app, Width, "builder-conditional-access").Picture;
        AssertLight(Light(app, () => OpenCard(app, Width, "light-builder-conditional-access").Picture));

        builder.SaveCommand.Execute(null);
        RunbookPageViewModel changes = app.Shell.Pages.OfType<RunbookPageViewModel>().Single(page => page.Id == "runs/access-changes");
        app.Shell.CurrentPage = changes;
        changes.RunCommand.Execute(null);
        PassUntil(clock, changes, "Succeeded Succeeded");
        UiThreadHost.Until(() => changes.History.Count == 1);
        changes.SelectedStep = changes.Steps[1];
        Picture run = Picture.Of(new ShellView { DataContext = app.Shell }, Width, TallHeight, "conditional-access-step");
        AssertLight(Light(app, () => Picture.Of(new ShellView { DataContext = app.Shell }, Width, TallHeight, "light-runs-conditional-access")));

        Assert.AreEqual(PageMark.Attention, changes.Mark);
        Assert.AreEqual(
            "Require phishing-resistant MFA for admins|Block sign-ins from outside the UK|Expenses on phones: approved apps only|Require a compliant or hybrid joined device",
            string.Join('|', changes.SelectedStep.Grid!.ShownRows.Select(row => row[0])));
        AssertDrawn(building);
        AssertDrawn(run);

        Assert.AreEqual("Open Conditional Access", changes.SelectedStep.OpenPageText);
        changes.OpenPageCommand.Execute(null);
        Assert.AreEqual("conditional-access", app.Shell.CurrentPage?.Id);
    });

    // An HTTP request is set up in the builder over the demo's made-up CMDB: the API taken from the
    // settings file, the path, a query that names the runbook's input, where the rows are and the
    // columns shown. Run on its own from its card, the panel under it lists the site's changes; saved
    // and run, the page shows the request, the status and the rows, and never a header or the
    // password. Drawn dark, light and in the narrowest window.
    [TestMethod]
    public void An_http_request_is_set_up_in_the_builder_and_lists_the_apis_rows_on_its_own_and_once_run() => UiThreadHost.Run(() =>
    {
        FakeTimeProvider clock = Clock();
        using ComposedApp app = Compose(clock);
        BuilderPageViewModel builder = app.Shell.Pages.OfType<BuilderPageViewModel>().Single();
        app.Shell.CurrentPage = builder;
        builder.DraftName = "Change review";
        builder.InputKinds.ChooseCommand.Execute(builder.InputKinds.Choices.Single(choice => choice.Value == "text"));
        builder.InputName = "site";
        builder.AddInputCommand.Execute(null);
        builder.AddCommand.Execute(StepBlock.Of("sign-in"));
        builder.AddCommand.Execute(StepBlock.Of("http"));
        HttpStepViewModel http = (HttpStepViewModel)builder.Selected!;
        http.Name = "Changes today";
        http.Path = "v1/changes";
        http.AddParameterCommand.Execute(null);
        http.Parameters[0].Name = "date";
        http.Parameters[0].Value = "{date}";
        http.AddParameterCommand.Execute(null);
        http.Parameters[1].Name = "site";
        http.Parameters[1].Value = "{site}";
        http.Rows = "items";
        http.Columns = "id, title, device, owner, window, risk";
        http.Expect.ChooseCommand.Execute(http.Expect.Choices.Single(choice => choice.Value == "some"));
        Picture building = OpenCard(app, Width, "builder-http").Picture;
        AssertLight(Light(app, () => OpenCard(app, Width, "light-builder-http").Picture));
        AssertDrawnAt(OpenCard(app, 960, "builder-http-960").Picture, 960);

        Assert.AreEqual((DemoCmdb.Id, "CMDB", string.Empty), (http.Api, http.ApiField.Chosen?.Text, builder.ProblemText));
        Assert.AreEqual("GET v1/changes from CMDB · expects results", http.Summary);

        builder.TryStepCommand.Execute(http);
        StepTrialViewModel trial = http.Trial!;
        Assert.AreEqual("site", string.Join(' ', trial.Inputs.Select(input => input.Name)));
        trial.Inputs[0].Text = "LON";
        trial.StartCommand.Execute(null);
        UiThreadHost.Until(() => trial.HasResult && !trial.IsRunning);
        builder.ChooseCommand.Execute(http);
        (Picture tried, ShellView view) = TrialInSight(app.Shell, http, TallHeight, "builder-try-http");

        Assert.AreEqual((StepState.Succeeded, "CMDB returned 3 rows."), (trial.Shown!.State, Said(view, "BuilderTrySummary")));
        Assert.AreEqual("CHG0041021|CHG0041022|CHG0041025", string.Join('|', trial.Grid!.ShownRows.Select(row => row[0])));
        Assert.AreEqual(("Run step Changes today", true), Trying(view, http));
        AssertDrawn(tried);
        AssertLight(Light(app, () => TrialInSight(app.Shell, http, TallHeight, "builder-try-http-light").Picture));
        trial.CloseCommand.Execute(null);

        builder.SaveCommand.Execute(null);
        app.Shell.Toasts.Items.Single().CloseCommand.Execute(null);
        RunbookPageViewModel review = app.Shell.Pages.OfType<RunbookPageViewModel>().Single(page => page.Id == "runs/change-review");
        app.Shell.CurrentPage = review;
        review.Inputs[0].Text = "LON";
        review.RunCommand.Execute(null);
        PassUntil(clock, review, "Succeeded Succeeded");
        UiThreadHost.Until(() => review.History.Count == 1);
        review.SelectedStep = review.Steps[1];
        ShellView shown = new() { DataContext = app.Shell };
        Picture run = Picture.Of(shown, Width, TallHeight, "http-step");
        AssertLight(Light(app, () => Picture.Of(new ShellView { DataContext = app.Shell }, Width, TallHeight, "light-http-step")));
        AssertDrawnAt(Picture.Of(new ShellView { DataContext = app.Shell }, 960, TallHeight, "http-step-960"), 960);

        RunbookStepViewModel changes = review.SelectedStep;
        Assert.AreEqual("id title device owner window risk", string.Join(' ', changes.Grid!.Columns.Select(column => column.Name)));
        Assert.AreEqual("CHG0041021|CHG0041022|CHG0041025", string.Join('|', changes.Grid.ShownRows.Select(row => row[0])));
        Assert.AreEqual(
            "request: GET https://cmdb.contoso.example/api/v1/changes?date=2026-01-12&site=LON|status: 200|expected: at least one row (warning if none found)",
            string.Join('|', changes.ResultFacts.Select(fact => $"{fact.Label}: {fact.Value}")));

        // Not a header, the user's name with the password, or the password itself, anywhere on the page.
        string said = string.Join('\n', Descendants(shown).OfType<TextBlock>().Select(text => text.Text));
        Assert.DoesNotContain(DemoCmdb.Password, said, StringComparison.Ordinal);
        Assert.DoesNotContain("Authorization", said, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Basic ", said, StringComparison.Ordinal);
        AssertDrawn(building);
        AssertDrawn(run);
    });

    // A manual check is set up in the builder with its instructions and a link. Run, it waits for
    // nothing, so it asks at once while the alerts are read: its panel shows the instructions, the
    // link, the note and the answers, and a line above the diagram says what waits, in dark, light,
    // narrow and at 150%. Answered, its line says so.
    [TestMethod]
    public void A_manual_check_is_set_up_in_the_builder_and_asks_on_its_panel_once_run() => UiThreadHost.Run(() =>
    {
        FakeTimeProvider clock = Clock();
        using ComposedApp app = Compose(clock, TimeSpan.FromSeconds(1));
        BuilderPageViewModel builder = app.Shell.Pages.OfType<BuilderPageViewModel>().Single();
        app.Shell.CurrentPage = builder;
        builder.DraftName = "Mailbox review";
        builder.AddCommand.Execute(StepBlock.Of("sign-in"));
        builder.AddCommand.Execute(StepBlock.Of("alerts"));
        builder.AddCommand.Execute(StepBlock.Of("manual"));
        ManualStepViewModel manual = (ManualStepViewModel)builder.Selected!;
        manual.Name = "Phishing mailbox";
        manual.Instructions = "Open the SOC shared mailbox.\nReview this week's phishing reports and note any that need follow-up.";
        manual.Link = "https://outlook.office.com/mail/";
        Assert.AreEqual(string.Empty, builder.ProblemText);
        Picture building = Picture.Of(new ShellView { DataContext = app.Shell }, Width, 1200, "builder-manual");

        builder.SaveCommand.Execute(null);
        app.Shell.Toasts.Items.Single().CloseCommand.Execute(null);
        RunbookPageViewModel review = app.Shell.Pages.OfType<RunbookPageViewModel>().Single(page => page.Id == "runs/mailbox-review");
        app.Shell.CurrentPage = review;
        Assert.AreEqual(AppTexts.ScheduleWaitsForManual.Format(), review.WaitsForPerson);
        review.RunCommand.Execute(null);
        PassUntil(clock, review, "Succeeded Running Succeeded");
        RunbookStepViewModel asking = review.Steps[1];
        Assert.AreEqual((true, asking, "Action required: Phishing mailbox."), (asking.IsAsking, review.SelectedStep, review.AskingText));
        asking.Note = "2 reports, both spam.";
        Picture asked = Draw(app.Shell, "runs-manual");

        ShellView shown = new() { DataContext = app.Shell };
        shown.Measure(new Size(Width, Height));
        shown.Arrange(new Rect(0, 0, Width, Height));
        shown.UpdateLayout();
        Assert.AreEqual("Action required: Phishing mailbox.", Find<TextBlock>(shown, block => AutomationProperties.GetAutomationId(block) == "RunAsking").Text);
        Assert.AreEqual(manual.Instructions, Find<TextBox>(shown, box => AutomationProperties.GetAutomationId(box) == "RunManualInstructions").Text);
        Button found = Find<Button>(shown, button => AutomationProperties.GetAutomationId(button) == "RunManualFound");
        Assert.AreEqual((Visibility.Visible, true), (found.Visibility, found.IsEnabled));
        Assert.IsTrue(IsShown(Find<TextBox>(shown, box => AutomationProperties.GetAutomationId(box) == "RunManualNote")));
        AssertRunPageFits(shown, narrow: false, "Asking on 1280 by 800");
        Assert.IsTrue(File.Exists(Picture.Of(new ShellView { DataContext = app.Shell }, 960, Height, "runs-manual-960").Path), "The narrowest the window may be.");
        AssertLight(Light(app, () => Draw(app.Shell, "light-runs-manual")));

        TextViewModel text = app.Settings.Appearance.Text;
        try
        {
            using Appearance larger = new(Application.Current.Resources, new DarkWindows());
            larger.Follow(app.Settings.Appearance);
            text.TextFont = text.TextFonts.FirstOrDefault(font => font.Family == "Verdana") ?? text.TextFonts[0];
            for (int step = 0; step < 5; step++)
            {
                text.LargerCommand.Execute(null);
            }

            Assert.AreEqual(150, text.Size);
            AssertDrawn(Picture.Of(new ShellView { DataContext = app.Shell }, Width, LargerTextHeight, "text-150-runs-manual"));
            ShellView usual = new() { DataContext = app.Shell };
            AssertDrawn(Picture.Of(usual, Width, Height, "text-150-runs-manual-800"));
            AssertRunPageFits(usual, narrow: true, "Asking at 150% on 1280 by 800");
        }
        finally
        {
            Appearance.PaintText(Application.Current.Resources, textFont: null, codeFont: null, size: 100);
        }

        found.Command.Execute(null);
        PassUntil(clock, review, "Succeeded Succeeded Succeeded");
        UiThreadHost.Until(() => review.History.Count == 1);
        Picture answered = Draw(app.Shell, "runs-manual-found");

        Assert.AreEqual(("Found something", "2 reports, both spam.", false), (asking.StatusLine, asking.Summary, review.IsAsking));
        Assert.AreEqual(PageMark.Attention, review.Mark);
        AssertDrawn(building);
        AssertDrawn(asked);
        AssertDrawn(answered);
    });

    [TestMethod]
    public void An_alerts_step_is_set_up_in_the_builder_and_lists_the_alerts_once_run() => UiThreadHost.Run(() =>
    {
        FakeTimeProvider clock = Clock();
        using ComposedApp app = Compose(clock, TimeSpan.FromSeconds(1));
        BuilderPageViewModel builder = app.Shell.Pages.OfType<BuilderPageViewModel>().Single();
        app.Shell.CurrentPage = builder;
        builder.DraftName = "Shift start";
        builder.AddCommand.Execute(StepBlock.Of("sign-in"));
        builder.AddCommand.Execute(StepBlock.Of("alerts"));
        AlertsStepViewModel alerts = (AlertsStepViewModel)builder.Selected!;
        alerts.Window.ChooseCommand.Execute(alerts.Window.Choices.Single(choice => choice.Value == "7d"));
        alerts.Severity.ChooseCommand.Execute(alerts.Severity.Choices.Single(choice => choice.Value == "medium"));
        alerts.Status.ChooseCommand.Execute(alerts.Status.Choices.Single(choice => choice.Value == "any"));
        Picture building = Draw(app.Shell, "builder-alerts");

        builder.SaveCommand.Execute(null);
        RunbookPageViewModel shift = app.Shell.Pages.OfType<RunbookPageViewModel>().Single(page => page.Id == "runs/shift-start");
        app.Shell.CurrentPage = shift;
        shift.RunCommand.Execute(null);
        PassUntil(clock, shift, "Succeeded Succeeded");
        UiThreadHost.Until(() => shift.History.Count == 1);
        shift.SelectedStep = shift.Steps[1];
        Picture run = Draw(app.Shell, "alerts-step");

        Assert.IsTrue(shift.Steps[1].HasTable);
        Assert.AreEqual(PageMark.Attention, shift.Mark, "A new runbook's alerts check expects none, and the made-up tenant has some.");
        ShellView shown = new() { DataContext = app.Shell };
        shown.Measure(new Size(Width, Height));
        shown.Arrange(new Rect(0, 0, Width, Height));
        shown.UpdateLayout();
        Button open = Find<Button>(shown, button => AutomationProperties.GetAutomationId(button) == "RunOpenPage");
        Assert.AreEqual((Visibility.Visible, "Open Alerts"), (open.Visibility, open.Content));
        Assert.AreEqual(Visibility.Collapsed, Find<Button>(shown, button => AutomationProperties.GetAutomationId(button) == "RunOpenInHunting").Visibility);
        AssertDrawn(building);
        AssertDrawn(run);
    });

    // Alerts from every Defender XDR service: the source chosen with chips on the alerts card, and
    // once run, a Source column naming each alert's service, dark and light.
    [TestMethod]
    public void An_alerts_step_reading_every_service_is_set_up_with_chips_and_names_each_alerts_service_once_run() => UiThreadHost.Run(() =>
    {
        FakeTimeProvider clock = Clock();
        using ComposedApp app = Compose(clock, TimeSpan.FromSeconds(1));
        BuilderPageViewModel builder = app.Shell.Pages.OfType<BuilderPageViewModel>().Single();
        app.Shell.CurrentPage = builder;
        builder.DraftName = "All alerts";
        builder.AddCommand.Execute(StepBlock.Of("sign-in"));
        builder.AddCommand.Execute(StepBlock.Of("alerts"));
        AlertsStepViewModel alerts = (AlertsStepViewModel)builder.Selected!;
        alerts.Source.ChooseCommand.Execute(alerts.Source.Choices.Single(choice => choice.Value == "all"));
        alerts.Window.ChooseCommand.Execute(alerts.Window.Choices.Single(choice => choice.Value == "7d"));
        alerts.Severity.ChooseCommand.Execute(alerts.Severity.Choices.Single(choice => choice.Value == "medium"));
        Picture building = Draw(app.Shell, "builder-alerts-all");

        builder.SaveCommand.Execute(null);

        // The note that it was saved would cover the step's panel.
        foreach (ToastViewModel note in app.Shell.Toasts.Items.ToArray())
        {
            note.CloseCommand.Execute(null);
        }

        RunbookPageViewModel all = app.Shell.Pages.OfType<RunbookPageViewModel>().Single(page => page.Id == "runs/all-alerts");
        app.Shell.CurrentPage = all;
        all.RunCommand.Execute(null);
        PassUntil(clock, all, "Succeeded Succeeded");
        UiThreadHost.Until(() => all.History.Count == 1);
        all.SelectedStep = all.Steps[1];
        Picture run = Picture.Of(new ShellView { DataContext = app.Shell }, Width, TallHeight, "alerts-all-step");

        Assert.AreEqual("Id Severity Status Source Title Device Category Incident Created", string.Join(' ', all.Steps[1].Table!.Columns));
        Assert.Contains("Identity", all.Steps[1].Table!.Rows.Select(row => row[3]));
        AssertDrawn(building);
        AssertDrawn(run);
        using Appearance appearance = new(Application.Current.Resources, new LightWindows());
        try
        {
            appearance.Follow(app.Settings.Appearance);
            AssertLight(Picture.Of(new ShellView { DataContext = app.Shell }, Width, TallHeight, "light-alerts-all-step"));
            app.Shell.CurrentPage = builder;
            AssertLight(Draw(app.Shell, "light-builder-alerts-all"));
        }
        finally
        {
            Appearance.Paint(Application.Current.Resources, Palettes.For(Theme.Dark, CodeColours.App));
        }
    });

    // The open queue at any time, nobody's, from two services: set up with chips in the builder,
    // drawn dark, light and narrow, and once run, each incident with its devices, users and last update.
    [TestMethod]
    public void An_incidents_step_is_set_up_in_the_builder_and_lists_each_incidents_devices_and_users_once_run() => UiThreadHost.Run(() =>
    {
        FakeTimeProvider clock = Clock();
        using ComposedApp app = Compose(clock, TimeSpan.FromSeconds(1));
        BuilderPageViewModel builder = app.Shell.Pages.OfType<BuilderPageViewModel>().Single();
        app.Shell.CurrentPage = builder;
        builder.DraftName = "Unassigned queue";
        builder.AddCommand.Execute(StepBlock.Of("sign-in"));
        builder.AddCommand.Execute(StepBlock.Of("incidents"));
        IncidentsStepViewModel queue = (IncidentsStepViewModel)builder.Selected!;
        queue.Severity.ChooseCommand.Execute(queue.Severity.Choices.Single(choice => choice.Value.Length == 0));
        queue.Owner.ChooseCommand.Execute(queue.Owner.Choices.Single(choice => choice.Value == "unassigned"));
        queue.Sources.ToggleCommand.Execute(queue.Sources.Choices.Single(choice => choice.Value == "endpoint"));
        queue.Sources.ToggleCommand.Execute(queue.Sources.Choices.Single(choice => choice.Value == "sentinel"));
        (Picture timed, ShellView timedView) = Card(Width, "builder-incidents");
        Assert.AreEqual(Visibility.Visible, Find<Grid>(timedView, grid => AutomationProperties.GetAutomationId(grid) == "BuilderIncidentsTimeOf").Visibility);
        Picture narrow = Card(960, "builder-incidents-960").Picture;
        queue.Window.ChooseCommand.Execute(queue.Window.Choices.Single(choice => choice.Value == "any"));
        (Picture building, ShellView shown) = Card(Width, "builder-incidents-any-time");
        Assert.AreEqual(Visibility.Collapsed, Find<Grid>(shown, grid => AutomationProperties.GetAutomationId(grid) == "BuilderIncidentsTimeOf").Visibility, "Any time is on no time.");
        AssertLight(Light(app, () => Card(Width, "light-builder-incidents").Picture));

        builder.SaveCommand.Execute(null);
        RunbookPageViewModel unassigned = app.Shell.Pages.OfType<RunbookPageViewModel>().Single(page => page.Id == "runs/unassigned-queue");
        app.Shell.CurrentPage = unassigned;
        unassigned.RunCommand.Execute(null);
        PassUntil(clock, unassigned, "Succeeded Succeeded");
        UiThreadHost.Until(() => unassigned.History.Count == 1);
        unassigned.SelectedStep = unassigned.Steps[1];
        ShellView ran = new() { DataContext = app.Shell };
        Picture run = Picture.Of(ran, Width, TallHeight, "incidents-step");

        // The table scrolled sideways to its devices and users.
        ((ScrollViewer)Find<ResultGrid>(ran).FindName("Sideways")).ScrollToHorizontalOffset(unassigned.SelectedStep.Grid!.Columns.TakeWhile(column => column.Name != "Devices").Sum(column => column.Width));
        Picture columns = Picture.Of(ran, Width, TallHeight, "incidents-step-columns");

        Assert.AreEqual(PageMark.Attention, unassigned.Mark, "The made-up tenant has open incidents nobody owns, from both services.");
        Assert.AreEqual("4127 4126 4112", string.Join(' ', unassigned.SelectedStep.Grid!.ShownRows.Select(row => row[0])));
        AssertDrawn(timed);
        AssertDrawnAt(narrow, 960);
        AssertDrawn(building);
        AssertDrawn(run);
        AssertDrawn(columns);

        // The builder with the card's own rows scrolled up into sight.
        (Picture Picture, ShellView View) Card(int width, string name)
        {
            ShellView view = new() { DataContext = app.Shell };
            view.Measure(new Size(width, TallHeight));
            view.Arrange(new Rect(0, 0, width, TallHeight));
            view.UpdateLayout();
            ((ScrollViewer)Find<BuilderView>(view).FindName("Editor")).ScrollToBottom();
            view.UpdateLayout();
            return (Picture.Of(view, width, TallHeight, name), view);
        }
    });

    // The made-up tenant has alerts: the hunt set to run only if they found none is not needed,
    // and the approvals check set to run only if they found some runs.
    [TestMethod]
    public void A_step_set_to_run_only_if_an_earlier_one_found_none_is_not_needed_once_run() => UiThreadHost.Run(() =>
    {
        FakeTimeProvider clock = Clock();
        using ComposedApp app = Compose(clock, TimeSpan.FromSeconds(1));
        BuilderPageViewModel builder = app.Shell.Pages.OfType<BuilderPageViewModel>().Single();
        app.Shell.CurrentPage = builder;
        builder.DraftName = "Quiet morning";
        builder.AddCommand.Execute(StepBlock.Of("sign-in"));
        builder.AddCommand.Execute(StepBlock.Of("alerts"));
        AlertsStepViewModel alerts = (AlertsStepViewModel)builder.Selected!;
        alerts.Status.ChooseCommand.Execute(alerts.Status.Choices.Single(choice => choice.Value == "any"));
        alerts.Window.ChooseCommand.Execute(alerts.Window.Choices.Single(choice => choice.Value == "7d"));
        builder.AddCommand.Execute(StepBlock.Of("approvals"));
        BuilderStepViewModel approvals = builder.Selected!;
        approvals.OnlyIfSteps.ChooseCommand.Execute(approvals.OnlyIfSteps.Choices[1]);
        builder.AddCommand.Execute(StepBlock.Of("hunt"));
        HuntStepViewModel hunt = (HuntStepViewModel)builder.Selected!;
        hunt.Name = "Sweep the quiet devices";
        hunt.Query = "DeviceInfo\n| where Timestamp > ago(1d)\n| summarize arg_max(Timestamp, *) by DeviceId";
        hunt.OnlyIfSteps.ChooseCommand.Execute(hunt.OnlyIfSteps.Choices.Single(choice => choice.Value == "alerts"));
        hunt.OnlyIfTests.ChooseCommand.Execute(hunt.OnlyIfTests.Choices.Single(choice => choice.Value == "none"));
        Assert.AreEqual(string.Empty, builder.ProblemText);
        builder.ChooseCommand.Execute(approvals);
        Picture building = Draw(app.Shell, "builder-only-if");

        builder.SaveCommand.Execute(null);
        RunbookPageViewModel quiet = app.Shell.Pages.OfType<RunbookPageViewModel>().Single(page => page.Id == "runs/quiet-morning");
        app.Shell.CurrentPage = quiet;
        quiet.RunCommand.Execute(null);
        PassUntil(clock, quiet, "Succeeded Succeeded Succeeded NotNeeded");
        UiThreadHost.Until(() => quiet.History.Count == 1);
        quiet.SelectedStep = quiet.Steps.Single(step => step.State == StepState.NotNeeded);
        Picture run = Draw(app.Shell, "only-if-step");

        Assert.AreEqual("Condition not met: runs only if Alerts has no results. Later steps ran as normal.", quiet.SelectedStep.Summary);
        AssertDrawn(building);
        AssertDrawn(run);
    });

    // A new Create Jira issue step runs only if a check before it has a warning. A hunt that fails
    // doesn't lose the record: the comment and the issue still go to Jira with what the alerts
    // check found, the hunt listed with the reason, and each step warns that a check didn't succeed.
    [TestMethod]
    public void A_check_that_fails_is_recorded_in_jira_with_the_rest_and_the_record_warns() => UiThreadHost.Run(() =>
    {
        // Answers come at once, so the issue type's lists are read as the step goes in.
        FakeTimeProvider clock = Clock();
        using ComposedApp app = Compose(clock);
        BuilderPageViewModel builder = app.Shell.Pages.OfType<BuilderPageViewModel>().Single();
        app.Shell.CurrentPage = builder;
        builder.DraftName = "Morning sweep";
        builder.AddCommand.Execute(StepBlock.Of("sign-in"));
        builder.AddCommand.Execute(StepBlock.Of("alerts"));
        AlertsStepViewModel alerts = (AlertsStepViewModel)builder.Selected!;
        alerts.Status.ChooseCommand.Execute(alerts.Status.Choices.Single(choice => choice.Value == "any"));
        alerts.Window.ChooseCommand.Execute(alerts.Window.Choices.Single(choice => choice.Value == "7d"));

        // In a workspace the made-up tenant doesn't have, so the hunt fails saying so.
        builder.AddCommand.Execute(StepBlock.Of("hunt"));
        HuntStepViewModel hunt = (HuntStepViewModel)builder.Selected!;
        hunt.Name = "Agents not reporting";
        hunt.Query = "Heartbeat\n| summarize Last = max(TimeGenerated) by Computer\n| where Last < ago(1d)";
        hunt.Workspace = "law-contoso-archive";
        builder.AddCommand.Execute(StepBlock.Of("jira"));
        ((JiraRecordStepViewModel)builder.Selected!).Issue = "SOC-1047";
        builder.AddCommand.Execute(StepBlock.Of("jira-issue"));
        JiraIssueStepViewModel raise = (JiraIssueStepViewModel)builder.Selected!;
        raise.Project = "soc";
        raise.IssueSummary = "Morning sweep findings";
        UiThreadHost.Until(() => raise.PriorityField.List is { IsRead: true } && raise.AssigneeField.List is { IsRead: true });

        ShellView view = new() { DataContext = app.Shell };
        Picture building = Picture.Of(view, Width, 1700, "builder-only-if-checks");
        BuilderView page = Find<BuilderView>(view);

        Assert.AreEqual((string.Empty, "Runs only if a check before it has a warning"), (builder.ProblemText, raise.OnlyIfSummary));
        Assert.IsTrue(Descendants(page).OfType<RadioButton>().Any(chip => AutomationProperties.GetName(chip) == "Run condition: Checks before it" && chip.IsChecked == true));
        AssertDrawn(building);

        builder.SaveCommand.Execute(null);

        // The note that it was saved would cover the step's panel.
        foreach (ToastViewModel note in app.Shell.Toasts.Items.ToArray())
        {
            note.CloseCommand.Execute(null);
        }

        RunbookPageViewModel sweep = app.Shell.Pages.OfType<RunbookPageViewModel>().Single(each => each.Id == "runs/morning-sweep");
        app.Shell.CurrentPage = sweep;
        sweep.RunCommand.Execute(null);
        PassUntil(clock, sweep, "Succeeded Succeeded Failed Succeeded Succeeded");
        UiThreadHost.Until(() => sweep.History.Count == 1);
        sweep.SelectedStep = sweep.Steps[3];
        Picture recorded = Draw(app.Shell, "runs-record-failed-check");

        Assert.AreEqual("any of 2 checks has a warning", sweep.Steps[4].OnlyIfText);
        foreach (RunbookStepViewModel record in sweep.Steps.Skip(3))
        {
            Assert.IsTrue(record.NeedsAttention, record.Summary);
            Assert.Contains(" Checks: 1 of 2. Findings: ", record.Summary);
            Assert.EndsWith(" 1 check didn't succeed.", record.Summary);
        }

        Assert.StartsWith("Added comment to SOC-1047.", sweep.Steps[3].Summary);
        AssertDrawn(recorded);

        using Appearance appearance = new(Application.Current.Resources, new LightWindows());
        try
        {
            appearance.Follow(app.Settings.Appearance);
            AssertLight(Draw(app.Shell, "light-runs-record-failed-check"));
            app.Shell.CurrentPage = builder;
            AssertLight(Picture.Of(new ShellView { DataContext = app.Shell }, Width, 1700, "light-builder-only-if-checks"));
        }
        finally
        {
            // Every other picture is of the app's own dark.
            Appearance.Paint(Application.Current.Resources, Palettes.For(Theme.Dark, CodeColours.App));
        }
    });

    // A runbook that asks for a device: the field says what is wrong as it is typed, Run waits for
    // it, and each hunt says what it was given. In the builder, what it asks for is listed above
    // its steps.
    [TestMethod]
    public void A_runbook_that_asks_for_a_device_waits_for_it_and_its_hunts_say_what_they_were_given() => UiThreadHost.Run(() =>
    {
        FakeTimeProvider clock = Clock();
        using ComposedApp app = Compose(clock, TimeSpan.FromSeconds(1));
        RunbookPageViewModel look = app.Shell.Pages.OfType<RunbookPageViewModel>().Single(page => page.Id == RunbookPageViewModel.IdFor(DemoRunbooks.DeviceLookId));
        app.Shell.CurrentPage = look;
        look.Inputs[0].Text = "lt con 0142";
        Picture wrong = Draw(app.Shell, "device-asks");
        Assert.IsFalse(look.RunCommand.CanExecute(null));

        look.Inputs[0].Text = "lt-con-0142";
        look.RunCommand.Execute(null);
        PassUntil(clock, look, "Succeeded Succeeded Succeeded Succeeded Succeeded");
        UiThreadHost.Until(() => look.History.Count == 1);
        look.SelectedStep = look.Steps.Single(step => step.Id == "processes");
        Picture run = Draw(app.Shell, "device-run");

        Assert.AreEqual("device: lt-con-0142", look.SelectedStep.ResultFacts[0].Value);
        Assert.StartsWith("let device = \"lt-con-0142\";", look.SelectedStep.SentQuery);
        look.SelectedStep = look.Steps.Single(step => step.Id == "raise");
        Picture raised = Draw(app.Shell, "device-raised");
        Assert.AreEqual(("SOC-1052", "https://contoso-demo.atlassian.net/browse/SOC-1052"), (look.SelectedStep.ResultFacts[0].Value, look.SelectedStep.ResultFacts[1].Value));
        Assert.StartsWith("Created SOC-1052 in SOC.", look.SelectedStep.Summary);
        BuilderPageViewModel builder = app.Shell.Pages.OfType<BuilderPageViewModel>().Single();
        app.Shell.CurrentPage = builder;
        builder.OpenCommand.Execute(builder.Mine.Single(item => item.Settings.Id == DemoRunbooks.DeviceLookId));
        Picture building = Draw(app.Shell, "builder-asks");
        builder.OpenAskCommand.Execute(null);
        Picture form = Draw(app.Shell, "builder-ask-form");

        Assert.AreEqual("device: Device", builder.Inputs.Single().Text);
        Assert.IsTrue(builder.Steps.OfType<HuntStepViewModel>().All(hunt => !hunt.HasFindings));
        AssertDrawn(wrong);
        AssertDrawn(run);
        AssertDrawn(building);
        AssertDrawn(form);
        AssertDrawn(raised);
    });

    // A note asked for at Run: a box of several lines that grows with them, dark and light, and
    // once run, the Jira comment it went into, line by line as typed.
    [TestMethod]
    public void A_runbook_that_asks_for_a_note_takes_several_lines_and_puts_them_in_its_jira_comment() => UiThreadHost.Run(() =>
    {
        FakeTimeProvider clock = Clock();
        using ComposedApp app = Compose(clock, TimeSpan.FromSeconds(1));
        BuilderPageViewModel builder = app.Shell.Pages.OfType<BuilderPageViewModel>().Single();
        builder.CodeText = """
            {"runbooks": {"shift-handover": {"name": "Shift handover", "purpose": "Records the shift's handover on the SOC ticket.",
              "inputs": [{"as": "handover", "kind": "note"}],
              "steps": [
                {"id": "sign-in", "kind": "sign-in"},
                {"id": "incidents", "kind": "incidents", "after": ["sign-in"]},
                {"id": "record", "kind": "jira", "after": ["incidents"], "issue": "SOC-1047", "results": false, "comment": ["Handover from the day shift:", "{handover}"]}]}}}
            """;
        builder.SaveCommand.Execute(null);
        RunbookPageViewModel handover = app.Shell.Pages.OfType<RunbookPageViewModel>().Single(page => page.Id == "runs/shift-handover");
        app.Shell.CurrentPage = handover;
        handover.Inputs[0].Text = "Isolated lt-con-0142 at 14:10, waiting on the user to call back.\nIncident 4127 is with Avery Quinn.\nNothing else open.";
        ShellView view = new() { DataContext = app.Shell };
        Picture asked = Picture.Of(view, Width, Height, "note-asks");
        TextBox box = Find<TextBox>(view, text => AutomationProperties.GetAutomationId(text) == "RunInput_handover");

        Assert.AreEqual((true, true), (box.AcceptsReturn, handover.RunCommand.CanExecute(null)));
        Assert.IsGreaterThan(box.MinHeight, box.ActualHeight, "Three lines grow the box past its least.");
        AssertDrawn(asked);

        // The note that it was saved would cover the step's panel.
        foreach (ToastViewModel note in app.Shell.Toasts.Items.ToArray())
        {
            note.CloseCommand.Execute(null);
        }

        handover.RunCommand.Execute(null);
        PassUntil(clock, handover, "Succeeded Succeeded Succeeded");
        UiThreadHost.Until(() => handover.History.Count == 1);
        handover.SelectedStep = handover.Steps.Single(step => step.Id == "record");
        Picture recorded = Picture.Of(new ShellView { DataContext = app.Shell }, Width, TallHeight, "note-recorded");
        AssertDrawn(recorded);
        using Appearance appearance = new(Application.Current.Resources, new LightWindows());
        try
        {
            appearance.Follow(app.Settings.Appearance);
            AssertLight(Draw(app.Shell, "light-note-asks"));
        }
        finally
        {
            Appearance.Paint(Application.Current.Resources, Palettes.For(Theme.Dark, CodeColours.App));
        }
    });

    // A step that raises an issue when the alerts check found some: its own summary, previewed as
    // it will be created, a description, a priority and an assignee picked from the demo's site,
    // and labels of its own.
    [TestMethod]
    public void A_step_that_raises_a_jira_issue_is_set_up_in_the_builder() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        BuilderPageViewModel builder = app.Shell.Pages.OfType<BuilderPageViewModel>().Single();
        app.Shell.CurrentPage = builder;
        JiraIssueStepViewModel raise = Raise(builder);

        ShellView view = new() { DataContext = app.Shell };
        Picture building = Picture.Of(view, Width, 1400, "builder-raise");
        BuilderView page = Find<BuilderView>(view);

        Assert.AreEqual((string.Empty, "Creates an issue in SOC (Task)", "Runs only if step 2 (Check alerts) has results"), (builder.ProblemText, raise.Summary, raise.OnlyIfSummary));
        Assert.AreEqual("Preview: High severity alerts, 2026-01-12", Find<TextBlock>(page, text => AutomationProperties.GetAutomationId(text) == "BuilderJiraPreview").Text);
        Assert.AreEqual("Summary", AutomationProperties.GetName(Find<TextBox>(page, box => AutomationProperties.GetAutomationId(box) == "BuilderJiraSummary")));
        Assert.AreEqual("Description", AutomationProperties.GetName(Find<TextBox>(page, box => AutomationProperties.GetAutomationId(box) == "BuilderJiraDescription")));
        Assert.AreEqual(("High", "Priority"), (((PickOption)Find<ComboBox>(page, box => AutomationProperties.GetAutomationId(box) == "BuilderJiraPriority").SelectedItem).Text, AutomationProperties.GetName(Find<ComboBox>(page, box => AutomationProperties.GetAutomationId(box) == "BuilderJiraPriority"))));
        Assert.AreEqual(("Sam Patel", "Assignee"), (((PickOption)Find<ComboBox>(page, box => AutomationProperties.GetAutomationId(box) == "BuilderJiraAssignee").SelectedItem).Text, AutomationProperties.GetName(Find<ComboBox>(page, box => AutomationProperties.GetAutomationId(box) == "BuilderJiraAssignee"))));
        Assert.IsTrue(Descendants(page).OfType<RadioButton>().Any(chip => AutomationProperties.GetName(chip) == "Create: Once a day" && chip.IsChecked == true));
        AssertDrawn(building);

        // SOC's Incident requires a team, which a runbook can't set: the step says so, and the runbook can't be saved.
        raise.TypeField.Chosen = raise.TypeField.Choices.Single(choice => choice.Value == "Incident");
        UiThreadHost.Until(() => raise.PriorityField.List is { IsRead: true });
        Picture refused = Picture.Of(new ShellView { DataContext = app.Shell }, Width, 1400, "builder-raise-refused");

        Assert.AreEqual("Step 3: Incident in SOC requires Team, which a runbook can't set. Select another issue type, or make Team optional in Jira.", builder.ProblemText);
        AssertDrawn(refused);
    });

    // A comment of the person's own, naming what the runbook asks for, without the check results.
    [TestMethod]
    public void A_step_that_adds_a_jira_comment_takes_its_own_text_in_the_builder() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        BuilderPageViewModel builder = app.Shell.Pages.OfType<BuilderPageViewModel>().Single();
        app.Shell.CurrentPage = builder;
        JiraRecordStepViewModel record = Comment(builder);

        ShellView view = new() { DataContext = app.Shell };
        Picture building = Picture.Of(view, Width, 1100, "builder-comment");
        BuilderView page = Find<BuilderView>(view);
        TextBox comment = Find<TextBox>(page, box => AutomationProperties.GetAutomationId(box) == "BuilderJiraComment");

        Assert.AreEqual((string.Empty, "Placeholders: {device}, {date}, {runbook}"), (builder.ProblemText, record.PlaceholdersText));
        Assert.AreEqual(("Comment", true), (AutomationProperties.GetName(comment), comment.AcceptsReturn));
        Assert.IsTrue(Descendants(page).OfType<RadioButton>().Any(chip => AutomationProperties.GetName(chip) == "Check results: Don't include" && chip.IsChecked == true));
        AssertDrawn(building);
    });

    // The two Jira cards in the light theme, as the dark pictures above have them.
    [TestMethod]
    public void The_jira_cards_in_the_builder_are_drawn_light() => UiThreadHost.Run(() =>
    {
        using ComposedApp raising = Compose();
        using ComposedApp commenting = Compose();
        using Appearance appearance = new(Application.Current.Resources, new LightWindows());
        try
        {
            appearance.Follow(raising.Settings.Appearance);
            BuilderPageViewModel raise = raising.Shell.Pages.OfType<BuilderPageViewModel>().Single();
            raising.Shell.CurrentPage = raise;
            _ = Raise(raise);
            AssertLight(Picture.Of(new ShellView { DataContext = raising.Shell }, Width, 1400, "light-builder-raise"));

            BuilderPageViewModel comment = commenting.Shell.Pages.OfType<BuilderPageViewModel>().Single();
            commenting.Shell.CurrentPage = comment;
            _ = Comment(comment);
            AssertLight(Picture.Of(new ShellView { DataContext = commenting.Shell }, Width, 1100, "light-builder-comment"));
        }
        finally
        {
            // Every other picture is of the app's own dark.
            Appearance.Paint(Application.Current.Resources, Palettes.For(Theme.Dark, CodeColours.App));
        }
    });

    // The devices the alerts check found, given to a hunt as a list: set up with chips in the
    // builder, and said once run, with the query as it was sent.
    [TestMethod]
    public void A_hunt_given_the_devices_an_alerts_check_found_is_set_up_and_says_what_it_was_given() => UiThreadHost.Run(() =>
    {
        FakeTimeProvider clock = Clock();
        using ComposedApp app = Compose(clock, TimeSpan.FromSeconds(1));
        BuilderPageViewModel builder = app.Shell.Pages.OfType<BuilderPageViewModel>().Single();
        app.Shell.CurrentPage = builder;
        builder.DraftName = "Alerted devices";
        builder.AddCommand.Execute(StepBlock.Of("sign-in"));
        builder.AddCommand.Execute(StepBlock.Of("alerts"));
        AlertsStepViewModel alerts = (AlertsStepViewModel)builder.Selected!;
        alerts.Status.ChooseCommand.Execute(alerts.Status.Choices.Single(choice => choice.Value == "any"));
        alerts.Window.ChooseCommand.Execute(alerts.Window.Choices.Single(choice => choice.Value == "7d"));
        builder.AddCommand.Execute(StepBlock.Of("hunt"));
        HuntStepViewModel hunt = (HuntStepViewModel)builder.Selected!;
        hunt.Name = "What ran on the alerted devices";
        hunt.Query = "DeviceProcessEvents\n| where DeviceName in (alerts_Device)";
        hunt.UseColumns!.ChooseCommand.Execute(hunt.UseColumns.Choices.Single(choice => choice.Value == "Device"));
        hunt.AddUseCommand.Execute(null);
        hunt.UseColumns.ChooseCommand.Execute(hunt.UseColumns.Choices.Single(choice => choice.Value == "Id"));
        Assert.AreEqual(string.Empty, builder.ProblemText);
        Picture building = Draw(app.Shell, "builder-use");

        builder.SaveCommand.Execute(null);
        RunbookPageViewModel alerted = app.Shell.Pages.OfType<RunbookPageViewModel>().Single(page => page.Id == "runs/alerted-devices");
        app.Shell.CurrentPage = alerted;
        alerted.RunCommand.Execute(null);
        PassUntil(clock, alerted, "Succeeded Succeeded Succeeded");
        UiThreadHost.Until(() => alerted.History.Count == 1);
        alerted.SelectedStep = alerted.Steps[2];
        Picture run = Draw(app.Shell, "use-step");

        Assert.StartsWith("alerts_Device: ", alerted.SelectedStep.ResultFacts[0].Value);
        Assert.StartsWith("let alerts_Device = dynamic([\"", alerted.SelectedStep.SentQuery);
        AssertDrawn(building);
        AssertDrawn(run);
    });

    // The demo profile names three vaults, one of which refuses: the step says so beside what it found.
    [TestMethod]
    public void An_expiry_step_is_set_up_in_the_builder_and_lists_what_ends_soon_once_run() => UiThreadHost.Run(() =>
    {
        FakeTimeProvider clock = Clock();
        using ComposedApp app = Compose(clock, TimeSpan.FromSeconds(1));
        BuilderPageViewModel builder = app.Shell.Pages.OfType<BuilderPageViewModel>().Single();
        app.Shell.CurrentPage = builder;
        builder.DraftName = "Ending soon";
        builder.AddCommand.Execute(StepBlock.Of("sign-in"));
        builder.AddCommand.Execute(StepBlock.Of("expiry"));
        ExpiryStepViewModel expiry = (ExpiryStepViewModel)builder.Selected!;
        expiry.Days.ChooseCommand.Execute(expiry.Days.Choices.Single(choice => choice.Value == "90"));
        expiry.Apps.ChooseCommand.Execute(expiry.Apps.Choices.Single(choice => choice.Value == "enterprise"));
        Picture building = Draw(app.Shell, "builder-expiry");

        builder.SaveCommand.Execute(null);
        RunbookPageViewModel ending = app.Shell.Pages.OfType<RunbookPageViewModel>().Single(page => page.Id == "runs/ending-soon");
        app.Shell.CurrentPage = ending;
        ending.RunCommand.Execute(null);
        PassUntil(clock, ending, "Succeeded Succeeded");
        UiThreadHost.Until(() => ending.History.Count == 1);
        ending.SelectedStep = ending.Steps[1];
        Picture run = Draw(app.Shell, "expiry-step");

        Assert.IsTrue(ending.Steps[1].HasTable);
        Assert.AreEqual(PageMark.Attention, ending.Mark);
        AssertDrawn(building);
        AssertDrawn(run);
    });

    [TestMethod]
    public void An_approvals_step_lists_the_requests_waiting_on_the_person_once_run() => UiThreadHost.Run(() =>
    {
        FakeTimeProvider clock = Clock();
        using ComposedApp app = Compose(clock, TimeSpan.FromSeconds(1));
        BuilderPageViewModel builder = app.Shell.Pages.OfType<BuilderPageViewModel>().Single();
        app.Shell.CurrentPage = builder;
        builder.DraftName = "Waiting on me";
        builder.AddCommand.Execute(StepBlock.Of("sign-in"));
        builder.AddCommand.Execute(StepBlock.Of("approvals"));
        builder.SaveCommand.Execute(null);
        RunbookPageViewModel waiting = app.Shell.Pages.OfType<RunbookPageViewModel>().Single(page => page.Id == "runs/waiting-on-me");
        app.Shell.CurrentPage = waiting;
        waiting.RunCommand.Execute(null);
        PassUntil(clock, waiting, "Succeeded Succeeded");
        UiThreadHost.Until(() => waiting.History.Count == 1);
        waiting.SelectedStep = waiting.Steps[1];
        Picture run = Draw(app.Shell, "approvals-step");

        Assert.HasCount(3, waiting.Steps[1].Table!.Rows);
        Assert.AreEqual(PageMark.Attention, waiting.Mark);
        AssertDrawn(run);
    });

    // A window snapped to half a 1920 screen is 960 wide, the least it may be: the runbook keeps
    // its room there, with the person's runbooks above it, and the buttons above its name.
    [TestMethod]
    public void The_builder_in_a_narrow_window_puts_your_runbooks_above_the_runbook_so_its_name_keeps_its_room() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        BuilderPageViewModel builder = app.Shell.Pages.OfType<BuilderPageViewModel>().Single();
        app.Shell.CurrentPage = builder;
        builder.DraftName = "Morning MDE check";
        builder.AddCommand.Execute(StepBlock.Of("sign-in"));
        builder.AddCommand.Execute(StepBlock.Of("pim"));
        builder.AddCommand.Execute(StepBlock.Of("jira"));

        foreach ((int width, bool narrow) in new[] { (960, true), (Width, false) })
        {
            ShellView view = new() { DataContext = app.Shell };
            Picture picture = Picture.Of(view, width, 700, $"builder-{width}");
            BuilderView page = Find<BuilderView>(view);
            ScrollViewer yours = (ScrollViewer)page.FindName("Yours");
            TextBox name = Find<TextBox>(page, box => AutomationProperties.GetAutomationId(box) == "BuilderName");

            Assert.AreEqual(narrow, page.IsNarrow, $"At {width}");
            Assert.AreEqual(narrow ? 0 : 1, Grid.GetRow(yours), $"At {width}");
            Assert.IsGreaterThan(narrow ? 280 : 200, name.ActualWidth, $"The name box at {width}");
            Assert.IsTrue(File.Exists(picture.Path));
        }
    });

    // Closing the window with a runbook not saved: the builder is shown asking, as Windows asks it,
    // with its three buttons and the question whole at the narrowest the window may be.
    [TestMethod]
    public void Closing_with_a_runbook_not_saved_shows_the_builder_asking_save_dont_save_or_cancel() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        BuilderPageViewModel builder = app.Shell.Pages.OfType<BuilderPageViewModel>().Single();
        builder.DraftName = "Morning MDE check";
        builder.AddCommand.Execute(StepBlock.Of("sign-in"));
        builder.AddCommand.Execute(StepBlock.Of("incidents"));

        Assert.IsFalse(app.Shell.MayClose(() => { }));
        Assert.AreSame(builder, app.Shell.CurrentPage);

        foreach (int width in new[] { Width, 960 })
        {
            ShellView view = new() { DataContext = app.Shell };
            Picture picture = Picture.Of(view, width, Height, width == Width ? "builder-closing" : $"builder-closing-{width}");
            BuilderView page = Find<BuilderView>(view);
            List<Button> asked = [.. Descendants(page).OfType<Button>().Where(button => AutomationProperties.GetAutomationId(button).StartsWith("BuilderUnsaved", StringComparison.Ordinal))];
            TextBlock question = Find<TextBlock>(page, text => AutomationProperties.GetAutomationId(text) == "BuilderUnsaved");

            Assert.AreEqual("Save|Don't save|Cancel", string.Join('|', asked.Select(button => button.Content)), $"At {width}");
            Assert.IsTrue(asked.All(button => button.IsEnabled), $"At {width}");
            Assert.AreEqual("Save changes to Morning MDE check before closing?", question.Text);
            Assert.IsGreaterThan(150, question.ActualWidth, $"The question at {width}");
            AssertDrawn(picture);
        }
    });

    // A runbook typed as JSON whose steps wait otherwise than their order gives: the page says
    // which steps Save changes, each of their cards says how, and the JSON that Save writes it
    // otherwise. A card open shows its description.
    [TestMethod]
    public void A_runbook_that_waits_otherwise_than_its_order_says_what_save_changes() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        BuilderPageViewModel builder = app.Shell.Pages.OfType<BuilderPageViewModel>().Single();
        app.Shell.CurrentPage = builder;
        builder.ShowsCode = true;
        builder.CodeText = /*lang=json,strict*/ """
            {"runbooks":{"chained-checks":{"name":"Chained checks","steps":[
              {"id":"sign-in","kind":"sign-in"},
              {"id":"alerts","kind":"alerts","after":["sign-in"]},
              {"id":"incidents","kind":"incidents","after":["alerts"],"purpose":"Open incidents left from the night shift."},
              {"id":"record","kind":"jira","after":["incidents"],"issue":"OPS-123"}]}}}
            """;
        builder.ChooseCommand.Execute(builder.Steps[2]);

        ShellView view = new() { DataContext = app.Shell };
        Picture picture = Picture.Of(view, Width, Height, "builder-waits");
        BuilderView page = Find<BuilderView>(view);
        string Said(string id) => string.Join('|', Descendants(page).OfType<TextBlock>().Where(text => AutomationProperties.GetAutomationId(text) == id && text.Visibility == Visibility.Visible).Select(text => text.Text));

        Assert.AreEqual("Saving changes what steps 3 and 4 wait for, to follow the order of the steps.", Said("BuilderWaitsChanged"));
        Assert.AreEqual("Waits for step 1 once saved, not step 2.|Waits for steps 2 and 3 once saved, not step 3.", Said("BuilderStepWaits"));
        Assert.AreEqual(AppTexts.BuilderCodeDiffers.Format(), Said("BuilderCodeDiffers"));
        Assert.AreEqual("Open incidents left from the night shift.", Find<TextBox>(page, box => AutomationProperties.GetAutomationId(box) == "BuilderStepPurpose").Text);
        AssertDrawn(picture);
    });

    // Without a Jira site, the Jira steps to add say where to add one. The page is drawn alone:
    // the made-up tenant has a Jira site.
    [TestMethod]
    public void On_a_profile_without_a_jira_site_the_jira_steps_to_add_say_where_to_add_one() => UiThreadHost.Run(() =>
    {
        BuilderPageViewModel builder = new(new OwnRunbooksInMemory(), [], new NoShelf(), _ => true, lists: new BuilderLists(workspaces: _ => Task.FromResult(new PickRead([]))));
        BuilderView page = new() { DataContext = builder };
        Border framed = new() { Child = page };
        framed.SetResourceReference(Border.BackgroundProperty, "Bg.Base");

        // Tall enough for every step to add, the Jira steps last.
        Picture picture = Picture.Of(framed, Width - 216, 1800, "builder-no-jira");
        List<string> marked = [.. Descendants(page).OfType<TextBlock>().Where(text => AutomationProperties.GetAutomationId(text) == "BuilderBlockNoJira" && text.Visibility == Visibility.Visible).Select(text => ((StepBlock)text.DataContext).Kind)];

        Assert.AreEqual("jira-check jira jira-issue", string.Join(' ', marked));
        Assert.IsTrue(File.Exists(picture.Path));

        using ComposedApp app = Compose();
        app.Shell.CurrentPage = app.Shell.Pages.OfType<BuilderPageViewModel>().Single();
        ShellView demo = new() { DataContext = app.Shell };
        _ = Picture.Of(demo, Width, Height, "builder-jira");
        Assert.IsFalse(Descendants(demo).OfType<TextBlock>().Any(text => AutomationProperties.GetAutomationId(text) == "BuilderBlockNoJira" && text.Visibility == Visibility.Visible), "The made-up tenant has a Jira site.");
    });

    [TestMethod]
    public void The_devices_page_draws_names_looked_up_with_what_was_found_on_the_one_chosen_and_those_not_seen_lately() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        DevicesPageViewModel devices = app.Shell.Pages.OfType<DevicesPageViewModel>().Single();
        app.Shell.CurrentPage = devices;
        devices.NamesText = "lt-con-0142.contoso.example\nweb01\nmac-con-0005.contoso.example\nkiosk-07\nlt-con-0200";
        devices.LookUpCommand.Execute(null);
        UiThreadHost.Until(() => devices.HasRows && !devices.IsLoading);
        devices.ChooseCommand.Execute(devices.Rows[0]);
        UiThreadHost.Until(() => devices.FindingsRead.IsCompleted);
        string alerts = devices.Rows[0].Findings!.AlertsText;
        Picture looked = Draw(app.Shell, "devices");
        devices.ChooseCommand.Execute(devices.Rows[1]);
        UiThreadHost.Until(() => devices.FindingsRead.IsCompleted);
        Picture records = Draw(app.Shell, "devices-records");

        devices.ChooseStaleCommand.Execute(devices.StaleChoices[0]);
        UiThreadHost.Until(() => devices.Rows.Count == 3 && !devices.IsLoading);
        Picture stale = Draw(app.Shell, "devices-stale");

        Assert.AreEqual("3 devices not seen in 7 days.", devices.CountText);
        Assert.AreEqual("2 open, 1 resolved.", alerts);
        AssertDrawn(looked);
        AssertDrawn(records);
        AssertDrawn(stale);
    });

    [TestMethod]
    public void The_alerts_page_draws_the_weeks_alerts_and_the_one_chosen() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        AlertsPageViewModel alerts = app.Shell.Pages.OfType<AlertsPageViewModel>().Single();
        app.Shell.CurrentPage = alerts;
        alerts.IncludeResolved = true;
        alerts.ReadCommand.Execute(null);
        UiThreadHost.Until(() => alerts.HasRows && !alerts.IsLoading);
        alerts.ChooseCommand.Execute(alerts.Rows[1]);
        Picture drawn = Draw(app.Shell, "alerts");

        Assert.AreEqual("5 alerts in the last 7 days, 4 open. 5 shown.", alerts.CountText);
        AssertDrawn(drawn);
    });

    [TestMethod]
    public void The_indicators_page_draws_each_indicator_and_the_one_chosen() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        IndicatorsPageViewModel indicators = app.Shell.Pages.OfType<IndicatorsPageViewModel>().Single();
        app.Shell.CurrentPage = indicators;
        indicators.ReadCommand.Execute(null);
        UiThreadHost.Until(() => indicators.HasRows && !indicators.IsLoading);
        indicators.ChooseCommand.Execute(indicators.Rows[2]);
        Picture drawn = Draw(app.Shell, "indicators");

        Assert.AreEqual("7 indicators: 3 block, 2 allow, 1 expired. 7 shown.", indicators.CountText);
        AssertDrawn(drawn);
    });

    [TestMethod]
    public void The_users_page_draws_someone_with_their_groups_roles_and_sign_ins() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        UsersPageViewModel users = app.Shell.Pages.OfType<UsersPageViewModel>().Single();
        app.Shell.CurrentPage = users;
        users.Query = "avery.quinn@contoso.example";
        users.LookUpCommand.Execute(null);
        UiThreadHost.Until(() => users.SignInsText.Length > 0 && !users.IsLoading);
        Picture drawn = Draw(app.Shell, "users");

        Assert.AreEqual(("4 groups, 1 direct", "1 active, 3 eligible"), (users.GroupsText, users.RolesText));
        AssertDrawn(drawn);
    });

    [TestMethod]
    public void The_conditional_access_page_draws_each_policy_and_the_one_chosen_with_names() => UiThreadHost.Run(() =>
    {
        FakeTimeProvider clock = Clock();
        using ComposedApp app = Compose(clock);
        ConditionalAccessPageViewModel policies = app.Shell.Pages.OfType<ConditionalAccessPageViewModel>().Single();
        app.Shell.CurrentPage = policies;
        policies.ReadCommand.Execute(null);
        UiThreadHost.Until(() => policies.HasRows && !policies.IsLoading);

        // Graph takes one Conditional Access request a second: the named locations wait their turn.
        UiThreadHost.Advance(clock, TimeSpan.FromSeconds(2));
        policies.ChooseCommand.Execute(policies.Rows[2]);
        UiThreadHost.Until(() => policies.NamesText.Length == 0 && policies.Rows[2].Facts.Any(fact => fact.Value == "Emergency access"));
        Picture drawn = Draw(app.Shell, "conditional-access");

        Assert.AreEqual("9 policies: 6 on, 2 report-only, 1 off. 9 shown.", policies.CountText);
        AssertDrawn(drawn);
    });

    [TestMethod]
    public void The_expiry_page_draws_what_ends_soonest_a_vault_it_could_not_read_and_the_one_chosen() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        ExpiryPageViewModel expiry = app.Shell.Pages.OfType<ExpiryPageViewModel>().Single();
        app.Shell.CurrentPage = expiry;
        expiry.ReadCommand.Execute(null);
        UiThreadHost.Until(() => expiry.HasRows && !expiry.IsLoading);
        expiry.ChooseCommand.Execute(expiry.Rows[1]);
        Picture drawn = Draw(app.Shell, "expiry");

        Assert.AreEqual("16 credentials: 2 expired, 6 expiring within 30 days. 8 shown.", expiry.CountText);
        Assert.IsTrue(expiry.HasWarning);
        AssertDrawn(drawn);
    });

    [TestMethod]
    public void The_timeline_page_draws_a_devices_events_and_the_one_chosen() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        DevicesPageViewModel devices = app.Shell.Pages.OfType<DevicesPageViewModel>().Single();
        TimelinePageViewModel timeline = app.Shell.Pages.OfType<TimelinePageViewModel>().Single();
        devices.NamesText = "lt-con-0142";
        devices.LookUpCommand.Execute(null);
        UiThreadHost.Until(() => devices.HasRows && devices.Rows[0].IsFound);
        devices.Selected = devices.Rows[0];
        devices.OpenTimelineCommand.Execute(null);
        UiThreadHost.Until(() => timeline.HasRows && !timeline.IsLoading);
        timeline.ChooseCommand.Execute(timeline.Rows.First(row => row.Event.Id == "da4127-1"));
        Picture drawn = Draw(app.Shell, "timeline");

        Assert.AreSame(timeline, app.Shell.CurrentPage, "The Devices page's Timeline button opens the Timeline page.");
        Assert.AreEqual("14 events on lt-con-0142.contoso.example in the last 24 hours. 14 shown.", timeline.CountText);
        AssertDrawn(drawn);
    });

    [TestMethod]
    public void The_analyzer_page_draws_each_devices_findings_and_one_chosen() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        AnalyzerPageViewModel analyzer = app.Shell.Pages.OfType<AnalyzerPageViewModel>().Single();
        app.Shell.CurrentPage = analyzer;
        analyzer.ChooseCommand.Execute(analyzer.FindingRows[0]);
        Picture drawn = Draw(app.Shell, "analyzer");

        Assert.AreEqual("3 devices: 2 errors, 3 warnings. 11 shown.", analyzer.CountText);
        AssertDrawn(drawn);
    });

    [TestMethod]
    public void The_pivot_page_draws_where_addresses_were_seen_and_opens_a_hunt() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        PivotPageViewModel pivot = app.Shell.Pages.OfType<PivotPageViewModel>().Single();
        app.Shell.CurrentPage = pivot;
        pivot.IndicatorsText = "203.0.113.66\n198.51.100.23\n192.0.2.44\n192.0.2.250";
        pivot.FindCommand.Execute(null);
        UiThreadHost.Until(() => pivot.HasRows && !pivot.IsLoading);
        pivot.ChooseCommand.Execute(pivot.Rows[0]);
        Picture drawn = Draw(app.Shell, "pivot");

        Assert.AreEqual("3 of 4 indicators found in the last 7 days. Searched 45 columns in 27 tables.", pivot.CountText);
        AssertDrawn(drawn);
        pivot.OpenHuntCommand.Execute(null);
        HuntPageViewModel hunt = app.Shell.Pages.OfType<HuntPageViewModel>().Single();
        Assert.AreSame(hunt, app.Shell.CurrentPage, "Open in Hunting shows the Hunting page.");
        Assert.AreEqual(pivot.Rows[0].Query, hunt.Query);
    });

    [TestMethod]
    public void The_rail_draws_its_sections_the_pinned_runbook_and_the_folder_the_runbook_on_show_is_in() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        app.Shell.CurrentPage = app.Shell.Pages.Single(page => page.Id == RunbookPageViewModel.IdFor(DemoRunbooks.HandoverId));
        ShellView view = new() { DataContext = app.Shell };
        Picture drawn = Picture.Of(view, Width, Height, "rail");

        Assert.AreEqual(
            "Workspace|Runbooks|Windows 11 daily checks|My runbooks|Weekly|Friday handover|Device investigation|App",
            string.Join('|', app.Shell.Rail.Entries.Select(entry => entry switch
            {
                RailSectionEntry section => section.Title,
                RailGroupEntry group => group.Title,
                RailPageEntry { Page.Place: not RailPlace.Workspace and not RailPlace.App } page => page.Page.Name,
                _ => null,
            }).OfType<string>()));
        Assert.IsTrue(app.Shell.Rail.Entries.OfType<RailPageEntry>().Single(entry => entry.IsCurrent).IsInFolder);
        AssertDrawn(drawn);

        // Each line says what it is to a screen reader, and to the click-through CI runs on the demo.
        Assert.AreEqual(
            string.Join('|', app.Shell.Rail.Entries.OfType<RailPageEntry>().Select(entry => entry.Page.Name)),
            string.Join('|', Named(view, "RailPage")));
        Assert.AreEqual("Weekly", string.Join('|', Named(view, "RailGroup")));
    });

    [TestMethod]
    public void The_cases_page_draws_each_case_by_its_service_level_and_the_one_chosen_with_its_tasks() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        CasesPageViewModel cases = app.Shell.Pages.OfType<CasesPageViewModel>().Single();
        app.Shell.CurrentPage = cases;
        cases.ReadCommand.Execute(null);
        UiThreadHost.Until(() => cases.HasRows && !cases.IsLoading);
        cases.ChooseCommand.Execute(cases.Rows[0]);
        UiThreadHost.Until(() => cases.Tasks.Count > 0 && !cases.IsReadingCase);
        Picture drawn = Draw(app.Shell, "cases");

        Assert.AreEqual("6 cases: 4 from incidents, 2 created manually. SLAs: 1 breached, 1 at risk. 6 shown.", cases.CountText);
        AssertDrawn(drawn);
    });

    [TestMethod]
    public void The_detections_page_draws_each_rule_and_the_one_chosen_as_yaml() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        DetectionsPageViewModel detections = app.Shell.Pages.OfType<DetectionsPageViewModel>().Single();
        app.Shell.CurrentPage = detections;
        detections.ReadCommand.Execute(null);
        UiThreadHost.Until(() => detections.HasRows && !detections.IsLoading);
        detections.ChooseCommand.Execute(detections.Rows[4]);
        Picture drawn = Draw(app.Shell, "detections");

        Assert.AreEqual("6 rules: 4 enabled, 1 disabled, 1 auto-disabled. 6 shown.", detections.CountText);
        AssertDrawn(drawn);
        detections.OpenHuntCommand.Execute(null);
        HuntPageViewModel hunt = app.Shell.Pages.OfType<HuntPageViewModel>().Single();
        Assert.AreSame(hunt, app.Shell.CurrentPage, "Open in Hunting shows the Hunting page.");
        Assert.AreEqual(detections.Rows[4].Query, hunt.Query);
    });

    [TestMethod]
    public void The_device_checks_page_draws_each_device_a_column_a_check() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        DeviceChecksPageViewModel checks = app.Shell.Pages.OfType<DeviceChecksPageViewModel>().Single();
        app.Shell.CurrentPage = checks;
        checks.NamesText = "lt-con-0142.contoso.example\nlt-con-0087.contoso.example\nkiosk-07.contoso.example\nlt-con-0200\nmac-con-0005.contoso.example";
        checks.Active = true;
        checks.GroupsText = "Finance laptops";
        checks.Compliant = true;
        checks.AntivirusUpToDate = true;
        checks.CheckCommand.Execute(null);
        UiThreadHost.Until(() => checks.HasRows && !checks.IsChecking);
        Picture drawn = Draw(app.Shell, "device-checks");

        Assert.AreEqual("1 of 5 passed all checks.", checks.CountText);
        AssertDrawn(drawn);
    });

    [TestMethod]
    public void Changing_incidents_draws_the_form_the_plan_and_what_became_of_each() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        IncidentsPageViewModel incidents = app.Shell.Pages.OfType<IncidentsPageViewModel>().Single();
        app.Start();
        UiThreadHost.Until(() => incidents.HasRows && !incidents.IsLoading);
        app.Shell.CurrentPage = incidents;

        // Two ticked: the bar offers one change to both.
        incidents.Rows[0].IsTicked = true;
        incidents.Rows[1].IsTicked = true;
        incidents.ChooseCommand.Execute(incidents.Rows[0]);
        Picture ticked = Draw(app.Shell, "incidents-ticked");

        // The form, filled in: taken, in progress, tagged, with a comment.
        incidents.ChangeTickedCommand.Execute(null);
        TriageViewModel triage = incidents.Triage!;
        Choose(triage, triage.Owners, "Me");
        Choose(triage, triage.Statuses, "In progress");
        Choose(triage, triage.Classifications, "True positive");
        Choose(triage, triage.Determinations, "Compromised account");
        triage.AddTags = "Spray";
        triage.Comment = "Taken: resetting the accounts the spray reached.";
        Picture form = Draw(app.Shell, "triage-form");

        // The plan: each incident read first, and only what differs.
        triage.ReviewCommand.Execute(null);
        UiThreadHost.Until(() => triage.IsPlanned);
        Picture planned = Draw(app.Shell, "triage-plan");

        // Sent, and the queue read again.
        triage.SendCommand.Execute(null);
        UiThreadHost.Until(() => triage.IsSent && !incidents.IsLoading);
        Picture sent = Draw(app.Shell, "triage-sent");

        Assert.AreEqual("Applied 4 changes.", triage.Said);
        Assert.AreEqual(AppTexts.ProfilesBusyTriage.Format(), app.Busy());
        AssertDrawn(ticked);
        AssertDrawnUnderRequest(form);
        AssertDrawnUnderRequest(planned);
        AssertDrawnUnderRequest(sent);
        incidents.CloseTriageCommand.Execute(null);
        Assert.IsNull(app.Busy());
    });

    [TestMethod]
    public void A_decision_opens_over_the_approvals_page_with_its_plan_and_holds_the_profile_until_closed() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        ApprovalsPageViewModel approvals = app.Shell.Pages.OfType<ApprovalsPageViewModel>().Single();
        app.Start();
        UiThreadHost.Until(() => approvals.HasRows && !approvals.IsLoading);
        app.Shell.CurrentPage = approvals;
        approvals.ChooseCommand.Execute(approvals.Rows[1]);
        approvals.ApproveCommand.Execute(null);
        DecisionViewModel decision = approvals.Decision!;
        decision.Reason = "On the rota for the agent update";
        decision.ReviewCommand.Execute(null);
        UiThreadHost.Until(() => decision.IsPlanned);

        Picture picture = Draw(app.Shell, "approvals-decision");

        Assert.AreEqual(AppTexts.ProfilesBusyDecision.Format(), app.Busy());
        AssertDrawnUnderRequest(picture);
        approvals.CloseDecisionCommand.Execute(null);
        Assert.IsNull(app.Busy());
    });

    [TestMethod]
    public void Several_ticked_are_decided_under_one_reason_each_with_its_own_line_of_the_plan() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        ApprovalsPageViewModel approvals = app.Shell.Pages.OfType<ApprovalsPageViewModel>().Single();
        app.Start();
        UiThreadHost.Until(() => approvals.HasRows && !approvals.IsLoading);
        app.Shell.CurrentPage = approvals;
        approvals.TickAllCommand.Execute(null);
        Picture ticked = Draw(app.Shell, "approvals-ticked");
        approvals.ApproveTickedCommand.Execute(null);
        DecisionViewModel decision = approvals.Decision!;
        decision.Reason = "Agent update window, change CHG0031207";
        decision.ReviewCommand.Execute(null);
        UiThreadHost.Until(() => decision.IsPlanned);
        decision.LeaveOutCommand.Execute(decision.Lines[0]);

        Picture planned = Draw(app.Shell, "approvals-many");

        Assert.AreEqual(("3 selected", "Ready to approve 2 requests, one at a time."), (approvals.SelectionText, decision.Said));
        AssertDrawn(ticked);
        AssertDrawnUnderRequest(planned);
        approvals.CloseDecisionCommand.Execute(null);
    });

    [TestMethod]
    public void A_value_chosen_in_the_results_becomes_a_where_line_and_the_hunt_runs_again() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        HuntPageViewModel hunt = app.Shell.Pages.OfType<HuntPageViewModel>().Single();
        app.Shell.CurrentPage = hunt;
        hunt.OpenPickerCommand.Execute(null);
        hunt.Picker!.Filter = "script hosts";
        hunt.Picker.OpenCommand.Execute(null);
        hunt.RunCommand.Execute(null);
        UiThreadHost.Until(() => hunt.HasRows && !hunt.IsRunning);

        hunt.ShowOnlyCommand.Execute(hunt.Table!.Rows[0].Cells[3]);
        UiThreadHost.Until(() => !hunt.IsRunning && hunt.Result!.Rows.Count < 2000);
        Assert.AreEqual(286, hunt.Result!.Rows.Count);
        hunt.ChooseWindowCommand.Execute(hunt.Windows.Single(choice => choice.Window == HuntWindow.LastHour));
        hunt.RunCommand.Execute(null);
        UiThreadHost.Until(() => !hunt.IsRunning && hunt.Result!.Rows.Count < 286);
        Picture picture = Draw(app.Shell, "hunt-filtered");

        Assert.EndsWith("| where FileName == \"whoami.exe\"", hunt.Query);
        Assert.AreEqual(13, hunt.Result!.Rows.Count);
        AssertDrawn(picture);
    });

    [TestMethod]
    public void A_hunts_results_are_recorded_in_jira_after_a_plan_and_the_profile_waits_until_it_is_closed() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        HuntPageViewModel hunt = app.Shell.Pages.OfType<HuntPageViewModel>().Single();
        app.Shell.CurrentPage = hunt;
        hunt.RunCommand.Execute(null);
        UiThreadHost.Until(() => hunt.HasRows && !hunt.IsRunning);
        hunt.OpenRecordCommand.Execute(null);
        HuntRecordViewModel record = hunt.Record!;
        record.Issue = "SOC-1042";

        // The made-up site refuses the first read of comments, as a token that ran out would be.
        record.ReviewCommand.Execute(null);
        UiThreadHost.Until(() => !record.IsBusy && record.Said.Length > 0);
        record.ReviewCommand.Execute(null);
        UiThreadHost.Until(() => record.IsPlanned);
        Picture picture = Draw(app.Shell, "hunt-record");

        Assert.AreEqual(AppTexts.ProfilesBusyRecord.Format(), app.Busy());
        Assert.IsTrue(record.CanSend);
        AssertDrawnUnderRequest(picture);
        hunt.CloseRecordCommand.Execute(null);
        Assert.IsNull(app.Busy());
    });

    [TestMethod]
    public void The_hunt_picker_lists_the_teams_hunts_the_runbooks_and_what_ran_earlier() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        HuntPageViewModel hunt = app.Shell.Pages.OfType<HuntPageViewModel>().Single();
        app.Shell.CurrentPage = hunt;
        hunt.RunCommand.Execute(null);
        UiThreadHost.Until(() => hunt.HasRows);
        hunt.OpenPickerCommand.Execute(null);

        Picture picture = Draw(app.Shell, "hunt-library");

        Assert.AreEqual(7, hunt.Picker!.Matches.Count);
        Assert.IsTrue(hunt.Picker.Matches[^1].IsEarlier);
        AssertDrawnUnderRequest(picture);
    });

    [TestMethod]
    public void Two_thousand_rows_draw_quickly_sorted_and_found_and_the_table_scrolls_sideways() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        HuntPageViewModel hunt = app.Shell.Pages.OfType<HuntPageViewModel>().Single();
        app.Shell.CurrentPage = hunt;
        hunt.OpenPickerCommand.Execute(null);
        hunt.Picker!.Filter = "script hosts";
        hunt.Picker.OpenCommand.Execute(null);
        hunt.RunCommand.Execute(null);
        UiThreadHost.Until(() => hunt.HasRows);
        Picture all = Draw(app.Shell, "hunt-table");
        hunt.Table!.SortByCommand.Execute(hunt.Table.Columns[1]);
        hunt.Table.Find = "certutil";

        System.Diagnostics.Stopwatch drawing = System.Diagnostics.Stopwatch.StartNew();
        Picture found = Draw(app.Shell, "hunt-table-found");
        drawing.Stop();

        Assert.AreEqual((2000, "286 of 2000 rows shown"), (hunt.Result!.Rows.Count, hunt.Table.ShownText));
        Assert.AreEqual("LT-CON-0001", hunt.Table.ShownRows[0][1]);
        Assert.IsGreaterThan(1000.0, hunt.Table.TotalWidth);
        Assert.IsLessThan(5000, drawing.ElapsedMilliseconds);
        AssertDrawn(all);
        AssertDrawn(found);
    });

    [TestMethod]
    public void A_folded_area_draws_only_its_heading() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        using PimPageViewModel pim = Loaded(app);
        pim.FoldCommand.Execute(pim.Rows.First(row => row.Area == PimArea.Azure));

        Picture picture = Draw(app.Shell, "pim-folded");

        Assert.IsTrue(pim.Rows.Where(row => row.Area == PimArea.Azure).All(row => row.IsFolded));
        AssertDrawn(picture);
    });

    [TestMethod]
    public void The_setup_check_reads_every_part_and_marks_the_rail_when_all_is_well() => UiThreadHost.Run(() =>
    {
        FakeTimeProvider clock = Clock();
        using ComposedApp app = Compose(clock, TimeSpan.FromSeconds(1));
        ShellViewModel shell = app.Shell;
        RunbookPageViewModel setup = shell.Pages.OfType<RunbookPageViewModel>().Single(page => page.Id == "runs/setup-check");
        shell.CurrentPage = setup;

        setup.RunCommand.Execute(null);
        PassUntil(clock, setup, "Succeeded Succeeded Succeeded Succeeded Succeeded Succeeded");
        UiThreadHost.Until(() => setup.History.Count == 1);
        // The demo's made-up CMDB takes a password: the setup check looks that it is set.
        Assert.AreEqual("CMDB API", setup.Steps.Single(step => step.Id == "api-cmdb").Name);
        setup.SelectedStep = setup.Steps.Single(step => step.Id == "pim");
        Picture picture = Draw(shell, "setup-check");
        setup.SelectedStep = setup.Steps.Single(step => step.Id == "network");
        Picture network = Draw(shell, "setup-check-network");

        Assert.AreEqual(PageMark.Good, setup.Mark);
        AssertDrawn(picture);
        AssertDrawn(network);
    });

    [TestMethod]
    public void A_step_turned_off_is_passed_over_and_the_steps_after_it_still_run() => UiThreadHost.Run(() =>
    {
        FakeTimeProvider clock = Clock();
        using ComposedApp app = Compose(clock, TimeSpan.FromSeconds(1));
        ShellViewModel shell = app.Shell;
        RunbookPageViewModel runs = shell.Pages.OfType<RunbookPageViewModel>().First();
        shell.CurrentPage = runs;
        RunbookStepViewModel pim = runs.Steps.Single(step => step.Id == "pim");

        runs.TurnCommand.Execute(pim);
        runs.RunCommand.Execute(null);
        PassUntil(clock, runs, "Succeeded TurnedOff Succeeded Succeeded Succeeded Succeeded Failed");
        UiThreadHost.Until(() => runs.History.Count == 1);
        runs.SelectedStep = pim;
        _ = Draw(shell, "runs-off");

        Assert.IsTrue(pim.IsOff);
        Assert.IsTrue(runs.History[0].HasOff);
    });

    // What a hunt step found goes on: its rows to the clipboard, its query to the Hunting page as it ran.
    [TestMethod]
    public void A_hunt_steps_rows_can_be_copied_and_its_query_opened_in_hunting_from_the_run() => UiThreadHost.Run(() =>
    {
        FakeTimeProvider clock = Clock();
        using ComposedApp app = Compose(clock, TimeSpan.FromSeconds(1));
        ShellViewModel shell = app.Shell;
        RunbookPageViewModel runs = shell.Pages.OfType<RunbookPageViewModel>().First();
        shell.CurrentPage = runs;
        runs.RunCommand.Execute(null);
        PassUntil(clock, runs, "Succeeded Succeeded Succeeded Succeeded Succeeded Succeeded Failed");
        UiThreadHost.Until(() => runs.History.Count == 1);
        RunbookStepViewModel admins = runs.Steps.Single(step => step.Id == "admins");
        runs.SelectedStep = admins;
        ShellView view = new() { DataContext = shell };
        view.Measure(new Size(Width, Height));
        view.Arrange(new Rect(0, 0, Width, Height));
        view.UpdateLayout();
        Button copy = Find<Button>(view, button => AutomationProperties.GetAutomationId(button) == "RunCopyTable");

        Picture picture = Picture.Of(view, Width, Height, "runs-step-actions");

        Assert.IsTrue(admins.HasTable);
        Assert.AreEqual(Visibility.Visible, copy.Visibility);
        Assert.AreEqual(Visibility.Visible, Find<Button>(view, button => AutomationProperties.GetAutomationId(button) == "RunOpenInHunting").Visibility);
        Assert.AreEqual(Visibility.Collapsed, Find<Button>(view, button => AutomationProperties.GetAutomationId(button) == "RunOpenPage").Visibility, "A hunt opens in Hunting, not a page of its own.");
        Assert.AreEqual(Visibility.Visible, Find<Button>(view, button => AutomationProperties.GetAutomationId(button) == "RunCopyReport").Visibility);
        Assert.AreEqual(Visibility.Visible, Find<Button>(view, button => AutomationProperties.GetAutomationId(button) == "RunSaveReport").Visibility);
        Assert.IsTrue(runs.CopyReportCommand.CanExecute(null));
        Assert.IsTrue(runs.CopyTableCommand.CanExecute(null));
        Assert.IsTrue(runs.OpenInHuntingCommand.CanExecute(null));
        AssertDrawn(picture);

        runs.OpenInHuntingCommand.Execute(null);
        HuntPageViewModel hunt = shell.Pages.OfType<HuntPageViewModel>().Single();
        HuntStep step = (HuntStep)admins.Step;
        Assert.AreSame(hunt, shell.CurrentPage);
        Assert.AreEqual((step.Query, step.Window), (hunt.Query, hunt.Window));
    });

    // An incidents step's rows each lead to the incident's page in the Defender portal: the row
    // chosen is marked, and the button over the table opens it. Nothing is opened here: the app's
    // own opener would start a browser.
    [TestMethod]
    public void An_incidents_steps_rows_lead_to_the_defender_portal_from_the_row_chosen() => UiThreadHost.Run(() =>
    {
        FakeTimeProvider clock = Clock();
        using ComposedApp app = Compose(clock, TimeSpan.FromSeconds(1));
        RunbookPageViewModel runs = IncidentsRun(app, clock);
        ResultGridViewModel table = runs.SelectedStep.Grid!;

        Picture picture = Picture.Of(new ShellView { DataContext = app.Shell }, Width, TallHeight, "runs-incidents-links");

        Assert.IsTrue(table.HasLinks);
        Assert.IsTrue(table.Rows.All(row => row.Link is { Scheme: "https", Host: "security.microsoft.com" }));
        Assert.AreEqual(("Open in Defender", true), (table.OpenText, runs.OpenRowCommand.CanExecute(table.Chosen)));
        Assert.IsTrue(table.Rows[0].IsChosen);
        AssertDrawn(picture);
    });

    // A hunt step's table of twelve columns: each as wide as its words, the whole wider than the
    // panel and scrolling sideways, with the first fifty of its sixty rows drawn.
    [TestMethod]
    public void A_hunt_steps_table_of_twelve_columns_is_as_wide_as_its_words_and_scrolls_sideways() => UiThreadHost.Run(() =>
    {
        FakeTimeProvider clock = Clock();
        using ComposedApp app = Compose(clock);
        using RunHistory history = new(null);
        ShellViewModel shell = TwelveColumns(clock, history);

        Picture picture = Draw(shell, "runs-twelve-columns");

        ResultGridViewModel table = ((RunbookPageViewModel)shell.CurrentPage).SelectedStep.Grid!;
        Assert.AreEqual((12, 50, 60), (table.Columns.Count, table.Rows.Count, table.ShownRows.Count));
        Assert.IsGreaterThan(Width, table.TotalWidth);
        Assert.IsGreaterThan(0, table.MoreRowsText.Length);
        AssertDrawn(picture);
    });

    // A step that raised a Jira issue shows its key, and a button that opens the issue: the site
    // from the profile and the key as checked, nothing else.
    [TestMethod]
    public void A_jira_steps_issue_is_a_button_that_opens_it_built_from_the_profiles_site_and_the_key() => UiThreadHost.Run(() =>
    {
        FakeTimeProvider clock = Clock();
        using ComposedApp app = Compose(clock, TimeSpan.FromSeconds(1));
        RunbookPageViewModel look = RaisedRun(app, clock);

        ShellView view = new() { DataContext = app.Shell };
        Picture picture = Picture.Of(view, Width, TallHeight, "runs-jira-link");

        StepFactViewModel link = look.SelectedStep.ResultFacts.Single(fact => fact.HasLink);
        Assert.AreEqual(("https://contoso-demo.atlassian.net/browse/SOC-1052", "Open SOC-1052"), (link.Link!.AbsoluteUri, link.LinkText));
        Assert.IsTrue(look.OpenFactCommand.CanExecute(link));
        AssertDrawn(picture);
        AssertFactsFit(view, "At 1280 by 1040");
    });

    // The same three in the light theme, and at a text size of 150% in another font.
    [TestMethod]
    public void A_steps_links_and_wide_table_draw_in_the_light_theme_and_in_larger_text() => UiThreadHost.Run(() =>
    {
        FakeTimeProvider clock = Clock();
        using ComposedApp app = Compose(clock, TimeSpan.FromSeconds(1));
        using RunHistory history = new(null);
        ShellViewModel wide = TwelveColumns(clock, history);
        RunbookPageViewModel runs = IncidentsRun(app, clock);
        RunbookPageViewModel look = RaisedRun(app, clock);
        TextViewModel text = app.Settings.Appearance.Text;
        try
        {
            using (Appearance light = new(Application.Current.Resources, new LightWindows()))
            {
                light.Follow(app.Settings.Appearance);
                Assert.AreEqual(Theme.Light, app.Settings.Appearance.Drawn);
                app.Shell.CurrentPage = runs;
                AssertLight(Picture.Of(new ShellView { DataContext = app.Shell }, Width, TallHeight, "light-runs-incidents-links"));
                AssertLight(Draw(wide, "light-runs-twelve-columns"));
                app.Shell.CurrentPage = look;
                AssertLight(Picture.Of(new ShellView { DataContext = app.Shell }, Width, TallHeight, "light-runs-jira-link"));
            }

            Appearance.Paint(Application.Current.Resources, Palettes.For(Theme.Dark, CodeColours.App));
            using Appearance larger = new(Application.Current.Resources, new DarkWindows());
            larger.Follow(app.Settings.Appearance);
            text.TextFont = text.TextFonts.FirstOrDefault(font => font.Family == "Verdana") ?? text.TextFonts[0];
            for (int step = 0; step < 5; step++)
            {
                text.LargerCommand.Execute(null);
            }

            Assert.AreEqual(150, text.Size);
            app.Shell.CurrentPage = runs;
            AssertDrawn(Picture.Of(new ShellView { DataContext = app.Shell }, Width, LargerTextHeight, "text-150-runs-incidents-links"));

            // In a window of the usual size, a page narrow for its text.
            ShellView usual = new() { DataContext = app.Shell };
            AssertDrawn(Picture.Of(usual, Width, Height, "text-150-runs-incidents"));
            AssertRunPageFits(usual, narrow: true, "At 150% on 1280 by 800");
            AssertDrawn(Draw(wide, "text-150-runs-twelve-columns"));
            app.Shell.CurrentPage = look;
            ShellView raised = new() { DataContext = app.Shell };
            AssertDrawn(Picture.Of(raised, Width, LargerTextHeight, "text-150-runs-jira-link"));
            AssertFactsFit(raised, "At 150% on 1280 by 1900");
        }
        finally
        {
            // Every other picture is of the app's own dark, at 100%.
            Appearance.Paint(Application.Current.Resources, Palettes.For(Theme.Dark, CodeColours.App));
            Appearance.PaintText(Application.Current.Resources, textFont: null, codeFont: null, size: 100);
        }
    });

    // A preview of the device investigation: every hunt runs, and the step that would create an issue
    // only plans it, and shows the issue's fields and its description as a run would send them.
    // Nothing is created or kept, and nothing is offered to run again. In the light theme too, and at
    // a text size of 150% in another font, where Preview stays beside Run.
    [TestMethod]
    public void A_preview_shows_the_issue_a_run_would_create_and_creates_nothing() => UiThreadHost.Run(() =>
    {
        FakeTimeProvider clock = Clock();
        using ComposedApp app = Compose(clock, TimeSpan.FromSeconds(1));
        RunbookPageViewModel look = PreviewedRun(app, clock);
        TextViewModel text = app.Settings.Appearance.Text;
        try
        {
            ShellView view = new() { DataContext = app.Shell };
            Picture picture = Picture.Of(view, Width, TallHeight, "runs-preview");

            RunbookStepViewModel raise = look.SelectedStep;
            Assert.AreEqual(("raise", true, true), (raise.Id, raise.IsPlanned, raise.HasDraft));
            Assert.StartsWith(AppTexts.RunsSummaryPreview.Format(), look.SummaryText);
            Assert.AreEqual((false, false), (look.HasHistory, look.RunAgainCommand.CanExecute(null)));
            Button preview = Find<Button>(view, button => AutomationProperties.GetAutomationId(button) == "RunPreview");
            Assert.AreEqual((AppTexts.RunsPreview.Format(), true), (preview.Content, preview.IsEnabled));
            Assert.AreEqual(raise.DraftText, Find<TextBox>(view, box => AutomationProperties.GetAutomationId(box) == "RunDraft").Text);
            DiagnosticsPageViewModel diagnostics = app.Diagnostics ?? throw new AssertFailedException("The demo has a diagnostics page.");
            Assert.IsFalse(diagnostics.Requests.Any(row => row.Method != "GET" && row.Address.Contains(".atlassian.net/", StringComparison.Ordinal)), "Nothing was sent to Jira.");
            AssertDrawn(picture);
            AssertRunPageFits(view, narrow: false, "At 1280 by 1040");

            using (Appearance light = new(Application.Current.Resources, new LightWindows()))
            {
                light.Follow(app.Settings.Appearance);
                Assert.AreEqual(Theme.Light, app.Settings.Appearance.Drawn);
                AssertLight(Picture.Of(new ShellView { DataContext = app.Shell }, Width, TallHeight, "light-runs-preview"));
            }

            Appearance.Paint(Application.Current.Resources, Palettes.For(Theme.Dark, CodeColours.App));
            using Appearance larger = new(Application.Current.Resources, new DarkWindows());
            larger.Follow(app.Settings.Appearance);
            text.TextFont = text.TextFonts.FirstOrDefault(font => font.Family == "Verdana") ?? text.TextFonts[0];
            for (int step = 0; step < 5; step++)
            {
                text.LargerCommand.Execute(null);
            }

            Assert.AreEqual(150, text.Size);
            AssertDrawn(Picture.Of(new ShellView { DataContext = app.Shell }, Width, LargerTextHeight, "text-150-runs-preview"));

            // In a window of the usual size, a page narrow for its text.
            ShellView usual = new() { DataContext = app.Shell };
            AssertDrawn(Picture.Of(usual, Width, Height, "text-150-runs-preview-usual"));
            AssertRunPageFits(usual, narrow: true, "At 150% on 1280 by 800");
        }
        finally
        {
            // Every other picture is of the app's own dark, at 100%.
            Appearance.Paint(Application.Current.Resources, Palettes.For(Theme.Dark, CodeColours.App));
            Appearance.PaintText(Application.Current.Resources, textFont: null, codeFont: null, size: 100);
        }
    });

    // A preview of the daily checks that fails at the record step, as Jira refuses its first reads:
    // the role a run would find active is outlined as planned, and nothing offers to run again.
    [TestMethod]
    public void A_preview_that_fails_marks_what_it_planned_and_offers_no_re_run() => UiThreadHost.Run(() =>
    {
        FakeTimeProvider clock = Clock();
        using ComposedApp app = Compose(clock, TimeSpan.FromSeconds(1));
        ShellViewModel shell = app.Shell;
        RunbookPageViewModel runs = shell.Pages.OfType<RunbookPageViewModel>().First();
        shell.CurrentPage = runs;

        runs.PreviewCommand.Execute(null);
        PassUntil(clock, runs, "Succeeded Succeeded Succeeded Succeeded Succeeded Succeeded Failed");
        UiThreadHost.Until(() => !runs.IsRunning);
        ShellView view = new() { DataContext = shell };
        Picture picture = Picture.Of(view, Width, Height, "runs-preview-failed");

        Assert.AreEqual(("jira", true), (runs.SelectedStep.Id, runs.Steps.Single(step => step.Id == "pim").IsPlanned));
        Assert.IsFalse(Descendants(view).OfType<Button>().Any(button => ReferenceEquals(button.Command, runs.RunAgainCommand) && IsShown(button)), "A preview offers no re-run.");
        Assert.IsEmpty(runs.History);
        AssertDrawn(picture);
    });

    // The device investigation previewed to its end: the page chooses the step that would create an issue.
    private static RunbookPageViewModel PreviewedRun(ComposedApp app, FakeTimeProvider clock)
    {
        RunbookPageViewModel look = app.Shell.Pages.OfType<RunbookPageViewModel>().Single(page => page.Id == RunbookPageViewModel.IdFor(DemoRunbooks.DeviceLookId));
        app.Shell.CurrentPage = look;
        look.Inputs[0].Text = "lt-con-0142";
        look.PreviewCommand.Execute(null);
        PassUntil(clock, look, "Succeeded Succeeded Succeeded Succeeded Succeeded");
        UiThreadHost.Until(() => !look.IsRunning);
        return look;
    }

    // The first runbook run to its end, its incidents step chosen and the first row of its table
    // chosen, as a click on the row does.
    private static RunbookPageViewModel IncidentsRun(ComposedApp app, FakeTimeProvider clock)
    {
        RunbookPageViewModel runs = app.Shell.Pages.OfType<RunbookPageViewModel>().First();
        app.Shell.CurrentPage = runs;
        runs.RunCommand.Execute(null);
        PassUntil(clock, runs, "Succeeded Succeeded Succeeded Succeeded Succeeded Succeeded Failed");
        UiThreadHost.Until(() => runs.History.Count == 1);
        runs.SelectedStep = runs.Steps.Single(step => step.Id == "incidents");
        ResultGridViewModel table = runs.SelectedStep.Grid!;
        table.Choose(table.Rows[0].Cells[0]);
        return runs;
    }

    // The device investigation run to its end, with the step that raised an issue chosen.
    private static RunbookPageViewModel RaisedRun(ComposedApp app, FakeTimeProvider clock)
    {
        RunbookPageViewModel look = app.Shell.Pages.OfType<RunbookPageViewModel>().Single(page => page.Id == RunbookPageViewModel.IdFor(DemoRunbooks.DeviceLookId));
        app.Shell.CurrentPage = look;
        look.Inputs[0].Text = "lt-con-0142";
        look.RunCommand.Execute(null);
        PassUntil(clock, look, "Succeeded Succeeded Succeeded Succeeded Succeeded");
        UiThreadHost.Until(() => look.History.Count == 1);
        look.SelectedStep = look.Steps.Single(step => step.Id == "raise");
        return look;
    }

    // The run page as laid out: the chosen step's name and chips whole in its header, and every
    // button there inside the panel; the summary three lines at most, with the report's buttons on
    // the run button's line; and the runs kept under the step's panel on a page narrow for its
    // text, beside it on a wider one.
    private static void AssertRunPageFits(ShellView view, bool narrow, string at)
    {
        RunbookView page = Find<RunbookView>(view);
        RunbookPageViewModel runs = (RunbookPageViewModel)page.DataContext;
        RunbookStepViewModel step = runs.SelectedStep;
        Assert.AreEqual(narrow, page.IsNarrow, at);

        FrameworkElement chosen = (FrameworkElement)page.FindName("Chosen");
        FoldingBar header = Find<FoldingBar>(chosen);
        TextBlock[] named = [Find<TextBlock>(header, block => block.Text == step.Name), Find<TextBlock>(header, block => block.Text == step.KindText), Find<TextBlock>(header, block => block.Name == "StateWords")];
        foreach (TextBlock words in named)
        {
            Assert.IsTrue(Whole(words), $"{at}: '{words.Text}' is cut short.");
            AssertInside(words, chosen, $"{at}: '{words.Text}'");
        }

        foreach (Button button in Descendants(header).OfType<Button>().Where(IsShown))
        {
            AssertInside(button, chosen, $"{at}: {button.Content}");
        }

        FrameworkElement bar = (FrameworkElement)page.FindName("RunBar");
        TextBlock summary = (TextBlock)page.FindName("Summary");
        Assert.IsLessThanOrEqualTo((3 * summary.LineHeight) + 1, summary.ActualHeight, $"{at}: '{summary.Text}' runs to more than three lines.");
        AssertInside(summary, bar, $"{at}: '{summary.Text}'");
        Button run = Find<Button>(bar, button => ReferenceEquals(button.Command, runs.RunCommand));
        foreach (Button report in Descendants(bar).OfType<Button>().Where(button => AutomationProperties.GetAutomationId(button) is "RunCopyReport" or "RunSaveReport" && IsShown(button)))
        {
            Assert.AreEqual(Bounds(run, bar).Top + (run.ActualHeight / 2), Bounds(report, bar).Top + (report.ActualHeight / 2), 1, $"{at}: {report.Content} is on the run button's line.");
            AssertInside(report, bar, $"{at}: {report.Content}");
        }

        Rect panel = Bounds(chosen, page);
        Rect kept = Bounds((FrameworkElement)page.FindName("Kept"), page);
        if (narrow)
        {
            Assert.IsGreaterThanOrEqualTo(panel.Bottom, kept.Top, $"{at}: the runs kept are under the step's panel.");
            Assert.AreEqual(panel.Width, kept.Width, 1, $"{at}: the runs kept are as wide as the step's panel.");
        }
        else
        {
            Assert.IsGreaterThan(panel.Right, kept.Left, $"{at}: the runs kept are beside the step's panel.");
            Assert.AreEqual(panel.Top, kept.Top, 1, $"{at}: the runs kept are beside the step's panel.");
        }
    }

    // A step's facts as laid out: the labels of each list in a column no wider than they need, and
    // each value with room for every word of it on a line, so it wraps at its spaces and hyphens
    // and never inside a word.
    private static void AssertFactsFit(ShellView view, string at)
    {
        FrameworkElement chosen = (FrameworkElement)Find<RunbookView>(view).FindName("Chosen");
        foreach (ItemsControl list in Descendants(chosen).OfType<ItemsControl>().Where(Grid.GetIsSharedSizeScope))
        {
            TextBlock[] labels = [.. Descendants(list).OfType<TextBlock>().Where(block => block.Name == "Label")];
            double widest = labels.Where(IsShown).Select(label => label.DesiredSize.Width).DefaultIfEmpty(0).Max();
            foreach (TextBlock label in labels)
            {
                Grid fact = (Grid)VisualTreeHelper.GetParent(label);
                Assert.IsLessThanOrEqualTo(widest + 1, fact.ColumnDefinitions[0].ActualWidth, $"{at}: the labels' column is wider than '{label.Text}' and the rest need.");
            }
        }

        TextBox[] values = [.. Descendants(chosen).OfType<TextBox>().Where(box => box.Name == "Plain" && IsShown(box))];
        Assert.IsNotEmpty(values, at);
        foreach (TextBox value in values)
        {
            foreach (string piece in Pieces(value.Text))
            {
                TextBlock set = new() { Text = piece, FontFamily = value.FontFamily, FontSize = value.FontSize, FontWeight = value.FontWeight, FontStyle = value.FontStyle, FontStretch = value.FontStretch };
                set.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                Assert.IsLessThanOrEqualTo(value.ActualWidth, set.DesiredSize.Width, $"{at}: '{piece}' of '{value.Text}' is wider than its line.");
            }
        }
    }

    // What a line of words may be broken into: its words, at its spaces and new lines, and their
    // parts after a hyphen.
    private static IEnumerable<string> Pieces(string words)
    {
        foreach (string[] parts in words.Split([' ', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries).Select(word => word.Split('-')))
        {
            for (int index = 0; index < parts.Length; index++)
            {
                yield return index < parts.Length - 1 ? $"{parts[index]}-" : parts[index];
            }
        }
    }

    // Whether words are drawn whole: at least as wide as the same words set out with no limit.
    private static bool Whole(TextBlock words)
    {
        TextBlock free = new() { Text = words.Text, FontFamily = words.FontFamily, FontSize = words.FontSize, FontWeight = words.FontWeight, FontStyle = words.FontStyle, FontStretch = words.FontStretch };
        TextOptions.SetTextFormattingMode(free, TextOptions.GetTextFormattingMode(words));
        free.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        return words.ActualWidth + 1 >= free.DesiredSize.Width;
    }

    // An element drawn within another's sides, where its edges would cut it off.
    private static void AssertInside(FrameworkElement element, FrameworkElement within, string what)
    {
        Rect bounds = Bounds(element, within);
        Assert.IsGreaterThanOrEqualTo(-1, bounds.Left, $"{what} starts past the left edge.");
        Assert.IsLessThanOrEqualTo(within.ActualWidth + 1, bounds.Right, $"{what} runs past the right edge.");
    }

    private static Rect Bounds(FrameworkElement element, Visual within) =>
        element.TransformToAncestor(within).TransformBounds(new Rect(element.RenderSize));

    // Shown when it and everything it is in are: drawn off screen, nothing is IsVisible.
    private static bool IsShown(DependencyObject element) =>
        element is not UIElement { Visibility: not Visibility.Visible } && (VisualTreeHelper.GetParent(element) is not { } parent || IsShown(parent));

    // A runbook of one hunt, run, on a page of its own: the made-up table has twelve columns and
    // sixty rows.
    private static ShellViewModel TwelveColumns(FakeTimeProvider clock, RunHistory history)
    {
        HuntStep hunt = new("processes", WideWords.With(), WideWords.With(), "DeviceProcessEvents\n| take 60", new WideRunner(), [], HuntWindow.LastDay);
        RunbookPageViewModel page = new(new Runbook("wide", WideWords.With(), WideWords.With(), [hunt]), new RunbookRunner(clock), clock, history);
        ShellViewModel shell = new([page], null, isDemo: true, "0.1.0", clock: clock);
        page.Connect(_ => true, (_, _) => { }, new NoSaver());
        page.RunCommand.Execute(null);
        UiThreadHost.Until(() => page.HasRun && !page.IsRunning);
        return shell;
    }

    private static readonly Core.Words.TextEntry WideWords = new("test.screens.wide", "Process events");

    // Answers every query with the same made-up table: twelve columns, sixty rows.
    private sealed class WideRunner : IHuntRunner
    {
        private static readonly string[] Columns =
        [
            "Timestamp", "DeviceName", "AccountName", "ActionType", "FileName", "FolderPath", "SHA256",
            "ProcessCommandLine", "InitiatingProcessFileName", "InitiatingProcessCommandLine", "RemoteIP", "ReportId",
        ];

        public Task<HuntResult> RunAsync(string query, HuntWindow window, CancellationToken cancellationToken) =>
            Task.FromResult(new HuntResult(Columns, [.. Enumerable.Range(1, 60).Select(Row)], TimeSpan.FromSeconds(1)));

        private static IReadOnlyList<string> Row(int row) =>
        [
            $"2026-01-12T08:{row % 60:00}:00Z",
            $"lt-con-{row % 7:0000}",
            row % 2 == 0 ? "a.fraser" : "j.okafor",
            "ProcessCreated",
            row % 3 == 0 ? "powershell.exe" : "certutil.exe",
            @"C:\Windows\System32\WindowsPowerShell\v1.0",
            string.Concat(Enumerable.Repeat("0f1e2d3c", 8)),
            "powershell.exe -NoProfile -ExecutionPolicy Bypass -File C:\\ProgramData\\Contoso\\Scripts\\Get-Inventory.ps1",
            "cmd.exe",
            "cmd.exe /c C:\\ProgramData\\Contoso\\inventory.cmd",
            $"192.0.2.{row}",
            $"{1000 + row}",
        ];
    }

    // Offers nothing to save into: a picture never saves.
    private sealed class NoSaver : IFileSaver
    {
        public SaveOutcome Save(FileOffer offer) => SaveOutcome.Cancelled;
    }

    [TestMethod]
    public void The_runbook_page_fills_in_as_the_run_goes_and_keeps_the_rest_when_a_step_fails() => UiThreadHost.Run(() =>
    {
        // Each answer from the made-up tenant takes a second, so the run can be caught part way.
        FakeTimeProvider clock = Clock();
        using ComposedApp app = Compose(clock, TimeSpan.FromSeconds(1));
        ShellViewModel shell = app.Shell;
        RunbookPageViewModel runs = shell.Pages.OfType<RunbookPageViewModel>().First();
        shell.CurrentPage = runs;

        // Part of the way: signed in, the role found active, the queue and the three hunts out side by side.
        runs.RunCommand.Execute(null);
        PassUntil(clock, runs, "Succeeded Succeeded Running Running Running Running Waiting");
        runs.SelectedStep = runs.Steps.Single(step => step.Id == "pim");
        Picture during = Draw(shell, "runs-running");

        // To the end: the record step fails, as an expired sign-in would, and is chosen.
        PassUntil(clock, runs, "Succeeded Succeeded Succeeded Succeeded Succeeded Succeeded Failed");
        UiThreadHost.Until(() => runs.History.Count == 1);
        ShellView wide = new() { DataContext = shell };
        Picture failed = Picture.Of(wide, Width, Height, "runs-failed");
        AssertRunPageFits(wide, narrow: false, "At 1280 by 800");

        // In the window the UI tests use, the page is narrow for its text: the runs go under the step's panel.
        ShellView small = new() { DataContext = shell };
        AssertDrawnAt(Picture.Of(small, 1040, 736, "runs-failed-1040"), 1040);
        AssertRunPageFits(small, narrow: true, "At 1040 by 736");
        Find<ScrollViewer>(small, scroller => scroller.Name == "Page").ScrollToEnd();
        AssertDrawnAt(Picture.Of(small, 1040, 736, "runs-failed-1040-end"), 1040);
        Assert.AreEqual("jira", runs.SelectedStep.Id);
        Assert.AreEqual(PageMark.Problem, runs.Mark);
        Assert.IsTrue(runs.RunAgainCommand.CanExecute(null));

        // Again from that step: only it runs, and it reads what the hunts gave.
        runs.RunAgainCommand.Execute(null);
        PassUntil(clock, runs, "Succeeded Succeeded Succeeded Succeeded Succeeded Succeeded Succeeded");
        UiThreadHost.Until(() => runs.History.Count == 2);
        Picture recorded = Draw(shell, "runs-recorded");
        Assert.AreEqual("True:True False:False", string.Join(' ', runs.History.Select(row => $"{row.AllDone}:{row.IsAgain}")));
        Assert.IsTrue(runs.History[1].HasFailure);
        // The admins check expects no rows and finds a new local administrator: the run is done,
        // with one thing to look at.
        Assert.AreEqual((PageMark.Attention, true), (runs.Mark, runs.History[0].HasLook));

        runs.SelectedStep = runs.Steps.Single(step => step.Id == "admins");
        Assert.IsTrue(runs.SelectedStep.NeedsAttention);
        _ = Draw(shell, "runs-look");

        runs.SelectedStep = runs.Steps.Single(step => step.Id == "updates");
        Picture done = Draw(shell, "runs-done");

        // Every request the run sent, the refused reads among them, and the record it added chosen.
        DiagnosticsPageViewModel diagnostics = app.Diagnostics ?? throw new AssertFailedException("The demo has a diagnostics page.");
        shell.CurrentPage = diagnostics;
        diagnostics.Selected = diagnostics.Requests.First(row => row.Method == "POST" && row.Address.EndsWith("/comment", StringComparison.Ordinal));
        Picture seen = Draw(shell, "diagnostics");

        AssertDrawn(during);
        AssertDrawn(failed);
        AssertDrawn(recorded);
        AssertDrawn(done);
        AssertDrawn(seen);
        Assert.AreEqual(2, diagnostics.Requests.Count(row => row.StatusText == "401"));
        Assert.AreEqual("windows-11-daily-checks jira send changes send change", string.Join(' ', diagnostics.Selected.Recorded.ReachedBy.Select(above => above.Name)));
    });

    [TestMethod]
    public void The_runbook_page_stops_part_way_and_keeps_what_finished() => UiThreadHost.Run(() =>
    {
        FakeTimeProvider clock = Clock();
        using ComposedApp app = Compose(clock, TimeSpan.FromSeconds(1));
        ShellViewModel shell = app.Shell;
        RunbookPageViewModel runs = shell.Pages.OfType<RunbookPageViewModel>().First();
        shell.CurrentPage = runs;

        // Stopped with the queue and the three hunts out: they stop, the record step never starts.
        runs.RunCommand.Execute(null);
        PassUntil(clock, runs, "Succeeded Succeeded Running Running Running Running Waiting");
        runs.StopCommand.Execute(null);
        UiThreadHost.Until(() => !runs.IsRunning && runs.History.Count == 1);
        Picture stopped = Draw(shell, "runs-stopped");

        Assert.AreEqual("Succeeded Succeeded Stopped Stopped Stopped Stopped Waiting", States(runs));
        Assert.IsTrue(runs.RunAgainCommand.CanExecute(null));
        Assert.IsTrue(runs.History[0].IsStopped);
        Assert.AreEqual("incidents", runs.SelectedStep.Id);
        AssertDrawn(stopped);
    });

    [TestMethod]
    public void The_jira_page_draws_who_the_token_reads_as_and_an_issue_looked_up() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        JiraPageViewModel jira = app.Jira ?? throw new AssertFailedException("The demo has a Jira page.");
        UiThreadHost.Until(() => jira.State == AtlassianState.SignedIn);
        app.Shell.CurrentPage = jira;
        jira.IssueKey = "SOC-1042";
        jira.LookUpCommand.Execute(null);
        UiThreadHost.Until(() => jira.HasIssue);

        Picture picture = Draw(app.Shell, "jira");

        AssertDrawn(picture);
    });

    [TestMethod]
    public void The_jira_page_draws_its_projects_a_search_and_the_issue_chosen_from_it() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        JiraPageViewModel jira = app.Jira ?? throw new AssertFailedException("The demo has a Jira page.");
        UiThreadHost.Until(() => jira.State == AtlassianState.SignedIn);
        app.Shell.CurrentPage = jira;
        jira.ReadProjectsCommand.Execute(null);
        UiThreadHost.Until(() => jira.HasProjects);
        jira.SearchCommand.Execute(null);
        UiThreadHost.Until(() => jira.HasResults && !jira.IsSearching);
        jira.ChooseIssueCommand.Execute(jira.Results[0]);

        // Tall enough for the search card under the issue: the page scrolls in the window.
        Picture picture = Picture.Of(new ShellView { DataContext = app.Shell }, Width, 1500, "jira-search");

        Assert.IsTrue(File.Exists(picture.Path));
        Assert.AreEqual(RailColour, picture.ColourAt(4, 400));
        Assert.IsGreaterThan(200, picture.Colours);
        Assert.AreEqual(("SOC-1051", 7), (jira.Issue?.Key, jira.Results.Count));
    });

    [TestMethod]
    public void The_jira_change_panel_draws_over_the_page_with_what_each_issue_ticked_will_get() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        JiraPageViewModel jira = app.Jira ?? throw new AssertFailedException("The demo has a Jira page.");
        UiThreadHost.Until(() => jira.State == AtlassianState.SignedIn);
        app.Shell.CurrentPage = jira;
        jira.SearchCommand.Execute(null);
        UiThreadHost.Until(() => jira.HasResults && !jira.IsSearching);
        foreach (JiraIssueRowViewModel row in jira.Results.Where(row => row.Key is "SOC-1050" or "SOC-1047" or "OPS-210"))
        {
            row.IsTicked = true;
        }

        Picture ticked = Draw(app.Shell, "jira-ticked");
        jira.ChangeTickedCommand.Execute(null);
        JiraChangeViewModel change = jira.Change!;
        change.ChooseCommand.Execute(change.Assignees[1]);
        change.StatusText = "Done";
        change.AddLabels = "reviewed";
        change.ReviewCommand.Execute(null);
        UiThreadHost.Until(() => change.IsPlanned);

        Picture planned = Draw(app.Shell, "jira-change");

        AssertDrawn(ticked);

        // The page scrolls as a whole, so its scroll bar is at the window's edge: the dim is
        // checked beside it, and the card in the middle stands out from it.
        Assert.AreEqual(RailColour, planned.ColourAt(4, 400));
        Assert.AreEqual(DimmedPageColour, planned.ColourAt(Width - 40, 60));
        Assert.AreNotEqual(DimmedPageColour, planned.ColourAt(216 + ((Width - 216) / 2), Height / 2));
        Assert.AreEqual((LineTone.Change, LineTone.Problem, LineTone.Change), (change.Lines[0].Tone, change.Lines[1].Tone, change.Lines[2].Tone));
    });

    [TestMethod]
    public void The_command_palette_draws_over_the_page_with_what_matches_first() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        app.Shell.Palette.OpenCommand.Execute(null);
        app.Shell.Palette.Query = "run";

        Picture picture = Draw(app.Shell, "palette");

        // The window is dimmed behind the palette, and the palette's card is drawn at the top.
        Assert.IsTrue(File.Exists(picture.Path));
        Assert.AreNotEqual(RailColour, picture.ColourAt(4, 400));
        Assert.AreEqual(RailColour, picture.ColourAt(Width / 2, 64));
        Assert.IsGreaterThan(200, picture.Colours);
        Assert.AreEqual("Run device checks|Run hunting query|Run Windows 11 daily checks|Run Friday handover|Run Device investigation|Run Setup check|Go to My runbooks|Open hunt: Devices missing security updates|Open hunt: Real-time protection off|Open hunt: New local administrators|New runbook", string.Join('|', app.Shell.Palette.Matches.Select(item => item.Name)));
    });

    [TestMethod]
    public void The_profile_picker_drops_down_under_the_profile_button_and_a_switch_brings_that_profiles_frame() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        ShellViewModel first = app.Shell;
        first.OpenProfilesCommand.Execute(null);

        Picture picture = Draw(first, "profiles");

        // The window is dimmed behind the picker, and the picker's card is drawn at the right.
        Assert.AreNotEqual(RailColour, picture.ColourAt(4, 400));
        Assert.AreEqual(RailColour, picture.ColourAt(Width - 40, 64));
        Assert.IsGreaterThan(200, picture.Colours);
        Assert.AreEqual("contoso-demo contoso-demo-cli", string.Join(' ', first.Profiles!.Matches.Select(choice => choice.Name)));

        first.Profiles.MoveDownCommand.Execute(null);
        first.Profiles.ChooseCommand.Execute(null);
        Picture switched = Draw(app.Shell, "profiles-switched");

        Assert.AreEqual("contoso-demo-cli", app.Shell.SignIn?.ProfileName);
        Assert.IsFalse(first.Profiles.IsOpen);
        AssertDrawn(switched);
    });

    [TestMethod]
    public void The_settings_page_draws_the_zoom_the_keys_and_what_the_app_is_and_a_zoom_redraws_the_window_larger() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        app.Shell.CurrentPage = app.Settings;

        Picture picture = Draw(app.Shell, "settings");
        AssertDrawn(picture);

        app.Shell.Zoom.ZoomInCommand.Execute(null);
        app.Shell.Zoom.ZoomInCommand.Execute(null);
        Picture zoomed = Draw(app.Shell, "settings-zoomed");

        // Larger, the rail is drawn wider (seen beside its heading), and the page no longer fits, so it scrolls.
        Assert.AreEqual("120%", app.Shell.Zoom.LevelText);
        Assert.AreEqual((PageColour, RailColour), (picture.ColourAt(240, 75), zoomed.ColourAt(240, 75)));
        Assert.IsGreaterThan(200, zoomed.Colours);
    });

    // Off until the person turns it on, saying whose it is and what it sends, with the licence shipped beside the app.
    [TestMethod]
    public void The_settings_page_draws_microsofts_kql_parser_off_with_its_licence_open() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        app.Shell.CurrentPage = app.Settings;
        app.Settings.Kql.ShowsLicence = true;
        ShellView view = new() { DataContext = app.Shell };
        view.Measure(new Size(Width, Height));
        view.Arrange(new Rect(0, 0, Width, Height));
        view.UpdateLayout();
        CheckBox parser = Find<CheckBox>(view, box => AutomationProperties.GetAutomationId(box) == "KqlParser");
        // The switch at the top of what is shown, with its words and the licence below it.
        parser.BringIntoView(new Rect(0, 0, parser.ActualWidth, Height - 140));

        Picture picture = Picture.Of(view, Width, Height, "settings-kql");

        TextBox licence = Find<TextBox>(view, box => AutomationProperties.GetAutomationId(box) == "KqlParserLicence");
        Assert.IsFalse(parser.IsChecked ?? true);
        StringAssert.Contains(licence.Text, "Apache License", StringComparison.Ordinal);
        StringAssert.Contains(licence.Text, "Version 2.0, January 2004", StringComparison.Ordinal);
        Assert.AreEqual(Visibility.Visible, licence.Visibility);
        Assert.IsTrue(File.Exists(picture.Path));
    });

    // Set on the Settings page: a line for each schedule, in the order of their times, and the form
    // that adds one, at the usual width, the narrowest, in the light theme and at a text size of
    // 150%. The next morning, a runbook that changes things is offered in a note that stays, and not run.
    [TestMethod]
    public void Scheduled_runbooks_are_set_in_settings_and_one_that_changes_things_is_offered_in_a_note() => UiThreadHost.Run(() =>
    {
        FakeTimeProvider clock = Clock();
        using ComposedApp app = Compose(clock, TimeSpan.FromSeconds(1));
        app.Shell.CurrentPage = app.Settings;
        SchedulesViewModel schedules = app.Settings.Schedules!;
        AddSchedule(schedules, "Friday handover", "16:00", ScheduleDays.Friday);
        AddSchedule(schedules, "Windows 11 daily checks", "07:30", ScheduleDays.Weekdays);
        schedules.AddCommand.Execute(null);
        ScheduleEditorViewModel form = schedules.Adding!;
        form.ChooseRunbookCommand.Execute(form.Runbooks.Single(chip => chip.Text == "Device investigation"));
        form.AtText = "12:00";

        (Picture picture, ShellView view) = SchedulesInSight(app.Shell, Width, Height, "settings-schedules");

        Assert.AreEqual("Windows 11 daily checks, 07:30, Mon to Fri|Friday handover, 16:00, Fri", string.Join('|', schedules.Rows));
        Assert.AreEqual("It makes changes (PIM activation, Jira comment or issue), so a notification prompts you to run it. Next run: tomorrow at 07:30.", schedules.Rows[0].Said);
        Assert.AreEqual("It includes manual checks, so a notification prompts you to run it. Next run: Friday at 16:00.", schedules.Rows[1].Said);
        Assert.AreEqual("Device investigation requires inputs, so a notification prompts you to run it. Next run: today at 12:00.", form.Explained);
        // What the UI tests reach for, each drawn.
        string[] reached = ["ScheduleEdit", "ScheduleRemove", "ShiftRunbooks", "ShiftRunbook", "ShiftAt", "ScheduleDay", "ShiftExplained", "ScheduleSave", "ScheduleCancel", "SchedulesZone"];
        foreach (string id in reached)
        {
            Assert.IsTrue(Descendants(view).Any(element => AutomationProperties.GetAutomationId(element) == id && IsShown(element)), id);
        }

        AssertDrawn(picture);
        AssertDrawnAt(SchedulesInSight(app.Shell, 960, Height, "settings-schedules-960").Picture, 960);
        AssertLight(Light(app, () => SchedulesInSight(app.Shell, Width, Height, "light-settings-schedules").Picture));
        TextViewModel text = app.Settings.Appearance.Text;
        try
        {
            using Appearance larger = new(Application.Current.Resources, new DarkWindows());
            larger.Follow(app.Settings.Appearance);
            text.TextFont = text.TextFonts.FirstOrDefault(font => font.Family == "Verdana") ?? text.TextFonts[0];
            for (int step = 0; step < 5; step++)
            {
                text.LargerCommand.Execute(null);
            }

            Assert.AreEqual(150, text.Size);
            AssertDrawn(SchedulesInSight(app.Shell, Width, TallHeight, "text-150-settings-schedules").Picture);
        }
        finally
        {
            // Every other picture is of the app's own dark, at 100%, the note's Settings page included.
            text.AsWindowsCommand.Execute(null);
            text.TextFont = text.TextFonts[0];
            Appearance.Paint(Application.Current.Resources, Palettes.For(Theme.Dark, CodeColours.App));
            Appearance.PaintText(Application.Current.Resources, textFont: null, codeFont: null, size: 100);
        }

        form.CancelCommand.Execute(null);
        UiThreadHost.Advance(clock, TimeSpan.FromHours(22.5));
        UiThreadHost.Until(() => app.Shell.Toasts.Items.Any(note => note.Text.StartsWith("Scheduled runbook", StringComparison.Ordinal)));
        Picture offered = Draw(app.Shell, "schedule-note");

        RunbookPageViewModel daily = app.Shell.Pages.OfType<RunbookPageViewModel>().Single(page => page.Id == RunbookPageViewModel.IdFor(DemoRunbooks.DailyChecksId));
        Assert.AreEqual((false, false), (daily.IsRunning, daily.HasRun));
        ToastViewModel offer = app.Shell.Toasts.Items.Single(item => item.Text.StartsWith("Scheduled runbook", StringComparison.Ordinal));
        Assert.AreEqual("Scheduled runbook: Windows 11 daily checks is ready. It makes changes (PIM activation, Jira comment or issue), so select Run on its page to start it.", offer.Text);
        Assert.AreEqual((true, true), (offer.Stays, offer.CanOpen));
        AssertDrawn(offered);
        offer.OpenCommand.Execute(null);
        Assert.AreSame(daily, app.Shell.CurrentPage);

        // The views drawn above follow the page to the runbook: they bind to it now, while the app is
        // here. Left for later, the bindings were made as the test process ended, and WPF threw.
        UiThreadHost.Settle();
    });

    // The APIs the settings file names, on the Settings page: the made-up CMDB with its password set,
    // a service desk whose token isn't, with the form that sets it open, and one with no sign-in.
    // Drawn in a frame of its own over APIs the test makes, so the demo's own stay as they are: dark,
    // light and in the narrowest window.
    [TestMethod]
    public void The_settings_page_lists_the_apis_and_whether_each_password_or_token_is_set() => UiThreadHost.Run(() =>
    {
        FakeTimeProvider clock = Clock();
        using ComposedApp app = Compose(clock);
        using DemoNetwork network = new(clock, strict: true);
        HttpApi cmdb = DemoTenant.ApiList[0];
        HttpApi desk = new("servicedesk", "Service desk", new Uri("https://servicedesk.contoso.example/rest/"), ApiAuth.Bearer, null);
        HttpApi status = new("status", "Status page", new Uri("https://status.contoso.example/"), ApiAuth.None, null);
        HttpApis apis = new([cmdb, desk, status], network, new MemorySecretStore(), clock, "ldo-dotnet/screens");
        apis.Keep(cmdb, DemoCmdb.Password);
        ApisViewModel listed = new(apis);
        listed.Refresh();
        SettingsPageViewModel settings = new(app.Settings.Zoom, "0.1.0", null, _ => true, app.Settings.Appearance, app.Settings.Kql) { Apis = listed };
        ShellViewModel shell = new([settings], null, isDemo: false, "0.1.0");
        listed.Rows[1].SetCommand.Execute(null);

        (Picture picture, ShellView view) = ApisInSight(shell, Width, Height, "settings-apis");

        Assert.AreEqual("CMDB|Service desk|Status page", string.Join('|', listed.Rows.Select(row => row.Name)));
        Assert.AreEqual("Basic, as svc-ldo|Bearer token|No sign-in", string.Join('|', listed.Rows.Select(row => row.AuthText)));
        Assert.AreEqual("Password set|No token set|", string.Join('|', listed.Rows.Select(row => row.StateText)));
        Assert.AreEqual("Set password: CMDB|Remove password: CMDB", string.Join('|', Descendants(view).OfType<Button>().Where(button => AutomationProperties.GetAutomationId(button) is "ApiSet" or "ApiRemove" && IsShown(button)).Select(AutomationProperties.GetName)));
        PasswordBox secret = Find<PasswordBox>(view, box => AutomationProperties.GetAutomationId(box) == "ApiSecret" && IsShown(box));
        Assert.AreEqual(("Token", string.Empty), (AutomationProperties.GetName(secret), secret.Password));
        string[] reached = ["ApiSave", "ApiCancel"];
        foreach (string id in reached)
        {
            Assert.IsTrue(Descendants(view).Any(element => AutomationProperties.GetAutomationId(element) == id && IsShown(element)), id);
        }

        string said = string.Join('\n', Descendants(view).OfType<TextBlock>().Select(text => text.Text));
        Assert.DoesNotContain(DemoCmdb.Password, said, StringComparison.Ordinal);
        AssertDrawn(picture);
        AssertDrawnAt(ApisInSight(shell, 960, Height, "settings-apis-960").Picture, 960);
        AssertLight(Light(app, () => ApisInSight(shell, Width, Height, "light-settings-apis").Picture));
    });

    [TestMethod]
    public void Notes_stack_in_the_corner_newest_lowest_with_a_failure_marked() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        ShellViewModel shell = app.Shell;
        shell.Toasts.Show(new ToastEventArgs("Global Reader: Done"));
        shell.Toasts.Show(new ToastEventArgs("Windows 11 daily checks: 6 of 7 steps done.", isFailure: true));

        Picture picture = Draw(shell, "toasts");

        // The notes sit over the page at the bottom right, above the status bar, lighter than what is under them.
        Assert.AreEqual("#21262d", picture.ColourAt(Width - 100, Height - 60));
        Assert.AreEqual("#21262d", picture.ColourAt(Width - 100, Height - 122));
        Assert.AreNotEqual("#21262d", picture.ColourAt(Width - 100, Height - 180));
        AssertDrawn(picture);
    });

    [TestMethod]
    public void The_page_for_runbooks_that_cannot_be_used_draws_what_was_wrong_and_what_a_runbook_looks_like() => UiThreadHost.Run(() =>
    {
        ConfigException broken = Assert.ThrowsExactly<ConfigException>(() => RunbookSettings.AllFrom(SettingsFile.Parse(
            """{"runbooks":{"windows-11-daily-checks":{"name":"Windows 11 daily checks","steps":[{"id":"sign-in","kind":"sign-in"},{"id":"mail","kind":"email","after":["sign-in"]}]}}}""",
            "settings.json")));
        Problem problem = Problem.From(broken);
        ShellViewModel shell = new([new RunbookHelpPageViewModel(@"C:\Users\you\AppData\Roaming\ldo-dotnet\settings.json", problem)], null, isDemo: false, "0.1.0");

        AssertDrawn(Draw(shell, "runs-help"));
    });

    [TestMethod]
    public void The_jira_page_draws_how_to_add_a_profile_when_there_is_none() => UiThreadHost.Run(() =>
    {
        ShellViewModel shell = new([new JiraPageViewModel(null, null, TimeProvider.System)], null, isDemo: false, "0.1.0");

        AssertDrawn(Draw(shell, "jira-none"));
    });

    [TestMethod]
    public void The_welcome_page_says_where_the_settings_go_and_what_was_wrong_with_them() => UiThreadHost.Run(() =>
    {
        // A made-up path, so the pictures are the same on every machine and name no one.
        const string file = @"C:\Users\you\AppData\Roaming\ldo-dotnet\settings.json";
        ConfigException wrong = Assert.ThrowsExactly<ConfigException>(() => AppSettings.From(SettingsFile.Parse("""{"microsoft":{"profiles":{"contoso":{"tenant_id":"contoso.example"}}}}""", file)));

        // Made-up folders too: nothing is zoomed, so nothing is written to them.
        AppFolders folders = new(@"C:\Users\you\AppData\Roaming\ldo-dotnet", @"C:\Users\you\AppData\Local\ldo-dotnet");
        using ComposedApp empty = new(new WelcomePageViewModel(file, null, () => { }), folders);
        using ComposedApp broken = new(new WelcomePageViewModel(file, Problem.From(wrong), () => { }), folders);

        // The form, filled in: its write button is never pressed here, so nothing is written.
        StarterFormViewModel starter = new(file, () => null)
        {
            TenantId = "aaaaaaaa-0000-0000-0000-000000000001",
            Description = "Contoso production",
            JiraSite = "contoso",
            JiraEmail = "a.fraser@contoso.example",
        };
        using ComposedApp form = new(new WelcomePageViewModel(file, null, () => { }, starter), folders);

        AssertDrawn(Draw(empty.Shell, "welcome"));
        AssertDrawn(Draw(broken.Shell, "welcome-problem"));
        AssertDrawn(Draw(form.Shell, "welcome-form"));
    });

    private static FakeTimeProvider Clock() => new(new DateTimeOffset(2026, 1, 12, 9, 0, 0, TimeSpan.Zero));

    // A runbook that raises an issue in SOC when the alerts check found some, every field of the step set.
    private static JiraIssueStepViewModel Raise(BuilderPageViewModel builder)
    {
        builder.DraftName = "Alerts to Jira";
        builder.AddCommand.Execute(StepBlock.Of("sign-in"));
        builder.AddCommand.Execute(StepBlock.Of("alerts"));
        builder.AddCommand.Execute(StepBlock.Of("jira-issue"));
        JiraIssueStepViewModel raise = (JiraIssueStepViewModel)builder.Selected!;
        raise.Project = "soc";
        raise.IssueSummary = "High severity alerts";
        raise.IssueDescription = "Review the alerts below and assign an owner.\nRaised by {runbook}.";
        raise.Labels = "alerts weekly";
        raise.OnlyIfSteps.ChooseCommand.Execute(raise.OnlyIfSteps.Choices.Single(choice => choice.Value == "alerts"));
        raise.OnlyIfTests.ChooseCommand.Execute(raise.OnlyIfTests.Choices.Single(choice => choice.Value == "some"));
        UiThreadHost.Until(() => raise.PriorityField.List is { IsRead: true } && raise.AssigneeField.List is { IsRead: true });
        raise.PriorityField.Chosen = raise.PriorityField.Choices.Single(choice => choice.Text == "High");
        raise.AssigneeField.Chosen = raise.AssigneeField.Choices.Single(choice => choice.Text == "Sam Patel");
        return raise;
    }

    // A runbook that asks for a device and comments on SOC-1042 after its alerts check, with text of its own and no results.
    private static JiraRecordStepViewModel Comment(BuilderPageViewModel builder)
    {
        builder.DraftName = "Device handover";
        builder.InputName = "device";
        builder.AddInputCommand.Execute(null);
        builder.AddCommand.Execute(StepBlock.Of("sign-in"));
        builder.AddCommand.Execute(StepBlock.Of("alerts"));
        builder.AddCommand.Execute(StepBlock.Of("jira"));
        JiraRecordStepViewModel record = (JiraRecordStepViewModel)builder.Selected!;
        record.Issue = "SOC-1042";
        record.Comment = "Checked {device} on {date}.\nHandover to the next shift.";
        record.Results.ChooseCommand.Execute(record.Results.Choices.Single(choice => choice.Value == "omit"));
        return record;
    }

    private static void Choose(TriageViewModel triage, IEnumerable<TriageChoice> row, string text) =>
        triage.ChooseCommand.Execute(row.Single(choice => choice.Text == text));

    private static ComposedApp Compose() => Compose(Clock());

    // The app looks at its sign-in as it opens: every picture shows the header once it has.
    private static ComposedApp Compose(FakeTimeProvider clock, TimeSpan latency = default)
    {
        // Without a commit, so the pictures are the same from one commit to the next.
        ComposedApp app = Composition.Demo(clock, latency, ComposedApp.Stamp with { Commit = null });
        app.Start();
        UiThreadHost.Until(() => app.Shell.SignIn?.State == SignInState.SignedIn);
        return app;
    }

    // The real engine reads the made-up tenant on the thread pool: the page is drawn once it has.
    private static PimPageViewModel Loaded(ComposedApp app)
    {
        PimPageViewModel pim = app.Pim ?? throw new AssertFailedException("The demo has a PIM page.");
        app.Shell.CurrentPage = pim;
        UiThreadHost.Until(() => !pim.IsLoading && pim.Rows.Count > 0);
        return pim;
    }

    private static PimRequestViewModel Reviewed(PimPageViewModel pim, string role, string reason, string duration)
    {
        pim.ActCommand.Execute(pim.Rows.First(row => row.Role == role));
        PimRequestViewModel request = pim.Request!;
        request.Reason = reason;
        request.Duration = duration;
        request.ReviewCommand.Execute(null);
        UiThreadHost.Until(() => request.Stage == RequestStage.Planned);
        return request;
    }

    // Time goes by in small steps until the steps stand as wanted. The engine works on the thread
    // pool, so after each step of the clock the page is given a moment to catch up; the clock
    // stops as soon as the states match, and nothing waiting on it moves until it goes on.
    private static void PassUntil(FakeTimeProvider clock, RunbookPageViewModel runs, string states)
    {
        for (int tick = 0; tick < 600; tick++)
        {
            for (int look = 0; look < 10; look++)
            {
                UiThreadHost.Settle();
                if (States(runs) == states)
                {
                    return;
                }

                Thread.Sleep(2);
            }

            UiThreadHost.Advance(clock, TimeSpan.FromSeconds(0.1));
        }

        Assert.AreEqual(states, States(runs));
    }

    // On every page, the chip that is chosen stays chosen when it is pressed again. A plain
    // ToggleButton unchecked itself, so the chip looked unchosen while its filter still applied.
    [TestMethod]
    public void On_every_page_pressing_the_chip_already_chosen_leaves_it_chosen() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        int pressed = 0;
        List<string> lost = [];
        foreach (PageViewModel page in app.Shell.Pages)
        {
            app.Shell.CurrentPage = page;
            // Laid out and not drawn: this looks at the chips, and a picture of each page is drawn elsewhere.
            ShellView view = new() { DataContext = app.Shell };
            view.Measure(new Size(Width, Height));
            view.Arrange(new Rect(0, 0, Width, Height));
            view.UpdateLayout();
            UiThreadHost.Settle();
            // A chip that turns something on and off by its command is meant to go off: left out.
            foreach (Chip chip in Descendants(view).OfType<Chip>().Where(chip => chip.IsChecked == true && chip.IsEnabled && chip.Visibility == Visibility.Visible && !TurnsOff(chip)).ToList())
            {
                Press(chip);
                UiThreadHost.Settle();
                pressed++;
                if (chip.IsChecked != true)
                {
                    lost.Add($"{page.Name}: {AutomationProperties.GetName(chip)}");
                }
            }
        }

        Assert.IsEmpty(lost, string.Join(Environment.NewLine, lost));
        Assert.IsGreaterThan(15, pressed, "The demo's pages have a chosen chip on most of them.");
    });

    // The chips that are switches and not one of a row: a press turns them off again.
    private static bool TurnsOff(Chip chip) =>
        chip.GetBindingExpression(ToggleButton.IsCheckedProperty)?.ResolvedSourcePropertyName is "IsOn" or "FailuresOnly";

    // The names UI Automation reads, of the elements with an automation id, in the order drawn.
    private static List<string> Named(DependencyObject under, string automationId)
    {
        List<string> names = [];
        for (int index = 0; index < VisualTreeHelper.GetChildrenCount(under); index++)
        {
            DependencyObject child = VisualTreeHelper.GetChild(under, index);
            if (AutomationProperties.GetAutomationId(child) == automationId)
            {
                names.Add(AutomationProperties.GetName(child));
            }

            names.AddRange(Named(child, automationId));
        }

        return names;
    }

    // A button pressed as the mouse or the space bar presses it: its own toggling, then its click.
    private static void Press(ButtonBase button) =>
        typeof(ButtonBase).GetMethod("OnClick", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(button, null);

    private static T Find<T>(DependencyObject under, Func<T, bool>? matches = null)
        where T : DependencyObject =>
        Descendants(under).OfType<T>().FirstOrDefault(found => matches?.Invoke(found) ?? true)
        ?? throw new AssertFailedException($"There is no {typeof(T).Name} drawn.");

    // The nearest element of a type that holds this one, as UI Automation finds the scroller around an element.
    private static T Ancestor<T>(DependencyObject under)
        where T : DependencyObject
    {
        for (DependencyObject? up = VisualTreeHelper.GetParent(under); up is not null; up = VisualTreeHelper.GetParent(up))
        {
            if (up is T found)
            {
                return found;
            }
        }

        throw new AssertFailedException($"There is no {typeof(T).Name} around it.");
    }

    private static IEnumerable<DependencyObject> Descendants(DependencyObject under)
    {
        for (int index = 0; index < VisualTreeHelper.GetChildrenCount(under); index++)
        {
            DependencyObject child = VisualTreeHelper.GetChild(under, index);
            yield return child;
            foreach (DependencyObject below in Descendants(child))
            {
                yield return below;
            }
        }
    }

    private static string States(RunbookPageViewModel runs) => string.Join(' ', runs.Steps.Select(step => step.State));

    [TestMethod]
    public void The_light_theme_draws_the_pages_light_and_the_code_in_the_colours_chosen() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        ShellViewModel shell = app.Shell;
        using Appearance appearance = new(Application.Current.Resources, new LightWindows());
        try
        {
            // As Windows, and this Windows is light.
            appearance.Follow(app.Settings.Appearance);
            Assert.AreEqual(Theme.Light, app.Settings.Appearance.Drawn);

            shell.CurrentPage = app.Settings;
            AssertLight(Draw(shell, "light-settings"));

            HuntPageViewModel hunt = shell.Pages.OfType<HuntPageViewModel>().Single();
            shell.CurrentPage = hunt;
            hunt.RunCommand.Execute(null);
            UiThreadHost.Until(() => hunt.Result is not null && !hunt.IsRunning);
            AssertLight(Draw(shell, "light-hunt"));

            AlertsPageViewModel alerts = shell.Pages.OfType<AlertsPageViewModel>().Single();
            shell.CurrentPage = alerts;
            alerts.ReadCommand.Execute(null);
            UiThreadHost.Until(() => alerts.HasRows && !alerts.IsLoading);
            alerts.ChooseCommand.Execute(alerts.Rows[1]);
            AssertLight(Draw(shell, "light-alerts"));

            shell.CurrentPage = Loaded(app);
            AssertLight(Draw(shell, "light-pim"));

            shell.CurrentPage = shell.Pages.OfType<RunbookPageViewModel>().First();
            AssertLight(Draw(shell, "light-runs"));

            BuilderPageViewModel builder = shell.Pages.OfType<BuilderPageViewModel>().Single();
            shell.CurrentPage = builder;
            builder.DraftName = "Morning";
            builder.AddCommand.Execute(StepBlock.Of("sign-in"));
            builder.AddCommand.Execute(StepBlock.Of("incidents"));
            builder.AddCommand.Execute(StepBlock.Of("alerts"));
            AssertLight(Draw(shell, "light-builder"));

            app.Settings.Appearance.Code = CodeColours.ColourSafe;
            shell.CurrentPage = hunt;
            AssertLight(Draw(shell, "light-hunt-colour-safe"));

            app.Settings.Appearance.Theme = ThemeChoice.Dark;
            AssertDrawn(Draw(shell, "dark-hunt-colour-safe"));
        }
        finally
        {
            // Every other picture is of the app's own dark.
            Appearance.Paint(Application.Current.Resources, Palettes.For(Theme.Dark, CodeColours.App));
        }
    });

    [TestMethod]
    public void Larger_text_in_another_font_reflows_the_pages_rather_than_cutting_words_off() => UiThreadHost.Run(() =>
    {
        using ComposedApp app = Compose();
        ShellViewModel shell = app.Shell;
        TextViewModel text = app.Settings.Appearance.Text;
        using Appearance appearance = new(Application.Current.Resources, new DarkWindows());
        try
        {
            appearance.Follow(app.Settings.Appearance);
            text.TextFont = text.TextFonts.FirstOrDefault(font => font.Family == "Verdana") ?? text.TextFonts[0];
            for (int step = 0; step < 5; step++)
            {
                text.LargerCommand.Execute(null);
            }

            Assert.AreEqual(150, text.Size);
            Assert.AreEqual(19.5, (double)Application.Current.Resources["Size.13"]);

            shell.CurrentPage = app.Settings;
            AssertDrawn(Draw(shell, "text-150-settings"));

            HuntPageViewModel hunt = shell.Pages.OfType<HuntPageViewModel>().Single();
            shell.CurrentPage = hunt;
            hunt.RunCommand.Execute(null);
            UiThreadHost.Until(() => hunt.Result is not null && !hunt.IsRunning);
            AssertDrawn(Draw(shell, "text-150-hunt"));

            shell.CurrentPage = Loaded(app);
            AssertDrawn(Draw(shell, "text-150-pim"));

            shell.CurrentPage = shell.Pages.OfType<RunbookPageViewModel>().First();
            AssertDrawn(Draw(shell, "text-150-runs"));
        }
        finally
        {
            Appearance.PaintText(Application.Current.Resources, textFont: null, codeFont: null, size: 100);
        }
    });

    // Each workspace page at a larger text size on the usual window, and at 100% on the window CI's
    // runners give the UI tests, with its data read and a row chosen: it reflows, and scrolls where
    // the window is too short for it, rather than cut words off, draw them over each other or
    // squeeze a table out. A page that scrolls is drawn again at its foot. Then each form over a
    // page, as it is filled in: its boxes go under one another rather than shrink.
    [TestMethod]
    [DataRow(125, Width, Height)]
    [DataRow(200, Width, Height)]
    [DataRow(100, 1040, 736)]
    public void At_larger_text_or_in_a_smaller_window_each_workspace_page_keeps_its_words_whole_and_its_tables_room(int size, int width, int height) => UiThreadHost.Run(() =>
    {
        FakeTimeProvider clock = Clock();
        using ComposedApp app = Compose(clock);
        List<(PageViewModel Page, string Name, string Key, double Least)> pages = Workspace(app, clock);
        List<string> problems = [];
        string drawn = width == Width ? $"text-{size}" : $"window-{width}";
        try
        {
            Appearance.PaintText(Application.Current.Resources, textFont: null, codeFont: null, size: size);
            foreach ((PageViewModel page, string name, string key, double least) in pages)
            {
                app.Shell.CurrentPage = page;
                ShellView view = new() { DataContext = app.Shell };
                Picture picture = Picture.Of(view, width, height, $"{drawn}-{name}");
                Assert.IsTrue(File.Exists(picture.Path));
                Assert.AreEqual(RailColour, picture.ColourAt(4, 400), name);
                Assert.IsGreaterThan(200, picture.Colours, name);
                problems.AddRange(WorkspacePageProblems(view, key, least, size / 100.0).Select(problem => $"{name}: {problem}"));
                if (Descendants(view).OfType<ScrollViewer>().FirstOrDefault(scroller => scroller.Name == "Page" && scroller.ScrollableHeight > 0) is { } scrolls)
                {
                    scrolls.ScrollToEnd();
                    Assert.IsTrue(File.Exists(Picture.Of(view, width, height, $"{drawn}-{name}-end").Path));
                }
            }

            foreach ((PageViewModel page, string name, string layer) in Forms(app))
            {
                app.Shell.CurrentPage = page;
                ShellView view = new() { DataContext = app.Shell };
                Assert.IsTrue(File.Exists(Picture.Of(view, width, height, $"{drawn}-{name}").Path));
                problems.AddRange(WorkspacePageProblems(view, string.Empty, 0, size / 100.0, layer).Select(problem => $"{name}: {problem}"));
            }
        }
        finally
        {
            Appearance.PaintText(Application.Current.Resources, textFont: null, codeFont: null, size: 100);
        }

        Assert.IsEmpty(problems, $"At {size}% on {width} by {height}:{Environment.NewLine}{string.Join(Environment.NewLine, problems.Distinct())}");
    });

    // Every workspace page with its data read and a row chosen, as its own picture has it, the
    // binding behind the column that says what a row is, where it has one, and the least room that
    // column has at a text size of 100%: 200, or where the table already has less on a 1280 window,
    // as the devices' names, the names on the device checks, the analyzer's checks and the roles in
    // PIM do, a little under that.
    private static List<(PageViewModel Page, string Name, string Key, double Least)> Workspace(ComposedApp app, FakeTimeProvider clock)
    {
        ShellViewModel shell = app.Shell;
        IncidentsPageViewModel incidents = shell.Pages.OfType<IncidentsPageViewModel>().Single();
        UiThreadHost.Until(() => incidents.HasRows && !incidents.IsLoading);
        incidents.ChooseCommand.Execute(incidents.Rows[0]);

        CasesPageViewModel cases = shell.Pages.OfType<CasesPageViewModel>().Single();
        cases.ReadCommand.Execute(null);
        UiThreadHost.Until(() => cases.HasRows && !cases.IsLoading);
        cases.ChooseCommand.Execute(cases.Rows[0]);
        UiThreadHost.Until(() => cases.Tasks.Count > 0 && !cases.IsReadingCase);

        AlertsPageViewModel alerts = shell.Pages.OfType<AlertsPageViewModel>().Single();
        alerts.IncludeResolved = true;
        alerts.ReadCommand.Execute(null);
        UiThreadHost.Until(() => alerts.HasRows && !alerts.IsLoading);
        alerts.ChooseCommand.Execute(alerts.Rows[1]);

        IndicatorsPageViewModel indicators = shell.Pages.OfType<IndicatorsPageViewModel>().Single();
        indicators.ReadCommand.Execute(null);
        UiThreadHost.Until(() => indicators.HasRows && !indicators.IsLoading);
        indicators.ChooseCommand.Execute(indicators.Rows[2]);

        // The timeline first: it is opened from the devices page, which then looks up the rest.
        DevicesPageViewModel devices = shell.Pages.OfType<DevicesPageViewModel>().Single();
        TimelinePageViewModel timeline = shell.Pages.OfType<TimelinePageViewModel>().Single();
        devices.NamesText = "lt-con-0142";
        devices.LookUpCommand.Execute(null);
        UiThreadHost.Until(() => devices.HasRows && devices.Rows[0].IsFound);
        devices.Selected = devices.Rows[0];
        devices.OpenTimelineCommand.Execute(null);
        UiThreadHost.Until(() => timeline.HasRows && !timeline.IsLoading);
        timeline.ChooseCommand.Execute(timeline.Rows.First(row => row.Event.Id == "da4127-1"));
        devices.NamesText = "lt-con-0142.contoso.example\nweb01\nmac-con-0005.contoso.example\nkiosk-07\nlt-con-0200";
        devices.LookUpCommand.Execute(null);
        UiThreadHost.Until(() => devices.HasRows && devices.Rows.Count == 5 && !devices.IsLoading);
        devices.ChooseCommand.Execute(devices.Rows[0]);
        UiThreadHost.Until(() => devices.FindingsRead.IsCompleted);

        DeviceChecksPageViewModel checks = shell.Pages.OfType<DeviceChecksPageViewModel>().Single();
        checks.NamesText = "lt-con-0142.contoso.example\nlt-con-0087.contoso.example\nkiosk-07.contoso.example\nlt-con-0200\nmac-con-0005.contoso.example";
        checks.Active = true;
        checks.GroupsText = "Finance laptops";
        checks.Compliant = true;
        checks.AntivirusUpToDate = true;
        checks.CheckCommand.Execute(null);
        UiThreadHost.Until(() => checks.HasRows && !checks.IsChecking);

        AnalyzerPageViewModel analyzer = shell.Pages.OfType<AnalyzerPageViewModel>().Single();
        analyzer.ChooseCommand.Execute(analyzer.FindingRows[0]);

        PivotPageViewModel pivot = shell.Pages.OfType<PivotPageViewModel>().Single();
        pivot.IndicatorsText = "203.0.113.66\n198.51.100.23\n192.0.2.44\n192.0.2.250";
        pivot.FindCommand.Execute(null);
        UiThreadHost.Until(() => pivot.HasRows && !pivot.IsLoading);
        pivot.ChooseCommand.Execute(pivot.Rows[0]);

        UsersPageViewModel users = shell.Pages.OfType<UsersPageViewModel>().Single();
        users.Query = "avery.quinn@contoso.example";
        users.LookUpCommand.Execute(null);
        UiThreadHost.Until(() => users.SignInsText.Length > 0 && !users.IsLoading);

        ConditionalAccessPageViewModel policies = shell.Pages.OfType<ConditionalAccessPageViewModel>().Single();
        policies.ReadCommand.Execute(null);
        UiThreadHost.Until(() => policies.HasRows && !policies.IsLoading);
        UiThreadHost.Advance(clock, TimeSpan.FromSeconds(2));
        policies.ChooseCommand.Execute(policies.Rows[2]);
        UiThreadHost.Until(() => policies.NamesText.Length == 0 && policies.Rows[2].Facts.Any(fact => fact.Value == "Emergency access"));

        ExpiryPageViewModel expiry = shell.Pages.OfType<ExpiryPageViewModel>().Single();
        expiry.ReadCommand.Execute(null);
        UiThreadHost.Until(() => expiry.HasRows && !expiry.IsLoading);
        expiry.ChooseCommand.Execute(expiry.Rows[1]);

        HuntPageViewModel hunt = shell.Pages.OfType<HuntPageViewModel>().Single();
        hunt.RunCommand.Execute(null);
        UiThreadHost.Until(() => hunt.Result is not null && !hunt.IsRunning);

        DetectionsPageViewModel detections = shell.Pages.OfType<DetectionsPageViewModel>().Single();
        detections.ReadCommand.Execute(null);
        UiThreadHost.Until(() => detections.HasRows && !detections.IsLoading);
        detections.ChooseCommand.Execute(detections.Rows[4]);

        PimPageViewModel pim = Loaded(app);
        pim.ChooseCommand.Execute(pim.Rows.First(row => row.Role == "Security Administrator"));
        UiThreadHost.Until(() => pim.Details!.Settings.Count > 0);

        ApprovalsPageViewModel approvals = shell.Pages.OfType<ApprovalsPageViewModel>().Single();
        UiThreadHost.Until(() => approvals.HasRows && !approvals.IsLoading);
        approvals.ChooseCommand.Execute(approvals.Rows[1]);

        JiraPageViewModel jira = app.Jira ?? throw new AssertFailedException("The demo has a Jira page.");
        UiThreadHost.Until(() => jira.State == AtlassianState.SignedIn);
        jira.IssueKey = "SOC-1042";
        jira.LookUpCommand.Execute(null);
        UiThreadHost.Until(() => jira.HasIssue);
        jira.SearchCommand.Execute(null);
        UiThreadHost.Until(() => jira.HasResults && !jira.IsSearching);

        DiagnosticsPageViewModel diagnostics = app.Diagnostics ?? throw new AssertFailedException("The demo has a diagnostics page.");
        diagnostics.Selected = diagnostics.Requests.OrderByDescending(row => row.Address.Length).First();

        return
        [
            (incidents, "incidents", "Title", 200), (cases, "cases", "Name", 200), (alerts, "alerts", "Title", 200), (indicators, "indicators", "Value", 200),
            (devices, "devices", "Name", 120), (checks, "device-checks", "Name", 160), (analyzer, "analyzer", "Check", 160), (timeline, "timeline", "Detail", 200),
            (pivot, "pivot", "Indicator", 200), (users, "users", "Name", 200), (policies, "conditional-access", "Name", 200), (expiry, "expiry", "NameText", 200),
            (hunt, "hunt", string.Empty, 200), (detections, "detections", "Name", 200), (pim, "pim", "Role", 100), (approvals, "approvals", "Who", 200),
            (jira, "jira", "Summary", 200), (diagnostics, "diagnostics", "ShortAddress", 200),
        ];
    }

    // The forms over the workspace pages, each opened on the row the page has chosen and filled in
    // as before a review, with the name of the layer it is drawn on.
    private static List<(PageViewModel Page, string Name, string Layer)> Forms(ComposedApp app)
    {
        ShellViewModel shell = app.Shell;
        PimPageViewModel pim = Loaded(app);
        pim.ActCommand.Execute(pim.Rows.First(row => row.Role == "Security Administrator"));
        pim.Request!.Reason = "Incident 4471: suspicious sign-ins";

        IncidentsPageViewModel incidents = shell.Pages.OfType<IncidentsPageViewModel>().Single();
        incidents.Rows[0].IsTicked = true;
        incidents.Rows[1].IsTicked = true;
        incidents.ChangeTickedCommand.Execute(null);
        TriageViewModel triage = incidents.Triage!;
        Choose(triage, triage.Statuses, "In progress");
        triage.Comment = "Taken: resetting the accounts the spray reached.";

        ApprovalsPageViewModel approvals = shell.Pages.OfType<ApprovalsPageViewModel>().Single();
        approvals.ApproveCommand.Execute(null);
        approvals.Decision!.Reason = "On the rota for the agent update";

        HuntPageViewModel hunt = shell.Pages.OfType<HuntPageViewModel>().Single();
        hunt.OpenRecordCommand.Execute(null);
        hunt.Record!.Issue = "SOC-1042";

        JiraPageViewModel jira = app.Jira ?? throw new AssertFailedException("The demo has a Jira page.");
        foreach (JiraIssueRowViewModel row in jira.Results.Where(row => row.Key is "SOC-1050" or "SOC-1047"))
        {
            row.IsTicked = true;
        }

        jira.ChangeTickedCommand.Execute(null);
        jira.Change!.StatusText = "Done";

        return
        [
            (pim, "pim-request", "RequestLayer"), (incidents, "incidents-triage", "TriageLayer"), (approvals, "approvals-decision", "DecisionLayer"),
            (hunt, "hunt-record", "RecordLayer"), (jira, "jira-change", "ChangeLayer"),
        ];
    }

    // What is wrong with a workspace page as laid out, or with the layer of it named. Each button,
    // box and word is inside the page and drawn whole, but where a table scrolls sideways: no part
    // of it cut off by the room it was given, a button's words not ended in an ellipsis, nor a
    // label's; nothing is drawn over anything else; each box to type in has a usable width, 140 at
    // 100% grown with the text; each list shows a few rows, or all it has; and the cells of the
    // column that says what a row is are whole, or have the room they have at 100% (the least
    // given), grown with the text.
    private static IEnumerable<string> WorkspacePageProblems(ShellView view, string key, double least, double scale, string layer = "")
    {
        ContentControl page = Find<ContentControl>(view, control => control.Content is PageViewModel);
        FrameworkElement looked = layer.Length > 0 ? Find<Grid>(page, grid => grid.Name == layer) : page;
        object label = Application.Current.Resources["Text.Label"];
        List<(FrameworkElement Element, Rect Seen)> drawn = [];
        foreach (FrameworkElement element in Descendants(looked).OfType<FrameworkElement>().Where(element => IsShown(element) && !Within<TextBox>(element, page) && !Within<PasswordBox>(element, page) && !Within<ScrollBar>(element, page)))
        {
            if (element is ScrollViewer { VerticalScrollBarVisibility: not ScrollBarVisibility.Disabled } list && list.Name != "Page" && list.ViewportHeight + 1 < Math.Min(list.ExtentHeight, 150 * scale))
            {
                yield return $"a list shows {list.ViewportHeight:0} of its {list.ExtentHeight:0}.";
            }

            (Rect seen, Rect room) = Seen(element, page);
            if (element is not (ButtonBase or TextBox or PasswordBox or TextBlock) || element is TextBlock { Text.Length: 0, Inlines.Count: 0 } || (seen.IsEmpty && !room.IsEmpty))
            {
                continue;
            }

            // In a table that scrolls sideways, a column out of sight is not past the page's side.
            Rect bounds = Bounds(element, page);
            if ((bounds.Right > page.ActualWidth + 1 || bounds.Left < -1) && !Within<ScrollViewer>(element, page, Sideways))
            {
                yield return $"{Said(element)} runs past the page's side.";
            }
            else if (room.IsEmpty || room.Width + 1 < bounds.Width || room.Height + 1 < bounds.Height)
            {
                yield return $"{Said(element)} is cut off.";
            }

            if (element is ButtonBase button && Descendants(button).OfType<TextBlock>().FirstOrDefault(words => IsShown(words) && !Whole(words)) is { } shortened)
            {
                yield return $"{Said(shortened)} on a button ends in an ellipsis.";
            }

            if (element is TextBox or PasswordBox && element.ActualWidth < 140 * scale)
            {
                yield return $"{Said(element)} is {element.ActualWidth:0} wide.";
            }

            if (element is TextBlock words && words.Style == label && !WholeOrWrapped(words))
            {
                yield return $"the label {Said(words)} ends in an ellipsis.";
            }

            if (element is TextBlock cell && key.Length > 0 && cell.GetBindingExpression(TextBlock.TextProperty)?.ParentBinding.Path.Path == key && !WholeOrWrapped(cell) && cell.ActualWidth < least * scale)
            {
                yield return $"the column of {key} has {cell.ActualWidth:0} of a row.";
            }

            // A query's coloured copy lies under its box, which draws only the caret and the selection.
            if (!seen.IsEmpty && element is not KqlTextBlock)
            {
                drawn.Add((element, seen));
            }
        }

        for (int one = 0; one < drawn.Count; one++)
        {
            for (int other = one + 1; other < drawn.Count; other++)
            {
                Rect both = Rect.Intersect(drawn[one].Seen, drawn[other].Seen);
                if (!both.IsEmpty && both.Width > 1 && both.Height > 1 && !drawn[one].Element.IsAncestorOf(drawn[other].Element) && !drawn[other].Element.IsAncestorOf(drawn[one].Element))
                {
                    yield return $"{Said(drawn[one].Element)} is drawn over {Said(drawn[other].Element)}.";
                }
            }
        }
    }

    // Whether words are drawn whole, or wrapped onto lines that are all in sight.
    private static bool WholeOrWrapped(TextBlock words)
    {
        if (words.TextWrapping == TextWrapping.NoWrap)
        {
            return Whole(words);
        }

        TextBlock free = new() { Text = words.Text, FontFamily = words.FontFamily, FontSize = words.FontSize, FontWeight = words.FontWeight, FontStyle = words.FontStyle, FontStretch = words.FontStretch, TextWrapping = words.TextWrapping };
        TextOptions.SetTextFormattingMode(free, TextOptions.GetTextFormattingMode(words));
        free.Measure(new Size(words.ActualWidth, double.PositiveInfinity));
        return words.ActualHeight + 1 >= free.DesiredSize.Height;
    }

    // How a problem names an element: its words, or its kind and its name or words.
    private static string Said(FrameworkElement element) => element switch
    {
        TextBlock words => $"'{(words.Text.Length > 0 ? words.Text : new TextRange(words.ContentStart, words.ContentEnd).Text)}'",
        _ when AutomationProperties.GetName(element) is { Length: > 0 } name => $"the {element.GetType().Name} '{name}'",
        _ => $"the {element.GetType().Name} {string.Join(' ', Descendants(element).OfType<TextBlock>().Select(Said))}",
    };

    // The part of an element drawn, on the page: what the room it was given, the room given to what
    // holds it and the lists it is in leave of it; and the part the room it was given leaves, as if
    // every list it is in were scrolled to it, so a row out of a list's sight, or a column out of a
    // sideways table's, is not taken for one cut off. The page's own scroller is left out: the page
    // is looked at as a whole, scrolled or not.
    private static (Rect Seen, Rect Room) Seen(FrameworkElement element, FrameworkElement page)
    {
        Rect seen = Bounds(element, page);
        Rect room = seen;
        for (DependencyObject? at = element; at is not null && at != page; at = VisualTreeHelper.GetParent(at))
        {
            if (at is FrameworkElement { TemplatedParent: not ScrollViewer { Name: "Page" } } part && LayoutInformation.GetLayoutClip(part) is { } clip)
            {
                Rect kept = part.TransformToAncestor(page).TransformBounds(clip.Bounds);
                seen.Intersect(kept);
                if (part is not ScrollContentPresenter { TemplatedParent: ScrollViewer list })
                {
                    room.Intersect(kept);
                }
                else if (!Sideways(list))
                {
                    room.Intersect(new Rect(kept.X, -1e6, kept.Width, 2e6));
                }
            }
        }

        return (seen, room);
    }

    // Whether a scroller goes sideways.
    private static bool Sideways(ScrollViewer scroller) => scroller.HorizontalScrollBarVisibility != ScrollBarVisibility.Disabled;

    // Whether an element is inside another of a type, and one that matches, below a container.
    private static bool Within<T>(DependencyObject element, DependencyObject container, Func<T, bool>? matches = null)
        where T : DependencyObject
    {
        for (DependencyObject? up = VisualTreeHelper.GetParent(element); up is not null && up != container; up = VisualTreeHelper.GetParent(up))
        {
            if (up is T found && (matches?.Invoke(found) ?? true))
            {
                return true;
            }
        }

        return false;
    }

    // A pick box drawn with its list open below it, as a click opens it, on a layer over the window,
    // the box scrolled into sight with room for it: its pop-out is never opened here, which would
    // put a window on the desktop.
    private static (Picture Picture, ComboBox Box, FrameworkElement List) WithListOpen(ShellViewModel shell, string automationId, int width, string name)
    {
        ShellView view = new() { DataContext = shell };
        Canvas layer = new();
        Grid both = new();
        both.Children.Add(view);
        both.Children.Add(layer);

        // A control round it, so the screen reader's check reads the list with the window.
        UserControl root = new() { Content = both };
        root.Measure(new Size(width, Height));
        root.Arrange(new Rect(0, 0, width, Height));
        root.UpdateLayout();

        ComboBox box = Find<ComboBox>(view, combo => AutomationProperties.GetAutomationId(combo) == automationId);
        Popup popup = (Popup)box.Template.FindName("PART_Popup", box);
        FrameworkElement list = (FrameworkElement)popup.Child;
        popup.Child = null;

        // The pop-out takes its words' look from the box, as the list now takes it from the layer.
        layer.SetValue(TextElement.FontFamilyProperty, box.FontFamily);
        layer.SetValue(TextElement.FontSizeProperty, box.FontSize);
        layer.SetValue(TextElement.ForegroundProperty, box.Foreground);
        layer.Children.Add(list);
        root.UpdateLayout();
        box.BringIntoView(new Rect(0, 0, box.ActualWidth, box.ActualHeight + list.ActualHeight + 8));
        root.UpdateLayout();
        Point at = box.TranslatePoint(new Point(0, box.ActualHeight), root);
        Canvas.SetLeft(list, at.X);
        Canvas.SetTop(list, at.Y);
        return (Picture.Of(root, width, Height, name), box, list);
    }

    // A picture drawn light, as the person may have it, then the app's own dark again.
    private static Picture Light(ComposedApp app, Func<Picture> draw)
    {
        using Appearance appearance = new(Application.Current.Resources, new LightWindows());
        try
        {
            appearance.Follow(app.Settings.Appearance);
            return draw();
        }
        finally
        {
            Appearance.Paint(Application.Current.Resources, Palettes.For(Theme.Dark, CodeColours.App));
        }
    }

    // The builder with the open card's own rows scrolled up into sight, under the runbook's last step.
    private static (Picture Picture, ShellView View) OpenCard(ComposedApp app, int width, string name)
    {
        ShellView view = new() { DataContext = app.Shell };
        view.Measure(new Size(width, TallHeight));
        view.Arrange(new Rect(0, 0, width, TallHeight));
        view.UpdateLayout();
        ((ScrollViewer)Find<BuilderView>(view).FindName("Editor")).ScrollToBottom();
        view.UpdateLayout();
        return (Picture.Of(view, width, TallHeight, name), view);
    }

    // The builder drawn with its steps scrolled up into sight, from the line above them.
    private static (Picture Picture, ShellView View) StepsInSight(ShellViewModel shell, int width, string name)
    {
        ShellView view = new() { DataContext = shell };
        view.Measure(new Size(width, Height));
        view.Arrange(new Rect(0, 0, width, Height));
        view.UpdateLayout();
        BuilderView page = Find<BuilderView>(view);
        ScrollViewer editor = (ScrollViewer)page.FindName("Editor");
        FrameworkElement above = (FrameworkElement)page.FindName("Removed");
        editor.ScrollToVerticalOffset(above.TranslatePoint(new Point(0, 0), (UIElement)editor.Content).Y - 8);
        view.UpdateLayout();
        return (Picture.Of(view, width, Height, name), view);
    }

    // A hunt added to the runbook being built, named and with its query.
    private static HuntStepViewModel Hunt(BuilderPageViewModel builder, string name, string query)
    {
        builder.AddCommand.Execute(StepBlock.Of("hunt"));
        HuntStepViewModel hunt = (HuntStepViewModel)builder.Selected!;
        hunt.Name = name;
        hunt.Query = query;
        return hunt;
    }

    // A step run on its own from its card, its card then closed so the panel under it is in sight.
    // The real engine reads the made-up tenant on the thread pool: drawn once it has.
    private static StepTrialViewModel Tried(BuilderPageViewModel builder, BuilderStepViewModel step)
    {
        builder.TryStepCommand.Execute(step);
        StepTrialViewModel trial = step.Trial ?? throw new AssertFailedException("The panel opens under the card.");
        UiThreadHost.Until(() => trial.HasResult && !trial.IsRunning);
        builder.ChooseCommand.Execute(step);
        return trial;
    }

    // The builder drawn with a step's card scrolled up into sight, the panel under it below.
    private static (Picture Picture, ShellView View) TrialInSight(ShellViewModel shell, BuilderStepViewModel step, int height, string name)
    {
        ShellView view = new() { DataContext = shell };
        return (TrialInSight(view, step, Width, height, name), view);
    }

    private static Picture TrialInSight(FrameworkElement root, BuilderStepViewModel step, int width, int height, string name)
    {
        root.Measure(new Size(width, height));
        root.Arrange(new Rect(0, 0, width, height));
        root.UpdateLayout();
        BuilderView page = Find<BuilderView>(root);
        ScrollViewer editor = (ScrollViewer)page.FindName("Editor");
        Border card = Find<Border>((ItemsControl)page.FindName("StepList"), border => border.Name == "Card" && border.DataContext == step);
        editor.ScrollToVerticalOffset(card.TranslatePoint(new Point(0, 0), (UIElement)editor.Content).Y - 8);
        root.UpdateLayout();
        return Picture.Of(root, width, height, name);
    }

    // The words shown by the text blocks with this id, one line each.
    private static string Said(FrameworkElement view, string id) =>
        string.Join('|', Descendants(view).OfType<TextBlock>().Where(text => AutomationProperties.GetAutomationId(text) == id && text.Visibility == Visibility.Visible).Select(text => text.Text));

    // What the card's Run step or Preview step button says to a screen reader, and whether it is on.
    private static (string Name, bool IsEnabled) Trying(FrameworkElement view, BuilderStepViewModel step)
    {
        Button button = Find<Button>(view, each => AutomationProperties.GetAutomationId(each) == "BuilderTryStep" && each.DataContext == step);
        return (AutomationProperties.GetName(button), button.IsEnabled);
    }

    // The Settings page drawn with its scheduled runbooks scrolled up into sight, from their heading.
    private static (Picture Picture, ShellView View) SchedulesInSight(ShellViewModel shell, int width, int height, string name)
    {
        ShellView view = new() { DataContext = shell };
        view.Measure(new Size(width, height));
        view.Arrange(new Rect(0, 0, width, height));
        view.UpdateLayout();
        ItemsControl list = Find<ItemsControl>(view, each => AutomationProperties.GetAutomationId(each) == "Schedules");
        ScrollViewer page = Ancestor<ScrollViewer>(list);
        page.ScrollToVerticalOffset(list.TranslatePoint(new Point(0, 0), (UIElement)page.Content).Y - 72);
        view.UpdateLayout();
        return (Picture.Of(view, width, height, name), view);
    }

    // The Settings page drawn with its APIs scrolled up into sight, from the line above them.
    private static (Picture Picture, ShellView View) ApisInSight(ShellViewModel shell, int width, int height, string name)
    {
        ShellView view = new() { DataContext = shell };
        view.Measure(new Size(width, height));
        view.Arrange(new Rect(0, 0, width, height));
        view.UpdateLayout();
        ItemsControl list = Find<ItemsControl>(view, each => AutomationProperties.GetAutomationId(each) == "Apis");
        ScrollViewer page = Ancestor<ScrollViewer>(list);
        page.ScrollToVerticalOffset(list.TranslatePoint(new Point(0, 0), (UIElement)page.Content).Y - 72);
        view.UpdateLayout();
        return (Picture.Of(view, width, height, name), view);
    }

    // A schedule added as a person adds one: the runbook's chip, the time typed, and the days turned on or off.
    private static void AddSchedule(SchedulesViewModel schedules, string runbook, string at, ScheduleDays days)
    {
        schedules.AddCommand.Execute(null);
        ScheduleEditorViewModel form = schedules.Adding!;
        form.ChooseRunbookCommand.Execute(form.Runbooks.Single(chip => chip.Text == runbook));
        form.AtText = at;
        foreach (ScheduleDayViewModel day in form.Days.Where(day => day.IsOn != ((days & day.Day) != ScheduleDays.None)).ToList())
        {
            form.ToggleDayCommand.Execute(day);
        }

        form.SaveCommand.Execute(null);
    }

    // A picture at the window's usual width, or at the narrowest it may be, where the page's own
    // corner is elsewhere.
    private static void AssertDrawnAt(Picture picture, int width)
    {
        if (width == Width)
        {
            AssertDrawn(picture);
            return;
        }

        Assert.IsTrue(File.Exists(picture.Path));
        Assert.AreEqual(RailColour, picture.ColourAt(4, 400));
        Assert.AreEqual(PageColour, picture.ColourAt(width - 24, 60));
        Assert.IsGreaterThan(200, picture.Colours);
    }

    private static void AssertLight(Picture picture)
    {
        IReadOnlyDictionary<string, string> light = Palettes.For(Theme.Light, CodeColours.App);
        Assert.IsTrue(File.Exists(picture.Path));
        Assert.AreEqual(light["Bg.Raised"], picture.ColourAt(4, 400), "The rail.");
        Assert.AreEqual(light["Bg.Base"], picture.ColourAt(PageEdge, 60), "The page.");
        Assert.IsGreaterThan(200, picture.Colours);
    }

    private static Picture Draw(ShellViewModel shell, string name) =>
        Picture.Of(new ShellView { DataContext = shell }, Width, Height, name);

    // The builder with its editor scrolled to the end, where the step just added is, open.
    private static Picture EditorEnd(ShellViewModel shell, string name)
    {
        ShellView view = new() { DataContext = shell };
        view.Measure(new Size(Width, TallHeight));
        view.Arrange(new Rect(0, 0, Width, TallHeight));
        view.UpdateLayout();
        ((ScrollViewer)Find<BuilderView>(view).FindName("Editor")).ScrollToBottom();
        view.UpdateLayout();
        return Picture.Of(view, Width, TallHeight, name);
    }

    // A request is drawn over the page, which is dimmed behind it; the rail is not.
    private static void AssertDrawnUnderRequest(Picture picture)
    {
        Assert.IsTrue(File.Exists(picture.Path));
        Assert.AreEqual(RailColour, picture.ColourAt(4, 400));
        Assert.AreEqual(DimmedPageColour, picture.ColourAt(Width - 4, 60));

        // The middle of the page, beside the rail, which every request's card covers: it stands
        // out from the dim. (A point at a card's edge landed on whatever the page had behind it.)
        Assert.AreNotEqual(DimmedPageColour, picture.ColourAt(216 + ((Width - 216) / 2), Height / 2));
        Assert.IsGreaterThan(200, picture.Colours);
    }

    // A rail with nothing on it and nothing running, for a builder drawn alone.
    // Refuses every hunt as Graph refuses a query it can't parse, and passes the rest to the made-up tenant.
    private sealed class RefusesHunts(DemoNetwork network) : ITransportSource, IDisposable
    {
        public const string Unparsed = "Query could not be parsed at 'whre' on line [2,3]";

        private readonly HttpMessageInvoker invoker = new(new Handler(network));

        public HttpMessageInvoker GetInvoker() => invoker;

        public void Dispose() => invoker.Dispose();

        private sealed class Handler(DemoNetwork network) : HttpMessageHandler
        {
#pragma warning disable CA2000 // A handler hands its response to the caller, which disposes it.
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
                request.RequestUri?.AbsolutePath == "/v1.0/security/runHuntingQuery"
                    ? Task.FromResult(Refusal(request))
                    : network.GetInvoker().SendAsync(request, cancellationToken);
#pragma warning restore CA2000

            // The caller disposes the answer, as it does any a handler gives.
            private static HttpResponseMessage Refusal(HttpRequestMessage request) => new(HttpStatusCode.BadRequest)
            {
                Content = new StringContent(new JsonObject { ["error"] = new JsonObject { ["code"] = "BadRequest", ["message"] = Unparsed } }.ToJsonString(), Encoding.UTF8, "application/json"),
                RequestMessage = request,
            };
        }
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

    private sealed class DarkWindows : IWindowsLook
    {
        public event EventHandler? Changed
        {
            add { }
            remove { }
        }

        public bool AppsUseLight => false;

        public bool HighContrast => false;

        public int TextSize => 100;

        // The pictures are of the final look: nothing moves in them.
        public bool Animates => false;
    }

    private sealed class LightWindows : IWindowsLook
    {
        public event EventHandler? Changed
        {
            add { }
            remove { }
        }

        public bool AppsUseLight => true;

        public bool HighContrast => false;

        public int TextSize => 100;

        public bool Animates => false;
    }

    private static void AssertDrawn(Picture picture)
    {
        Assert.IsTrue(File.Exists(picture.Path));
        Assert.AreEqual(RailColour, picture.ColourAt(4, 400));
        Assert.AreEqual(PageColour, picture.ColourAt(PageEdge, 60));

        // Text, icons and tints: a page that lost its words or its theme would hold a handful.
        Assert.IsGreaterThan(200, picture.Colours);
    }
}
