using LibreDevOps.Ldo.App.Builder;
using LibreDevOps.Ldo.App.Hunt;
using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Tests.Pim;
using LibreDevOps.Ldo.App.Tests.Runs;
using LibreDevOps.Ldo.Atlassian;
using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.MicrosoftCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.LogAnalytics;
using LibreDevOps.Ldo.MicrosoftCloud.Pim;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.App.Tests.Builder;

[TestClass]
public sealed class BuilderStepsTests
{
    [TestMethod]
    public void A_hunt_steps_query_is_checked_as_it_is_typed_and_a_mistake_keeps_it_from_being_saved()
    {
        HuntStepViewModel hunt = new("devices") { Name = "Devices", Number = 2 };
        Assert.IsFalse(hunt.HasFindings, "Nothing typed, nothing found: the step asks for a query instead.");
        Assert.AreEqual("Step 2: Query is required.", hunt.Problem());

        hunt.Query = "DeviceInfo\n| where DeviceName == \"web01";

        HuntFindingViewModel open = hunt.Findings.Single();
        Assert.AreEqual(("kql.literal.open", true), (open.Code, open.IsError));
        Assert.AreEqual($"Step 2: query error at 2:23: {open.Message}", hunt.Problem());

        hunt.Query = "DeviceInfo\n| where DeviceName == \"web01\"";
        Assert.IsFalse(hunt.HasFindings);
        Assert.IsNull(hunt.Problem());
    }

    // The devices the alerts check found, given to a hunt: chosen with chips, named, added, and the
    // query checked with the list declared before it, as it is sent.
    [TestMethod]
    public void A_hunt_is_given_a_column_of_a_check_before_it_with_chips_and_a_name()
    {
        SignInStepViewModel signIn = new("sign-in") { Number = 1 };
        AlertsStepViewModel alerts = new("alerts") { Number = 2 };
        PlainStepViewModel roles = new(StepBlock.Of("pim-read"), "roles") { Number = 3 };
        HuntStepViewModel deep = new("deep") { Name = "Deep", Number = 4, Checks = new KqlChecks(usesMicrosoft: true), Query = "DeviceProcessEvents\n| where DeviceName in (alerts_Device)" };
        Assert.IsFalse(deep.ShowsUses, "Nothing before it lists rows yet.");
        Assert.IsTrue(deep.HasFindings, "A list not yet given is a name the parser does not know.");

        deep.Offer([signIn, alerts, roles]);

        Assert.IsTrue(deep.ShowsUses);
        Assert.AreEqual("2. Check alerts", string.Join('|', deep.UseSteps.Choices.Select(choice => choice.Text)), "Reading PIM roles lists no rows.");
        Assert.AreEqual("Id Severity Status Title Device Category Incident Created", string.Join(' ', deep.UseColumns!.Choices.Select(choice => choice.Text)));
        Assert.AreEqual(("alerts_Id", false), (deep.UseName, deep.TypesColumn));
        deep.UseColumns.ChooseCommand.Execute(deep.UseColumns.Choices.Single(choice => choice.Value == "Device"));
        Assert.AreEqual("alerts_Device", deep.UseName);
        int changed = 0;
        deep.Changed += (_, _) => changed++;

        deep.AddUseCommand.Execute(null);

        Assert.AreEqual(("alerts_Device: Device column from 2. Check alerts", 1), (deep.Uses.Single().Text, changed));
        Assert.AreEqual("Remove alerts_Device: Device column from 2. Check alerts", deep.Uses.Single().RemoveName);
        Assert.IsFalse(deep.HasFindings, string.Join('\n', deep.Findings.Select(finding => finding.Message)));
        Assert.IsFalse(deep.AddUseCommand.CanExecute(null), "A name is used once.");
        HuntStepSettings settings = (HuntStepSettings)deep.ToSettings(["sign-in"], "runbooks.d.steps[3]");
        Assert.AreEqual(("sign-in alerts", new HuntUse("alerts", "Device", "alerts_Device")), (string.Join(' ', settings.Basics.After), settings.Uses!.Single()));
        deep.UseName = "where";
        Assert.IsFalse(deep.AddUseCommand.CanExecute(null), "KQL's own words are not names.");

        // Five at most, as the file allows.
        foreach (string column in new[] { "Id", "Title", "Status", "Category" })
        {
            deep.UseColumns.ChooseCommand.Execute(deep.UseColumns.Choices.Single(choice => choice.Value == column));
            deep.AddUseCommand.Execute(null);
        }

        deep.UseColumns.ChooseCommand.Execute(deep.UseColumns.Choices.Single(choice => choice.Value == "Severity"));
        Assert.AreEqual((5, false), (deep.Uses.Count, deep.AddUseCommand.CanExecute(null)));

        foreach (HuntUseViewModel use in deep.Uses.ToList())
        {
            deep.RemoveUseCommand.Execute(use);
        }

        deep.RemoveUseCommand.Execute(null);
        Assert.IsEmpty(deep.Uses);
        Assert.AreEqual(("sign-in", null), (string.Join(' ', deep.ToSettings(["sign-in"], "p").Basics.After), ((HuntStepSettings)deep.ToSettings(["sign-in"], "p")).Uses));
        Assert.IsTrue(deep.HasFindings);
    }

