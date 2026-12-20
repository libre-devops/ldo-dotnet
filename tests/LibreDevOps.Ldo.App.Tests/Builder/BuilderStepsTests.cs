using LibreDevOps.Ldo.App.Builder;
using LibreDevOps.Ldo.App.Hunt;
using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Tests.Pim;
using LibreDevOps.Ldo.App.Tests.Runs;
using LibreDevOps.Ldo.Atlassian;
using LibreDevOps.Ldo.Atlassian.Jira;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.MicrosoftCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Defender;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.Incidents;
using LibreDevOps.Ldo.MicrosoftCloud.LogAnalytics;
using LibreDevOps.Ldo.MicrosoftCloud.Pim;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;
using LibreDevOps.Ldo.MicrosoftCloud.Words;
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
        Assert.AreEqual($"Step 2: Query has an error at 2:23: {open.Message}", hunt.Problem());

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
        Assert.AreEqual(("Columns from earlier steps: 2. Check alerts", "Column: Device"), (deep.UseSteps.Choices[0].Spoken, deep.UseColumns.Choices[4].Spoken));
        deep.UseColumns.ChooseCommand.Execute(deep.UseColumns.Choices.Single(choice => choice.Value == "Device"));
        Assert.AreEqual(("alerts_Device", string.Empty, false), (deep.UseName, deep.UseProblem, deep.HasUseProblem));
        int changed = 0;
        deep.Changed += (_, _) => changed++;

        deep.AddUseCommand.Execute(null);

        Assert.AreEqual(("alerts_Device: Device column from 2. Check alerts", 1), (deep.Uses.Single().Text, changed));
        Assert.AreEqual("Remove alerts_Device: Device column from 2. Check alerts", deep.Uses.Single().RemoveName);
        Assert.IsFalse(deep.HasFindings, string.Join('\n', deep.Findings.Select(finding => finding.Message)));
        Assert.IsFalse(deep.AddUseCommand.CanExecute(null), "A name is used once.");
        Assert.AreEqual(("alerts_Device is already used in this runbook.", true), (deep.UseProblem, deep.HasUseProblem));
        HuntStepSettings settings = (HuntStepSettings)deep.ToSettings(["sign-in"], "runbooks.d.steps[3]");
        Assert.AreEqual(("sign-in alerts", new HuntUse("alerts", "Device", "alerts_Device")), (string.Join(' ', settings.Basics.After), settings.Uses!.Single()));
        deep.UseName = "where";
        Assert.IsFalse(deep.AddUseCommand.CanExecute(null), "KQL's own words are not names.");
        Assert.AreEqual("Use letters, digits and underscores, starting with a letter. KQL keywords can't be used.", deep.UseProblem);
        deep.UseName = " ";
        Assert.AreEqual((string.Empty, false), (deep.UseProblem, deep.AddUseCommand.CanExecute(null)), "Nothing typed yet: the empty box says enough.");

        // Five at most, as the file allows.
        foreach (string column in new[] { "Id", "Title", "Status", "Category" })
        {
            deep.UseColumns.ChooseCommand.Execute(deep.UseColumns.Choices.Single(choice => choice.Value == column));
            deep.AddUseCommand.Execute(null);
        }

        deep.UseColumns.ChooseCommand.Execute(deep.UseColumns.Choices.Single(choice => choice.Value == "Severity"));
        Assert.AreEqual((5, false, "A hunt takes at most 5 columns."), (deep.Uses.Count, deep.AddUseCommand.CanExecute(null), deep.UseProblem));

        foreach (HuntUseViewModel use in deep.Uses.ToList())
        {
            deep.RemoveUseCommand.Execute(use);
        }

        deep.RemoveUseCommand.Execute(null);
        Assert.IsEmpty(deep.Uses);
        Assert.AreEqual(("sign-in", null), (string.Join(' ', deep.ToSettings(["sign-in"], "p").Basics.After), ((HuntStepSettings)deep.ToSettings(["sign-in"], "p")).Uses));
        Assert.IsTrue(deep.HasFindings);
    }

    // An incidents check offers its devices and users, each given to the hunt a value at a time.
    [TestMethod]
    public void A_hunt_is_offered_the_devices_and_users_of_an_incidents_check_before_it()
    {
        IncidentsStepViewModel queue = new("queue") { Number = 1 };
        HuntStepViewModel deep = new("deep") { Name = "Deep", Number = 2, Query = "DeviceLogonEvents\n| where AccountName in~ (queue_Users)" };

        deep.Offer([queue]);

        Assert.AreEqual("Id Severity Status Title Owner Sources Devices Users Created Updated", string.Join(' ', deep.UseColumns!.Choices.Select(choice => choice.Text)));
        deep.UseColumns.ChooseCommand.Execute(deep.UseColumns.Choices.Single(choice => choice.Value == "Users"));
        deep.AddUseCommand.Execute(null);
        Assert.AreEqual(new HuntUse("queue", "Users", "queue_Users"), ((HuntStepSettings)deep.ToSettings([], "p")).Uses!.Single());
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
        Assert.AreEqual(string.Empty, deep.UseProblem);
        List<string?> said = [];
        deep.PropertyChanged += (_, e) => said.Add(e.PropertyName);
        deep.UseColumnTyped = "Device Name";
        Assert.Contains(nameof(HuntStepViewModel.UseProblem), said);
        Assert.AreEqual("seen_Device_Name", deep.UseName);
        deep.AddUseCommand.Execute(null);
        Assert.AreEqual(new HuntUse("seen", "Device Name", "seen_Device_Name"), deep.Uses.Single().Use);
        deep.UseColumnTyped = new string('x', 129);
        Assert.IsFalse(deep.AddUseCommand.CanExecute(null), "A column name past 128 letters is not one.");
        Assert.AreEqual("Column: use at most 128 characters.", deep.UseProblem);

        HuntStepViewModel numbered = new("deep-2") { Name = "Deep", Number = 2, Query = "T" };
        numbered.Offer([new HuntStepViewModel("2-day") { Number = 1, Query = "T" }]);
        numbered.UseColumnTyped = "Id";
        Assert.AreEqual("_2_day_Id", numbered.UseName);
    }

    // As a team's file has it; moved above the step it uses, the hunt says so.
    [TestMethod]
    public void A_new_hunt_expects_no_results_and_one_read_from_a_file_keeps_what_it_expects()
    {
        RunbookSettings read = RunbookSettings.AllFrom(RunbookSettingsTests.File("""
            {"d":{"name":"D","steps":[{"id":"any","kind":"hunt","name":"Any","query":"DeviceInfo"},{"id":"some","kind":"hunt","name":"Some","query":"DeviceInfo","expect":"some"}]}}
            """)).Single();

        Assert.AreEqual("none", new HuntStepViewModel("new").Expect.Value);
        Assert.AreEqual("any some", string.Join(' ', read.Steps.Select(step => ((HuntStepViewModel)BuilderStepViewModel.From(step)).Expect.Value)));
    }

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
        Assert.AreEqual("Step 1: a column comes from a step that's no longer before it. Remove the column, or reorder the steps.", deep.Problem());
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
        Assert.AreEqual("Unresolved alerts, high · last 24 hours · expects no results", fresh.Summary);
        AlertsStepSettings made = (AlertsStepSettings)fresh.ToSettings(["sign-in"], "here");
        Assert.AreEqual((HuntWindow.LastDay, "high", true, HuntExpect.NoRows, "sign-in"), (made.Window, made.Severity, made.OpenOnly, made.Expect, made.Basics.After.Single()));

        AlertsStepViewModel written = new("alerts", new AlertsStepSettings(new StepBasics("alerts", "Mine", null, [], "here"), HuntWindow.LastWeek, null, OpenOnly: false, HuntExpect.Anything));
        Assert.AreEqual(("Mine", "All alerts, any severity · last 7 days"), (written.Name, written.Summary));
        written.Severity.ChooseCommand.Execute(written.Severity.Choices.Single(choice => choice.Value == "medium"));
        Assert.AreEqual("All alerts, medium and above · last 7 days", written.Summary);
        AlertsStepSettings kept = (AlertsStepSettings)written.ToSettings([], "here");
        Assert.AreEqual((HuntWindow.LastWeek, "medium", false, HuntExpect.Anything), (kept.Window, kept.Severity, kept.OpenOnly, kept.Expect));
        Assert.IsTrue(written.IsCheck);
        Assert.IsInstanceOfType<AlertsStepViewModel>(BuilderStepViewModel.From(kept));
        Assert.IsInstanceOfType<AlertsStepViewModel>(BuilderStepViewModel.New(StepBlock.Of("alerts"), "alerts-2"));
    }

    // Defender for Endpoint's alerts unless every service's are chosen, said in the summary, kept in
    // the file, and read back; on an Azure CLI profile, every service's can't run.
    [TestMethod]
    public void An_alerts_step_reads_defender_for_endpoint_unless_every_service_is_chosen()
    {
        AlertsStepViewModel alerts = new("alerts") { Number = 2 };
        Assert.AreEqual(("endpoint", "Source: Defender for Endpoint"), (alerts.Source.Value, alerts.Source.Choices.Single(choice => choice.IsChosen).Spoken));
        Assert.AreEqual(AlertSource.Endpoint, ((AlertsStepSettings)alerts.ToSettings([], "here")).Source);

        alerts.Source.ChooseCommand.Execute(alerts.Source.Choices.Single(choice => choice.Value == "all"));

        Assert.AreEqual("Unresolved alerts, high · all services · last 24 hours · expects no results", alerts.Summary);
        AlertsStepSettings kept = (AlertsStepSettings)alerts.ToSettings([], "here");
        Assert.AreEqual(AlertSource.All, kept.Source);
        Assert.AreEqual("all", ((AlertsStepViewModel)BuilderStepViewModel.From(kept)).Source.Value);
        Assert.AreEqual(CloudTexts.AlertsAllHintScope.Format(), StepReach.Of(kept, SignInMethod.AzureCli)!.Why);
    }

    // A new incidents check reads anyone's open high incidents from any service created in the last
    // day. Its owner and services are chips; one read from the file keeps what it says.
    [TestMethod]
    public void An_incidents_step_starts_with_anyones_from_any_service_and_keeps_its_owner_services_and_time()
    {
        IncidentsStepViewModel fresh = new("queue");
        Assert.AreEqual("Open incidents, high · last 24 hours · expects no results", fresh.Summary);
        Assert.AreEqual(("anyone", "created", true), (fresh.Owner.Value, fresh.TimeOf.Value, fresh.HasTimeOf));
        Assert.AreEqual("Anyone|Unassigned|Me", string.Join('|', fresh.Owner.Choices.Select(choice => choice.Text)));
        Assert.AreEqual("Created|Last updated", string.Join('|', fresh.TimeOf.Choices.Select(choice => choice.Text)));
        Assert.AreEqual(
            "Any|Endpoint|Identity|Cloud Apps|Office 365|XDR|Entra ID Protection|App Governance|DLP|Defender for Cloud|Sentinel|Insider Risk",
            string.Join('|', fresh.Sources.Choices.Select(choice => choice.Text)));
        Assert.AreEqual(("Owner: Me", "Service sources: Sentinel"), (fresh.Owner.Choices[2].Spoken, fresh.Sources.Choices[10].Spoken));
        Assert.IsTrue(fresh.Sources.Choices[0].IsOn, "Any is on while no service is.");
        IncidentsStepSettings made = (IncidentsStepSettings)fresh.ToSettings([], "here");
        Assert.AreEqual((IncidentOwner.Anyone, false, false, 0), (made.Owner, made.AnyTime, made.ByUpdated, made.Sources.Count));

        IncidentsStepViewModel written = new(
            "mine",
            new IncidentsStepSettings(new StepBasics("mine", "Mine", null, [], "here"), HuntWindow.LastWeek, null, OpenOnly: false, HuntExpect.Anything)
            {
                Owner = IncidentOwner.Me,
                ByUpdated = true,
                Sources = ["endpoint", "sentinel"],
            });
        Assert.AreEqual("All incidents, any severity · assigned to me · from Endpoint, Sentinel · updated in the last 7 days", written.Summary);
        Assert.AreEqual(("me", "updated", false), (written.Owner.Value, written.TimeOf.Value, written.Sources.Choices[0].IsOn));
        int changed = 0;
        written.Changed += (_, _) => changed++;
        written.Owner.ChooseCommand.Execute(written.Owner.Choices.Single(choice => choice.Value == "unassigned"));
        written.TimeOf.ChooseCommand.Execute(written.TimeOf.Choices.Single(choice => choice.Value == "created"));
        written.Sources.ToggleCommand.Execute(written.Sources.Choices.Single(choice => choice.Value == "endpoint"));
        Assert.AreEqual("All incidents, any severity · unassigned · from Sentinel · last 7 days", written.Summary);
        IncidentsStepSettings kept = (IncidentsStepSettings)written.ToSettings([], "here");
        Assert.AreEqual((IncidentOwner.Unassigned, false, false, "sentinel", HuntWindow.LastWeek), (kept.Owner, kept.AnyTime, kept.ByUpdated, string.Join(' ', kept.Sources), kept.Window));
        Assert.AreEqual(3, changed, "Each chip pressed changes the step.");
    }

    // Any time is offered while the step reads open incidents: chosen, it hides which time the range
    // is on; the step set to every status in its place falls back to the widest window.
    [TestMethod]
    public void Any_time_is_offered_for_open_incidents_alone_and_hides_which_time_the_range_is_on()
    {
        IncidentsStepViewModel queue = new("queue");
        Assert.AreEqual("1 hour|24 hours|7 days|30 days|Any time", string.Join('|', queue.Window.Choices.Select(choice => choice.Text)));
        List<string> said = [];
        queue.PropertyChanged += (_, e) => said.Add(e.PropertyName!);

        queue.Window.ChooseCommand.Execute(queue.Window.Choices.Single(choice => choice.Value == "any"));

        Assert.IsFalse(queue.HasTimeOf);
        Assert.Contains(nameof(IncidentsStepViewModel.HasTimeOf), said);
        Assert.AreEqual("Open incidents, high · any time · expects no results", queue.Summary);
        IncidentsStepSettings open = (IncidentsStepSettings)queue.ToSettings([], "here");
        Assert.AreEqual((true, HuntWindow.LastMonth, false), (open.AnyTime, open.Window, open.ByUpdated));

        ChoiceRow before = queue.Window;
        queue.Status.ChooseCommand.Execute(queue.Status.Choices.Single(choice => choice.Value == "any"));

        Assert.AreNotSame(before, queue.Window);
        Assert.AreEqual("1 hour|24 hours|7 days|30 days", string.Join('|', queue.Window.Choices.Select(choice => choice.Text)));
        Assert.AreEqual(("30d", true), (queue.Window.Value, queue.HasTimeOf));
        Assert.AreEqual("All incidents, high · last 30 days · expects no results", queue.Summary);

        queue.Window.ChooseCommand.Execute(queue.Window.Choices.Single(choice => choice.Value == "7d"));
        queue.Status.ChooseCommand.Execute(queue.Status.Choices.Single(choice => choice.Value == "open"));
        Assert.AreEqual(("7d", "1 hour|24 hours|7 days|30 days|Any time"), (queue.Window.Value, string.Join('|', queue.Window.Choices.Select(choice => choice.Text))), "A window other than any time stays as it was.");
        Assert.AreEqual("Open incidents, high · last 7 days · expects no results", queue.Summary);

        IncidentsStepViewModel written = new("open", new IncidentsStepSettings(new StepBasics("open", null, null, [], "here"), HuntWindow.LastMonth, "high", OpenOnly: true, HuntExpect.NoRows) { AnyTime = true });
        Assert.AreEqual(("any", false), (written.Window.Value, written.HasTimeOf));
    }

    // The services are chips any number of which may be on: Any turns the rest off, and turning the
    // last one off turns Any on again.
    [TestMethod]
    public void Service_sources_are_chips_any_number_of_which_may_be_on_after_any_for_none_of_them()
    {
        IncidentsStepViewModel queue = new("queue");
        ToggleRow sources = queue.Sources;
        int changed = 0;
        sources.Changed += (_, _) => changed++;

        sources.ToggleCommand.Execute(sources.Choices.Single(choice => choice.Value == "sentinel"));
        sources.ToggleCommand.Execute(sources.Choices.Single(choice => choice.Value == "endpoint"));

        Assert.AreEqual(("endpoint sentinel", false, 2), (string.Join(' ', sources.Values), sources.Choices[0].IsOn, changed), "The values come in the order the chips are.");
        Assert.AreEqual("Endpoint|Sentinel", string.Join('|', sources.Texts));

        sources.ToggleCommand.Execute(sources.Choices[0]);
        Assert.AreEqual((0, true, 3), (sources.Values.Count, sources.Choices[0].IsOn, changed));
        sources.ToggleCommand.Execute(sources.Choices[0]);
        Assert.AreEqual(3, changed, "Any, already on, changes nothing.");

        sources.ToggleCommand.Execute(sources.Choices.Single(choice => choice.Value == "office"));
        sources.ToggleCommand.Execute(sources.Choices.Single(choice => choice.Value == "office"));
        Assert.AreEqual((0, true, 5), (sources.Values.Count, sources.Choices[0].IsOn, changed), "Turning the last one off turns Any on.");

        sources.ToggleCommand.Execute(null);
        sources.ToggleCommand.Execute(new ToggleChoice("sentinel", "Not one of its chips"));
        Assert.AreEqual(5, changed);
        Assert.AreEqual(("Sentinel", "Microsoft Sentinel"), (sources.Choices[10].ToString(), new ToggleRow(new ToggleChoice(string.Empty, "Any"), [new ToggleChoice("sentinel", "Microsoft Sentinel")], ["sentinel", "elsewhere"]).Choices[1].Spoken));
        Assert.AreEqual("sentinel", string.Join(' ', new ToggleRow(new ToggleChoice(string.Empty, "Any"), [new ToggleChoice("sentinel", "Microsoft Sentinel")], ["sentinel", "elsewhere"]).Values), "A value not offered is left out.");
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

    // The ID is entered at Run, so the step is offered the runbook's Incident inputs alone, and
    // keeps the one it has while the runbook still asks for it.
    [TestMethod]
    public void A_read_incident_step_is_offered_the_runbooks_incident_inputs_alone_and_keeps_its_own()
    {
        IncidentReadStepViewModel fresh = Assert.IsInstanceOfType<IncidentReadStepViewModel>(BuilderStepViewModel.New(StepBlock.Of("incident"), "case"));
        fresh.Number = 1;
        Assert.AreEqual((false, true, "No Incident input", "Step 1: Incident input is required. Add an input of type Incident."), (fresh.HasInputs, fresh.NeedsInput, fresh.Summary, fresh.Problem()));
        Assert.IsTrue(fresh.IsCheck && fresh.FindsRows);

        fresh.Ask([new RunInput("device", RunInputKind.Device), new RunInput("case_id", RunInputKind.Incident), new RunInput("merged", RunInputKind.Incident, Optional: true)]);
        Assert.AreEqual(("{case_id} {merged}", "case_id", "Incident ID from {case_id}"), (string.Join(' ', fresh.IncidentInput.Choices.Select(choice => choice.Text)), fresh.Input, fresh.Summary));
        Assert.AreEqual((true, false, null), (fresh.HasInputs, fresh.NeedsInput, fresh.Problem()));
        fresh.IncidentInput.ChooseCommand.Execute(fresh.IncidentInput.Choices[1]);
        Assert.AreEqual("merged", ((IncidentReadStepSettings)fresh.ToSettings([], "here")).Input);

        // Told the same again, nothing moves; the input it had gone, it takes the first left, and with none, none.
        ChoiceRow row = fresh.IncidentInput;
        fresh.Ask([new RunInput("case_id", RunInputKind.Incident), new RunInput("merged", RunInputKind.Incident, Optional: true)]);
        Assert.AreSame(row, fresh.IncidentInput);
        fresh.Ask([new RunInput("case_id", RunInputKind.Incident)]);
        Assert.AreEqual("case_id", fresh.Input);
        fresh.Ask([]);
        Assert.AreEqual((string.Empty, false), (fresh.Input, fresh.HasInputs));

        IncidentReadStepViewModel written = Assert.IsInstanceOfType<IncidentReadStepViewModel>(BuilderStepViewModel.From(new IncidentReadStepSettings(new StepBasics("case", "Triage", null, [], "here"), "case_id")));
        Assert.AreEqual(("Triage", "case_id", "Incident ID from {case_id}"), (written.Name, written.Input, written.Summary));
        written.Ask([new RunInput("case_id", RunInputKind.Incident)]);
        Assert.AreEqual(("case_id", "{case_id}"), (written.Input, written.IncidentInput.Choices.Single().Text));
        Assert.ThrowsExactly<ArgumentNullException>(() => written.Ask(null!));
    }

    [TestMethod]
    public void A_detection_rules_check_starts_on_the_rules_defender_turned_off_and_keeps_what_it_was_given()
    {
        DetectionsStepViewModel fresh = Assert.IsInstanceOfType<DetectionsStepViewModel>(BuilderStepViewModel.New(StepBlock.Of("detections"), "rules"));
        Assert.AreEqual(("Auto-disabled rules", "Auto-disabled Disabled Both"), (fresh.Summary, string.Join(' ', fresh.Status.Choices.Select(choice => choice.Text))));
        Assert.AreEqual("auto-disabled", ((DetectionsStepSettings)fresh.ToSettings([], "here")).Status);
        Assert.IsTrue(fresh.IsCheck && fresh.FindsRows);

        DetectionsStepViewModel written = Assert.IsInstanceOfType<DetectionsStepViewModel>(BuilderStepViewModel.From(new DetectionsStepSettings(new StepBasics("rules", null, null, [], "here"), "disabled")));
        Assert.AreEqual(("disabled", "Disabled rules"), (written.Status.Value, written.Summary));
        written.Status.ChooseCommand.Execute(written.Status.Choices[2]);
        Assert.AreEqual(("any", "Auto-disabled or disabled rules"), (((DetectionsStepSettings)written.ToSettings([], "here")).Status, written.Summary));
    }

    [TestMethod]
    public void A_conditional_access_check_starts_on_a_week_of_changes_in_any_state_and_keeps_what_it_was_given()
    {
        ConditionalAccessStepViewModel fresh = Assert.IsInstanceOfType<ConditionalAccessStepViewModel>(BuilderStepViewModel.New(StepBlock.Of("conditional-access"), "policies"));
        Assert.AreEqual(("Policies created or modified · last 7 days", "All On Report-only Off"), (fresh.Summary, string.Join(' ', fresh.State.Choices.Select(choice => choice.Text))));
        ConditionalAccessStepSettings made = (ConditionalAccessStepSettings)fresh.ToSettings([], "here");
        Assert.AreEqual((HuntWindow.LastWeek, "any"), (made.Window, made.State));
        Assert.IsTrue(fresh.IsCheck && fresh.FindsRows);

        ConditionalAccessStepViewModel written = Assert.IsInstanceOfType<ConditionalAccessStepViewModel>(BuilderStepViewModel.From(new ConditionalAccessStepSettings(new StepBasics("policies", null, null, [], "here"), HuntWindow.LastMonth, "report-only")));
        Assert.AreEqual("Report-only policies created or modified · last 30 days", written.Summary);
        written.State.ChooseCommand.Execute(written.State.Choices.Single(choice => choice.Value == "enabled"));
        Assert.AreEqual("Enabled policies created or modified · last 30 days", written.Summary);
        written.State.ChooseCommand.Execute(written.State.Choices.Single(choice => choice.Value == "disabled"));
        written.Window.ChooseCommand.Execute(written.Window.Choices.Single(choice => choice.Value == "24h"));
        ConditionalAccessStepSettings kept = (ConditionalAccessStepSettings)written.ToSettings([], "here");
        Assert.AreEqual((HuntWindow.LastDay, "disabled", "Disabled policies created or modified · last 24 hours"), (kept.Window, kept.State, written.Summary));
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
        Assert.AreEqual("Step 5: Labels: use at most 10, each up to 255 characters.", raise.Problem());
        raise.Labels = "  device-review   weekly ";

        Assert.IsNull(raise.Problem());
        Assert.AreEqual(("Creates an issue in SOC (Bug)", 6), (raise.Summary, changed));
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
        Assert.AreEqual("Creates an issue in SOC (Task)", fresh.Summary);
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

    // Once the role's policy is read, Maximum says how long it is, a longer duration can't be
    // chosen and its tooltip says why, and one kept from a file that is too long stops the save.
    [TestMethod]
    public async Task A_pim_steps_durations_follow_its_roles_policy_once_read()
    {
        using Demo demo = new();
        PimStepViewModel pim = new("pim", new PimStepRole(PimArea.Entra, "Security Administrator", null, "Checks", "8h")) { Number = 2 };

        Assert.AreEqual("Maximum|1 hour|4 hours|8 hours", Chips(pim));
        Assert.IsTrue(pim.DurationChips.All(chip => chip.CanChoose && chip.Tip is null));
        Assert.IsNull(pim.Problem(), "Nothing is known of the policy yet.");

        await Policy(demo, pim);

        Assert.AreEqual("Maximum (4 hours)|1 hour|4 hours|8 hours", Chips(pim));
        Assert.AreEqual(("Duration: Maximum (4 hours)", true), (pim.DurationChips[0].Spoken, pim.DurationChips[0].CanChoose));
        Assert.AreEqual((false, "Security Administrator allows at most 4 hours."), (pim.DurationChips[3].CanChoose, pim.DurationChips[3].Tip));
        Assert.IsTrue(pim.DurationChips[3].IsChosen, "Kept from the file, though too long.");
        Assert.AreEqual("Step 2: Security Administrator allows at most 4 hours. Select a shorter duration.", pim.Problem());

        pim.DurationChips[1].IsChosen = true;
        pim.DurationChips[3].IsChosen = true;

        Assert.AreEqual(("1h", null), (pim.Duration.Value, pim.Problem()));
        Assert.IsFalse(pim.ShowsTicket);
    }

    // A duration written by hand in a team's file gets a chip of its own, held to the policy as the others are.
    [TestMethod]
    public async Task A_duration_from_a_file_longer_than_the_policy_allows_stops_the_save_before_the_ticket_does()
    {
        using Demo demo = new();
        PimStepViewModel pim = new("pim", new PimStepRole(PimArea.Entra, "User Administrator", null, "Checks", "150m")) { Number = 3 };

        await Policy(demo, pim);

        Assert.AreEqual("Maximum (2 hours)|1 hour|4 hours|8 hours|150m", Chips(pim));
        Assert.AreEqual("User Administrator allows at most 2 hours.", pim.DurationChips[4].Tip);
        Assert.AreEqual("Step 3: User Administrator allows at most 2 hours. Select a shorter duration.", pim.Problem());

        pim.DurationChips[0].IsChosen = true;

        Assert.AreEqual("Step 3: User Administrator requires a ticket number.", pim.Problem());
    }

    // A role that requires ticket information asks for it, and its policy keeps a step without a
    // ticket number from being saved; what PIM's form would refuse of it does too.
    [TestMethod]
    public async Task A_role_that_requires_a_ticket_number_shows_its_boxes_and_is_not_saved_without_one()
    {
        using Demo demo = new();
        PimStepViewModel pim = new("pim") { Number = 2 };
        pim.Use(demo.Lists);
        await demo.Lists.Roles!.WantAsync();

        pim.RoleField.Chosen = pim.RoleField.Choices.Single(choice => choice.Text == "Contributor");
        await demo.Lists.RolePolicy(((PimPick)pim.RoleField.Chosen!.Item!).Standing)!.WantAsync();

        Assert.IsTrue(pim.ShowsTicket);
        Assert.AreEqual("Step 2: Contributor requires a ticket number.", pim.Problem());

        pim.TicketSystem = "Jira";
        Assert.AreEqual("Step 2: Ticket system requires a ticket number.", pim.Problem());

        pim.Ticket = " OPS-123 ";
        Assert.IsNull(pim.Problem());
        PimStepRole role = ((PimStepSettings)pim.ToSettings([], "here")).Role;
        Assert.AreEqual(("OPS-123", "Jira"), (role.Ticket, role.TicketSystem));

        pim.Ticket = "OPS-123\nOPS-124";
        Assert.AreEqual("Step 2: Ticket number must be a single line.", pim.Problem());
    }

    // A step read with ticket information shows it, whatever the policy; one without shows no boxes.
    [TestMethod]
    public void A_step_read_with_ticket_information_shows_its_boxes()
    {
        PimStepViewModel kept = new("kept", new PimStepRole(PimArea.Azure, "Contributor", null, "Deploy", null, "OPS-123"));
        PimStepViewModel none = new("none", new PimStepRole(PimArea.Azure, "Contributor", null, "Deploy", null));

        Assert.AreEqual((true, "OPS-123", string.Empty), (kept.ShowsTicket, kept.Ticket, kept.TicketSystem));
        Assert.IsFalse(none.ShowsTicket);
        Assert.IsNull(((PimStepSettings)none.ToSettings([], "here")).Role.Ticket);
    }

    // What a run does at a role that requires approval is said under the role before the runbook
    // is saved, with what else PIM checks.
    [TestMethod]
    public async Task A_role_that_requires_approval_says_what_a_run_does_at_the_step()
    {
        using Demo demo = new();
        PimStepViewModel pim = new("pim", new PimStepRole(PimArea.Azure, "Owner", "sub-contoso-platform-prod", "Checks", null)) { Number = 2 };

        await Policy(demo, pim);

        Assert.AreEqual(
            "Owner requires approval from Contoso Security Leads. When the step runs, it sends the request and fails until it's approved, and the steps after it are skipped. Once it's approved, select Re-run failed steps."
            + "|Owner requires MFA. If the request is rejected, sign in again with MFA.",
            string.Join('|', pim.Notes));
        Assert.IsTrue(pim.HasNotes);
        Assert.IsNull(pim.Problem(), "Approval is said, not refused.");
    }

    // A policy that couldn't be read is said under the role and stops nothing: the step checks it
    // when it runs. Once the person signs in it is read again.
    [TestMethod]
    public async Task A_role_whose_policy_could_not_be_read_says_so_stops_nothing_and_is_read_again()
    {
        using Demo demo = new();
        bool broken = true;
        ProfileSession session = demo.Session;
        BuilderLists lists = new(
            roles: token => BuilderReads.RolesAsync(session.Pim, token),
            policies: (role, token) => BuilderReads.RolePolicyAsync(session.Pim, broken ? role with { RoleId = "not-an-id" } : role, token));
        PimStepViewModel pim = new("pim", new PimStepRole(PimArea.Entra, "Security Administrator", null, "Checks", "8h")) { Number = 2 };
        pim.Use(lists);
        await lists.Roles!.WantAsync();
        Standing role = ((PimPick)pim.RoleField.Chosen!.Item!).Standing;
        await lists.RolePolicy(role)!.WantAsync();

        Assert.IsNull(pim.Policy);
        StringAssert.StartsWith(pim.Notes.Single(), "Couldn't read the PIM settings for Security Administrator: ", StringComparison.Ordinal);
        StringAssert.EndsWith(pim.Notes.Single(), " The duration and ticket number are checked when the step runs.", StringComparison.Ordinal);
        Assert.IsNull(pim.Problem());
        Assert.AreEqual("Maximum|1 hour|4 hours|8 hours", Chips(pim));

        broken = false;
        lists.ReadMicrosoftAgain();
        await lists.RolePolicy(role)!.WantAsync();

        Assert.IsNotNull(pim.Policy);
        Assert.AreEqual("Step 2: Security Administrator allows at most 4 hours. Select a shorter duration.", pim.Problem());
    }

    // The policy read from the open profile is not the one a runbook set to another runs against.
    [TestMethod]
    public async Task The_open_profiles_policy_is_not_held_against_a_runbook_set_to_another_profile()
    {
        using Demo demo = new();
        PimStepViewModel pim = new("pim", new PimStepRole(PimArea.Entra, "Security Administrator", null, "Checks", "8h")) { Number = 2 };
        await Policy(demo, pim);

        pim.RunsOn("contoso-demo-cli");

        Assert.AreEqual((null, false), (pim.Policy, pim.HasNotes));
        Assert.AreEqual("Maximum|1 hour|4 hours|8 hours", Chips(pim));
        Assert.IsNull(pim.Problem());

        pim.RunsOn(null);

        Assert.IsNotNull(pim.Policy);
    }

    // What PIM's form refuses of a reason keeps the runbook from being saved.
    [TestMethod]
    [DataRow("Morning\tchecks", "Step 2: Reason must be a single line.")]
    [DataRow("long", "Step 2: Reason must be 500 characters or fewer.")]
    public void A_reason_pim_would_refuse_stops_the_save(string reason, string problem)
    {
        PimStepViewModel pim = new("pim", new PimStepRole(PimArea.Entra, "Security Reader", null, reason == "long" ? new string('x', 501) : reason, null)) { Number = 2 };

        Assert.AreEqual(problem, pim.Problem());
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
        Assert.AreEqual("Sign in to load this list.", signIn.ProfileField.StatusText);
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
    public void Without_a_jira_site_every_pick_of_a_jira_step_says_where_to_add_one()
    {
        JiraIssueStepViewModel raise = new("raise");
        JiraRecordStepViewModel record = new("jira");

        // Before the builder gives it the lists, an issue type waits for its project.
        Assert.AreEqual("Select a project first.", raise.TypeField.StatusText);

        raise.Use(new BuilderLists());

        // With no site there is no project to select first.
        Assert.AreEqual("Add a Jira site in Settings to load this list.", record.IssueField.StatusText);
        Assert.AreEqual(("Add a Jira site in Settings to load this list.", "Add a Jira site in Settings to load this list."), (raise.ProjectField.StatusText, raise.TypeField.StatusText));
        Assert.AreEqual(("Select a project", "Select an issue", true), (raise.ProjectField.Prompt, record.IssueField.Prompt, raise.ProjectField.ShowsPrompt));
    }

    // A step just added on a site with one project has nothing to choose between, and Task is
    // only the type to start on where the project has it.
    [TestMethod]
    public void A_new_jira_issue_step_takes_the_only_project_and_an_issue_type_that_project_has()
    {
        BuilderLists lists = Lists(projects: [Project("SOC")], types: _ => [Kind("Bug"), Kind("Incident")]);
        JiraIssueStepViewModel raise = Assert.IsInstanceOfType<JiraIssueStepViewModel>(BuilderStepViewModel.New(StepBlock.Of("jira-issue"), "raise"));
        raise.Number = 2;

        raise.Use(lists);

        Assert.AreEqual(("SOC", "Bug", null, string.Empty), (raise.Project, raise.Type, raise.Problem(), raise.Warning));
        Assert.AreEqual("Creates an issue in SOC (Bug)", raise.Summary);
    }

    [TestMethod]
    public void A_new_jira_issue_step_with_projects_to_choose_between_takes_none_and_starts_on_task()
    {
        BuilderLists lists = Lists(projects: [Project("OPS"), Project("SOC")], types: _ => [Kind("Task"), Kind("Bug")]);
        JiraIssueStepViewModel raise = Assert.IsInstanceOfType<JiraIssueStepViewModel>(BuilderStepViewModel.New(StepBlock.Of("jira-issue"), "raise"));
        raise.Number = 2;

        raise.Use(lists);

        Assert.AreEqual((string.Empty, "Task", "Step 2: Project is required.", true), (raise.Project, raise.Type, raise.Problem(), raise.ProjectField.ShowsPrompt));

        raise.ProjectField.Chosen = raise.ProjectField.Choices[1];

        Assert.AreEqual(("SOC", "Task", null), (raise.Project, raise.Type, raise.Problem()));
    }

    // Written by hand or made on another site, the type is the runbook's own: it is kept, and the
    // runbook can't be saved to fail at every run. A project picked here takes a type of its own.
    [TestMethod]
    public void An_issue_type_the_project_does_not_have_stops_the_save_until_a_type_or_another_project_is_picked()
    {
        BuilderLists lists = Lists(
            projects: [Project("OPS"), Project("SOC")],
            types: project => project == "SOC" ? [Kind("Task"), Kind("Incident")] : [Kind("Change"), Kind("Problem")]);
        JiraIssueStepViewModel raise = new("raise", new JiraIssueStepSettings(new StepBasics("raise", "Raise", null, [], "here"), "soc", "Epic", null)) { Number = 3 };
        int rechecked = 0;
        raise.Rechecked += (_, _) => rechecked++;

        raise.Use(lists);

        Assert.AreEqual(("Epic", "Step 3: SOC has no issue type Epic. Select another issue type."), (raise.Type, raise.Problem()));
        Assert.AreEqual(("Issue type: Not an issue type in this project", true), (raise.Warning, raise.HasWarning));
        Assert.IsGreaterThan(0, rechecked, "The page is told to look again once the types are read.");

        raise.TypeField.Chosen = raise.TypeField.Choices.Single(choice => choice.Value == "Incident");

        Assert.AreEqual(("Incident", null, string.Empty), (raise.Type, raise.Problem(), raise.Warning));

        // OPS has no Incident and no Task: its first type.
        raise.ProjectField.Chosen = raise.ProjectField.Choices.Single(choice => choice.Value == "OPS");

        Assert.AreEqual(("OPS", "Change", null), (raise.Project, raise.Type, raise.Problem()));

        // SOC has no Change: Task, which it has.
        raise.ProjectField.Chosen = raise.ProjectField.Choices.Single(choice => choice.Value == "SOC");

        Assert.AreEqual(("SOC", "Task", null), (raise.Project, raise.Type, raise.Problem()));
    }

    // A type the project has is kept when the project is picked, and one whose list could not be
    // read is never said to be missing.
    [TestMethod]
    public void An_issue_type_is_left_alone_when_the_project_has_it_or_its_types_could_not_be_read()
    {
        BuilderLists lists = Lists(projects: [Project("OPS"), Project("SOC")], types: project => project == "SOC" ? [Kind("Task"), Kind("Incident")] : null);
        JiraIssueStepViewModel raise = new("raise", new JiraIssueStepSettings(new StepBasics("raise", "Raise", null, [], "here"), "OPS", "Incident", null)) { Number = 3 };

        raise.Use(lists);

        Assert.AreEqual(("Incident", null, string.Empty), (raise.Type, raise.Problem(), raise.Warning));
        Assert.StartsWith("Couldn't load the list: ", raise.TypeField.StatusText);

        raise.ProjectField.Chosen = raise.ProjectField.Choices.Single(choice => choice.Value == "SOC");

        Assert.AreEqual(("SOC", "Incident", null), (raise.Project, raise.Type, raise.Problem()));
    }

    // A manual check's instructions are the team's own words, required, and its link an https address
    // or nothing; its card's line is the first line of what it asks.
    [TestMethod]
    public void A_manual_check_needs_instructions_takes_an_https_link_or_none_and_is_read_back_as_written()
    {
        ManualStepViewModel manual = Assert.IsInstanceOfType<ManualStepViewModel>(BuilderStepViewModel.New(StepBlock.Of("manual"), "manual"));
        manual.Number = 3;
        Assert.AreEqual(("Manual check", "No instructions", true, false), (manual.Title, manual.Summary, manual.IsCheck, manual.FindsRows));
        Assert.AreEqual("Step 3: Instructions is required.", manual.Problem());
        int changed = 0;
        manual.Changed += (_, _) => changed++;

        manual.Instructions = "\n  Open the SOC mailbox.  \r\nReview new reports.\n";
        Assert.AreEqual((null, "Open the SOC mailbox."), (manual.Problem(), manual.Summary));

        manual.Link = "http://contoso.sharepoint.com/sites/soc";
        Assert.AreEqual("Step 3: Link must be an https address, such as https://contoso.sharepoint.com/sites/soc.", manual.Problem());
        manual.Link = "https://avery:secret@contoso.sharepoint.com/sites/soc";
        Assert.AreEqual("Step 3: Link must be an https address, such as https://contoso.sharepoint.com/sites/soc.", manual.Problem());
        manual.Link = " https://contoso.sharepoint.com/sites/soc ";
        Assert.IsNull(manual.Problem());

        ManualStepSettings settings = (ManualStepSettings)manual.ToSettings([], "here");
        Assert.AreEqual(("\n  Open the SOC mailbox.  \nReview new reports.\n", "https://contoso.sharepoint.com/sites/soc"), (settings.Instructions, settings.Link?.AbsoluteUri), "Kept as typed, its line breaks \\n.");
        Assert.IsGreaterThanOrEqualTo(4, changed);

        ManualStepViewModel back = Assert.IsInstanceOfType<ManualStepViewModel>(BuilderStepViewModel.From(settings));
        Assert.AreEqual((settings.Instructions, "https://contoso.sharepoint.com/sites/soc"), (back.Instructions, back.Link));

        manual.Instructions = "Bell\u0007";
        Assert.AreEqual("Step 3: Instructions must be up to 2,000 characters, with no control characters.", manual.Problem());
        manual.Instructions = new string('x', ManualStep.LongestInstructions + 1);
        Assert.AreEqual("Step 3: Instructions must be up to 2,000 characters, with no control characters.", manual.Problem());
        manual.Instructions = "Look.";
        manual.Link = "  ";
        Assert.AreEqual((null, null), (manual.Problem(), ((ManualStepSettings)manual.ToSettings([], "here")).Link));
    }

    // A comment's own text may name the runbook's inputs; with the results left out, it is all there is.
    [TestMethod]
    public void A_comment_step_takes_its_own_text_and_whether_the_results_go_with_it()
    {
        JiraRecordStepViewModel record = new("jira", "ops-1") { Number = 4 };
        Assert.AreEqual((string.Empty, "include", false), (record.Comment, record.Results.Value, record.HasPlaceholders));
        int changed = 0;
        record.Changed += (_, _) => changed++;

        record.Comment = "Checked {device} for {runbook}.";
        Assert.AreEqual("Step 4: Comment uses {device}, which isn't an input of this runbook. Available placeholders: {date}, {runbook}.", record.Problem());

        record.Ask("Device", [new RunInput("device", RunInputKind.Device)]);
        Assert.AreEqual((null, "Placeholders: {device}, {date}, {runbook}", true), (record.Problem(), record.PlaceholdersText, record.HasPlaceholders));

        record.Comment = "Bell\u0007";
        Assert.AreEqual("Step 4: Comment must be up to 10,000 characters, with no control characters.", record.Problem());

        record.Comment = "  ";
        record.Results.Choices.Single(choice => choice.Value == "omit").IsChosen = true;
        Assert.AreEqual("Step 4: Comment is required when check results aren't included.", record.Problem());

        record.Comment = "Line one\r\nLine two";
        JiraStepSettings settings = (JiraStepSettings)record.ToSettings(["checks"], "here");
        Assert.AreEqual(("OPS-1", "Line one\nLine two", false), (settings.Issue, settings.Comment, settings.Results));
        Assert.IsGreaterThanOrEqualTo(4, changed);

        JiraRecordStepViewModel back = Assert.IsInstanceOfType<JiraRecordStepViewModel>(BuilderStepViewModel.From(settings));
        Assert.AreEqual(("Line one\nLine two", "omit"), (back.Comment, back.Results.Value));
        Assert.IsNull(((JiraStepSettings)new JiraRecordStepViewModel("jira", "OPS-1").ToSettings(["checks"], "here")).Comment);
    }

    // The summary box says what an empty summary sends, and the preview what the issue will be called.
    [TestMethod]
    public void A_new_issue_s_summary_is_previewed_with_each_input_as_its_placeholder()
    {
        JiraIssueStepViewModel raise = new("raise") { Number = 3 };
        Assert.AreEqual(("Optional", false), (raise.SummaryHint, raise.HasSummaryPreview));

        raise.Ask("Look into a device", [new RunInput("device", RunInputKind.Device)]);
        Assert.AreEqual(("Look into a device", true), (raise.SummaryHint, raise.HasSummaryPreview));
        Assert.AreEqual("Preview: Look into a device ({device}), {date}", raise.SummaryPreview);

        raise.IssueSummary = "Investigate {device}";
        Assert.AreEqual("Preview: Investigate {device}, {date}", raise.SummaryPreview);

        raise.Once.Choices.Single(choice => choice.Value == "open").IsChosen = true;
        Assert.AreEqual("Preview: Investigate {device}", raise.SummaryPreview);

        // With the lists, the day is the clock's.
        raise.Use(Lists(clock: new FakeTimeProvider(PimPages.Morning)));
        raise.Once.Choices.Single(choice => choice.Value == "day").IsChosen = true;
        Assert.AreEqual("Preview: Investigate {device}, 2026-12-15", raise.SummaryPreview);
    }

    // A note goes in the description, or a comment: the summary is one line, and its preview never
    // names one among what was given.
    [TestMethod]
    public void A_note_is_a_placeholder_of_a_comment_and_a_description_but_never_of_a_summary()
    {
        RunInput[] inputs = [new RunInput("device", RunInputKind.Device), new RunInput("handover", RunInputKind.Note)];
        JiraRecordStepViewModel record = new("jira", "OPS-1") { Number = 2, Comment = "Handover:\n{handover}" };
        record.Ask("Device", inputs);
        Assert.AreEqual((null, "Placeholders: {device}, {handover}, {date}, {runbook}"), (record.Problem(), record.PlaceholdersText));

        JiraIssueStepViewModel raise = new("raise") { Number = 3, Project = "SOC" };
        raise.Ask("Look into a device", inputs);
        Assert.AreEqual("Preview: Look into a device ({device}), {date}", raise.SummaryPreview);

        raise.IssueDescription = "Handover:\n{handover}";
        Assert.IsNull(raise.Problem());
        raise.IssueSummary = "Handover {handover}";
        Assert.AreEqual("Step 3: Summary can't use {handover}, which is a note. Use it in the description.", raise.Problem());
        raise.IssueSummary = "Handover {devise}";
        Assert.AreEqual("Step 3: Summary uses {devise}, which isn't an input of this runbook. Available placeholders: {device}, {date}, {runbook}.", raise.Problem());
    }

    [TestMethod]
    public void A_new_issue_s_summary_and_description_are_checked_as_they_are_typed()
    {
        JiraIssueStepViewModel raise = new("raise") { Number = 3, Project = "SOC" };
        raise.Ask("Device", [new RunInput("device", RunInputKind.Device)]);

        raise.IssueSummary = "Bell\u0007";
        Assert.AreEqual("Step 3: Summary must be one line of up to 255 characters.", raise.Problem());
        raise.IssueSummary = new string('s', 256);
        Assert.AreEqual("Step 3: Summary must be one line of up to 255 characters.", raise.Problem());
        raise.IssueSummary = "On {devise}";
        Assert.AreEqual("Step 3: Summary uses {devise}, which isn't an input of this runbook. Available placeholders: {device}, {date}, {runbook}.", raise.Problem());
        raise.IssueSummary = "   ";
        Assert.IsNull(raise.Problem());

        raise.IssueDescription = new string('d', 10_001);
        Assert.AreEqual("Step 3: Description must be up to 10,000 characters, with no control characters.", raise.Problem());
        raise.IssueDescription = "For {ip}";
        Assert.AreEqual("Step 3: Description uses {ip}, which isn't an input of this runbook. Available placeholders: {device}, {date}, {runbook}.", raise.Problem());
        raise.IssueDescription = "For {device}";
        Assert.IsNull(raise.Problem());
    }

    // Everything the step holds is written back, and read back the same.
    [TestMethod]
    public void A_new_issue_s_own_fields_are_written_and_read_back_the_same()
    {
        JiraIssueStepSettings written = new(new StepBasics("raise", "Raise", null, ["fixes"], "here"), "SOC", "Bug", ["device-review"])
        {
            Summary = "Investigate {device}",
            Description = "Line one\nLine two",
            Results = false,
            Once = JiraOnce.WhileOpen,
            Priority = "High",
            Assignee = "712020:aaaaaaaa-0000-0000-0000-0000000000a2",
            AssigneeName = "Sam Patel",
        };

        JiraIssueStepViewModel raise = Assert.IsInstanceOfType<JiraIssueStepViewModel>(BuilderStepViewModel.From(written));
        JiraIssueStepSettings again = (JiraIssueStepSettings)raise.ToSettings(["fixes"], "here");

        Assert.AreEqual(("Investigate {device}", "Line one\nLine two", "omit", "open"), (raise.IssueSummary, raise.IssueDescription, raise.Results.Value, raise.Once.Value));
        Assert.AreEqual(("High", "Sam Patel"), (raise.PriorityField.Chosen?.Text, raise.AssigneeField.Chosen?.Text));
        Assert.AreEqual(written with { Basics = again.Basics, Labels = null }, again with { Labels = null });
        Assert.AreEqual("device-review", string.Join(' ', again.Labels!));

        // Me and unassigned are words of their own: no name is kept with them.
        raise.AssigneeField.Chosen = raise.AssigneeField.Choices.Single(choice => choice.Value == "me");
        Assert.AreEqual(("me", null), (((JiraIssueStepSettings)raise.ToSettings(["fixes"], "here")).Assignee, ((JiraIssueStepSettings)raise.ToSettings(["fixes"], "here")).AssigneeName));
        raise.AssigneeField.Chosen = raise.AssigneeField.Choices.Single(choice => choice.Text == "Automatic");
        Assert.AreEqual((null, null), (((JiraIssueStepSettings)raise.ToSettings(["fixes"], "here")).Assignee, ((JiraIssueStepSettings)raise.ToSettings(["fixes"], "here")).AssigneeName));
    }

    [TestMethod]
    public void A_new_issue_step_starts_with_the_results_once_a_day_and_the_project_s_own_priority_and_assignee()
    {
        JiraIssueStepViewModel raise = new("raise");

        Assert.AreEqual(("include", "day", "Project default", "Automatic"), (raise.Results.Value, raise.Once.Value, raise.PriorityField.Chosen?.Text, raise.AssigneeField.Chosen?.Text));
        Assert.AreEqual("Automatic Unassigned Me", string.Join(' ', raise.AssigneeField.Choices.Select(choice => choice.Text)));
        Assert.AreEqual(("Select a project first.", "Select a project and an issue type first."), (raise.AssigneeField.StatusText, raise.PriorityField.StatusText));
        Assert.AreEqual("Check results: Include", raise.Results.Choices.Single(choice => choice.IsChosen).Spoken);
        Assert.AreEqual("Create: Once a day", raise.Once.Choices.Single(choice => choice.IsChosen).Spoken);
    }

    // The issue type's create screen gives the priorities, Project default saying which is the project's own.
    [TestMethod]
    public void The_priorities_are_the_issue_type_s_and_a_priority_it_lacks_stops_the_save()
    {
        BuilderLists lists = Lists(projects: [Project("SOC")], types: _ => [Kind("Task"), Kind("Incident")], screens: (_, _) => Screen());
        JiraIssueStepViewModel raise = new("raise", new JiraIssueStepSettings(new StepBasics("raise", "Raise", null, [], "here"), "SOC", "Task", null) { Priority = "Urgent" }) { Number = 3 };

        raise.Use(lists);

        Assert.AreEqual("Project default (Medium)|High|Medium|Low|Urgent", string.Join('|', raise.PriorityField.Choices.Select(choice => choice.Detail.Length > 0 && choice.Text == "Project default" ? $"{choice.Text} ({choice.Detail})" : choice.Text)));
        Assert.AreEqual("Step 3: Task in SOC has no priority Urgent. Available priorities: High, Medium, Low. Set the step's priority to one of these in the builder or the runbook file.", raise.Problem());
        Assert.IsTrue(raise.PriorityField.IsMissing);

        raise.PriorityField.Chosen = raise.PriorityField.Choices.Single(choice => choice.Text == "High");

        Assert.AreEqual(("High", null), (raise.Priority, raise.Problem()));
    }

    // A type that requires a field a runbook can't set would fail every run: the step says so before it is saved.
    [TestMethod]
    public void An_issue_type_that_requires_a_field_a_runbook_cannot_set_stops_the_save()
    {
        BuilderLists lists = Lists(projects: [Project("SOC")], types: _ => [Kind("Task"), Kind("Incident")], screens: (_, type) => type == "Incident" ? Screen(new JiraField("customfield_10001", "Team", true, false, "team", [])) : Screen());
        JiraIssueStepViewModel raise = new("raise", new JiraIssueStepSettings(new StepBasics("raise", "Raise", null, [], "here"), "SOC", "Incident", null)) { Number = 3 };

        raise.Use(lists);

        Assert.AreEqual("Step 3: Incident in SOC requires Team, which a runbook can't set. Select another issue type, or make Team optional in Jira.", raise.Problem());

        raise.TypeField.Chosen = raise.TypeField.Choices.Single(choice => choice.Value == "Task");

        Assert.IsNull(raise.Problem());
    }

    // People who can be assigned come after Automatic, Unassigned and Me; one kept who isn't among them stops the save.
    [TestMethod]
    public void The_assignee_is_picked_from_the_people_who_can_be_assigned_and_one_who_cannot_stops_the_save()
    {
        PickOption sam = new("712020:aaaaaaaa-0000-0000-0000-0000000000a2", "Sam Patel", "sam.patel@contoso.example", new JiraPerson("712020:aaaaaaaa-0000-0000-0000-0000000000a2", "Sam Patel", "sam.patel@contoso.example"));
        BuilderLists lists = Lists(projects: [Project("SOC")], types: _ => [Kind("Task")], screens: (_, _) => Screen(), people: _ => new PickRead([sam]));
        JiraIssueStepViewModel raise = new("raise", new JiraIssueStepSettings(new StepBasics("raise", "Raise", null, [], "here"), "SOC", "Task", null) { Assignee = "712020:aaaaaaaa-0000-0000-0000-0000000000a7", AssigneeName = "Morgan Ellis" }) { Number = 3 };

        raise.Use(lists);

        Assert.AreEqual("Automatic|Unassigned|Me|Sam Patel|Morgan Ellis", string.Join('|', raise.AssigneeField.Choices.Select(choice => choice.Text)));
        Assert.AreEqual("Step 3: The assignee can't be assigned issues in SOC. Select another assignee.", raise.Problem());

        raise.AssigneeField.Chosen = raise.AssigneeField.Choices.Single(choice => choice.Text == "Sam Patel");

        Assert.AreEqual(("712020:aaaaaaaa-0000-0000-0000-0000000000a2", "Sam Patel", null), (raise.Assignee, raise.AssigneeName, raise.Problem()));
    }

    // Another type reads its own priorities, and another project its own people: a value the new
    // one lacks is not kept as if it were fine.
    [TestMethod]
    public void Changing_the_project_or_the_type_reads_their_lists_and_a_value_they_lack_stops_the_save()
    {
        JiraFieldValue[] two = [new("2", "High"), new("4", "Low")];
        JiraCreateScreen bug = new(
        [
            new JiraField("summary", "Summary", true, false, "string", []),
            new JiraField("description", "Description", false, false, "string", []),
            new JiraField("assignee", "Assignee", false, false, "user", []),
            new JiraField("labels", "Labels", false, false, "array", []),
            new JiraField("priority", "Priority", false, true, "priority", two),
        ]);
        PickOption sam = new("712020:aaaaaaaa-0000-0000-0000-0000000000a2", "Sam Patel", string.Empty, new JiraPerson("712020:aaaaaaaa-0000-0000-0000-0000000000a2", "Sam Patel", null));
        PickOption jordan = new("712020:aaaaaaaa-0000-0000-0000-0000000000a5", "Jordan Lee", string.Empty, new JiraPerson("712020:aaaaaaaa-0000-0000-0000-0000000000a5", "Jordan Lee", null));
        BuilderLists lists = Lists(
            projects: [Project("OPS"), Project("SOC")],
            types: _ => [Kind("Task"), Kind("Bug")],
            screens: (_, type) => type == "Bug" ? bug : Screen(),
            people: project => new PickRead(project == "SOC" ? [sam] : [jordan]));
        JiraIssueStepViewModel raise = new("raise", new JiraIssueStepSettings(new StepBasics("raise", "Raise", null, [], "here"), "SOC", "Task", null) { Priority = "Medium" }) { Number = 3 };
        raise.Use(lists);
        raise.AssigneeField.Chosen = raise.AssigneeField.Choices.Single(choice => choice.Text == "Sam Patel");
        Assert.IsNull(raise.Problem());

        raise.TypeField.Chosen = raise.TypeField.Choices.Single(choice => choice.Value == "Bug");

        Assert.AreSame(lists.Priorities("SOC", "Bug"), raise.PriorityField.List);
        Assert.AreEqual("Step 3: Bug in SOC has no priority Medium. Available priorities: High, Low. Set the step's priority to one of these in the builder or the runbook file.", raise.Problem());
        raise.PriorityField.Chosen = raise.PriorityField.Choices.Single(choice => choice.Text == "Low");
        Assert.IsNull(raise.Problem());

        raise.ProjectField.Chosen = raise.ProjectField.Choices.Single(choice => choice.Value == "OPS");

        Assert.AreSame(lists.Assignees("OPS"), raise.AssigneeField.List);
        Assert.AreEqual(("Sam Patel", "Step 3: The assignee can't be assigned issues in OPS. Select another assignee."), (raise.AssigneeField.Chosen?.Text, raise.Problem()));
        Assert.AreEqual("Can't be assigned issues in this project", raise.AssigneeField.Chosen?.Detail);
    }

    // A list cut short by the most the app reads can't say who is missing from it.
    [TestMethod]
    public void An_assignee_is_never_said_to_be_missing_from_a_list_that_was_cut_short()
    {
        BuilderLists lists = Lists(projects: [Project("SOC")], types: _ => [Kind("Task")], screens: (_, _) => Screen(), people: _ => new PickRead([], "Showing the first 500 people who can be assigned."));
        JiraIssueStepViewModel raise = new("raise", new JiraIssueStepSettings(new StepBasics("raise", "Raise", null, [], "here"), "SOC", "Task", null) { Assignee = "712020:aaaaaaaa-0000-0000-0000-0000000000a7", AssigneeName = "Morgan Ellis" }) { Number = 3 };

        raise.Use(lists);

        Assert.AreEqual((null, false), (raise.Problem(), raise.AssigneeField.IsMissing));
    }

    // The demo's SOC Incident requires a team, its priorities have Medium for their default, and its people can be assigned.
    [TestMethod]
    public async Task On_the_demo_site_an_incident_in_soc_cannot_be_raised_and_a_task_takes_a_priority_and_a_person()
    {
        using Demo demo = new(jira: true);
        JiraIssueStepViewModel raise = new("raise", new JiraIssueStepSettings(new StepBasics("raise", "Raise", null, [], "here"), "SOC", "Incident", null)) { Number = 2 };
        raise.Use(demo.Lists);
        await demo.Lists.Priorities("SOC", "Incident")!.WantAsync();

        Assert.AreEqual("Step 2: Incident in SOC requires Team, which a runbook can't set. Select another issue type, or make Team optional in Jira.", raise.Problem());

        raise.Type = "Task";
        await demo.Lists.Priorities("SOC", "Task")!.WantAsync();
        await demo.Lists.Assignees("SOC")!.WantAsync();
        raise.PriorityField.Chosen = raise.PriorityField.Choices.Single(choice => choice.Text == "High");
        raise.AssigneeField.Chosen = raise.AssigneeField.Choices.Single(choice => choice.Text == "Sam Patel");

        Assert.AreEqual(("High", "712020:aaaaaaaa-0000-0000-0000-0000000000a2", null), (raise.Priority, raise.Assignee, raise.Problem()));
        Assert.AreEqual("Automatic Unassigned Me Avery Quinn Sam Patel Samira Khan Robin Shaw", string.Join(' ', raise.AssigneeField.Choices.Select(choice => choice.Text)));
        Assert.AreEqual("Medium", raise.PriorityField.Choices[0].Detail);
    }

    // Left to the profile's own workspace on a profile that has none, the check would fail at every run.
    [TestMethod]
    public void A_stale_tables_check_cannot_be_left_to_the_profiles_workspace_on_a_profile_without_one()
    {
        BuilderLists lists = Lists(workspaces: [Space("law-a"), Space("law-b")]);
        IngestionStepViewModel tables = new("tables", new IngestionStepSettings(new StepBasics("tables", null, null, [], "here"), null, 30, 24)) { Number = 2 };

        Assert.AreEqual(("Profile default", null), (tables.WorkspaceField.Chosen!.Text, tables.Problem()));

        tables.Use(lists);

        Assert.AreEqual("Step 2: Workspace is required. This profile has no default workspace.", tables.Problem());
        Assert.AreEqual(("law-a|law-b", null, true), (string.Join('|', tables.WorkspaceField.Choices.Select(choice => choice.Text)), tables.WorkspaceField.Chosen, tables.WorkspaceField.ShowsPrompt));

        tables.WorkspaceField.Chosen = tables.WorkspaceField.Choices[1];

        Assert.AreEqual(("law-b", null, "No data for 24 hours, last 30 days · in law-b"), (tables.Workspace, tables.Problem(), tables.Summary));
    }

    [TestMethod]
    public void A_new_stale_tables_check_takes_the_only_workspace_when_the_profile_has_none_of_its_own()
    {
        IngestionStepViewModel alone = Assert.IsInstanceOfType<IngestionStepViewModel>(BuilderStepViewModel.New(StepBlock.Of("ingestion"), "tables"));
        IngestionStepViewModel written = new("written", new IngestionStepSettings(new StepBasics("written", null, null, [], "here"), null, 30, 24));

        alone.Use(Lists(workspaces: [Space("law-a")]));
        written.Use(Lists(workspaces: [Space("law-a")]));

        Assert.AreEqual(("law-a", null), (alone.Workspace, alone.Problem()));
        Assert.AreEqual(string.Empty, written.Workspace, "A step read from a runbook is never changed for being opened.");
    }

    // The profile's own workspace is named, by its name once the list that has it is read, so
    // Profile default says where the check will run.
    [TestMethod]
    public void On_a_profile_with_a_workspace_of_its_own_profile_default_names_it()
    {
        BuilderLists lists = Lists(workspaces: [Space("law-a"), Space("law-soc")], workspace: "/subscriptions/0000/resourceGroups/rg-soc/providers/Microsoft.OperationalInsights/workspaces/law-soc");
        IngestionStepViewModel tables = Assert.IsInstanceOfType<IngestionStepViewModel>(BuilderStepViewModel.New(StepBlock.Of("ingestion"), "tables"));

        tables.Use(lists);

        Assert.AreEqual(("Profile default", "law-soc", string.Empty, null), (tables.WorkspaceField.Chosen!.Text, tables.WorkspaceField.Chosen.Detail, tables.Workspace, tables.Problem()));
        Assert.AreEqual("Profile default|law-a|law-soc", string.Join('|', tables.WorkspaceField.Choices.Select(choice => choice.Text)));
    }

    // The lists are the open profile's. A runbook whose sign-in names another profile is judged
    // against nothing: no value is called missing, none is taken, and each list says whose it is.
    [TestMethod]
    public void Of_a_runbook_that_runs_on_another_profile_nothing_is_called_missing_and_each_list_says_whose_it_is()
    {
        BuilderLists lists = Lists(workspaces: [Space("law-a")], open: "soc");
        IngestionStepViewModel tables = Assert.IsInstanceOfType<IngestionStepViewModel>(BuilderStepViewModel.New(StepBlock.Of("ingestion"), "tables"));
        HuntStepViewModel hunt = new("hunt") { Name = "Hunt", Query = "Heartbeat", Workspace = "law-lab" };
        tables.RunsOn("lab");
        hunt.RunsOn("lab");

        tables.Use(lists);
        hunt.Use(lists);

        Assert.AreEqual((string.Empty, "Profile default", string.Empty, null), (tables.Workspace, tables.WorkspaceField.Chosen!.Text, tables.WorkspaceField.Chosen.Detail, tables.Problem()));
        Assert.AreEqual("Read from soc. This runbook runs on lab.", tables.WorkspaceField.StatusText);
        Assert.AreEqual(("law-lab", string.Empty, string.Empty), (hunt.WorkspaceField.Chosen!.Text, hunt.WorkspaceField.Chosen.Detail, hunt.Warning));

        // Set to the open profile, or to any, the lists are its own again.
        hunt.RunsOn("soc");
        tables.RunsOn(null);

        Assert.AreEqual(("Not found on this profile", "Workspace: Not found on this profile", string.Empty), (hunt.WorkspaceField.Chosen!.Detail, hunt.Warning, hunt.WorkspaceField.StatusText));
        Assert.AreEqual("Step 0: Workspace is required. This profile has no default workspace.", tables.Problem());
    }

    // A list outlives the steps that pick from it: a step taken out lets go of it.
    [TestMethod]
    public void A_step_that_leaves_the_runbook_lets_go_of_its_lists()
    {
        int reads = 0;
        BuilderLists lists = new(workspaces: _ =>
        {
            reads++;
            return Task.FromResult(new PickRead([Space("law-a")]));
        });
        HuntStepViewModel hunt = new("hunt");
        hunt.Use(lists);

        hunt.Release();
        int told = 0;
        hunt.WorkspaceField.PropertyChanged += (_, _) => told++;
        lists.Workspaces!.RefreshCommand.Execute(null);

        Assert.AreEqual((2, 0, false), (reads, told, hunt.WorkspaceField.HasList));
    }

    // A chip row says its label before each chip, so that Any under Minimum severity is not the
    // Any under Expected result to somebody who cannot see which row it is in.
    [TestMethod]
    public void Each_chip_says_its_rows_label_first_for_a_screen_reader()
    {
        AlertsStepViewModel alerts = new("alerts");
        HuntStepViewModel hunt = new("hunt");
        DevicesStepViewModel devices = new("devices");
        PimStepViewModel pim = new("pim");

        Assert.AreEqual("Minimum severity: High", alerts.Severity.Choices.Single(choice => choice.IsChosen).Spoken);
        Assert.AreEqual("Time range: 24 hours", alerts.Window.Choices.Single(choice => choice.IsChosen).Spoken);
        Assert.AreEqual("Expected result: No results", hunt.Expect.Choices.Single(choice => choice.IsChosen).Spoken);
        Assert.AreEqual("Not seen for: 30 days", devices.Days.Choices.Single(choice => choice.IsChosen).Spoken);
        Assert.AreEqual("Duration: Maximum", pim.Duration.Choices.Single(choice => choice.IsChosen).Spoken);
        Assert.AreEqual("Run condition: Always", alerts.OnlyIfSteps.Choices.Single(choice => choice.IsChosen).Spoken);
    }

    private static PickOption Project(string key) => new(key, key, $"{key} project");

    private static PickOption Kind(string name) => new(name, name, string.Empty);

    private static PickOption Space(string name) =>
        new(name, name, "rg-soc", new Workspace(name, $"/subscriptions/0000/resourceGroups/rg-soc/providers/Microsoft.OperationalInsights/workspaces/{name}", $"00000000-0000-0000-0000-{name.Length:D12}"));

    // Lists read at once from what a test gives, with no service behind them. A project whose
    // types are null could not be read.
    private static BuilderLists Lists(
        IReadOnlyList<PickOption>? workspaces = null,
        IReadOnlyList<PickOption>? projects = null,
        Func<string, IReadOnlyList<PickOption>?>? types = null,
        string? open = null,
        string? workspace = null,
        Func<string, string, JiraCreateScreen?>? screens = null,
        Func<string, PickRead>? people = null,
        TimeProvider? clock = null) => new(
            workspaces: workspaces is null ? null : _ => Task.FromResult(new PickRead(workspaces)),
            projects: projects is null ? null : _ => Task.FromResult(new PickRead(projects)),
            issues: projects is null ? null : _ => Task.FromResult(new PickRead([])),
            issueTypes: types is null ? null : (project, _) => types(project.ToUpperInvariant()) is { } found
                ? Task.FromResult(new PickRead(found))
                : throw new ApiException(CloudTexts.HuntingEmpty.With()) { Api = "Jira", Status = 404 },
            openProfile: open,
            defaultWorkspace: workspace,
            createScreens: screens is null ? null : (project, type, _) => Task.FromResult(screens(project.ToUpperInvariant(), type)),
            assignable: people is null ? null : (project, _) => Task.FromResult(people(project.ToUpperInvariant())),
            clock: clock);

    // A Task's create screen: what a runbook sets, three priorities with Medium the default, and any more fields given.
    private static JiraCreateScreen Screen(params JiraField[] more)
    {
        JiraFieldValue[] priorities = [new("2", "High"), new("3", "Medium"), new("4", "Low")];
        return new JiraCreateScreen(
        [
            new JiraField("summary", "Summary", true, false, "string", []),
            new JiraField("description", "Description", false, false, "string", []),
            new JiraField("assignee", "Assignee", false, false, "user", []),
            new JiraField("labels", "Labels", false, false, "array", []),
            new JiraField("priority", "Priority", false, true, "priority", priorities) { Default = priorities[1] },
            .. more,
        ]);
    }

    private static string Chips(PimStepViewModel pim) => string.Join('|', pim.DurationChips.Select(chip => chip.Text));

    // Gives the step the made-up tenant's lists, and waits for its role and the role's policy to be read.
    private static async Task Policy(Demo demo, PimStepViewModel pim)
    {
        pim.Use(demo.Lists);
        await demo.Lists.Roles!.WantAsync();
        await demo.Lists.RolePolicy(((PimPick)pim.RoleField.Chosen!.Item!).Standing)!.WantAsync();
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
            Lists = BuilderLists.For(sessions.For(DemoTenant.Profile), jira ? new AtlassianSession(DemoTenant.JiraProfile, DemoTenant.JiraParts(clock, network)) : null, DemoTenant.Profiles, clock);
        }

        public BuilderLists Lists { get; }

        public ProfileSession Session => sessions.For(DemoTenant.Profile);

        public void Dispose()
        {
            sessions.Dispose();
            network.Dispose();
        }
    }
}
