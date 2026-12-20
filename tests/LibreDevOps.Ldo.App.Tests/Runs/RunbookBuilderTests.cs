using System.Text.Json;
using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Settings;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Atlassian;
using LibreDevOps.Ldo.Atlassian.Jira;
using LibreDevOps.Ldo.Core.Apis;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Secrets;
using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.Demo.Jira;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.MicrosoftCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Cases;
using LibreDevOps.Ldo.MicrosoftCloud.Defender;
using LibreDevOps.Ldo.MicrosoftCloud.DefenderForCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Detections;
using LibreDevOps.Ldo.MicrosoftCloud.Devices;
using LibreDevOps.Ldo.MicrosoftCloud.Entra;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.Incidents;
using LibreDevOps.Ldo.MicrosoftCloud.LogAnalytics;
using LibreDevOps.Ldo.MicrosoftCloud.Pim;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.App.Tests.Runs;

[TestClass]
public sealed class RunbookBuilderTests : IDisposable
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
    private readonly DemoNetwork network;
    private readonly ProfileSessions sessions;
    private readonly AtlassianSession jira;

    public RunbookBuilderTests()
    {
        network = new DemoNetwork(clock, strict: true);
        sessions = new ProfileSessions(DemoTenant.Parts(clock, network));
        jira = new AtlassianSession(DemoTenant.JiraProfile, DemoTenant.JiraParts(clock, network));
    }

    public void Dispose()
    {
        sessions.Dispose();
        network.Dispose();
    }

    [TestMethod]
    public void A_written_runbook_is_built_from_the_same_steps_as_the_demos_with_each_kinds_own_words()
    {
        Runbook runbook = Build(RunbookSettingsTests.DailyChecks, jira);

        Assert.AreEqual(("windows-11-daily-checks", "Windows 11 daily checks"), (runbook.Id, runbook.Name.ToString()));
        Assert.AreEqual("sign-in | pim | updates | jira", string.Join(" | ", runbook.Stages.Select(stage => string.Join(' ', stage.Select(step => step.Id)))));
        Assert.AreEqual("SignIn Elevate Query Record", string.Join(' ', runbook.Steps.Select(step => step.Kind)));
        Assert.AreEqual(
            "Sign in to Azure|Activate Security Reader|Devices behind on updates|Add Jira comment",
            string.Join('|', runbook.Steps.Select(step => step.Name.ToString())));
        Assert.AreEqual("Keeps the day's record.", runbook.Steps[3].Purpose.ToString());
        Assert.Contains("Activates the role", runbook.Steps[1].Purpose.ToString());
    }

    [TestMethod]
    public async Task A_devices_step_lists_the_devices_not_seen_lately_on_the_made_up_tenant()
    {
        Runbook runbook = Build("""{"d":{"name":"D","steps":[{"id":"quiet","kind":"devices","older_than":"30d","expect":"none"}]}}""", null);
        DevicesStep step = (DevicesStep)runbook.Steps.Single();

        StepOutcome outcome = await step.RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual(("Stale devices", StepKind.Query, 30), (step.Name.ToString(), step.Kind, step.Days));
        Assert.AreEqual("2 devices not seen for 30 days, expected none.", outcome.Summary.ToString());
        Assert.IsTrue(outcome.NeedsAttention);
        Assert.AreEqual("web01.contoso.example lt-con-0077.contoso.example", string.Join(' ', outcome.Table!.Rows.Select(row => row[0])));
    }

    [TestMethod]
    public async Task A_hunt_naming_a_workspace_runs_in_log_analytics_and_says_so_in_its_plan()
    {
        Runbook runbook = Build("""{"d":{"name":"D","steps":[{"id":"sentinel","kind":"hunt","query":"DeviceInfo | take 1","window":"24h","workspace":"WORKSPACE"}]}}""".Replace("WORKSPACE", DemoTenant.WorkspaceId, StringComparison.Ordinal), null);
        HuntStep step = (HuntStep)runbook.Steps.Single();

        StepOutcome outcome = await step.RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual($"workspace {DemoTenant.WorkspaceId}", string.Join('|', step.Plan.Where(fact => fact.Label.Code == "logs.workspace").Select(fact => $"{fact.Label} {fact.Value}")));
        Assert.Contains($"POST api.loganalytics.io/v1/workspaces/{DemoTenant.WorkspaceId}/query", network.Asked);
        Assert.IsNotNull(outcome.Table);
        Assert.DoesNotContain("POST graph.microsoft.com/v1.0/security/runHuntingQuery", network.Asked);
    }

    [TestMethod]
    public async Task An_ingestion_step_reads_usage_in_the_profiles_workspace_unless_it_names_another()
    {
        Runbook runbook = Build("""{"d":{"name":"D","steps":[{"id":"tables","kind":"ingestion","window":"7d"},{"id":"elsewhere","kind":"ingestion","workspace":"bbbbbbbb-0000-0000-0000-00000000b002"}]}}""", null);
        IngestionStep step = (IngestionStep)runbook.Steps[0];

        StepOutcome outcome = await step.RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual("Stale tables", step.Name.ToString());
        Assert.Contains($"POST api.loganalytics.io/v1/workspaces/{DemoTenant.WorkspaceId}/query", network.Asked);
        Assert.AreEqual("CommonSecurityLog", outcome.Table!.Rows[0][0]);
        Assert.IsTrue(outcome.NeedsAttention);
        Assert.AreEqual((7, 24), (step.Days, step.QuietHours));
        Assert.AreEqual("workspace bbbbbbbb-0000-0000-0000-00000000b002", $"{runbook.Steps[1].Plan[0].Label} {runbook.Steps[1].Plan[0].Value}");
    }

    [TestMethod]
    public async Task A_defender_for_cloud_step_reads_every_subscription_the_sign_in_sees()
    {
        Runbook runbook = Build("""{"d":{"name":"D","steps":[{"id":"posture","kind":"defender-for-cloud","severity":"medium"}]}}""", null);
        DefenderForCloudStep step = (DefenderForCloudStep)runbook.Steps[0];

        StepOutcome outcome = await step.RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual(("Defender for Cloud", 1), (step.Name.ToString(), step.Reach));
        Assert.AreEqual("Unhealthy recommendations (Medium and above): 4. Subscriptions: 2.", outcome.Summary.ToString());
        Assert.AreEqual("sub-contoso-platform-prod sub-contoso-platform-prod sub-contoso-platform-dev sub-contoso-platform-prod", string.Join(' ', outcome.Table!.Rows.Select(row => row[3])));
        Assert.IsTrue(outcome.NeedsAttention);
    }

    // The made-up tenant's cases, as its Cases page shows them: two past or near their SLA with no owner, two due within a day.
    [TestMethod]
    public async Task A_cases_step_lists_the_open_cases_it_is_asked_for_most_urgent_first()
    {
        Runbook runbook = Build("""{"d":{"name":"D","steps":[{"id":"due","kind":"cases"},{"id":"unowned","kind":"cases","name":"Unowned cases","show":"unassigned"},{"id":"open","kind":"cases","show":"open"}]}}""", null);
        CasesStep due = Assert.IsInstanceOfType<CasesStep>(runbook.Steps[0]);

        StepOutcome[] outcomes = [.. await Task.WhenAll(runbook.Steps.Select(step => step.RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None)))];

        Assert.AreEqual(("Open cases", "Unowned cases", CaseFilter.Overdue), (due.Name.ToString(), runbook.Steps[1].Name.ToString(), due.Show));
        Assert.AreEqual(
            "Password spray against several accounts|Multi-stage incident involving Initial access & Execution on one endpoint|Suspicious inbox forwarding rule|Phishing campaign against finance",
            string.Join('|', outcomes[0].Table!.Rows.Select(row => row[0])));
        Assert.AreEqual(("4126 4127", 5), (string.Join(' ', outcomes[1].Table!.Rows.Select(row => row[6])), outcomes[2].Table!.Rows.Count));
        Assert.IsTrue(outcomes.All(outcome => outcome.NeedsAttention));
    }

    // A pivot and a device check take what they look for from the runbook's inputs and from earlier steps' columns, as a hunt does.
    [TestMethod]
    public async Task A_pivot_and_a_device_check_are_given_inputs_and_an_earlier_steps_column()
    {
        Runbook runbook = Build("""
            {"d":{"name":"D","inputs":[{"as":"ip","kind":"ip"},{"as":"device","kind":"device"}],"steps":[
              {"id":"sign-in","kind":"sign-in"},
              {"id":"alerts","kind":"alerts","after":["sign-in"]},
              {"id":"seen","kind":"pivot","after":["sign-in"],"type":"ip","indicators":"{ip}","window":"30d"},
              {"id":"check","kind":"device-checks","devices":["{device}"],"checks":["entra","compliant"],"use":[{"step":"alerts","column":"Device","as":"alerts_Device"}]}]}}
            """, null);
        PivotStep seen = Assert.IsInstanceOfType<PivotStep>(runbook.Steps[2]);
        DeviceChecksStep check = Assert.IsInstanceOfType<DeviceChecksStep>(runbook.Steps[3]);
        runbook.Inputs.Give(new Dictionary<string, string> { ["ip"] = "203.0.113.66", ["device"] = "lt-con-0087.contoso.example" });

        IReadOnlyList<StepReport> run = await RunAsync(runbook, []);

        Assert.AreEqual(("Indicator search", PivotKind.Ip, "ip", HuntWindow.LastMonth), (seen.Name.ToString(), seen.IndicatorKind, seen.Input, seen.Window));
        Assert.AreEqual(("Device checks", "entra compliant", "alerts:Device:Alerts"), (check.Name.ToString(), string.Join(' ', check.Checks), string.Join(' ', check.Uses.Select(use => $"{use.StepId}:{use.Column}:{use.StepName}"))));
        Assert.AreEqual("Succeeded Succeeded Succeeded Succeeded", string.Join(' ', run.Select(report => report.State)));
        Assert.AreEqual("DeviceNetworkEvents AlertEvidence", string.Join(' ', run[2].Outcome!.Table!.Rows.Select(row => row[1])));
        Assert.AreEqual(
            "lt-con-0087.contoso.example|Compliant|Failed|noncompliant;ws-con-0019.contoso.example|Compliant|Failed|not enrolled in Intune",
            string.Join(';', run[3].Outcome!.Table!.Rows.Select(row => string.Join('|', row))));
        Assert.AreEqual("input: device: lt-con-0087.contoso.example|input: alerts_Device: 2 values from Alerts", string.Join('|', run[3].Outcome!.Facts.Select(fact => $"{fact.Label}: {fact.Value}")));
        Assert.AreEqual(("lt-con-0142.contoso.example lt-con-0142.contoso.example ws-con-0019.contoso.example", "Devices that passed all checks: 1 of 3."), (string.Join(' ', run[1].Outcome!.Table!.Rows.Select(row => row[4])), run[3].Outcome!.Summary.ToString()));
        Assert.IsTrue(run[2].Outcome!.NeedsAttention && run[3].Outcome!.NeedsAttention);
    }

    // The incident is the one entered at Run. Its alerts' devices reach a hunt after it one by one,
    // as the incidents check's do.
    [TestMethod]
    public async Task A_read_incident_step_reads_the_incident_entered_at_run_and_gives_its_devices_to_a_later_hunt()
    {
        Runbook runbook = Build("""
            {"triage":{"name":"Triage","inputs":[{"as":"incident","kind":"incident"}],"steps":[
              {"id":"sign-in","kind":"sign-in"},
              {"id":"case","kind":"incident","after":["sign-in"],"incident":"{incident}"},
              {"id":"ran","kind":"hunt","after":["case"],"query":["DeviceProcessEvents","| where DeviceName in~ (devices)"],"use":[{"step":"case","column":"Devices","as":"devices"}]}]}}
            """, null);
        IncidentReadStep read = Assert.IsInstanceOfType<IncidentReadStep>(runbook.Steps[1]);
        Assert.AreEqual(("Incident details", StepKind.Query, "incident"), (read.Name.ToString(), read.Kind, read.Input.Name));
        Assert.AreSame(runbook.Inputs, read.Inputs);
        Assert.EndsWith("Read-only.", read.Purpose.ToString());

        runbook.Inputs.Give(new Dictionary<string, string> { ["incident"] = "4127" });
        IReadOnlyList<StepReport> run = await RunAsync(runbook, []);

        Assert.AreEqual("Succeeded Succeeded Succeeded", string.Join(' ', run.Select(report => report.State)));
        Assert.AreEqual("Incident 4127 is open, with 2 alerts.", run[1].Outcome!.Summary.ToString());
        Assert.Contains("GET graph.microsoft.com/v1.0/security/incidents/4127?$expand=alerts", network.Asked.Select(Uri.UnescapeDataString));
        string sent = run[2].Outcome!.Facts.Single(fact => fact.Label.Code == "hunting.sent").Value;
        Assert.Contains("let devices = dynamic([\"lt-con-0142.contoso.example\"]);", sent);
    }

    [TestMethod]
    public async Task A_detection_rules_check_lists_the_rules_defender_turned_off_on_the_made_up_tenant()
    {
        Runbook runbook = Build("""{"d":{"name":"D","steps":[{"id":"rules","kind":"detections"},{"id":"off","kind":"detections","status":"any"}]}}""", null);
        DetectionsStep step = (DetectionsStep)runbook.Steps[0];

        StepOutcome outcome = await step.RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);
        StepOutcome either = await runbook.Steps[1].RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual(("Disabled detection rules", StepKind.Query, "auto-disabled"), (step.Name.ToString(), step.Kind, step.Status));
        Assert.AreEqual("1 auto-disabled rule found, expected none.", outcome.Summary.ToString());
        Assert.AreEqual("Encoded command from an Office app", outcome.Table!.Rows.Single()[0]);
        Assert.AreEqual("Encoded command from an Office app|RDP from outside the estate", string.Join('|', either.Table!.Rows.Select(row => row[0])));
        Assert.IsTrue(outcome.NeedsAttention && either.NeedsAttention);
    }

    [TestMethod]
    public async Task A_conditional_access_check_lists_the_policies_changed_in_its_window_on_the_made_up_tenant()
    {
        Runbook runbook = Build("""{"d":{"name":"D","steps":[{"id":"policies","kind":"conditional-access"},{"id":"report","kind":"conditional-access","window":"30d","state":"report-only"}]}}""", null);
        ConditionalAccessStep step = (ConditionalAccessStep)runbook.Steps[0];

        StepOutcome week = await step.RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        // Graph takes Conditional Access reads at a pace: the second waits its turn.
        clock.Advance(TimeSpan.FromSeconds(2));
        StepOutcome month = await runbook.Steps[1].RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual(("Conditional Access changes", StepKind.Query, HuntWindow.LastWeek, "any"), (step.Name.ToString(), step.Kind, step.Window, step.State));
        Assert.AreEqual("Require phishing-resistant MFA for admins|Block sign-ins from outside the UK", string.Join('|', week.Table!.Rows.Select(row => row[0])));
        Assert.AreEqual("Expenses on phones: approved apps only|Require a compliant or hybrid joined device", string.Join('|', month.Table!.Rows.Select(row => row[0])), "A policy changed 30 days ago to the second is in a 30 day window.");
        Assert.IsTrue(week.NeedsAttention);
    }

    // The made-up CMDB's changes for the day at the site entered at Run, signed in to with the
    // password the demo keeps; a hunt after it is given a column of its rows. It waits for no
    // sign-in: it signs in to its own API.
    [TestMethod]
    public async Task An_http_request_lists_the_made_up_cmdbs_changes_and_gives_a_column_to_a_later_hunt()
    {
        Runbook runbook = Build(
            """
            {"d":{"name":"Change review","inputs":[{"as":"site","kind":"text"}],"steps":[
              {"id":"sign-in","kind":"sign-in"},
              {"id":"changes","kind":"http","api":"cmdb","path":"v1/changes","query":{"date":"{date}","site":"{site}"},"rows":"items","columns":["id","device","risk"],"expect":"none"},
              {"id":"deep","kind":"hunt","after":["sign-in","changes"],"query":["DeviceProcessEvents","| where DeviceName in (changed)"],"use":[{"step":"changes","column":"device","as":"changed"}]}]}}
            """,
            null,
            DemoTenant.Apis(clock, network));
        HttpStep changes = Assert.IsInstanceOfType<HttpStep>(runbook.Steps[1]);
        runbook.Inputs.Give(new Dictionary<string, string> { ["site"] = "LON" });

        IReadOnlyList<StepReport> run = await RunAsync(runbook, []);

        Assert.AreEqual(("HTTP request", StepKind.Query, "cmdb", false), (changes.Name.ToString(), changes.Kind, changes.Api.Id, changes.Changes));
        Assert.EndsWith("Read-only.", changes.Purpose.ToString());
        Assert.AreSame(runbook.Inputs, changes.Inputs);
        Assert.AreEqual("Succeeded Succeeded Succeeded", string.Join(' ', run.Select(report => report.State)), string.Join(" / ", run.Select(report => report.Error?.Message)));
        StepOutcome found = run[1].Outcome!;
        Assert.AreEqual("id device risk", string.Join(' ', found.Table!.Columns));
        Assert.AreEqual("CHG0041021 CHG0041022 CHG0041025", string.Join(' ', found.Table.Rows.Select(row => row[0])));
        Assert.IsTrue(found.NeedsAttention, "It expected none.");
        Assert.Contains("GET cmdb.contoso.example/api/v1/changes?date=2026-12-16&site=LON", network.Asked);
        IReadOnlyList<string> given = [.. run[2].Outcome!.Facts.Select(fact => fact.Value)];
        Assert.Contains("changed: 3 values from HTTP request", given);
        Assert.IsTrue(given.Any(fact => fact.Contains("let changed = dynamic([\"srv-sql-01.contoso.example\", \"lt-con-0142.contoso.example\", \"ws-con-0019.contoso.example\"]);", StringComparison.Ordinal)), string.Join(" / ", given));
        Assert.IsEmpty(StepReach.ServicesOf(RunbookSettings.AllFrom(RunbookSettingsTests.File("""{"d":{"name":"D","steps":[{"id":"h","kind":"http","api":"cmdb","path":"v1"}]}}""")).Single(), DemoTenant.Profile), "It reaches none of the profile's services.");
    }

    // A runbook from another computer whose settings file doesn't name the API still opens: the step
    // stands in, says which API in its plan, and fails saying where to add it, sending nothing.
    [TestMethod]
    public async Task An_http_request_to_an_api_the_settings_file_doesnt_name_fails_saying_so_and_sends_nothing()
    {
        const string Written = """{"d":{"name":"D","steps":[{"id":"changes","kind":"http","api":"itsm","path":"v1/changes"}]}}""";
        Runbook none = Build(Written, null);
        Runbook other = Build(Written, null, DemoTenant.Apis(clock, network));

        NoApiStep step = Assert.IsInstanceOfType<NoApiStep>(none.Steps.Single());
        Assert.IsInstanceOfType<NoApiStep>(other.Steps.Single());
        ConfigException missing = await Assert.ThrowsExactlyAsync<ConfigException>(() => step.RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None));

        Assert.AreEqual(("HTTP request", StepKind.Query, "itsm", false), (step.Name.ToString(), step.Kind, step.Api, step.Changes));
        Assert.AreEqual(("step.no.api", "step.no.api.hint"), (missing.Code, missing.Hint?.Code));
        Assert.AreEqual("itsm (not in the settings file)", step.Plan.Single().Value);
        Assert.IsEmpty(network.Asked);
    }

    // A manual check sends nothing anywhere, and asks no service for a token.
    [TestMethod]
    public void A_manual_check_is_built_with_its_instructions_and_link_and_the_kinds_own_words()
    {
        Runbook runbook = Build("""
            {"d":{"name":"D","steps":[
              {"id":"sign-in","kind":"sign-in"},
              {"id":"mailbox","kind":"manual","instructions":["Open the SOC mailbox.","Review new reports."],"link":"https://contoso.sharepoint.com/sites/soc"},
              {"id":"log","kind":"manual","name":"Shift log","purpose":"Reads the log. Read-only.","after":["sign-in"],"instructions":"Read the shift log."}]}}
            """, null);
        ManualStep mailbox = Assert.IsInstanceOfType<ManualStep>(runbook.Steps[1]);
        ManualStep log = Assert.IsInstanceOfType<ManualStep>(runbook.Steps[2]);

        Assert.AreEqual(("Manual check", "Shows the instructions and waits for your answer. Read-only."), (mailbox.Name.ToString(), mailbox.Purpose.ToString()));
        Assert.AreEqual(("Open the SOC mailbox.\nReview new reports.", "https://contoso.sharepoint.com/sites/soc"), (mailbox.Instructions, mailbox.Link?.AbsoluteUri));
        Assert.AreEqual(("Shift log", "Reads the log. Read-only.", null), (log.Name.ToString(), log.Purpose.ToString(), log.Link));
        Assert.AreEqual("sign-in mailbox | log", string.Join(" | ", runbook.Stages.Select(stage => string.Join(' ', stage.Select(step => step.Id)))));
        Assert.AreEqual((true, false, false), (mailbox.AsksPerson, mailbox.Changes, mailbox.Records));
        Assert.IsNull(mailbox.Asks, "The runbook's page asks the person, once it is made.");
        Assert.IsEmpty(StepReach.ServicesOf(RunbookSettings.AllFrom(RunbookSettingsTests.File("""{"d":{"name":"D","steps":[{"id":"m","kind":"manual","instructions":"Look."}]}}""")).Single(), DemoTenant.Profile));
    }

    [TestMethod]
    public async Task An_ingestion_step_with_no_workspace_anywhere_says_where_to_give_one()
    {
        Runbook runbook = new RunbookBuilder(sessions.For(DemoTenant.Profile with { Workspace = null }), null, clock)
            .Build(RunbookSettings.AllFrom(RunbookSettingsTests.File("""{"d":{"name":"D","steps":[{"id":"tables","kind":"ingestion"}]}}""")).Single());

        ConfigException error = await Assert.ThrowsExactlyAsync<ConfigException>(() => runbook.Steps.Single().RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None));

        Assert.AreEqual("ingestion.no.workspace", error.Code);
        Assert.IsFalse(runbook.Steps.Single().Plan.Any(fact => fact.Label.Code == "logs.workspace"));
    }

    [TestMethod]
    public void A_hunt_with_no_name_is_called_by_its_id_and_a_runbook_with_no_purpose_has_none()
    {
        Runbook runbook = Build("""{"d":{"name":"D","steps":[{"id":"sign-in","kind":"sign-in"},{"id":"devices","kind":"hunt","after":["sign-in"],"query":"DeviceInfo | take 1"}]}}""", null);

        Assert.AreEqual(("devices", string.Empty), (runbook.Steps[1].Name.ToString(), runbook.Purpose.ToString()));
    }

    // Its Sign in step asks for a token for each service the steps use, so one that needs the
    // person is found as a run starts; a step turned off on this device by then asks for nothing.
    [TestMethod]
    public void A_runbooks_sign_in_checks_each_service_the_steps_left_on_use()
    {
        RunbookSettings settings = RunbookSettings.AllFrom(RunbookSettingsTests.File("""{"d":{"name":"D","steps":[{"id":"sign-in","kind":"sign-in"},{"id":"alerts","kind":"alerts","after":["sign-in"]},{"id":"tables","kind":"ingestion","after":["sign-in"]}]}}""")).Single();
        HashSet<string> off = [];
        Runbook runbook = new RunbookBuilder(sessions.For(DemoTenant.CliProfile with { Workspace = DemoTenant.Profile.Workspace }), null, clock).Build(settings, () => off);

        Assert.AreEqual("Azure Resource Manager, Defender for Endpoint, Log Analytics", Services(runbook));
        off.Add("alerts");
        Assert.AreEqual("Azure Resource Manager, Log Analytics", Services(runbook));
        Assert.AreEqual("Microsoft Graph, Azure Resource Manager, Defender for Endpoint, Log Analytics", Services(new RunbookBuilder(sessions.For(DemoTenant.Profile), null, clock).Build(settings)));
        Assert.IsEmpty(network.Asked);
    }

    [TestMethod]
    public async Task With_no_atlassian_profile_a_jira_step_stands_in_passing_needing_a_look_and_the_rest_still_runs()
    {
        Runbook runbook = Build(RunbookSettingsTests.DailyChecks, null);
        Runbook check = Build("""{"c":{"name":"C","steps":[{"id":"jira","kind":"jira-check"}]}}""", null);

        NoSiteStep standIn = Assert.IsInstanceOfType<NoSiteStep>(runbook.Steps[3]);
        Assert.IsInstanceOfType<NoSiteStep>(check.Steps[0]);
        Assert.AreEqual(("jira", StepKind.Record, "updates"), (standIn.Id, standIn.Kind, standIn.DependsOn.Single()));
        Assert.AreEqual((true, false), (standIn.Records, check.Steps[0].Records), "It records its checks as the step it stands in for would.");
        Assert.AreEqual(("site", "not configured on this device"), (standIn.Plan[0].Label.ToString(), standIn.Plan[0].Value));
        StepOutcome outcome = await standIn.RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);
        Assert.AreEqual(("step.no.site", true), (outcome.Summary.Code, outcome.NeedsAttention));
    }

    // The made-up tenant has alerts: the step that runs only if they found some runs, the one
    // that runs only if they found none is not needed, and the step after that still runs.
    [TestMethod]
    public async Task A_step_runs_only_if_an_earlier_check_found_some_and_one_not_needed_lets_the_rest_run()
    {
        Runbook runbook = Build("""
            {"chain":{"name":"Chain","steps":[
              {"id":"sign-in","kind":"sign-in"},
              {"id":"alerts","kind":"alerts","after":["sign-in"],"window":"7d","severity":"medium","status":"any"},
              {"id":"deep","kind":"pim-read","after":["sign-in"],"only_if":{"step":"alerts","found":"some"}},
              {"id":"calm","kind":"approvals","after":["sign-in"],"only_if":{"step":"alerts","found":"none"}},
              {"id":"later","kind":"devices","after":["calm"]}]}}
            """, null);

        Assert.AreEqual((new StepCondition("alerts", StepTest.FoundSome), new StepCondition("alerts", StepTest.FoundNone)), (runbook.OnlyIf("deep"), runbook.OnlyIf("calm")));
        Assert.IsNull(runbook.OnlyIf("later"));
        Assert.AreEqual("sign-in alerts", string.Join(' ', runbook.Steps[2].DependsOn));
        IReadOnlyList<StepReport> run = await RunAsync(runbook, []);

        Assert.AreEqual("Succeeded Succeeded Succeeded NotNeeded Succeeded", string.Join(' ', run.Select(report => report.State)));
    }

    // The devices the alerts check found, given to a hunt as a list before its query.
    [TestMethod]
    public async Task A_hunt_given_the_devices_an_alerts_check_found_sends_them_as_a_list_named_for_the_step()
    {
        Runbook runbook = Build("""
            {"chain":{"name":"Chain","steps":[
              {"id":"sign-in","kind":"sign-in"},
              {"id":"alerts","kind":"alerts","after":["sign-in"],"window":"7d","severity":"medium","status":"any"},
              {"id":"deep","kind":"hunt","after":["sign-in"],"query":["DeviceProcessEvents","| where DeviceName in (alerts_Device)"],"use":[{"step":"alerts","column":"Device","as":"alerts_Device"}]}]}}
            """, null);

        HuntStep deep = Assert.IsInstanceOfType<HuntStep>(runbook.Steps[2]);
        Assert.AreEqual(new HuntInput("alerts_Device", "alerts", "Device", "Alerts"), deep.Uses.Single());
        Assert.AreEqual("sign-in alerts", string.Join(' ', deep.DependsOn));
        IReadOnlyList<StepReport> run = await RunAsync(runbook, []);

        Assert.AreEqual("Succeeded Succeeded Succeeded", string.Join(' ', run.Select(report => report.State)));
        int found = run[1].Outcome!.Table!.Rows.Select(row => row[4]).Distinct(StringComparer.Ordinal).Count();
        StepOutcome outcome = run[2].Outcome!;
        Assert.AreEqual($"alerts_Device: {found} values from Alerts", outcome.Facts[0].Value);
        Assert.StartsWith("let alerts_Device = dynamic([\"", outcome.Facts[1].Value);
    }

    // As when the builder runs a hunt on its own: the step it is given a column of isn't in the
    // runbook, so the list is empty, as for a step that didn't run, and named by the step's id.
    [TestMethod]
    public async Task A_hunt_given_a_column_of_a_step_not_in_the_runbook_runs_with_the_list_empty()
    {
        RunbookSettings chain = RunbookSettings.AllFrom(RunbookSettingsTests.File("""
            {"chain":{"name":"Chain","steps":[
              {"id":"sign-in","kind":"sign-in"},
              {"id":"alerts","kind":"alerts","after":["sign-in"]},
              {"id":"deep","kind":"hunt","after":["sign-in"],"query":["DeviceProcessEvents","| where DeviceName in (alerts_Device)"],"use":[{"step":"alerts","column":"Device","as":"alerts_Device"}]}]}}
            """)).Single();
        StepSettings deepAlone = chain.Steps[2] with { Basics = chain.Steps[2].Basics with { After = ["sign-in"] } };
        Runbook runbook = new RunbookBuilder(sessions.For(DemoTenant.Profile), null, clock).Build(chain with { Steps = [chain.Steps[0], deepAlone] });

        HuntStep deep = Assert.IsInstanceOfType<HuntStep>(runbook.Steps[1]);
        Assert.AreEqual(new HuntInput("alerts_Device", "alerts", "Device", "alerts"), deep.Uses.Single());
        IReadOnlyList<StepReport> run = await RunAsync(runbook, []);

        Assert.AreEqual("Succeeded Succeeded", string.Join(' ', run.Select(report => report.State)));
        Assert.AreEqual("alerts_Device: empty list (alerts didn't run)", run[1].Outcome!.Facts[0].Value);
    }

    // The device asked for at Run, shared by the runbook and each hunt, which reads only its rows.
    [TestMethod]
    public async Task A_runbook_that_asks_for_a_device_gives_it_to_each_hunt_by_name()
    {
        Runbook runbook = Build("""
            {"device":{"name":"Device","inputs":[{"as":"device","kind":"device"}],"steps":[
              {"id":"sign-in","kind":"sign-in"},
              {"id":"ran","kind":"hunt","after":["sign-in"],"query":["DeviceProcessEvents","| where DeviceName =~ device"]}]}}
            """, null);

        HuntStep ran = Assert.IsInstanceOfType<HuntStep>(runbook.Steps[1]);
        Assert.AreSame(runbook.Inputs, ran.Inputs);
        Assert.AreEqual("device:Device", string.Join(' ', runbook.Inputs.Asked.Select(input => $"{input.Name}:{input.Kind}")));
        runbook.Inputs.Give(new Dictionary<string, string> { ["device"] = "lt-con-0142" });
        IReadOnlyList<StepReport> run = await RunAsync(runbook, []);

        Assert.AreEqual("Succeeded Succeeded", string.Join(' ', run.Select(report => report.State)));
        Assert.AreEqual("device: lt-con-0142", run[1].Outcome!.Facts[0].Value);
        Assert.IsTrue(run[1].Outcome!.Table!.Rows.All(row => row[1] == "LT-CON-0142"), string.Join(',', run[1].Outcome!.Table!.Rows.Select(row => row[1])));
        Assert.HasCount(5, run[1].Outcome!.Table!.Rows);
    }

    // The device runbook raises an issue named for the device it was given, and only once that day.
    [TestMethod]
    public async Task A_runbook_raises_a_jira_issue_named_for_what_it_was_given_and_only_once_a_day()
    {
        const string Runbooks = """
            {"device":{"name":"Device","inputs":[{"as":"device","kind":"device"}],"steps":[
              {"id":"sign-in","kind":"sign-in"},
              {"id":"ran","kind":"hunt","after":["sign-in"],"query":["DeviceProcessEvents","| where DeviceName =~ device"]},
              {"id":"raise","kind":"jira-issue","after":["ran"],"project":"soc","labels":["device-review"]}]}}
            """;
        Runbook runbook = Build(Runbooks, jira);
        JiraIssueStep raise = Assert.IsInstanceOfType<JiraIssueStep>(runbook.Steps[2]);
        Assert.AreEqual(("Create Jira issue", "SOC"), (raise.Name.ToString(), raise.Project));
        Assert.AreEqual("Creates an issue in SOC (Task) with the results of earlier steps, at most once a day.", raise.Purpose.ToString());

        runbook.Inputs.Give(new Dictionary<string, string> { ["device"] = "lt-con-0142" });
        IReadOnlyList<StepReport> first = await RunAsync(runbook, []);
        Runbook again = Build(Runbooks, jira);
        again.Inputs.Give(new Dictionary<string, string> { ["device"] = "lt-con-0142" });
        IReadOnlyList<StepReport> second = await RunAsync(again, []);

        Assert.AreEqual("Succeeded Succeeded Succeeded", string.Join(' ', first.Select(report => report.State)));
        Assert.AreEqual(("step.jira.raised", "step.jira.raised.already"), (first[2].Outcome!.Summary.Code, second[2].Outcome!.Summary.Code));
        (string key, string summary, IReadOnlyList<string> labels) = network.Jira.Raised().Single();
        Assert.AreEqual(("SOC-1052", "Device (lt-con-0142), 2026-12-16", "ldo-runbook device-review"), (key, summary, string.Join(' ', labels)));
    }

    // The issue's own summary, description, priority and assignee reach Jira; the purpose says when it is created and what goes in it.
    [TestMethod]
    public async Task A_runbook_raises_an_issue_with_its_own_summary_description_priority_and_assignee()
    {
        const string Runbooks = """
            {"device":{"name":"Device","inputs":[{"as":"device","kind":"device"}],"steps":[
              {"id":"sign-in","kind":"sign-in"},
              {"id":"ran","kind":"hunt","after":["sign-in"],"query":["DeviceProcessEvents","| where DeviceName =~ device"]},
              {"id":"raise","kind":"jira-issue","after":["ran"],"project":"SOC","summary":"Investigate {device}","description":"{device} is missing updates.","results":false,"once":"open","priority":"High","assignee":"712020:aaaaaaaa-0000-0000-0000-0000000000a2","assignee_name":"Sam Patel"}]}}
            """;
        Runbook runbook = Build(Runbooks, jira);
        JiraIssueStep raise = Assert.IsInstanceOfType<JiraIssueStep>(runbook.Steps[2]);
        Assert.AreEqual("Creates an issue in SOC (Task), unless one is still open.", raise.Purpose.ToString());
        Assert.AreEqual("summary=Investigate {device} priority=High assignee=Sam Patel", string.Join(' ', raise.Plan.Where(fact => fact.Label.Code is "step.jira.summary" or "step.jira.priority" or "step.jira.assignee").Select(fact => $"{fact.Label}={fact.Value}")));

        runbook.Inputs.Give(new Dictionary<string, string> { ["device"] = "lt-con-0142" });
        IReadOnlyList<StepReport> reports = await RunAsync(runbook, []);

        Assert.AreEqual("Succeeded Succeeded Succeeded", string.Join(' ', reports.Select(report => report.State)));
        (string key, string summary, _) = network.Jira.Raised().Single();
        Assert.AreEqual(("SOC-1052", "Investigate lt-con-0142"), (key, summary));
        JiraIssue issue = await jira.Jira.IssueAsync(key, CancellationToken.None);
        Assert.AreEqual(("High", "Sam Patel"), (issue.Priority, issue.Assignee));
        StringAssert.Contains(network.Jira.DescriptionOf(key), "lt-con-0142 is missing updates.", StringComparison.Ordinal);
        Assert.DoesNotContain("Checks:", network.Jira.DescriptionOf(key)!, StringComparison.Ordinal);
    }

    [TestMethod]
    [DataRow(true, "day", "Creates an issue in SOC (Bug) with the results of earlier steps, at most once a day.")]
    [DataRow(true, "open", "Creates an issue in SOC (Bug) with the results of earlier steps, unless one is still open.")]
    [DataRow(false, "day", "Creates an issue in SOC (Bug), at most once a day.")]
    [DataRow(false, "open", "Creates an issue in SOC (Bug), unless one is still open.")]
    public void A_raised_issue_s_own_purpose_says_what_goes_in_it_and_when(bool results, string once, string purpose)
    {
        string runbooks = $$$"""{"d":{"name":"D","steps":[{"id":"a","kind":"sign-in"},{"id":"b","kind":"jira-issue","after":["a"],"project":"SOC","type":"Bug","description":"Text","results":{{{(results ? "true" : "false")}}},"once":"{{{once}}}"}]}}""";

        Assert.AreEqual(purpose, Build(runbooks, jira).Steps[1].Purpose.ToString());
    }

    // A comment's own text goes above the results, or alone, and the purpose says which.
    [TestMethod]
    public async Task A_runbook_adds_its_own_comment_with_or_without_the_results()
    {
        const string Runbooks = """
            {"d":{"name":"D","steps":[
              {"id":"sign-in","kind":"sign-in"},
              {"id":"note","kind":"jira","after":["sign-in"],"issue":"SOC-1050","comment":"Handover from {runbook}.","results":false},
              {"id":"full","kind":"jira","after":["sign-in"],"issue":"SOC-1050"}]}}
            """;
        Runbook runbook = Build(Runbooks, jira);

        Assert.AreEqual("Adds a comment to SOC-1050.", runbook.Steps[1].Purpose.ToString());
        Assert.AreEqual("Adds the results of earlier steps to SOC-1050 as a comment.", runbook.Steps[2].Purpose.ToString());
        IReadOnlyList<StepReport> reports = await RunAsync(runbook, []);

        Assert.AreEqual("Succeeded Succeeded Succeeded", string.Join(' ', reports.Select(report => report.State)), string.Join(" | ", reports.Select(report => report.Error?.ToString())));
        IReadOnlyList<string> comments = await jira.Jira.CommentsAsync("SOC-1050", CancellationToken.None);
        Assert.Contains("Handover from D.", comments);
        Assert.IsTrue(comments.Any(comment => comment.StartsWith("D, 2026-12-16\nSign in to Azure:", StringComparison.Ordinal)), string.Join(" | ", comments));
    }

    // The day a record and a raised issue are dated is today in the time zone chosen in Settings,
    // as the app's clock gives it: at 09:30 UTC this computer, ten hours behind, is at 23:30 the day
    // before, and that is the day, unless times are shown in UTC.
    [TestMethod]
    [DataRow(TimesChoice.System, "2026-12-15")]
    [DataRow(TimesChoice.Utc, "2026-12-16")]
    public async Task A_record_and_a_raised_issue_are_dated_today_in_the_time_zone_chosen_in_settings(TimesChoice times, string day)
    {
        clock.SetLocalTimeZone(TimeZoneInfo.CreateCustomTimeZone("ten-behind", TimeSpan.FromHours(-10), "ten-behind", "ten-behind"));
        const string Runbooks = """
            {"d":{"name":"D","steps":[
              {"id":"sign-in","kind":"sign-in"},
              {"id":"full","kind":"jira","after":["sign-in"],"issue":"SOC-1050"},
              {"id":"raise","kind":"jira-issue","after":["sign-in"],"project":"SOC"}]}}
            """;
        Runbook runbook = new RunbookBuilder(sessions.For(DemoTenant.Profile), jira, new ShownClock(clock, times)).Build(RunbookSettings.AllFrom(RunbookSettingsTests.File(Runbooks)).Single());

        IReadOnlyList<StepReport> reports = await RunAsync(runbook, []);

        Assert.AreEqual("Succeeded Succeeded Succeeded", string.Join(' ', reports.Select(report => report.State)), string.Join(" | ", reports.Select(report => report.Error?.ToString())));
        IReadOnlyList<string> comments = await jira.Jira.CommentsAsync("SOC-1050", CancellationToken.None);
        Assert.IsTrue(comments.Any(comment => comment.StartsWith($"D, {day}\nSign in to Azure:", StringComparison.Ordinal)), string.Join(" | ", comments));
        (string key, string summary, _) = network.Jira.Raised().Single();
        Assert.AreEqual($"D, {day}", summary);
        using JsonDocument description = JsonDocument.Parse(network.Jira.DescriptionOf(key)!);
        StringAssert.StartsWith(AdfText.Text(description.RootElement), $"D, {day}\nSign in to Azure:", StringComparison.Ordinal);
    }

    [TestMethod]
    public void With_no_atlassian_profile_a_step_that_raises_an_issue_stands_in()
    {
        Runbook runbook = Build("""{"d":{"name":"D","steps":[{"id":"sign-in","kind":"sign-in"},{"id":"a","kind":"alerts","after":["sign-in"]},{"id":"raise","kind":"jira-issue","after":["a"],"project":"SOC","type":"Bug","name":"File it"}]}}""", null);

        NoSiteStep standIn = Assert.IsInstanceOfType<NoSiteStep>(runbook.Steps[2]);
        Assert.AreEqual(("raise", "File it", "a", true), (standIn.Id, standIn.Name.ToString(), standIn.DependsOn.Single(), standIn.Records));

        // Without the results the step records no check, and nor does its stand-in.
        Runbook plain = Build("""{"d":{"name":"D","steps":[{"id":"a","kind":"alerts"},{"id":"raise","kind":"jira-issue","after":["a"],"project":"SOC","results":false},{"id":"note","kind":"jira","after":["a"],"issue":"OPS-1","results":false,"comment":"Checked."}]}}""", null);
        Assert.AreEqual("False False", string.Join(' ', plain.Steps.Skip(1).Select(step => step.Records)));
    }

    [TestMethod]
    public async Task Steps_that_only_read_are_built_with_their_own_words_and_change_nothing()
    {
        Runbook runbook = Build("""
            {"access":{"name":"Access","steps":[
              {"id":"sign-in","kind":"sign-in"},
              {"id":"roles","kind":"pim-read","after":["sign-in"]},
              {"id":"queue","kind":"incidents","after":["sign-in"],"severity":"high","expect":"none"},
              {"id":"token","kind":"jira-check"},
              {"id":"alerts","kind":"alerts","after":["sign-in"],"window":"7d","severity":"medium","status":"any"},
              {"id":"ending","kind":"expiry","after":["sign-in"],"within":"90d"},
              {"id":"waiting","kind":"approvals","after":["sign-in"]}]}}
            """, jira);

        Assert.AreEqual("sign-in token | roles queue alerts ending waiting", string.Join(" | ", runbook.Stages.Select(stage => string.Join(' ', stage.Select(step => step.Id)))));
        Assert.AreEqual("Sign in to Azure|PIM roles|Incident queue|Jira API token|Alerts|Expiring credentials|Pending approvals", string.Join('|', runbook.Steps.Select(step => step.Name.ToString())));
        ExpiryStep ending = Assert.IsInstanceOfType<ExpiryStep>(runbook.Steps[5]);
        Assert.AreEqual((90, false, "kv-contoso-app kv-contoso-soc kv-contoso-finance"), (ending.Days, ending.ServicePrincipals, string.Join(' ', ending.Vaults)));
        _ = Assert.IsInstanceOfType<ApprovalsStep>(runbook.Steps[6]);
        AlertsStep alerts = Assert.IsInstanceOfType<AlertsStep>(runbook.Steps[4]);
        Assert.AreEqual((HuntWindow.LastWeek, "medium", false, HuntExpect.Anything), (alerts.Window, alerts.Severity, alerts.OpenOnly, alerts.Expect));
        IncidentsStep queue = Assert.IsInstanceOfType<IncidentsStep>(runbook.Steps[2]);
        Assert.AreEqual((HuntWindow.LastDay, "high", true, HuntExpect.NoRows), (queue.Window, queue.Severity, queue.OpenOnly, queue.Expect));
        IReadOnlyList<StepReport> run = await RunAsync(runbook, []);

        Assert.AreEqual("Succeeded Succeeded Succeeded Succeeded Succeeded Succeeded Succeeded", string.Join(' ', run.Select(report => report.State)));
        StepOutcome raised = run.Single(report => report.StepId == "alerts").Outcome!;
        Assert.AreEqual(("Id Severity Status Title Device Category Incident Created", false), (string.Join(' ', raised.Table!.Columns), raised.NeedsAttention));
        Assert.IsNotEmpty(raised.Table.Rows);
        StepOutcome found = run.Single(report => report.StepId == "queue").Outcome!;
        Assert.AreEqual(("2 incidents found, expected none.", true, 2), (found.Summary.ToString(), found.NeedsAttention, found.Table?.Rows.Count));
        Assert.IsTrue(network.Asked.All(asked => asked.StartsWith("GET ", StringComparison.Ordinal)), string.Join(", ", network.Asked));
    }

    // An alerts step of every service reads Graph's security API, and the made-up tenant answers it
    // with alerts from Defender for Endpoint, Office 365, Identity, Cloud Apps and Entra ID Protection.
    [TestMethod]
    public async Task An_alerts_step_of_every_service_is_built_to_read_graph_and_names_each_alerts_service()
    {
        Runbook runbook = Build("""{"d":{"name":"D","steps":[{"id":"every","kind":"alerts","source":"all","window":"7d","status":"any"}]}}""", null);

        AlertsStep every = Assert.IsInstanceOfType<AlertsStep>(runbook.Steps.Single());
        IReadOnlyList<StepReport> run = await RunAsync(runbook, []);

        Assert.AreEqual((AlertSource.All, AppTexts.StepAlertsAllPurpose.Format()), (every.Source, every.Purpose.ToString()));
        StepOutcome read = run.Single().Outcome!;
        Assert.AreEqual("Source", read.Table!.Columns[3]);
        Assert.AreEqual(
            "Cloud Apps Endpoint Entra ID Protection Identity Office 365 Sentinel",
            string.Join(' ', read.Table.Rows.Select(row => row[3]).Distinct().Order(StringComparer.Ordinal)));
        Assert.IsTrue(network.Asked.Any(asked => asked.StartsWith("GET graph.microsoft.com/v1.0/security/alerts_v2?", StringComparison.Ordinal)), string.Join(", ", network.Asked));
    }

    // An incidents step's owner, time and services reach the step built, each service by Graph's
    // name, and the made-up tenant answers them: the signed-in user's open incident, the open high
    // ones nobody owns from two services, and the high ones updated in the last week.
    [TestMethod]
    public async Task An_incidents_step_is_built_with_its_owner_time_and_services_and_reads_them()
    {
        Runbook runbook = Build("""
            {"d":{"name":"D","steps":[
              {"id":"mine","kind":"incidents","owner":"me","window":"any","severity":"medium","status":"open"},
              {"id":"nobodys","kind":"incidents","owner":"unassigned","window":"any","severity":"high","sources":["sentinel","endpoint"]},
              {"id":"updated","kind":"incidents","window":"7d","by":"updated","severity":"high","status":"any"}]}}
            """, null);

        IncidentsStep mine = Assert.IsInstanceOfType<IncidentsStep>(runbook.Steps[0]);
        IncidentsStep nobodys = Assert.IsInstanceOfType<IncidentsStep>(runbook.Steps[1]);
        IncidentsStep updated = Assert.IsInstanceOfType<IncidentsStep>(runbook.Steps[2]);
        Assert.AreEqual((IncidentOwner.Me, true, false, 0), (mine.Owner, mine.AnyTime, mine.ByUpdated, mine.Sources.Count));
        Assert.AreEqual((IncidentOwner.Unassigned, true, "microsoftDefenderForEndpoint microsoftSentinel"), (nobodys.Owner, nobodys.AnyTime, string.Join(' ', nobodys.Sources)));
        Assert.AreEqual((IncidentOwner.Anyone, false, true, HuntWindow.LastWeek), (updated.Owner, updated.AnyTime, updated.ByUpdated, updated.Window));
        IReadOnlyList<StepReport> run = await RunAsync(runbook, []);

        Assert.AreEqual("Succeeded Succeeded Succeeded", string.Join(' ', run.Select(report => report.State)));
        Assert.AreEqual("4124", Ids(run, "mine"));
        Assert.AreEqual("4127 4126", Ids(run, "nobodys"));
        Assert.AreEqual("4127 4126 4109", Ids(run, "updated"));
        Assert.Contains("GET graph.microsoft.com/v1.0/me?%24select=userPrincipalName", network.Asked, "Me is the signed-in user, read first.");

        static string Ids(IReadOnlyList<StepReport> run, string step) =>
            string.Join(' ', run.Single(report => report.StepId == step).Outcome!.Table!.Rows.Select(row => row[0]));
    }

    // A sign-in refused in an earlier run is asked again as each run starts: the person may have run
    // az login since. Both the runbooks built from settings and the app's own check do so.
    [TestMethod]
    public void Each_run_starts_by_forgetting_which_sign_ins_needed_the_person()
    {
        Action forget = sessions.For(DemoTenant.Profile).SignIn.ForgetNeedsPerson;

        Assert.AreEqual(forget, Build("""{"d":{"name":"D","steps":[{"id":"a","kind":"sign-in"}]}}""", null).Starting);
        Assert.AreEqual(forget, SetupCheck.For(sessions.For(DemoTenant.Profile), null).Starting);
    }

    // Each API that takes a password or token has it looked for in the store, beside the rest, and
    // nothing is sent to it: one whose password isn't set fails saying where to set it.
    [TestMethod]
    public async Task The_setup_check_looks_for_each_apis_password_or_token_and_sends_nothing_to_it()
    {
        HttpApis apis = new([.. DemoTenant.ApiList, new HttpApi("status", "Status", new Uri("https://status.contoso.example/"), ApiAuth.None, null), new HttpApi("itsm", "ITSM", new Uri("https://itsm.contoso.example/api/"), ApiAuth.Bearer, null)], network, new MemorySecretStore(), clock, "ldo-dotnet/test");
        apis.Keep(apis.All[0], DemoCmdb.Password);
        Runbook check = SetupCheck.For(sessions.For(DemoTenant.Profile), null, apis);

        Assert.AreEqual("network sign-in api-cmdb api-itsm | pim hunting", string.Join(" | ", check.Stages.Select(stage => string.Join(' ', stage.Select(step => step.Id)))));
        Assert.AreEqual("CMDB API|ITSM API", string.Join('|', check.Steps.Where(step => step.Id.StartsWith("api-", StringComparison.Ordinal)).Select(step => step.Name.ToString())));
        IReadOnlyList<StepReport> run = await RunAsync(check, []);

        Assert.AreEqual(("Succeeded", "Failed"), (run.Single(report => report.StepId == "api-cmdb").State.ToString(), run.Single(report => report.StepId == "api-itsm").State.ToString()));
        Assert.AreEqual("apis.no.token", Assert.IsInstanceOfType<AuthException>(run.Single(report => report.StepId == "api-itsm").Error).Code);
        Assert.IsFalse(network.Asked.Any(asked => asked.Contains(DemoCmdb.Host, StringComparison.Ordinal) || asked.Contains("itsm.contoso.example", StringComparison.Ordinal)), string.Join(", ", network.Asked));
    }

    [TestMethod]
    public async Task The_apps_own_setup_check_reads_every_part_and_checks_jira_only_when_there_is_a_site()
    {
        Runbook with = SetupCheck.For(sessions.For(DemoTenant.Profile), jira);
        Runbook without = SetupCheck.For(sessions.For(DemoTenant.Profile), null);

        Assert.AreEqual(("setup-check", "Setup check"), (with.Id, with.Name.ToString()));
        Assert.AreEqual("network sign-in jira | pim hunting", string.Join(" | ", with.Stages.Select(stage => string.Join(' ', stage.Select(step => step.Id)))));
        Assert.AreEqual("network sign-in | pim hunting", string.Join(" | ", without.Stages.Select(stage => string.Join(' ', stage.Select(step => step.Id)))));

        IReadOnlyList<StepReport> run = await RunAsync(with, []);

        Assert.AreEqual("Succeeded Succeeded Succeeded Succeeded Succeeded", string.Join(' ', run.Select(report => report.State)), string.Join(" / ", run.Select(report => report.Error?.Message)));
        Assert.AreEqual(1, run.Single(report => report.StepId == "hunting").Outcome?.Table?.Rows.Count);
        StepOutcome? reach = run.Single(report => report.StepId == "network").Outcome;
        Assert.AreEqual(("Reached all 4 services.", false), (reach?.Summary.ToString(), reach?.NeedsAttention));
        Assert.IsTrue(network.Asked.Where(asked => !asked.Contains("runHuntingQuery", StringComparison.Ordinal)).All(asked => asked.StartsWith("GET ", StringComparison.Ordinal)), string.Join(", ", network.Asked));
    }

    [TestMethod]
    public async Task A_written_runbook_runs_on_the_made_up_tenant_and_site_and_records_once()
    {
        Runbook runbook = Build(RunbookSettingsTests.DailyChecks, jira);
        IReadOnlyList<StepReport> first = await RunAsync(runbook, []);

        IReadOnlyList<StepReport> second = await RunAsync(runbook, first);

        Assert.AreEqual("Succeeded Succeeded Succeeded Failed", string.Join(' ', first.Select(report => report.State)));
        Assert.AreEqual("Succeeded Succeeded Succeeded Succeeded", string.Join(' ', second.Select(report => report.State)));
        Assert.AreEqual("Added comment to SOC-1042. Checks: 1. Findings: 3.", second[3].Outcome?.Summary.ToString());
        Assert.HasCount(1, network.Jira.CommentsOn(DemoJiraSite.ChecksIssue));
    }

    // A runbook set to one profile: on it, it runs; on any other its sign-in fails before anything
    // is asked, and the steps that wait for it are not run, so the wrong tenant is never read.
    [TestMethod]
    public async Task A_runbook_set_to_a_profile_runs_on_it_and_on_another_stops_at_its_sign_in()
    {
        const string Written = """
            {"set":{"name":"Set","steps":[
              {"id":"sign-in","kind":"sign-in","profile":"PROFILE"},
              {"id":"alerts","kind":"alerts","after":["sign-in"]}]}}
            """;
        Runbook here = Build(Written.Replace("PROFILE", DemoTenant.ProfileName, StringComparison.Ordinal), null);
        Runbook elsewhere = Build(Written.Replace("PROFILE", "fabrikam", StringComparison.Ordinal), null);

        IReadOnlyList<StepReport> ran = await RunAsync(here, []);
        int asked = network.Asked.Count;
        IReadOnlyList<StepReport> stopped = await RunAsync(elsewhere, []);

        Assert.AreEqual("Succeeded Succeeded", string.Join(' ', ran.Select(report => report.State)));
        Assert.AreEqual("Failed Skipped", string.Join(' ', stopped.Select(report => report.State)));
        Assert.AreEqual("step.other.profile", Assert.IsInstanceOfType<ConfigException>(stopped[0].Error).Code);
        Assert.AreEqual(asked, network.Asked.Count, "Nothing was asked of the tenant.");
    }

    [TestMethod]
    public void The_builder_takes_no_null_runbook() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => new RunbookBuilder(sessions.For(DemoTenant.Profile), jira, clock).Build(null!));

    private Runbook Build(string runbooks, AtlassianSession? atlassian, HttpApis? apis = null) =>
        new RunbookBuilder(sessions.For(DemoTenant.Profile), atlassian, clock, apis).Build(RunbookSettings.AllFrom(RunbookSettingsTests.File(runbooks)).Single());

    // The services its Sign in step says it checks.
    private static string Services(Runbook runbook) => runbook.Steps[0].Plan.Single(fact => fact.Label.Code == "step.sign.in.services").Value;

    // The engine works on the thread pool, so the made-up clock moves a little at a time and waits
    // for the work to catch up.
    private async Task<IReadOnlyList<StepReport>> RunAsync(Runbook runbook, IReadOnlyList<StepReport> kept)
    {
        Task<IReadOnlyList<StepReport>> run = new RunbookRunner(clock).RunAsync(runbook, kept, _ => { }, CancellationToken.None);
        for (int tick = 0; tick < 2000 && !run.IsCompleted; tick++)
        {
            clock.Advance(TimeSpan.FromSeconds(0.1));
            await Task.Delay(2);
        }

        return await run;
    }
}