    // Another hunt's columns are its query's, so the column is typed.
    [TestMethod]
    public void A_hunt_is_given_a_column_of_a_hunt_before_it_by_typing_it()
    {
        HuntStepViewModel seen = new("seen") { Name = "Seen", Number = 1, Query = "DeviceInfo" };
        HuntStepViewModel deep = new("deep") { Name = "Deep", Number = 2, Query = "T" };

        deep.Offer([seen]);

        Assert.AreEqual((true, null), (deep.TypesColumn, deep.UseColumns));
        Assert.IsFalse(deep.AddUseCommand.CanExecute(null), "No column typed yet.");
        deep.UseColumnTyped = "Device Name";
        Assert.AreEqual("seen_Device_Name", deep.UseName);
        deep.AddUseCommand.Execute(null);
        Assert.AreEqual(new HuntUse("seen", "Device Name", "seen_Device_Name"), deep.Uses.Single().Use);
        deep.UseColumnTyped = new string('x', 129);
        Assert.IsFalse(deep.AddUseCommand.CanExecute(null), "A column name past 128 letters is not one.");

        HuntStepViewModel numbered = new("deep-2") { Name = "Deep", Number = 2, Query = "T" };
        numbered.Offer([new HuntStepViewModel("2-day") { Number = 1, Query = "T" }]);
        numbered.UseColumnTyped = "Id";
        Assert.AreEqual("_2_day_Id", numbered.UseName);
    }

    // As a team's file has it; moved above the step it uses, the hunt says so.
    [TestMethod]
    public void A_hunt_read_from_a_file_keeps_its_lists_and_one_from_a_step_no_longer_before_it_is_a_problem()
    {
        RunbookSettings read = RunbookSettings.AllFrom(RunbookSettingsTests.File("""
            {"d":{"name":"D","steps":[{"id":"alerts","kind":"alerts"},{"id":"deep","kind":"hunt","name":"Deep","query":"T | where D in (a_D)","use":[{"step":"alerts","column":"Device","as":"a_D"}]}]}}
            """)).Single();
        BuilderStepViewModel alerts = BuilderStepViewModel.From(read.Steps[0]);
        HuntStepViewModel deep = (HuntStepViewModel)BuilderStepViewModel.From(read.Steps[1]);
        alerts.Number = 1;
        deep.Number = 1;

        deep.Offer([]);
        Assert.AreEqual("a_D: Device column from alerts", deep.Uses.Single().Text);
        Assert.AreEqual("Step 1 uses a column from a step that's no longer before it. Remove the column, or reorder the steps.", deep.Problem());
        Assert.IsTrue(deep.ShowsUses);

        deep.Number = 2;
        deep.Offer([alerts]);
        Assert.AreEqual("a_D: Device column from 1. Check alerts", deep.Uses.Single().Text);
        Assert.IsNull(deep.Problem());
        Assert.AreEqual(RunbookJson.Write([read]), RunbookJson.Write([new RunbookSettings("d", "D", null, [alerts.ToSettings([], read.Steps[0].Basics.Place), deep.ToSettings(["alerts"], read.Steps[1].Basics.Place)])]));
    }

