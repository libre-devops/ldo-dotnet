using LibreDevOps.Ldo.App.Builder;
using LibreDevOps.Ldo.App.Hunt;
using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Tests.Runs;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;

namespace LibreDevOps.Ldo.App.Tests.Builder;

[TestClass]
public sealed class BuilderStepsTests
{
    [TestMethod]
    public void A_hunt_steps_query_is_checked_as_it_is_typed_and_a_mistake_keeps_it_from_being_saved()
    {
        HuntStepViewModel hunt = new("devices") { Name = "Devices", Number = 2 };
        Assert.IsFalse(hunt.HasFindings, "Nothing typed, nothing found: the step asks for a query instead.");
        Assert.AreEqual("Step 2: write the hunt's query.", hunt.Problem());

        hunt.Query = "DeviceInfo\n| where DeviceName == \"web01";

        HuntFindingViewModel open = hunt.Findings.Single();
        Assert.AreEqual(("kql.literal.open", true), (open.Code, open.IsError));
        Assert.AreEqual($"Step 2: the query has a mistake at 2:23: {open.Message}", hunt.Problem());

        hunt.Query = "DeviceInfo\n| where DeviceName == \"web01\"";
        Assert.IsFalse(hunt.HasFindings);
        Assert.IsNull(hunt.Problem());
    }

    // The devices the alerts check found, given to a hunt: chosen with chips, named, added, and the
    // query checked with the list declared before it, as it is sent.
    [TestMethod]
    public void A_hunt_is_given_a_column_of_a_check_before_it_with_chips_and_a_name()
    {
        PlainStepViewModel signIn = new(StepBlock.Of("sign-in"), "sign-in") { Number = 1 };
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

        Assert.AreEqual(("alerts_Device: the Device column of 2. Check alerts", 1), (deep.Uses.Single().Text, changed));
        Assert.AreEqual("Remove alerts_Device: the Device column of 2. Check alerts", deep.Uses.Single().RemoveName);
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
        Assert.AreEqual("a_D: the Device column of alerts", deep.Uses.Single().Text);
        Assert.AreEqual("Step 1 uses a column of a step that is no longer before it: take it out, or move the step back.", deep.Problem());
        Assert.IsTrue(deep.ShowsUses);

        deep.Number = 2;
        deep.Offer([alerts]);
        Assert.AreEqual("a_D: the Device column of 1. Check alerts", deep.Uses.Single().Text);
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
        Assert.AreEqual("Unresolved alerts, high · over 24h · expects none", fresh.Summary);
        AlertsStepSettings made = (AlertsStepSettings)fresh.ToSettings(["sign-in"], "here");
        Assert.AreEqual((HuntWindow.LastDay, "high", true, HuntExpect.NoRows, "sign-in"), (made.Window, made.Severity, made.OpenOnly, made.Expect, made.Basics.After.Single()));

        AlertsStepViewModel written = new("alerts", new AlertsStepSettings(new StepBasics("alerts", "Mine", null, [], "here"), HuntWindow.LastWeek, null, OpenOnly: false, HuntExpect.Anything));
        Assert.AreEqual(("Mine", "All alerts, any severity · over 7d"), (written.Name, written.Summary));
        written.Severity.ChooseCommand.Execute(written.Severity.Choices.Single(choice => choice.Value == "medium"));
        Assert.AreEqual("All alerts, medium and above · over 7d", written.Summary);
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
        Assert.AreEqual("Ended or ending within 30 days", fresh.Summary);
        ExpiryStepSettings made = (ExpiryStepSettings)fresh.ToSettings([], "here");
        Assert.AreEqual((30, false), (made.Days, made.ServicePrincipals));

        ExpiryStepViewModel written = new("expiry", new ExpiryStepSettings(new StepBasics("expiry", null, null, [], "here"), 7, ServicePrincipals: true));
        Assert.AreEqual("Ended or ending within 7 days · enterprise apps too", written.Summary);
        written.Days.ChooseCommand.Execute(written.Days.Choices.Single(choice => choice.Value == "90"));
        written.Apps.ChooseCommand.Execute(written.Apps.Choices.Single(choice => choice.Value == "registrations"));
        ExpiryStepSettings kept = (ExpiryStepSettings)written.ToSettings([], "here");
        Assert.AreEqual((90, false, "Ended or ending within 90 days"), (kept.Days, kept.ServicePrincipals, written.Summary));
        Assert.IsTrue(written.IsCheck);
        Assert.IsInstanceOfType<ExpiryStepViewModel>(BuilderStepViewModel.From(kept));
        Assert.IsInstanceOfType<ExpiryStepViewModel>(BuilderStepViewModel.New(StepBlock.Of("expiry"), "expiry-2"));
    }

    [TestMethod]
    public void An_approvals_step_has_nothing_to_set_and_counts_as_a_check()
    {
        BuilderStepViewModel approvals = BuilderStepViewModel.New(StepBlock.Of("approvals"), "approvals");

        Assert.AreEqual(("Lists the PIM requests waiting on you to approve them, and expects none.", true), (approvals.Summary, approvals.IsCheck));
        _ = Assert.IsInstanceOfType<ApprovalsStepSettings>(approvals.ToSettings([], "here"));
        _ = Assert.IsInstanceOfType<PlainStepViewModel>(BuilderStepViewModel.From(new ApprovalsStepSettings(new StepBasics("approvals", null, null, [], "here"))));
    }

    [TestMethod]
    public void A_step_that_raises_an_issue_needs_a_project_and_a_kind_and_takes_labels_apart_by_spaces()
    {
        JiraIssueStepViewModel raise = new("raise") { Number = 5 };
        Assert.AreEqual(("Task", "Give the project to raise it in"), (raise.Type, raise.Summary));
        Assert.AreEqual("Step 5: give a project's key, such as SOC.", raise.Problem());
        int changed = 0;
        raise.Changed += (_, _) => changed++;

        raise.Project = "soc";
        raise.Type = " ";
        Assert.AreEqual("Step 5: give the kind of issue to raise, such as Task.", raise.Problem());
        raise.Type = new string('t', 61);
        Assert.AreEqual("Step 5: give the kind of issue to raise, such as Task.", raise.Problem());
        raise.Type = "Bug";
        raise.Labels = string.Join(' ', Enumerable.Range(1, 11).Select(number => $"l{number}"));
        Assert.AreEqual("Step 5: labels are up to 10 words, each with no spaces.", raise.Problem());
        raise.Labels = "  device-review   weekly ";

        Assert.IsNull(raise.Problem());
        Assert.AreEqual(("Raises a Bug in SOC", 6), (raise.Summary, changed));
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
        Assert.AreEqual("Raises a Task in SOC", fresh.Summary);
    }
}