    // Microsoft's parser, once it is turned on: what it says about Defender's tables is a warning, which saves.
    [TestMethod]
    public void With_microsofts_parser_a_warning_is_listed_and_still_saves_and_a_workspace_is_checked_for_its_text_alone()
    {
        HuntStepViewModel hunt = new("signins") { Name = "Sign-ins", Number = 1, Checks = new KqlChecks(usesMicrosoft: true), Query = "DeviceLogonEvents | where" };

        Assert.AreEqual("kql.kusto", hunt.Findings.Single().Code);
        Assert.IsNotNull(hunt.Problem());

        hunt.Query = "SigninLogs | take 5";
        Assert.IsFalse(hunt.Findings.Single().IsError);
        Assert.IsNull(hunt.Problem());

        hunt.Workspace = "law-soc";
        Assert.IsFalse(hunt.HasFindings);
    }

    [TestMethod]
    public void Given_other_checks_it_checks_again_and_none_is_no_checks_at_all()
    {
        HuntStepViewModel hunt = new("h") { Query = "DeviceLogonEvents | where" };
        Assert.IsFalse(hunt.HasFindings);

        hunt.Checks = new KqlChecks(usesMicrosoft: true);

        Assert.IsTrue(hunt.HasFindings);
        Assert.ThrowsExactly<ArgumentNullException>(() => hunt.Checks = null!);
    }

    // A new alerts check starts as a daily one would want it: the last day's high alerts not
    // resolved, expecting none. One read from the file keeps what it says.
    [TestMethod]
    public void An_alerts_step_starts_as_a_daily_check_and_keeps_what_it_was_given()
    {
        AlertsStepViewModel fresh = new("alerts");
        Assert.AreEqual("Unresolved alerts, high · last 24h · expects no results", fresh.Summary);
        AlertsStepSettings made = (AlertsStepSettings)fresh.ToSettings(["sign-in"], "here");
        Assert.AreEqual((HuntWindow.LastDay, "high", true, HuntExpect.NoRows, "sign-in"), (made.Window, made.Severity, made.OpenOnly, made.Expect, made.Basics.After.Single()));

        AlertsStepViewModel written = new("alerts", new AlertsStepSettings(new StepBasics("alerts", "Mine", null, [], "here"), HuntWindow.LastWeek, null, OpenOnly: false, HuntExpect.Anything));
        Assert.AreEqual(("Mine", "All alerts, any severity · last 7d"), (written.Name, written.Summary));
        written.Severity.ChooseCommand.Execute(written.Severity.Choices.Single(choice => choice.Value == "medium"));
        Assert.AreEqual("All alerts, medium and above · last 7d", written.Summary);
        AlertsStepSettings kept = (AlertsStepSettings)written.ToSettings([], "here");
        Assert.AreEqual((HuntWindow.LastWeek, "medium", false, HuntExpect.Anything), (kept.Window, kept.Severity, kept.OpenOnly, kept.Expect));
        Assert.IsTrue(written.IsCheck);
        Assert.IsInstanceOfType<AlertsStepViewModel>(BuilderStepViewModel.From(kept));
        Assert.IsInstanceOfType<AlertsStepViewModel>(BuilderStepViewModel.New(StepBlock.Of("alerts"), "alerts-2"));
    }
    [TestMethod]
    public void An_expiry_step_starts_a_month_ahead_on_the_app_registrations_and_keeps_what_it_was_given()
    {
        ExpiryStepViewModel fresh = new("expiry");
        Assert.AreEqual("Expired or expiring within 30 days", fresh.Summary);
        ExpiryStepSettings made = (ExpiryStepSettings)fresh.ToSettings([], "here");
        Assert.AreEqual((30, false), (made.Days, made.ServicePrincipals));

        ExpiryStepViewModel written = new("expiry", new ExpiryStepSettings(new StepBasics("expiry", null, null, [], "here"), 7, ServicePrincipals: true));
        Assert.AreEqual("Expired or expiring within 7 days · including enterprise apps", written.Summary);
        written.Days.ChooseCommand.Execute(written.Days.Choices.Single(choice => choice.Value == "90"));
        written.Apps.ChooseCommand.Execute(written.Apps.Choices.Single(choice => choice.Value == "registrations"));
        ExpiryStepSettings kept = (ExpiryStepSettings)written.ToSettings([], "here");
        Assert.AreEqual((90, false, "Expired or expiring within 90 days"), (kept.Days, kept.ServicePrincipals, written.Summary));
        Assert.IsTrue(written.IsCheck);
        Assert.IsInstanceOfType<ExpiryStepViewModel>(BuilderStepViewModel.From(kept));
        Assert.IsInstanceOfType<ExpiryStepViewModel>(BuilderStepViewModel.New(StepBlock.Of("expiry"), "expiry-2"));
    }

    [TestMethod]
    public void An_approvals_step_has_nothing_to_set_and_counts_as_a_check()
    {
        BuilderStepViewModel approvals = BuilderStepViewModel.New(StepBlock.Of("approvals"), "approvals");

        Assert.AreEqual(("Lists PIM requests pending your approval and warns when any are found. Read-only.", true), (approvals.Summary, approvals.IsCheck));
        _ = Assert.IsInstanceOfType<ApprovalsStepSettings>(approvals.ToSettings([], "here"));
        _ = Assert.IsInstanceOfType<PlainStepViewModel>(BuilderStepViewModel.From(new ApprovalsStepSettings(new StepBasics("approvals", null, null, [], "here"))));
    }

    [TestMethod]
    public void A_step_that_raises_an_issue_needs_a_project_and_a_kind_and_takes_labels_apart_by_spaces()
    {
        JiraIssueStepViewModel raise = new("raise") { Number = 5 };
        Assert.AreEqual(("Task", "No project set"), (raise.Type, raise.Summary));
        Assert.AreEqual("Step 5: Project is required.", raise.Problem());
        int changed = 0;
        raise.Changed += (_, _) => changed++;

        raise.Project = "soc";
        raise.Type = " ";
        Assert.AreEqual("Step 5: Issue type is required.", raise.Problem());
        raise.Type = new string('t', 61);
        Assert.AreEqual("Step 5: Issue type is required.", raise.Problem());
        raise.Type = "Bug";
        raise.Labels = string.Join(' ', Enumerable.Range(1, 11).Select(number => $"l{number}"));
        Assert.AreEqual("Step 5: up to 10 labels, with no spaces in a label.", raise.Problem());
        raise.Labels = "  device-review   weekly ";

        Assert.IsNull(raise.Problem());
        Assert.AreEqual(("Creates a Bug in SOC", 6), (raise.Summary, changed));
        JiraIssueStepSettings settings = (JiraIssueStepSettings)raise.ToSettings(["fixes"], "runbooks.d.steps[4]");
        Assert.AreEqual(("SOC", "Bug", "device-review weekly", "fixes"), (settings.Project, settings.Type, string.Join(' ', settings.Labels!), string.Join(' ', settings.Basics.After)));
    }

    [TestMethod]
    public void A_step_that_raises_an_issue_is_read_back_as_written_and_a_blank_kind_is_a_task()
    {
        JiraIssueStepSettings written = new(new StepBasics("raise", "Raise it", "Why", ["fixes"], "runbooks.d.steps[4]"), "OPS", "Incident", ["a", "b"]);

        JiraIssueStepViewModel raise = (JiraIssueStepViewModel)BuilderStepViewModel.From(written);
        JiraIssueStepViewModel fresh = (JiraIssueStepViewModel)BuilderStepViewModel.New(StepBlock.Of("jira-issue"), "raise-2");
        fresh.Project = "SOC";
        fresh.Type = "";

        Assert.AreEqual(("OPS", "Incident", "a b", "Raise it", true), (raise.Project, raise.Type, raise.Labels, raise.Name, raise.IsRecord));
        JiraIssueStepSettings settings = (JiraIssueStepSettings)fresh.ToSettings(["fixes"], "runbooks.d.steps[5]");
        Assert.AreEqual(("Task", null), (settings.Type, settings.Labels));
        Assert.AreEqual("Creates a Task in SOC", fresh.Summary);
    }

    // The role is picked from those the profile is eligible for: the pick sets where it is held,
    // its name and the scope that tells it apart, and a role kept that isn't eligible is marked.
    [TestMethod]
    public async Task A_pim_step_picks_its_role_from_the_eligible_ones_with_the_scope_that_names_it()
    {
        using Demo demo = new();
        PimStepViewModel pim = new("pim") { Number = 2 };
        pim.Use(demo.Lists);
        await demo.Lists.Roles!.WantAsync();

        Assert.HasCount(12, pim.RoleField.Choices);
        Assert.IsNull(pim.RoleField.Chosen);
        Assert.AreEqual(("No role set", "Step 2: Role is required."), (pim.Summary, pim.Problem()));

        pim.RoleField.Chosen = pim.RoleField.Choices.Single(choice => choice.Text == "owner of Contoso Platform Admins");

        Assert.AreEqual(("groups", "owner", "Contoso Platform Admins"), (pim.Area.Value, pim.Role, pim.Scope));
        Assert.AreEqual("Activates owner (Contoso Platform Admins) in PIM for Groups", pim.Summary);
        Assert.AreEqual("owner of Contoso Platform Admins", pim.RoleField.Chosen!.Text);

        pim.RoleField.Chosen = pim.RoleField.Choices.Single(choice => choice.Text == "Security Reader");

        Assert.AreEqual(("entra", "Security Reader", string.Empty, "Security Reader"), (pim.Area.Value, pim.Role, pim.Scope, pim.RoleField.Chosen!.Text));

        PimStepViewModel kept = new("kept", new PimStepRole(PimArea.Azure, "Owner", "/subscriptions/cccccccc-0000-0000-0000-000000000001", "Checks", null));
        PimStepViewModel gone = new("gone", new PimStepRole(PimArea.Entra, "Global Administrator", null, "Checks", null));
        kept.Use(demo.Lists);
        gone.Use(demo.Lists);

        Assert.AreEqual("Owner", kept.RoleField.Chosen!.Text);
        Assert.AreEqual(("Global Administrator", "Not eligible on this profile"), (gone.RoleField.Chosen!.Text, gone.RoleField.Chosen.Detail));
    }

    // The sign-in's one setting is its profile, picked from the app's own and never typed: a new
    // step starts on the profile that is open, and Any profile lets the runbook run on whichever is.
    [TestMethod]
    public void A_new_sign_in_step_is_set_to_the_open_profile_and_another_or_any_profile_can_be_picked()
    {
        using Demo demo = new();
        SignInStepViewModel signIn = Assert.IsInstanceOfType<SignInStepViewModel>(BuilderStepViewModel.New(StepBlock.Of("sign-in"), "sign-in"));
        signIn.Number = 1;
        Assert.AreEqual((string.Empty, "Checks the profile is signed in before later steps run."), (signIn.Profile, signIn.Summary));

        signIn.Use(demo.Lists);

        Assert.AreEqual("Any profile|contoso-demo|contoso-demo-cli", string.Join('|', signIn.ProfileField.Choices.Select(choice => choice.Text)));
        Assert.AreEqual(
            ("contoso-demo", "contoso-demo", $"Interactive, tenant {DemoTenant.TenantId}"),
            (signIn.Profile, signIn.ProfileField.Chosen!.Text, signIn.ProfileField.Chosen.Detail));
        Assert.AreEqual(("Checks contoso-demo is signed in before later steps run.", string.Empty, false), (signIn.Summary, signIn.ProfileNote, signIn.HasProfileNote));
        Assert.AreEqual((false, string.Empty, false), (signIn.ProfileField.CanRefresh, signIn.ProfileField.StatusText, signIn.ProfileField.HasStatus));
        Assert.AreEqual(("BuilderSignInProfile", "Profile"), (signIn.ProfileField.AutomationId, signIn.ProfileField.Label));
        Assert.AreEqual("contoso-demo", ((SignInStepSettings)signIn.ToSettings([], "here")).Profile);
        Assert.IsNull(signIn.Problem());
        int changed = 0;
        signIn.Changed += (_, _) => changed++;

        signIn.ProfileField.Chosen = signIn.ProfileField.Choices[2];

        Assert.AreEqual(("contoso-demo-cli", 1), (signIn.Profile, changed));
        Assert.AreEqual(("Runs on contoso-demo-cli only. Lists on this page are read from the open profile, contoso-demo.", true), (signIn.ProfileNote, signIn.HasProfileNote));

        signIn.ProfileField.Chosen = signIn.ProfileField.Choices[0];

        Assert.AreEqual((string.Empty, "Any profile", "Runs on the open profile"), (signIn.Profile, signIn.ProfileField.Chosen!.Text, signIn.ProfileField.Chosen.Detail));
        Assert.AreEqual(("Checks the profile is signed in before later steps run.", string.Empty), (signIn.Summary, signIn.ProfileNote));
        Assert.IsNull(((SignInStepSettings)signIn.ToSettings([], "here")).Profile);

        // Given the lists again, a step the person set to any profile is not moved back.
        signIn.Use(demo.Lists);

        Assert.AreEqual(string.Empty, signIn.Profile);
    }

    // A runbook opened is shown as it was written: one with no profile is not quietly tied to the
    // open one, and one made for a profile this computer lacks keeps it, marked.
    [TestMethod]
    public void A_sign_in_read_from_a_runbook_keeps_what_it_was_written_with_and_a_profile_the_settings_lack_is_marked()
    {
        using Demo demo = new();
        StepBasics basics = new("sign-in", "Signed in?", "Why", [], "here");
        SignInStepViewModel any = Assert.IsInstanceOfType<SignInStepViewModel>(BuilderStepViewModel.From(new SignInStepSettings(basics)));
        SignInStepViewModel elsewhere = Assert.IsInstanceOfType<SignInStepViewModel>(BuilderStepViewModel.From(new SignInStepSettings(basics, "fabrikam")));
        any.Use(demo.Lists);
        elsewhere.Use(demo.Lists);

        Assert.AreEqual((string.Empty, "Any profile", "Signed in?", string.Empty), (any.Profile, any.ProfileField.Chosen!.Text, any.Title, any.ProfileNote));
        Assert.AreEqual(("fabrikam", "fabrikam", "Not in the settings file"), (elsewhere.Profile, elsewhere.ProfileField.Chosen!.Text, elsewhere.ProfileField.Chosen.Detail));
        Assert.AreEqual("Runs on fabrikam only. Lists on this page are read from the open profile, contoso-demo.", elsewhere.ProfileNote);
        SignInStepSettings written = (SignInStepSettings)elsewhere.ToSettings([], "here");
        Assert.AreEqual(("fabrikam", "Signed in?", "Why"), (written.Profile, written.Basics.Name, written.Basics.Purpose));
    }

    [TestMethod]
    public void Without_the_apps_profiles_a_new_sign_in_step_is_set_to_any_profile()
    {
        SignInStepViewModel signIn = new("sign-in");

        signIn.Use(new BuilderLists());

        Assert.AreEqual((string.Empty, "Any profile", string.Empty), (signIn.Profile, signIn.ProfileField.Chosen!.Text, signIn.ProfileNote));
        Assert.AreEqual("Sign in to a profile to load this list.", signIn.ProfileField.StatusText);
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => signIn.Use(null!));
    }

    [TestMethod]
    public async Task A_hunt_and_an_ingestion_step_pick_a_workspace_with_their_own_default_first()
    {
        using Demo demo = new();
        HuntStepViewModel hunt = new("hunt");
        IngestionStepViewModel ingestion = new("ingestion", new IngestionStepSettings(new StepBasics("ingestion", "Quiet tables", null, [], "here"), WorkspaceRef.Parse(DemoTenant.WorkspaceId), 30, 24));
        hunt.Use(demo.Lists);
        ingestion.Use(demo.Lists);
        await demo.Lists.Workspaces!.WantAsync();

        Assert.AreEqual("Defender XDR (advanced hunting)|law-contoso-platform|law-contoso-sentinel", string.Join('|', hunt.WorkspaceField.Choices.Select(choice => choice.Text)));
        Assert.AreEqual(string.Empty, hunt.WorkspaceField.Chosen!.Value);
        Assert.AreEqual(("Profile default", "law-contoso-sentinel"), (ingestion.WorkspaceField.Choices[0].Text, ingestion.WorkspaceField.Chosen!.Text));

        hunt.WorkspaceField.Chosen = hunt.WorkspaceField.Choices[2];

        Assert.AreEqual(("law-contoso-sentinel", "law-contoso-sentinel"), (hunt.Workspace, hunt.WorkspaceField.Chosen!.Value));
        hunt.WorkspaceField.Chosen = hunt.WorkspaceField.Choices[0];
        Assert.AreEqual(string.Empty, hunt.Workspace);
    }

    [TestMethod]
    public async Task Jira_steps_pick_an_open_issue_and_a_project_whose_issue_types_follow_it()
    {
        using Demo demo = new(jira: true);
        JiraRecordStepViewModel record = new("jira");
        JiraIssueStepViewModel raise = new("raise", new JiraIssueStepSettings(new StepBasics("raise", "Raise", null, [], "here"), "OPS", "Epic", null));
        record.Use(demo.Lists);
        raise.Use(demo.Lists);
        await demo.Lists.Issues!.WantAsync();
        await demo.Lists.Projects!.WantAsync();
        await demo.Lists.IssueTypes("OPS")!.WantAsync();

        record.IssueField.Chosen = record.IssueField.Choices.Single(choice => choice.Value == "SOC-1042");
        Assert.AreEqual(("SOC-1042", "Comments on SOC-1042"), (record.Issue, record.Summary));
        Assert.AreEqual(("Epic", "Not an issue type in this project"), (raise.TypeField.Chosen!.Value, raise.TypeField.Chosen.Detail));

        raise.ProjectField.Chosen = raise.ProjectField.Choices.Single(choice => choice.Value == "SOC");
        await demo.Lists.IssueTypes("SOC")!.WantAsync();
        raise.TypeField.Chosen = raise.TypeField.Choices.Single(choice => choice.Value == "Incident");

        Assert.AreEqual(("SOC", "Incident", "Task Bug Story Incident"), (raise.Project, raise.Type, string.Join(' ', raise.TypeField.Choices.Select(choice => choice.Value))));
        Assert.AreSame(demo.Lists.IssueTypes("SOC"), raise.TypeField.List);
    }

    [TestMethod]
    public void Without_a_jira_site_a_jira_step_says_where_to_add_one_and_issue_types_wait_for_a_project()
    {
        JiraIssueStepViewModel raise = new("raise");
        JiraRecordStepViewModel record = new("jira");
        raise.Use(new BuilderLists());

        Assert.AreEqual("Add a Jira site in Settings to load this list.", record.IssueField.StatusText);
        Assert.AreEqual(("Add a Jira site in Settings to load this list.", "Select a project first."), (raise.ProjectField.StatusText, raise.TypeField.StatusText));
    }

    // The made-up tenant and its Jira site, for the steps that pick from them.
    private sealed class Demo : IDisposable
    {
        private readonly DemoNetwork network;
        private readonly ProfileSessions sessions;

        public Demo(bool jira = false)
        {
            FakeTimeProvider clock = new(PimPages.Morning);
            network = new DemoNetwork(clock, strict: true);
            sessions = new ProfileSessions(DemoTenant.Parts(clock, network));
            Lists = BuilderLists.For(sessions.For(DemoTenant.Profile), jira ? new AtlassianSession(DemoTenant.JiraProfile, DemoTenant.JiraParts(clock, network)) : null, DemoTenant.Profiles);
        }

        public BuilderLists Lists { get; }

        public void Dispose()
        {
            sessions.Dispose();
            network.Dispose();
        }
    }
}
