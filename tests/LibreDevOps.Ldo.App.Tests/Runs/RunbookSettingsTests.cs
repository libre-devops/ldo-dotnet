using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.Atlassian.Jira;
using LibreDevOps.Ldo.Core.Apis;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Settings;
using LibreDevOps.Ldo.MicrosoftCloud.Defender;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.Incidents;
using LibreDevOps.Ldo.MicrosoftCloud.Pim;

namespace LibreDevOps.Ldo.App.Tests.Runs;

[TestClass]
public sealed class RunbookSettingsTests
{
    internal const string DailyChecks = /*lang=json,strict*/ """
        {
          "windows-11-daily-checks": {
            "name": "Windows 11 daily checks",
            "purpose": "Checks the Windows 11 estate and records what it found.",
            "steps": [
              { "id": "sign-in", "kind": "sign-in" },
              { "id": "pim", "kind": "pim", "after": ["sign-in"], "area": "entra", "role": "Security Reader", "reason": "Windows 11 daily checks", "duration": "1h" },
              { "id": "updates", "kind": "hunt", "after": ["pim"], "name": "Devices behind on updates", "window": "7d", "expect": "none",
                "query": ["DeviceTvmSoftwareVulnerabilities", "| where OSPlatform == \"Windows11\"", "| summarize Missing = dcount(CveId) by DeviceName", "| where Missing > 25"] },
              { "id": "jira", "kind": "jira", "after": ["updates"], "issue": "soc-1042", "purpose": "Keeps the day's record." }
            ]
          }
        }
        """;

    // A step for a role whose policy requires a ticket number gives it, as PIM records it.
    [TestMethod]
    public void A_pim_step_reads_its_ticket_number_and_system()
    {
        const string Ticketed = """{"deploy":{"name":"Deploy","steps":[{"id":"pim","kind":"pim","area":"azure","role":"Contributor","reason":"Deploy","ticket":"OPS-123","ticket_system":"Jira"}]}}""";

        PimStepSettings pim = Assert.IsInstanceOfType<PimStepSettings>(RunbookSettings.AllFrom(File(Ticketed)).Single().Steps.Single());

        Assert.AreEqual(new PimStepRole(PimArea.Azure, "Contributor", null, "Deploy", null, "OPS-123", "Jira"), pim.Role);
    }

    [TestMethod]
    public void A_runbook_is_read_with_its_steps_in_order_and_each_kinds_own_values()
    {
        RunbookSettings runbook = RunbookSettings.AllFrom(File(DailyChecks)).Single();

        Assert.AreEqual(("windows-11-daily-checks", "Windows 11 daily checks", 4), (runbook.Id, runbook.Name, runbook.Steps.Count));
        Assert.IsInstanceOfType<SignInStepSettings>(runbook.Steps[0]);
        PimStepSettings pim = Assert.IsInstanceOfType<PimStepSettings>(runbook.Steps[1]);
        Assert.AreEqual(new PimStepRole(PimArea.Entra, "Security Reader", null, "Windows 11 daily checks", "1h"), pim.Role);
        HuntStepSettings hunt = Assert.IsInstanceOfType<HuntStepSettings>(runbook.Steps[2]);
        Assert.AreEqual(("Devices behind on updates", "pim", 4, HuntWindow.LastWeek), (hunt.Basics.Name, hunt.Basics.After.Single(), hunt.Query.Split('\n').Length, hunt.Window));
        Assert.AreEqual(HuntExpect.NoRows, hunt.Expect);
        JiraStepSettings jira = Assert.IsInstanceOfType<JiraStepSettings>(runbook.Steps[3]);
        Assert.AreEqual(("SOC-1042", "runbooks.windows-11-daily-checks.steps[3]", "Keeps the day's record."), (jira.Issue, jira.Basics.Place, jira.Basics.Purpose));
    }

    [TestMethod]
    public void An_incidents_step_reads_its_window_severity_status_and_expectation_and_defaults_to_the_days_open_incidents()
    {
        RunbookSettings runbook = RunbookSettings.AllFrom(File("""
            {"q":{"name":"Q","steps":[
              {"id":"high","kind":"incidents","window":"7d","severity":"medium","status":"any","expect":"none"},
              {"id":"all","kind":"incidents"}]}}
            """)).Single();

        IncidentsStepSettings high = (IncidentsStepSettings)runbook.Steps[0];
        IncidentsStepSettings all = (IncidentsStepSettings)runbook.Steps[1];
        Assert.AreEqual((HuntWindow.LastWeek, "medium", false, HuntExpect.NoRows), (high.Window, high.Severity, high.OpenOnly, high.Expect));
        Assert.AreEqual((HuntWindow.LastDay, null, true, HuntExpect.Anything), (all.Window, all.Severity, all.OpenOnly, all.Expect));
        Assert.AreEqual((false, false, IncidentOwner.Anyone, 0), (all.AnyTime, all.ByUpdated, all.Owner, all.Sources.Count), "A step with none of the newer keys reads as it did before them.");
    }

    // Whose incidents, from which services (each once, kept in the order the app offers them), on
    // which time, and the open queue at any time, which the Incidents page opens at its widest.
    [TestMethod]
    public void An_incidents_step_reads_whose_from_which_services_on_which_time_and_open_ones_at_any_time()
    {
        RunbookSettings runbook = RunbookSettings.AllFrom(File("""
            {"q":{"name":"Q","steps":[
              {"id":"mine","kind":"incidents","owner":"me","by":"updated","sources":["sentinel","endpoint"]},
              {"id":"queue","kind":"incidents","window":"any","status":"open","owner":"unassigned"},
              {"id":"all","kind":"incidents","owner":"anyone","by":"created"}]}}
            """)).Single();

        IncidentsStepSettings mine = (IncidentsStepSettings)runbook.Steps[0];
        IncidentsStepSettings queue = (IncidentsStepSettings)runbook.Steps[1];
        IncidentsStepSettings all = (IncidentsStepSettings)runbook.Steps[2];
        Assert.AreEqual((IncidentOwner.Me, true, false, "endpoint sentinel", HuntWindow.LastDay), (mine.Owner, mine.ByUpdated, mine.AnyTime, string.Join(' ', mine.Sources), mine.Window));
        Assert.AreEqual((IncidentOwner.Unassigned, true, false, HuntWindow.LastMonth, true), (queue.Owner, queue.AnyTime, queue.ByUpdated, queue.Window, queue.OpenOnly));
        Assert.AreEqual((IncidentOwner.Anyone, false, 0), (all.Owner, all.ByUpdated, all.Sources.Count));
    }

    [TestMethod]
    public void An_alerts_step_reads_the_same_keys_as_an_incidents_step_with_the_same_defaults()
    {
        RunbookSettings runbook = RunbookSettings.AllFrom(File("""
            {"a":{"name":"A","steps":[
              {"id":"high","kind":"alerts","window":"1h","severity":"high","status":"any","expect":"some"},
              {"id":"all","kind":"alerts"}]}}
            """)).Single();

        AlertsStepSettings high = (AlertsStepSettings)runbook.Steps[0];
        AlertsStepSettings all = (AlertsStepSettings)runbook.Steps[1];
        Assert.AreEqual((HuntWindow.LastHour, "high", false, HuntExpect.SomeRows), (high.Window, high.Severity, high.OpenOnly, high.Expect));
        Assert.AreEqual((HuntWindow.LastDay, null, true, HuntExpect.Anything), (all.Window, all.Severity, all.OpenOnly, all.Expect));
        Assert.AreEqual((AlertSource.Endpoint, AlertSource.Endpoint), (high.Source, all.Source));
    }

    // Defender for Endpoint's alerts unless told every service's, whose table names each alert's
    // service, which a hunt after it may be given.
    [TestMethod]
    public void An_alerts_step_reads_defender_for_endpoint_unless_told_every_service_and_a_hunt_may_take_the_source()
    {
        RunbookSettings runbook = RunbookSettings.AllFrom(File("""
            {"a":{"name":"A","steps":[
              {"id":"endpoint","kind":"alerts","source":"endpoint"},
              {"id":"every","kind":"alerts","source":"all"},
              {"id":"hunt","kind":"hunt","after":["every"],"query":"T","use":[{"step":"every","column":"Source","as":"sources"}]}]}}
            """)).Single();

        Assert.AreEqual((AlertSource.Endpoint, AlertSource.All), (((AlertsStepSettings)runbook.Steps[0]).Source, ((AlertsStepSettings)runbook.Steps[1]).Source));
        Assert.AreEqual("Id Severity Status Source Title Device Category Incident Created", string.Join(' ', RunbookSettings.ColumnsOf(runbook.Steps[1])!));
        Assert.AreEqual("Id Severity Status Title Device Category Incident Created", string.Join(' ', RunbookSettings.ColumnsOf(runbook.Steps[0])!));
        ConfigException refused = Assert.ThrowsExactly<ConfigException>(() => RunbookSettings.AllFrom(File("""{"a":{"name":"A","steps":[{"id":"x","kind":"alerts","source":"office"}]}}""")));
        Assert.AreEqual("settings.bad.field", refused.Code);
        Assert.Contains("runbooks.a.steps[0].source", refused.Message, StringComparison.Ordinal);
        _ = Assert.ThrowsExactly<ConfigException>(() => RunbookSettings.AllFrom(File("""
            {"a":{"name":"A","steps":[{"id":"endpoint","kind":"alerts"},{"id":"hunt","kind":"hunt","after":["endpoint"],"query":"T","use":[{"step":"endpoint","column":"Source","as":"sources"}]}]}}
            """)));
    }

    [TestMethod]
    public void An_expiry_step_takes_its_days_as_the_cli_does_and_reads_the_enterprise_apps_only_when_told()
    {
        RunbookSettings runbook = RunbookSettings.AllFrom(File("""
            {"e":{"name":"E","steps":[
              {"id":"week","kind":"expiry","within":"7d","service_principals":true},
              {"id":"month","kind":"expiry"}]}}
            """)).Single();

        ExpiryStepSettings week = (ExpiryStepSettings)runbook.Steps[0];
        ExpiryStepSettings month = (ExpiryStepSettings)runbook.Steps[1];
        Assert.AreEqual((7, true), (week.Days, week.ServicePrincipals));
        Assert.AreEqual((30, false), (month.Days, month.ServicePrincipals));
    }

    [TestMethod]
    public void A_devices_step_takes_its_days_as_the_cli_does_and_thirty_when_not_given()
    {
        RunbookSettings runbook = RunbookSettings.AllFrom(File("""
            {"d": {"name": "D", "steps": [
              {"id": "quiet", "kind": "devices", "older_than": "45d", "expect": "none"},
              {"id": "any", "kind": "devices"}]}}
            """)).Single();

        DevicesStepSettings[] steps = [.. runbook.Steps.Cast<DevicesStepSettings>()];

        Assert.AreEqual((45, HuntExpect.NoRows), (steps[0].Days, steps[0].Expect));
        Assert.AreEqual((30, HuntExpect.Anything), (steps[1].Days, steps[1].Expect));
    }

    // Whether this computer has such a profile is not the file's to say: a runbook made on another still opens.
    [TestMethod]
    public void A_sign_in_may_name_the_one_profile_its_runbook_runs_on_and_names_none_unless_it_does()
    {
        RunbookSettings runbook = RunbookSettings.AllFrom(File("""
            {"d":{"name":"D","steps":[
              {"id": "set", "kind": "sign-in", "profile": "Contoso.prod_2-eu"},
              {"id": "any", "kind": "sign-in"}]}}
            """)).Single();

        Assert.AreEqual(("Contoso.prod_2-eu", null), (((SignInStepSettings)runbook.Steps[0]).Profile, ((SignInStepSettings)runbook.Steps[1]).Profile));
    }

    [TestMethod]
    public void A_file_with_no_runbooks_has_none() =>
        Assert.IsEmpty(RunbookSettings.AllFrom(SettingsFile.Parse("{}", "settings.json")));

    [TestMethod]
    [DataRow("""{"Daily":{}}""", "Runbook ID Daily isn't valid.", DisplayName = "a runbook's id")]
    [DataRow("""{"setup-check":{}}""", "Runbook ID setup-check is reserved for the built-in Setup check.", DisplayName = "the app's own runbook's id")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"pim-read","area":"azure"}]}}""", "runbooks.d.steps[0].area.", DisplayName = "a read step with a key of another kind")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"sign-in","profile":"two words"}]}}""", "runbooks.d.steps[0].profile must be a profile's name: letters, digits, dots, underscores and hyphens.", DisplayName = "a profile that could not be a profile's name")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"sign-in","profile":""}]}}""", "runbooks.d.steps[0].profile must be a profile's name", DisplayName = "a profile of no name")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"sign-in","profile":7}]}}""", "runbooks.d.steps[0].profile", DisplayName = "a profile that is not text")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"pim-read","profile":"soc"}]}}""", "runbooks.d.steps[0].profile.", DisplayName = "a profile on a step that is not a sign-in")]
    [DataRow("""{"d":{"steps":[{"id":"a","kind":"sign-in"}]}}""", "Settings file: runbooks.d is missing name.", DisplayName = "no name")]
    [DataRow("""{"d":{"name":"D","owner":"x","steps":[]}}""", "runbooks.d.owner.", DisplayName = "a key it does not know")]
    [DataRow("""{"d":{"name":"D"}}""", "runbooks.d.steps must be a list of one or more steps.", DisplayName = "no steps")]
    [DataRow("""{"d":{"name":"D","steps":[]}}""", "runbooks.d.steps must be a list of one or more steps.", DisplayName = "empty steps")]
    [DataRow("""{"d":{"name":"D","steps":[{"kind":"sign-in"}]}}""", "runbooks.d.steps[0] is missing id.", DisplayName = "no id")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"Sign In","kind":"sign-in"}]}}""", "runbooks.d.steps[0].id must be a name of lower-case letters, digits and hyphens.", DisplayName = "a step's id")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a\n","kind":"sign-in"}]}}""", "runbooks.d.steps[0].id must be a name", DisplayName = "an id with a line break")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"sign-in"},{"id":"a","kind":"sign-in"}]}}""", "runbooks.d.steps[1].id: a is already used by an earlier step.", DisplayName = "an id twice")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"hunt","after":["b"],"query":"T"},{"id":"b","kind":"sign-in"}]}}""", "runbooks.d.steps[0].after: b isn't an earlier step.", DisplayName = "after a later step")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a"}]}}""", "runbooks.d.steps[0] is missing kind.", DisplayName = "no kind")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"email"}]}}""", "runbooks.d.steps[0].kind must be sign-in, pim, pim-read, hunt, incidents, alerts, devices, expiry, approvals, ingestion, defender-for-cloud, cases, pivot, device-checks, incident, detections, conditional-access, http, manual, jira, jira-check or jira-issue.", DisplayName = "a kind it does not know")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"sign-in"},{"id":"b","kind":"sign-in","after":["a"]}]}}""", "runbooks.d.steps[1].after.", DisplayName = "a sign-in waiting")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"pim","role":"R","reason":"r"}]}}""", "runbooks.d.steps[0] is missing area.", DisplayName = "no area")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"pim","area":"aad","role":"R","reason":"r"}]}}""", "runbooks.d.steps[0].area must be entra, groups or azure.", DisplayName = "an area it does not know")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"pim","area":"azure","role":"R"}]}}""", "runbooks.d.steps[0] is missing reason.", DisplayName = "no reason")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"hunt"}]}}""", "runbooks.d.steps[0] is missing query.", DisplayName = "no query")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"hunt","query":"T","expect":"few"}]}}""", "runbooks.d.steps[0].expect must be none or some.", DisplayName = "an expectation it does not know")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"defender-for-cloud","severity":"critical"}]}}""", "runbooks.d.steps[0].severity must be high, medium or low.", DisplayName = "a severity Defender for Cloud does not have")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"defender-for-cloud","subscription":"x"}]}}""", "runbooks.d.steps[0].subscription", DisplayName = "a Defender for Cloud step with a key it does not take")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"cases","show":"closed"}]}}""", "runbooks.d.steps[0].show must be sla, unassigned or open.", DisplayName = "cases it does not show")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"cases","status":"open"}]}}""", "runbooks.d.steps[0].status.", DisplayName = "a cases step with an incidents step's key")]
    [DataRow("""{"d":{"name":"D","inputs":[{"as":"ip","kind":"ip"}],"steps":[{"id":"a","kind":"pivot","indicators":"{ip}"}]}}""", "runbooks.d.steps[0] is missing type.", DisplayName = "a pivot with no type")]
    [DataRow("""{"d":{"name":"D","inputs":[{"as":"ip","kind":"ip"}],"steps":[{"id":"a","kind":"pivot","type":"domain","indicators":"{ip}"}]}}""", "runbooks.d.steps[0].type must be ip, hash or user.", DisplayName = "a pivot on a type the Pivot page does not have")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"pivot","type":"ip","indicators":"203.0.113.66"}]}}""", "runbooks.d.steps[0].indicators must be the placeholder of one of the runbook's inputs, such as {ip}.", DisplayName = "a pivot on an address written in")]
    [DataRow("""{"d":{"name":"D","inputs":[{"as":"ip","kind":"ip"}],"steps":[{"id":"a","kind":"pivot","type":"ip","indicators":"{ip} {ip}"}]}}""", "runbooks.d.steps[0].indicators must be the placeholder of one of the runbook's inputs", DisplayName = "a pivot on a placeholder with more")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"pivot","type":"ip"}]}}""", "runbooks.d.steps[0].indicators must be the placeholder of one of the runbook's inputs, such as {ip}, or use in its place: one of the two at least.", DisplayName = "a pivot on nothing")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"pivot","type":"ip","indicators":"{ip}"}]}}""", "runbooks.d.steps[0].indicators must be placeholders of the runbook's ip inputs: {ip} is none of them.", DisplayName = "a pivot on an input the runbook does not ask for")]
    [DataRow("""{"d":{"name":"D","inputs":[{"as":"device","kind":"device"}],"steps":[{"id":"a","kind":"pivot","type":"hash","indicators":"{device}"}]}}""", "runbooks.d.steps[0].indicators must be placeholders of the runbook's hash inputs: {device} is none of them.", DisplayName = "a pivot on an input of another kind")]
    [DataRow("""{"d":{"name":"D","inputs":[{"as":"ip","kind":"ip"}],"steps":[{"id":"a","kind":"pivot","type":"ip","indicators":"{ip}","window":"2d"}]}}""", "runbooks.d.steps[0].window must be 30d, 7d, 24h or 1h.", DisplayName = "a pivot window it does not know")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"pim-read"},{"id":"b","kind":"pivot","type":"ip","use":[{"step":"a","column":"Role","as":"x"}]}]}}""", "runbooks.d.steps[1].use[0].step must be a step that lists rows", DisplayName = "a pivot on a step that lists no rows")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"alerts"},{"id":"b","kind":"pivot","type":"ip","use":[{"step":"a","column":"Host","as":"x"}]}]}}""", "runbooks.d.steps[1].use[0].column must be one of a's columns", DisplayName = "a pivot on a column a check does not have")]
    [DataRow("""{"d":{"name":"D","inputs":[{"as":"x","kind":"ip"}],"steps":[{"id":"a","kind":"alerts"},{"id":"b","kind":"pivot","type":"ip","use":[{"step":"a","column":"Device","as":"x"}]}]}}""", "runbooks.d.steps[1].use[0].as must be a name the runbook's inputs do not have already.", DisplayName = "a pivot's list named as an input")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"device-checks"}]}}""", "runbooks.d.steps[0].devices must be a list of device names or the placeholders of the runbook's device inputs, or use in its place: one of the two at least.", DisplayName = "device checks of nothing")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"device-checks","devices":[]}]}}""", "runbooks.d.steps[0].devices must be a list of up to 200 device names, such as web01, or the placeholders of the runbook's device inputs, such as {device}, each once.", DisplayName = "device checks of an empty list")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"device-checks","devices":["web 01"]}]}}""", "runbooks.d.steps[0].devices must be a list of up to 200 device names", DisplayName = "device checks of a name that isn't one")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"device-checks","devices":["web01","WEB01."]}]}}""", "runbooks.d.steps[0].devices must be a list of up to 200 device names", DisplayName = "device checks of one device twice")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"device-checks","devices":["{device}"]}]}}""", "runbooks.d.steps[0].devices must be placeholders of the runbook's device inputs: {device} is none of them.", DisplayName = "device checks of an input the runbook does not ask for")]
    [DataRow("""{"d":{"name":"D","inputs":[{"as":"ip","kind":"ip"}],"steps":[{"id":"a","kind":"device-checks","devices":["{ip}"]}]}}""", "runbooks.d.steps[0].devices must be placeholders of the runbook's device inputs: {ip} is none of them.", DisplayName = "device checks of an input of another kind")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"device-checks","devices":["web01"],"checks":["tags"]}]}}""", "runbooks.d.steps[0].checks must be a list of checks, each once: entra, defender, active, intune, compliant, antivirus.", DisplayName = "a device check the step does not make")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"device-checks","devices":["web01"],"checks":["entra","entra"]}]}}""", "runbooks.d.steps[0].checks must be a list of checks, each once", DisplayName = "a device check twice")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"device-checks","devices":["web01"],"checks":[]}]}}""", "runbooks.d.steps[0].checks must be a list of checks, each once", DisplayName = "no device checks")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"sign-in"},{"id":"b","kind":"device-checks","use":[{"step":"a","column":"Device","as":"x"}]}]}}""", "runbooks.d.steps[1].use[0].step must be a step that lists rows", DisplayName = "device checks of a step that lists no rows")]
    [DataRow("""{"d":{"name":"D","inputs":[{"as":"x","kind":"device"}],"steps":[{"id":"a","kind":"alerts"},{"id":"b","kind":"device-checks","use":[{"step":"a","column":"Device","as":"x"}]}]}}""", "runbooks.d.steps[1].use[0].as must be a name the runbook's inputs do not have already.", DisplayName = "a device check's list named as an input")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"incident"}]}}""", "runbooks.d.steps[0] is missing incident.", DisplayName = "a read incident step with no incident")]
    [DataRow("""{"d":{"name":"D","inputs":[{"as":"incident","kind":"incident"}],"steps":[{"id":"a","kind":"incident","incident":"4127"}]}}""", "runbooks.d.steps[0].incident must be one of the runbook's Incident inputs, written in braces, such as {incident}.", DisplayName = "an incident typed in place of an input")]
    [DataRow("""{"d":{"name":"D","inputs":[{"as":"incident","kind":"incident"}],"steps":[{"id":"a","kind":"incident","incident":"{Incident Id}"}]}}""", "runbooks.d.steps[0].incident must be one of the runbook's Incident inputs", DisplayName = "an incident input that could not be an input's name")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"incident","incident":"{incident}"}]}}""", "runbooks.d.steps[0].incident must be one of the runbook's Incident inputs", DisplayName = "an incident input the runbook doesn't ask for")]
    [DataRow("""{"d":{"name":"D","inputs":[{"as":"incident","kind":"device"}],"steps":[{"id":"a","kind":"incident","incident":"{incident}"}]}}""", "runbooks.d.steps[0].incident must be one of the runbook's Incident inputs", DisplayName = "an incident input of another kind")]
    [DataRow("""{"d":{"name":"D","inputs":[{"as":"incident","kind":"incident"}],"steps":[{"id":"a","kind":"incident","incident":"{incident}","window":"7d"}]}}""", "runbooks.d.steps[0].window.", DisplayName = "a read incident step with a key it does not take")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"detections","status":"enabled"}]}}""", "runbooks.d.steps[0].status must be auto-disabled, disabled or any.", DisplayName = "a detection rules status it does not know")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"detections","severity":"high"}]}}""", "runbooks.d.steps[0].severity.", DisplayName = "a detection rules check with a key it does not take")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"conditional-access","window":"any"}]}}""", "runbooks.d.steps[0].window must be 30d, 7d, 24h or 1h.", DisplayName = "a Conditional Access window it does not know")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"conditional-access","state":"on"}]}}""", "runbooks.d.steps[0].state must be enabled, report-only, disabled or any.", DisplayName = "a Conditional Access state it does not know")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"manual"}]}}""", "runbooks.d.steps[0] is missing instructions.", DisplayName = "a manual check with no instructions")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"manual","instructions":["  "]}]}}""", "runbooks.d.steps[0].instructions must be text of up to 2000 characters, with no control characters but tabs and line breaks.", DisplayName = "a manual check with blank instructions")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"manual","instructions":"Bell\u0007"}]}}""", "runbooks.d.steps[0].instructions must be text of up to 2000 characters", DisplayName = "a manual check's instructions with a control character")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"manual","instructions":"Look.","link":"http://contoso.example/soc"}]}}""", "runbooks.d.steps[0].link must be an https address, such as https://contoso.sharepoint.com/sites/soc.", DisplayName = "a manual check's link that isn't https")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"manual","instructions":"Look.","link":"https://avery:secret@contoso.example/soc"}]}}""", "runbooks.d.steps[0].link must be an https address", DisplayName = "a manual check's link with a user name and password")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"manual","instructions":"Look.","link":"mailbox"}]}}""", "runbooks.d.steps[0].link must be an https address", DisplayName = "a manual check's link that isn't an address")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"manual","instructions":"Look.","query":"T"}]}}""", "runbooks.d.steps[0].query.", DisplayName = "a manual check with a hunt's key")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"manual","instructions":"Look."},{"id":"b","kind":"hunt","query":"T","only_if":{"step":"a","found":"some"}}]}}""", "runbooks.d.steps[1].only_if.found must be used only on a step that lists rows", DisplayName = "only if a manual check found some")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"ingestion","window":"0d"}]}}""", "runbooks.d.steps[0].window must be a number of days from 1d to 730d, such as 30d.", DisplayName = "an ingestion window of no days")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"ingestion","window":"731d"}]}}""", "runbooks.d.steps[0].window must be a number of days from 1d to 730d, such as 30d.", DisplayName = "an ingestion window past two years")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"ingestion","window":"2w"}]}}""", "runbooks.d.steps[0].window must be a number of days from 1d to 730d, such as 30d.", DisplayName = "an ingestion window in weeks")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"ingestion","window":"7d","quiet_after":"7d"}]}}""", "runbooks.d.steps[0].quiet_after must be a number of hours or days shorter than the window, such as 24h or 2d.", DisplayName = "a quiet time as long as the window")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"ingestion","quiet_after":"0h"}]}}""", "runbooks.d.steps[0].quiet_after must be a number of hours or days shorter than the window, such as 24h or 2d.", DisplayName = "a quiet time of nothing")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"ingestion","quiet_after":"1 day"}]}}""", "runbooks.d.steps[0].quiet_after must be a number of hours or days shorter than the window, such as 24h or 2d.", DisplayName = "a quiet time in words")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"ingestion","workspace":"law soc"}]}}""", "runbooks.d.steps[0].workspace must be a Log Analytics workspace's Workspace ID, resource id or name.", DisplayName = "an ingestion workspace that names none")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"hunt","query":"T","workspace":"law soc"}]}}""", "runbooks.d.steps[0].workspace must be a Log Analytics workspace's Workspace ID, resource id or name.", DisplayName = "a workspace that names none")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"incidents","status":"closed"}]}}""", "runbooks.d.steps[0].status must be open or any.", DisplayName = "an incidents status it does not know")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"incidents","severity":"critical"}]}}""", "runbooks.d.steps[0].severity must be high, medium, low or informational.", DisplayName = "a severity it does not know")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"incidents","window":"2d"}]}}""", "runbooks.d.steps[0].window must be 30d, 7d, 24h, 1h or any.", DisplayName = "an incidents window it does not know")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"incidents","window":"any","status":"any"}]}}""", "runbooks.d.steps[0].window must be 30d, 7d, 24h or 1h when status is any: any time is for open incidents only.", DisplayName = "every incident ever")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"incidents","window":"any","by":"updated"}]}}""", "runbooks.d.steps[0].by must be left out when window is any.", DisplayName = "a time to be by at any time")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"incidents","by":"closed"}]}}""", "runbooks.d.steps[0].by must be created or updated.", DisplayName = "a time it does not know")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"incidents","owner":"avery.quinn@contoso.example"}]}}""", "runbooks.d.steps[0].owner must be anyone, unassigned or me.", DisplayName = "an owner by name")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"incidents","sources":["Sentinel"]}]}}""", "runbooks.d.steps[0].sources must be a list of service sources, each once: endpoint, identity, cloud-apps, office, xdr, entra, app-governance, dlp, cloud, sentinel, insider-risk.", DisplayName = "a service by the portal's name")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"incidents","sources":["sentinel","sentinel"]}]}}""", "runbooks.d.steps[0].sources must be a list of service sources, each once", DisplayName = "a service twice")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"incidents","sources":[]}]}}""", "runbooks.d.steps[0].sources must be a list of service sources, each once", DisplayName = "no services")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"incidents","sources":"sentinel"}]}}""", "runbooks.d.steps[0].sources must be a list of text.", DisplayName = "services not in a list")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"alerts","owner":"me"}]}}""", "runbooks.d.steps[0].owner.", DisplayName = "an alerts step with an incidents step's owner")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"expiry","within":"400d"}]}}""", "runbooks.d.steps[0].within must be a number of days from 1d to 365d, such as 30d.", DisplayName = "an expiry step looking too far ahead")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"expiry","vaults":["kv-a"]}]}}""", "runbooks.d.steps[0].vaults.", DisplayName = "an expiry step naming its own vaults")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"alerts","status":"closed"}]}}""", "runbooks.d.steps[0].status must be open or any.", DisplayName = "an alerts step with a status it does not know")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"alerts","older_than":"7d"}]}}""", "runbooks.d.steps[0].older_than.", DisplayName = "an alerts step with a devices key")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"incidents","query":"T"}]}}""", "runbooks.d.steps[0].query.", DisplayName = "an incidents step with a hunt's key")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"hunt","query":["  "]}]}}""", "runbooks.d.steps[0].query must be a KQL query.", DisplayName = "an empty query")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"devices","older_than":"0d"}]}}""", "runbooks.d.steps[0].older_than must be a number of days from 1d to 365d, such as 30d.", DisplayName = "no days")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"devices","older_than":"366d"}]}}""", "runbooks.d.steps[0].older_than must be a number", DisplayName = "too many days")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"devices","older_than":"30"}]}}""", "runbooks.d.steps[0].older_than must be a number", DisplayName = "days without a d")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"devices","older_than":"30d\n"}]}}""", "runbooks.d.steps[0].older_than must be a number", DisplayName = "days with a line break")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"devices","window":"7d"}]}}""", "runbooks.d.steps[0].window.", DisplayName = "a devices step with a window")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"hunt","query":7}]}}""", "runbooks.d.steps[0].query must be text, or a list of lines.", DisplayName = "a query that is not text")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"jira","issue":"OPS-1"}]}}""", "runbooks.d.steps[0].after must be the steps whose findings it records.", DisplayName = "a record of nothing")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"sign-in"},{"id":"b","kind":"jira","after":["a"]}]}}""", "runbooks.d.steps[1] is missing issue.", DisplayName = "no issue")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"sign-in"},{"id":"b","kind":"jira","after":["a"],"issue":"OPS 1"}]}}""", "runbooks.d.steps[1].issue must be an issue key, such as OPS-123.", DisplayName = "an issue key that is not one")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"jira-issue","project":"SOC"}]}}""", "runbooks.d.steps[0].after must be the steps whose findings it raises.", DisplayName = "an issue raised of nothing")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"sign-in"},{"id":"b","kind":"jira-issue","after":["a"]}]}}""", "runbooks.d.steps[1] is missing project.", DisplayName = "no project")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"sign-in"},{"id":"b","kind":"jira-issue","after":["a"],"project":"SOC 1"}]}}""", "runbooks.d.steps[1].project must be a project's key, such as SOC.", DisplayName = "a project that is not a key")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"sign-in"},{"id":"b","kind":"jira-issue","after":["a"],"project":"SOC","type":"Bug\u0007"}]}}""", "runbooks.d.steps[1].type must be a kind of issue the project has, such as Task or Bug.", DisplayName = "a kind of issue with a control character")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"sign-in"},{"id":"b","kind":"jira-issue","after":["a"],"project":"SOC","type":"TTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTT"}]}}""", "runbooks.d.steps[1].type must be a kind of issue the project has, such as Task or Bug.", DisplayName = "a kind of issue too long")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"sign-in"},{"id":"b","kind":"jira-issue","after":["a"],"project":"SOC","labels":["two words"]}]}}""", "runbooks.d.steps[1].labels must be a list of up to 10 labels, each one word with no spaces.", DisplayName = "a label with a space")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"sign-in"},{"id":"b","kind":"jira-issue","after":["a"],"project":"SOC","labels":["a","b","c","d","e","f","g","h","i","j","k"]}]}}""", "runbooks.d.steps[1].labels must be a list of up to 10 labels, each one word with no spaces.", DisplayName = "too many labels")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"sign-in"},{"id":"b","kind":"jira-issue","after":["a"],"project":"SOC","issue":"SOC-1"}]}}""", "runbooks.d.steps[1].issue.", DisplayName = "an issue key given to a step that raises one")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"sign-in"},{"id":"b","kind":"jira","after":["a"],"issue":"OPS-1","results":false}]}}""", "runbooks.d.steps[1].comment must be text when results is false: there is nothing else to add.", DisplayName = "a comment of nothing")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"sign-in"},{"id":"b","kind":"jira","after":["a"],"issue":"OPS-1","comment":"Bell\u0007"}]}}""", "runbooks.d.steps[1].comment must be text of up to 10000 characters, with no control characters but tabs and line breaks.", DisplayName = "a comment with a control character")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"sign-in"},{"id":"b","kind":"jira","after":["a"],"issue":"OPS-1","comment":"For {device}"}]}}""", "runbooks.d.steps[1].comment must be text whose placeholders name the runbook's inputs, {date} or {runbook}: {device} is none of them.", DisplayName = "a comment naming an input the runbook doesn't have")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"sign-in"},{"id":"b","kind":"jira","after":["a"],"issue":"OPS-1","results":"no"}]}}""", "runbooks.d.steps[1].results", DisplayName = "results not true or false")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"sign-in"},{"id":"b","kind":"jira-issue","after":["a"],"project":"SOC","summary":"Two\nlines"}]}}""", "runbooks.d.steps[1].summary must be one line of up to 255 characters.", DisplayName = "a summary of two lines")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"sign-in"},{"id":"b","kind":"jira-issue","after":["a"],"project":"SOC","summary":"Look at {devise}"}]}}""", "runbooks.d.steps[1].summary must be text whose placeholders name the runbook's inputs, {date} or {runbook}: {devise} is none of them.", DisplayName = "a summary naming an input the runbook doesn't have")]
    [DataRow("""{"d":{"name":"D","inputs":[{"as":"device","kind":"device"}],"steps":[{"id":"a","kind":"sign-in"},{"id":"b","kind":"jira-issue","after":["a"],"project":"SOC","description":["{device}","{ip}"]}]}}""", "runbooks.d.steps[1].description must be text whose placeholders name the runbook's inputs, {date} or {runbook}: {ip} is none of them.", DisplayName = "a description naming an input the runbook doesn't have")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"sign-in"},{"id":"b","kind":"jira-issue","after":["a"],"project":"SOC","once":"week"}]}}""", "runbooks.d.steps[1].once must be day or open.", DisplayName = "once a week")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"sign-in"},{"id":"b","kind":"jira-issue","after":["a"],"project":"SOC","priority":" "}]}}""", "runbooks.d.steps[1].priority must be a priority's name as the project has it, such as High.", DisplayName = "a priority of no name")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"sign-in"},{"id":"b","kind":"jira-issue","after":["a"],"project":"SOC","assignee":"avery.quinn@contoso.example"}]}}""", "runbooks.d.steps[1].assignee must be me, unassigned, or an Atlassian account ID.", DisplayName = "an assignee by email")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"sign-in"},{"id":"b","kind":"jira-issue","after":["a"],"project":"SOC","assignee":"me","assignee_name":"Avery Quinn"}]}}""", "runbooks.d.steps[1].assignee_name must be given only with an assignee's account ID.", DisplayName = "a name for me")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"sign-in"},{"id":"b","kind":"jira-issue","after":["a"],"project":"SOC","assignee_name":"Avery Quinn"}]}}""", "runbooks.d.steps[1].assignee_name must be given only with an assignee's account ID.", DisplayName = "a name for no assignee")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"sign-in"},{"id":"b","kind":"jira-issue","after":["a"],"project":"SOC","assignee":"712020:a1","assignee_name":"Two\nlines"}]}}""", "runbooks.d.steps[1].assignee_name must be the person's name, on one line.", DisplayName = "a name of two lines")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"alerts"},{"id":"b","kind":"hunt","query":"T","only_if":{"step":"c","found":"some"}},{"id":"c","kind":"alerts"}]}}""", "runbooks.d.steps[1].only_if.step: c isn't an earlier step.", DisplayName = "only if a later step")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"alerts"},{"id":"b","kind":"hunt","query":"T","only_if":{"step":"a"}}]}}""", "runbooks.d.steps[1].only_if.found must be some or none, or needs_look in its place", DisplayName = "only if with no test")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"alerts"},{"id":"b","kind":"hunt","query":"T","only_if":{"step":"a","found":"some","needs_look":true}}]}}""", "runbooks.d.steps[1].only_if.found must be some or none, or needs_look in its place", DisplayName = "only if with two tests")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"alerts"},{"id":"b","kind":"hunt","query":"T","only_if":{"step":"a","found":"many"}}]}}""", "runbooks.d.steps[1].only_if.found must be some or none.", DisplayName = "only if found many")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"pim-read"},{"id":"b","kind":"hunt","query":"T","only_if":{"step":"a","found":"none"}}]}}""", "runbooks.d.steps[1].only_if.found must be used only on a step that lists rows", DisplayName = "only if a step that lists no rows has no results")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"alerts"},{"id":"b","kind":"hunt","query":"T","only_if":{"step":"a","found":"some","when":"now"}}]}}""", "runbooks.d.steps[1].only_if.when.", DisplayName = "only if with a key it does not know")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"alerts"},{"id":"b","kind":"hunt","query":"T","only_if":"a"}]}}""", "runbooks.d.steps[1].only_if", DisplayName = "only if that is not a table")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"alerts"},{"id":"b","kind":"sign-in","only_if":{"step":"a","needs_look":true}}]}}""", "runbooks.d.steps[1].only_if.", DisplayName = "a sign-in only if")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"alerts"},{"id":"c","kind":"alerts"},{"id":"b","kind":"hunt","query":"T","only_if":{"step":"a","steps":["a","c"],"found":"some"}}]}}""", "runbooks.d.steps[2].only_if.steps must be left out when step is given.", DisplayName = "only if step and steps")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"alerts"},{"id":"b","kind":"hunt","query":"T","only_if":{"steps":["a"],"found":"some"}}]}}""", "runbooks.d.steps[1].only_if.steps must be a list of two or more different steps.", DisplayName = "only if steps of one")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"alerts"},{"id":"b","kind":"hunt","query":"T","only_if":{"steps":["a","a"],"found":"some"}}]}}""", "runbooks.d.steps[1].only_if.steps must be a list of two or more different steps.", DisplayName = "only if steps naming one twice")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"alerts"},{"id":"b","kind":"hunt","query":"T","only_if":{"steps":"a","found":"some"}}]}}""", "runbooks.d.steps[1].only_if.steps must be a list of text.", DisplayName = "only if steps not a list")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"alerts"},{"id":"b","kind":"hunt","query":"T","only_if":{"steps":["a","c"],"found":"some"}},{"id":"c","kind":"alerts"}]}}""", "runbooks.d.steps[1].only_if.steps: c isn't an earlier step.", DisplayName = "only if steps naming a later step")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"alerts"},{"id":"b","kind":"hunt","query":"T","only_if":{"needs_look":true}}]}}""", "runbooks.d.steps[1].only_if is missing step.", DisplayName = "only if naming no step on a step that waits for none")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"alerts"},{"id":"p","kind":"pim-read"},{"id":"b","kind":"hunt","query":"T","only_if":{"steps":["a","p"],"found":"some"}}]}}""", "runbooks.d.steps[2].only_if.found must be used only on steps that list rows: hunts and checks.", DisplayName = "only if several found some, one listing no rows")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"s","kind":"sign-in"},{"id":"a","kind":"alerts","after":["s"]},{"id":"b","kind":"jira","issue":"OPS-1","after":["s","a"],"only_if":{"found":"some"}}]}}""", "runbooks.d.steps[2].only_if.found must be used only on steps that list rows: hunts and checks.", DisplayName = "only if what it waits for found some, a sign-in among them")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"s","kind":"sign-in"},{"id":"b","kind":"jira","issue":"OPS-1","after":["s"],"only_if":{"found":"none"}}]}}""", "runbooks.d.steps[1].only_if.found must be used only on a step that lists rows: a hunt or a check.", DisplayName = "only if what it waits for found none, a sign-in alone")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"hunt","query":"T","use":[{"step":"b","column":"Device","as":"x"}]},{"id":"b","kind":"alerts"}]}}""", "runbooks.d.steps[0].use[0].step: b isn't an earlier step.", DisplayName = "use a later step")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"pim-read"},{"id":"b","kind":"hunt","query":"T","use":[{"step":"a","column":"Role","as":"x"}]}]}}""", "runbooks.d.steps[1].use[0].step must be a step that lists rows", DisplayName = "use a step that lists no rows")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"alerts"},{"id":"b","kind":"hunt","query":"T","use":[{"step":"a","column":"Host","as":"x"}]}]}}""", "runbooks.d.steps[1].use[0].column must be one of a's columns: Id, Severity, Status, Title, Device, Category, Incident, Created.", DisplayName = "use a column a check does not have")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"hunt","query":"T"},{"id":"b","kind":"hunt","query":"T","use":[{"step":"a","column":" ","as":"x"}]}]}}""", "runbooks.d.steps[1].use[0].column must be the name of a column the hunt gives.", DisplayName = "use a column of no name")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"alerts"},{"id":"b","kind":"hunt","query":"T","use":[{"step":"a","column":"Device","as":"where"}]}]}}""", "runbooks.d.steps[1].use[0].as must be a name for the list", DisplayName = "use a list named as a KQL word")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"alerts"},{"id":"b","kind":"hunt","query":"T","use":[{"step":"a","column":"Device","as":"x"},{"step":"a","column":"Id","as":"x"}]}]}}""", "runbooks.d.steps[1].use[1].as must be a name for the list", DisplayName = "use two lists of one name")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"alerts"},{"id":"b","kind":"hunt","query":"T","use":[]}]}}""", "runbooks.d.steps[1].use must be a list of one to 5 columns of steps before it.", DisplayName = "use nothing")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"alerts"},{"id":"b","kind":"hunt","query":"T","use":[{"step":"a","column":"Id","as":"a1"},{"step":"a","column":"Id","as":"a2"},{"step":"a","column":"Id","as":"a3"},{"step":"a","column":"Id","as":"a4"},{"step":"a","column":"Id","as":"a5"},{"step":"a","column":"Id","as":"a6"}]}]}}""", "runbooks.d.steps[1].use must be a list of one to 5 columns", DisplayName = "use six lists")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"alerts"},{"id":"b","kind":"hunt","query":"T","use":[{"step":"a","column":"Id","as":"x","from":"y"}]}]}}""", "runbooks.d.steps[1].use[0].from.", DisplayName = "use with a key it does not know")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"alerts"},{"id":"b","kind":"incidents","use":[{"step":"a","column":"Id","as":"x"}]}]}}""", "runbooks.d.steps[1].use.", DisplayName = "use on a step that is not a hunt")]
    [DataRow("""{"d":{"name":"D","inputs":[],"steps":[{"id":"a","kind":"sign-in"}]}}""", "runbooks.d.inputs must be a list of one to 5 things the runbook asks for.", DisplayName = "inputs empty")]
    [DataRow("""{"d":{"name":"D","inputs":[{"as":"a","kind":"ip"},{"as":"b","kind":"ip"},{"as":"c","kind":"ip"},{"as":"e","kind":"ip"},{"as":"f","kind":"ip"},{"as":"g","kind":"ip"}],"steps":[{"id":"a","kind":"sign-in"}]}}""", "runbooks.d.inputs must be a list of one to 5", DisplayName = "inputs six")]
    [DataRow("""{"d":{"name":"D","inputs":[{"as":"where","kind":"device"}],"steps":[{"id":"a","kind":"sign-in"}]}}""", "runbooks.d.inputs[0].as must be a name of letters, digits and underscores", DisplayName = "an input named as a KQL word")]
    [DataRow("""{"d":{"name":"D","inputs":[{"as":"x","kind":"device"},{"as":"x","kind":"ip"}],"steps":[{"id":"a","kind":"sign-in"}]}}""", "runbooks.d.inputs[1].as must be a name of letters", DisplayName = "two inputs of one name")]
    [DataRow("""{"d":{"name":"D","inputs":[{"kind":"device"}],"steps":[{"id":"a","kind":"sign-in"}]}}""", "runbooks.d.inputs[0] is missing as.", DisplayName = "an input with no name")]
    [DataRow("""{"d":{"name":"D","inputs":[{"as":"x","kind":"host"}],"steps":[{"id":"a","kind":"sign-in"}]}}""", "runbooks.d.inputs[0].kind", DisplayName = "an input of a kind not known")]
    [DataRow("""{"d":{"name":"D","inputs":[{"as":"x"}],"steps":[{"id":"a","kind":"sign-in"}]}}""", "runbooks.d.inputs[0] is missing kind.", DisplayName = "an input of no kind")]
    [DataRow("""{"d":{"name":"D","inputs":[{"as":"x","kind":"ip","optional":"yes"}],"steps":[{"id":"a","kind":"sign-in"}]}}""", "runbooks.d.inputs[0].optional", DisplayName = "an input optional not true or false")]
    [DataRow("""{"d":{"name":"D","inputs":[{"as":"x","kind":"ip","value":"y"}],"steps":[{"id":"a","kind":"sign-in"}]}}""", "runbooks.d.inputs[0].value.", DisplayName = "an input with a key it does not know")]
    [DataRow("""{"d":{"name":"D","inputs":[{"as":"x","kind":"device"}],"steps":[{"id":"a","kind":"alerts"},{"id":"b","kind":"hunt","query":"T","use":[{"step":"a","column":"Device","as":"x"}]}]}}""", "runbooks.d.steps[1].use[0].as must be a name the runbook's inputs do not have already.", DisplayName = "a list named as an input")]
    public void A_runbook_that_cannot_be_used_is_refused_naming_the_key_in_full(string runbooks, string said) =>
        Assert.Contains(said, Assert.ThrowsExactly<ConfigException>(() => RunbookSettings.AllFrom(File(runbooks))).Message);

    // A Jira step's own text: one line or a list of lines, its placeholders the runbook's inputs, date and runbook.
    [TestMethod]
    public void A_jira_step_s_own_text_and_fields_are_read_with_their_defaults()
    {
        const string Runbooks = """
            {"device":{"name":"Device","inputs":[{"as":"device","kind":"device"}],"steps":[
              {"id":"sign-in","kind":"sign-in"},
              {"id":"note","kind":"jira","after":["sign-in"],"issue":"ops-1","comment":["Checked {device}.","", "  Raised by {runbook} on {date}."],"results":false},
              {"id":"plain","kind":"jira","after":["sign-in"],"issue":"OPS-1","comment":"  "},
              {"id":"raise","kind":"jira-issue","after":["sign-in"],"project":"SOC","summary":"Investigate {device}","description":"Line one\r\nLine two","results":false,"once":"open","priority":" High ","assignee":"712020:aaaaaaaa-0000-0000-0000-0000000000a2","assignee_name":" Sam Patel "},
              {"id":"plain-raise","kind":"jira-issue","after":["sign-in"],"project":"SOC","assignee":"me"}]}}
            """;

        RunbookSettings runbook = RunbookSettings.AllFrom(File(Runbooks)).Single();

        JiraStepSettings note = Assert.IsInstanceOfType<JiraStepSettings>(runbook.Steps[1]);
        JiraStepSettings plain = Assert.IsInstanceOfType<JiraStepSettings>(runbook.Steps[2]);
        JiraIssueStepSettings raise = Assert.IsInstanceOfType<JiraIssueStepSettings>(runbook.Steps[3]);
        JiraIssueStepSettings plainRaise = Assert.IsInstanceOfType<JiraIssueStepSettings>(runbook.Steps[4]);
        Assert.AreEqual(("Checked {device}.\n\n  Raised by {runbook} on {date}.", false), (note.Comment, note.Results));
        Assert.AreEqual((null, true), (plain.Comment, plain.Results));
        Assert.AreEqual(("Investigate {device}", "Line one\nLine two", false, JiraOnce.WhileOpen), (raise.Summary, raise.Description, raise.Results, raise.Once));
        Assert.AreEqual(("High", "712020:aaaaaaaa-0000-0000-0000-0000000000a2", "Sam Patel"), (raise.Priority, raise.Assignee, raise.AssigneeName));
        Assert.AreEqual((null, null, true, JiraOnce.PerDay, null, "me", null), (plainRaise.Summary, plainRaise.Description, plainRaise.Results, plainRaise.Once, plainRaise.Priority, plainRaise.Assignee, plainRaise.AssigneeName));
    }

    // Only if the alerts found some, hunt deeper; record in Jira only if the hunt needs a look.
    // The step asked about is waited for, named in after or not.
    [TestMethod]
    public void A_step_runs_only_if_a_step_before_it_found_some_or_none_or_needs_a_look_and_waits_for_it()
    {
        RunbookSettings runbook = RunbookSettings.AllFrom(File("""
            {"d":{"name":"D","steps":[
              {"id":"alerts","kind":"alerts"},
              {"id":"deep","kind":"hunt","query":"T","only_if":{"step":"alerts","found":"some"}},
              {"id":"quiet","kind":"pim-read","after":["alerts"],"only_if":{"step":"alerts","found":"none"}},
              {"id":"note","kind":"jira","issue":"OPS-1","after":["alerts"],"only_if":{"step":"deep","needs_look":true}},
              {"id":"fine","kind":"jira-check","only_if":{"step":"quiet","needs_look":false}}]}}
            """)).Single();

        Assert.AreEqual("alerts:FoundSome alerts:FoundNone deep:NeedsLook quiet:LooksFine", string.Join(' ', runbook.Steps.Skip(1).Select(step => $"{string.Join(',', step.Basics.OnlyIf!.StepIds)}:{step.Basics.OnlyIf.Test}")));
        Assert.IsNull(runbook.Steps[0].Basics.OnlyIf);
        Assert.AreEqual("|alerts|alerts|alerts,deep|quiet", string.Join('|', runbook.Steps.Select(step => string.Join(',', step.Basics.After))));
        Assert.IsTrue(RunbookSettings.FindsRows(runbook.Steps[0]));
        Assert.IsFalse(RunbookSettings.FindsRows(runbook.Steps[2]));
    }

    // Only if any of several steps, or of every step it waits for: a step waits for each it names,
    // and one that names none asks about all it waits for.
    [TestMethod]
    public void A_step_runs_only_if_several_steps_or_every_step_it_waits_for_ended_a_certain_way()
    {
        RunbookSettings runbook = RunbookSettings.AllFrom(File("""
            {"d":{"name":"D","steps":[
              {"id":"alerts","kind":"alerts"},
              {"id":"queue","kind":"incidents"},
              {"id":"roles","kind":"pim-read"},
              {"id":"deep","kind":"hunt","query":"T","only_if":{"steps":["alerts","queue"],"found":"some"}},
              {"id":"look","kind":"approvals","after":["roles"],"only_if":{"steps":["queue","roles"],"needs_look":true}},
              {"id":"note","kind":"jira","issue":"OPS-1","after":["alerts","queue"],"only_if":{"needs_look":true}},
              {"id":"raise","kind":"jira-issue","project":"SOC","after":["alerts","queue","deep"],"only_if":{"found":"none"}}]}}
            """)).Single();

        Assert.AreEqual(
            "alerts,queue:FoundSome queue,roles:NeedsLook :NeedsLook :FoundNone",
            string.Join(' ', runbook.Steps.Skip(3).Select(step => $"{string.Join(',', step.Basics.OnlyIf!.StepIds)}:{step.Basics.OnlyIf.Test}")));
        Assert.AreEqual("alerts,queue|roles,queue|alerts,queue|alerts,queue,deep", string.Join('|', runbook.Steps.Skip(3).Select(step => string.Join(',', step.Basics.After))));
    }

    // A device and an IP address, the second optional, read and written back in order.
    [TestMethod]
    public void A_runbook_asks_for_things_at_run_of_each_kind_and_may_let_one_be_left_empty()
    {
        RunbookSettings runbook = RunbookSettings.AllFrom(File("""
            {"d":{"name":"D","inputs":[
              {"as":"device","kind":"device"},{"as":"user","kind":"user"},{"as":"ip","kind":"ip","optional":true},
              {"as":"incident","kind":"incident","optional":false},{"as":"file_hash","kind":"hash"}],
              "steps":[{"id":"a","kind":"hunt","query":"T"}]}}
            """)).Single();

        Assert.AreEqual("device:Device user:User ip:Ip? incident:Incident file_hash:Hash", string.Join(' ', runbook.Inputs!.Select(input => $"{input.Name}:{input.Kind}{(input.Optional ? "?" : string.Empty)}")));
        Assert.IsNull(RunbookSettings.AllFrom(File("""{"d":{"name":"D","steps":[{"id":"a","kind":"sign-in"}]}}""")).Single().Inputs);
        Assert.AreEqual("device user ip incident hash text note", string.Join(' ', Enum.GetValues<RunInputKind>().Select(RunbookSettings.InputKindName)));
    }

    // A note goes where the person's own words go: a comment, a new issue's description. Never into
    // a hunt, which may still use another input, or a value of the same name in a string or a comment.
    [TestMethod]
    public void A_note_is_read_and_may_be_named_in_a_comment_or_a_description()
    {
        RunbookSettings runbook = RunbookSettings.AllFrom(File("""
            {"d":{"name":"D","inputs":[{"as":"handover","kind":"note","optional":true},{"as":"device","kind":"device"}],
              "steps":[
                {"id":"a","kind":"hunt","query":["DeviceInfo // the handover", "| where DeviceName == device and Notes != \"handover\""]},
                {"id":"b","kind":"jira","after":["a"],"issue":"OPS-123","comment":"Handover:\n{handover}"},
                {"id":"c","kind":"jira-issue","after":["a"],"project":"SOC","summary":"Look into {device}","description":"{handover}"}]}}
            """)).Single();

        Assert.AreEqual("handover:Note? device:Device", string.Join(' ', runbook.Inputs!.Select(input => $"{input.Name}:{input.Kind}{(input.Optional ? "?" : string.Empty)}")));
    }

    // A note is several lines of the person's own words: a hunt is never given one, and a summary is one line.
    [TestMethod]
    [DataRow("""{"d":{"name":"D","inputs":[{"as":"handover","kind":"note"}],"steps":[{"id":"a","kind":"hunt","query":"DeviceInfo | where DeviceName == handover"}]}}""", "runbooks.d.steps[0].query must be a query that doesn't use handover: a note input goes only in a Jira comment", DisplayName = "a note in a hunt")]
    [DataRow("""{"d":{"name":"D","inputs":[{"as":"handover","kind":"note"}],"steps":[{"id":"a","kind":"alerts"},{"id":"b","kind":"jira-issue","after":["a"],"project":"SOC","summary":"Handover {handover}"}]}}""", "runbooks.d.steps[1].summary must be a summary without {handover}: a note input goes only in a Jira comment", DisplayName = "a note in a summary")]
    public void A_note_anywhere_but_a_comment_or_a_description_is_refused_saying_where(string runbooks, string said)
    {
        ConfigException refused = Assert.ThrowsExactly<ConfigException>(() => RunbookSettings.AllFrom(File(runbooks)));

        Assert.AreEqual("settings.bad.field", refused.Code);
        Assert.Contains(said, refused.Message, StringComparison.Ordinal);
    }

    // The team runbook one of the person's own was copied from, and its hash then: kept with the copy alone.
    [TestMethod]
    public void A_copy_reads_the_team_runbook_it_came_from_and_one_from_before_says_none()
    {
        string hash = new('a', 64);

        RunbookSettings copy = RunbookSettings.AllFrom(File($$$"""{"mine":{"name":"Mine","copied_from":{"id":"daily","name":"Daily checks","hash":"{{{hash}}}"},"steps":[{"id":"a","kind":"alerts"}]}}""")).Single();

        Assert.AreEqual(new CopiedFrom("daily", "Daily checks", hash), copy.CopiedFrom);
        Assert.IsNull(RunbookSettings.AllFrom(File(DailyChecks)).Single().CopiedFrom);
    }

    [TestMethod]
    [DataRow("""{"id":"Daily checks","name":"Daily checks","hash":"HASH"}""", "copied_from.id must be a team runbook's id", DisplayName = "an id that isn't one")]
    [DataRow("""{"id":"daily","name":"Daily\nchecks","hash":"HASH"}""", "copied_from.name must be a team runbook's name, on one line", DisplayName = "a name of two lines")]
    [DataRow("""{"id":"daily","name":"Daily checks","hash":"ABC"}""", "copied_from.hash must be a SHA-256 hash, as 64 lower-case hex digits", DisplayName = "a hash that isn't one")]
    [DataRow("""{"id":"daily","name":"Daily checks","hash":"HASH","when":"today"}""", "copied_from", DisplayName = "a key it doesn't have")]
    [DataRow("""{"name":"Daily checks","hash":"HASH"}""", "copied_from is missing id", DisplayName = "no id")]
    public void A_copys_link_to_a_team_runbook_that_cant_be_one_is_refused(string link, string said)
    {
        string runbooks = $$$"""{"mine":{"name":"Mine","copied_from":{{{link.Replace("HASH", new string('a', 64), StringComparison.Ordinal)}}},"steps":[{"id":"a","kind":"alerts"}]}}""";

        ConfigException refused = Assert.ThrowsExactly<ConfigException>(() => RunbookSettings.AllFrom(File(runbooks)));

        Assert.Contains(said, refused.Message, StringComparison.Ordinal);
    }

    // The kinds of check whose columns are known before they run.
    private static readonly string[] TableKinds = ["incidents", "alerts", "devices", "expiry", "approvals", "ingestion", "defender-for-cloud", "cases", "pivot", "device-checks", "incident", "detections", "conditional-access"];

    // The devices the alerts check found, and a column of another hunt, which only it knows.
    [TestMethod]
    public void A_hunt_is_given_columns_of_steps_before_it_and_waits_for_them()
    {
        RunbookSettings runbook = RunbookSettings.AllFrom(File("""
            {"d":{"name":"D","steps":[
              {"id":"alerts","kind":"alerts"},
              {"id":"seen","kind":"hunt","query":"T"},
              {"id":"deep","kind":"hunt","after":["seen"],"query":"T","use":[{"step":"alerts","column":"Device","as":"alerts_Device"},{"step":"seen","column":"Account Name","as":"seen_Account"}]}]}}
            """)).Single();

        HuntStepSettings deep = (HuntStepSettings)runbook.Steps[2];
        Assert.AreEqual("alerts:Device:alerts_Device seen:Account Name:seen_Account", string.Join(' ', deep.Uses!.Select(use => $"{use.Step}:{use.Column}:{use.Name}")));
        Assert.AreEqual("seen alerts", string.Join(' ', deep.Basics.After));
        Assert.IsNull(((HuntStepSettings)runbook.Steps[1]).Uses);
        Assert.AreEqual(("Device", null), (RunbookSettings.ColumnsOf(runbook.Steps[0])![4], RunbookSettings.ColumnsOf(runbook.Steps[1])));
        Assert.IsTrue(TableKinds.All(kind => RunbookSettings.ColumnsOf(kind) is { Count: > 0 }));
    }

    [TestMethod]
    public void A_hunt_runs_in_a_workspace_when_it_names_one_and_in_defender_xdr_when_not()
    {
        RunbookSettings runbook = RunbookSettings.AllFrom(File("""{"d":{"name":"D","steps":[{"id":"a","kind":"hunt","query":"T","workspace":" AAAAAAAA-0000-0000-0000-00000000A001 "},{"id":"b","kind":"hunt","query":"T"}]}}""")).Single();

        Assert.AreEqual("aaaaaaaa-0000-0000-0000-00000000a001", ((HuntStepSettings)runbook.Steps[0]).Workspace?.Value);
        Assert.IsNull(((HuntStepSettings)runbook.Steps[1]).Workspace);
    }

    [TestMethod]
    public void An_ingestion_step_reads_its_window_and_quiet_time_in_hours_or_days_and_has_the_cli_defaults()
    {
        RunbookSettings runbook = RunbookSettings.AllFrom(File("""{"d":{"name":"D","steps":[{"id":"a","kind":"ingestion","workspace":"law-soc","window":"7d","quiet_after":"2d"},{"id":"b","kind":"ingestion"}]}}""")).Single();
        IngestionStepSettings given = (IngestionStepSettings)runbook.Steps[0];
        IngestionStepSettings plain = (IngestionStepSettings)runbook.Steps[1];

        Assert.AreEqual(("law-soc", 7, 48), (given.Workspace?.Value, given.Days, given.QuietHours));
        Assert.AreEqual((null, 30, 24), (plain.Workspace, plain.Days, plain.QuietHours));
    }

    [TestMethod]
    public void A_defender_for_cloud_step_counts_high_alone_unless_told_otherwise()
    {
        RunbookSettings runbook = RunbookSettings.AllFrom(File("""{"d":{"name":"D","steps":[{"id":"a","kind":"defender-for-cloud"},{"id":"b","kind":"defender-for-cloud","severity":"low"}]}}""")).Single();

        Assert.AreEqual("high low", string.Join(' ', runbook.Steps.Cast<DefenderForCloudStepSettings>().Select(step => step.Severity)));
    }

    [TestMethod]
    public void A_cases_step_shows_the_cases_overdue_or_due_within_a_day_unless_told_otherwise()
    {
        RunbookSettings runbook = RunbookSettings.AllFrom(File("""{"d":{"name":"D","steps":[{"id":"a","kind":"cases"},{"id":"b","kind":"cases","show":"unassigned"},{"id":"c","kind":"cases","show":"open"},{"id":"d","kind":"cases","show":"sla"}]}}""")).Single();

        Assert.AreEqual("Overdue Unassigned AllOpen Overdue", string.Join(' ', runbook.Steps.Cast<CasesStepSettings>().Select(step => step.Show)));
        Assert.IsTrue(runbook.Steps.All(RunbookSettings.FindsRows));
    }

    // One of the runbook's inputs of the type, and the columns of steps before it, which it waits for, as a hunt does.
    [TestMethod]
    public void A_pivot_takes_an_input_of_its_type_or_columns_of_steps_before_it_and_a_week_unless_told_otherwise()
    {
        RunbookSettings runbook = RunbookSettings.AllFrom(File("""
            {"d":{"name":"D","inputs":[{"as":"ip","kind":"ip"},{"as":"file_hash","kind":"hash"}],"steps":[
              {"id":"queue","kind":"incidents"},
              {"id":"seen","kind":"pivot","type":"ip","indicators":"{ip}","window":"24h"},
              {"id":"users","kind":"pivot","type":"user","use":[{"step":"queue","column":"Users","as":"queue_Users"}]},
              {"id":"files","kind":"pivot","type":"hash","indicators":"{file_hash}","after":["seen"],"use":[{"step":"queue","column":"Title","as":"titles"}]}]}}
            """)).Single();
        PivotStepSettings seen = (PivotStepSettings)runbook.Steps[1];
        PivotStepSettings users = (PivotStepSettings)runbook.Steps[2];
        PivotStepSettings files = (PivotStepSettings)runbook.Steps[3];

        Assert.AreEqual((PivotKind.Ip, "ip", HuntWindow.LastDay, null), (seen.Type, seen.Input, seen.Window, seen.Uses));
        Assert.AreEqual((PivotKind.User, null, HuntWindow.LastWeek, "queue:Users:queue_Users", "queue"), (users.Type, users.Input, users.Window, string.Join(' ', users.Uses!.Select(use => $"{use.Step}:{use.Column}:{use.Name}")), string.Join(' ', users.Basics.After)));
        Assert.AreEqual((PivotKind.Hash, "file_hash", "seen queue"), (files.Type, files.Input, string.Join(' ', files.Basics.After)));
        Assert.AreEqual((RunInputKind.Ip, RunInputKind.Hash, RunInputKind.User), (RunbookSettings.InputKindOf(PivotKind.Ip), RunbookSettings.InputKindOf(PivotKind.Hash), RunbookSettings.InputKindOf(PivotKind.User)));
    }

    // Names and inputs as written; the checks in the order the Device checks page makes them, whichever order they were written in.
    [TestMethod]
    public void A_device_check_takes_names_inputs_or_columns_and_makes_every_check_unless_told_otherwise()
    {
        RunbookSettings runbook = RunbookSettings.AllFrom(File("""
            {"d":{"name":"D","inputs":[{"as":"device","kind":"device"}],"steps":[
              {"id":"alerts","kind":"alerts"},
              {"id":"named","kind":"device-checks","devices":["web01","{device}","lt-con-0087.contoso.example"],"checks":["antivirus","entra","compliant"]},
              {"id":"found","kind":"device-checks","use":[{"step":"alerts","column":"Device","as":"alerts_Device"}]}]}}
            """)).Single();
        DeviceChecksStepSettings named = (DeviceChecksStepSettings)runbook.Steps[1];
        DeviceChecksStepSettings found = (DeviceChecksStepSettings)runbook.Steps[2];

        Assert.AreEqual(("web01 {device} lt-con-0087.contoso.example", "entra compliant antivirus", null), (string.Join(' ', named.Devices!), string.Join(' ', named.Checks!), named.Uses));
        Assert.AreEqual((null, null, "alerts:Device:alerts_Device", "alerts"), (found.Devices, found.Checks, string.Join(' ', found.Uses!.Select(use => $"{use.Step}:{use.Column}:{use.Name}")), string.Join(' ', found.Basics.After)));
        Assert.AreEqual(("device", null, null), (RunbookSettings.InputOf("{device}"), RunbookSettings.InputOf("web01"), RunbookSettings.InputOf("{device}.contoso.example")));
    }

    // The incident's ID is entered at Run: the step names the Incident input it is entered in, never an ID.
    [TestMethod]
    public void A_read_incident_step_takes_its_id_from_an_incident_input_named_in_braces()
    {
        RunbookSettings runbook = RunbookSettings.AllFrom(File("""
            {"d":{"name":"D","inputs":[{"as":"device","kind":"device"},{"as":"case_id","kind":"incident","optional":true}],
              "steps":[{"id":"a","kind":"incident","incident":"{case_id}"}]}}
            """)).Single();

        IncidentReadStepSettings read = (IncidentReadStepSettings)runbook.Steps.Single();
        Assert.AreEqual(("case_id", true), (read.Input, RunbookSettings.FindsRows(read)));
        Assert.AreEqual("Alert", RunbookSettings.ColumnsOf(read)![0]);
    }

    [TestMethod]
    public void A_detection_rules_check_lists_auto_disabled_rules_unless_told_otherwise()
    {
        RunbookSettings runbook = RunbookSettings.AllFrom(File("""{"d":{"name":"D","steps":[{"id":"a","kind":"detections"},{"id":"b","kind":"detections","status":"disabled"},{"id":"c","kind":"detections","status":"any"}]}}""")).Single();

        Assert.AreEqual("auto-disabled disabled any", string.Join(' ', runbook.Steps.Cast<DetectionsStepSettings>().Select(step => step.Status)));
    }

    [TestMethod]
    public void A_conditional_access_check_looks_back_a_week_at_policies_in_any_state_unless_told_otherwise()
    {
        RunbookSettings runbook = RunbookSettings.AllFrom(File("""{"d":{"name":"D","steps":[{"id":"a","kind":"conditional-access"},{"id":"b","kind":"conditional-access","window":"30d","state":"report-only"}]}}""")).Single();
        ConditionalAccessStepSettings plain = (ConditionalAccessStepSettings)runbook.Steps[0];
        ConditionalAccessStepSettings given = (ConditionalAccessStepSettings)runbook.Steps[1];

        Assert.AreEqual((HuntWindow.LastWeek, "any"), (plain.Window, plain.State));
        Assert.AreEqual((HuntWindow.LastMonth, "report-only"), (given.Window, given.State));
    }

    // Its API by id, its path, its query in the file's order, where the list is and the fields shown:
    // its rows are a table a condition can ask about, of the columns it names, or of fields not known
    // before it runs.
    [TestMethod]
    public void An_http_request_reads_an_api_by_its_id_with_a_path_a_query_and_where_its_rows_are()
    {
        RunbookSettings runbook = RunbookSettings.AllFrom(File("""
            {"d":{"name":"D","inputs":[{"as":"site","kind":"text"}],"steps":[
              {"id":"changes","kind":"http","api":"cmdb","path":"v1/changes","query":{"date":"{date}","site":"{site}","state":"open"},"rows":"items","columns":["id","owner.name"],"expect":"some"},
              {"id":"ping","kind":"http","api":"status","path":"health"}]}}
            """)).Single();
        HttpStepSettings changes = (HttpStepSettings)runbook.Steps[0];
        HttpStepSettings ping = (HttpStepSettings)runbook.Steps[1];

        Assert.AreEqual(("cmdb", "v1/changes", "items", ApiExpect.SomeRows), (changes.Api, changes.Path, changes.Rows, changes.Expect));
        Assert.AreEqual("date={date} site={site} state=open", string.Join(' ', changes.Query!.Select(parameter => $"{parameter.Key}={parameter.Value}")));
        Assert.AreEqual("id owner.name", string.Join(' ', RunbookSettings.ColumnsOf(changes)!));
        Assert.AreEqual(("status", "health", null, null, null, ApiExpect.Anything), (ping.Api, ping.Path, ping.Query, ping.Rows, ping.Columns, ping.Expect));
        Assert.IsNull(RunbookSettings.ColumnsOf(ping), "Its fields are known only once it has run.");
        Assert.IsTrue(RunbookSettings.FindsRows(changes) && RunbookSettings.FindsRows(ping));
    }

    // A hunt after it takes a column of its rows: one it names, or, when it names none, any field.
    [TestMethod]
    public void A_hunt_is_given_a_column_of_an_http_requests_rows()
    {
        RunbookSettings runbook = RunbookSettings.AllFrom(File("""
            {"d":{"name":"D","steps":[
              {"id":"changes","kind":"http","api":"cmdb","path":"v1/changes","rows":"items","columns":["id","device"]},
              {"id":"any","kind":"http","api":"cmdb","path":"v1/changes"},
              {"id":"deep","kind":"hunt","query":"T","use":[{"step":"changes","column":"device","as":"changed"},{"step":"any","column":"owner","as":"owners"}]}]}}
            """)).Single();
        HuntStepSettings deep = (HuntStepSettings)runbook.Steps[2];

        Assert.AreEqual("changes.device:changed any.owner:owners", string.Join(' ', deep.Uses!.Select(use => $"{use.Step}.{use.Column}:{use.Name}")));
        Assert.AreEqual("changes any", string.Join(' ', deep.Basics.After));
    }

    // Anything that could send the request somewhere else, put a secret in its address, or name what
    // the runbook doesn't have, is refused as the file is read, naming the key.
    [TestMethod]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"http","path":"v1"}]}}""", "settings.missing", "runbooks.d.steps[0]", DisplayName = "no API")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"http","api":"CMDB Prod","path":"v1"}]}}""", "settings.bad.field", "runbooks.d.steps[0].api", DisplayName = "an API that could not be an id")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"http","api":"cmdb"}]}}""", "settings.missing", "runbooks.d.steps[0]", DisplayName = "no path")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"http","api":"cmdb","path":"../admin"}]}}""", "settings.bad.field", "runbooks.d.steps[0].path", DisplayName = "a path out of the base URL")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"http","api":"cmdb","path":"v1/%2e%2e/admin"}]}}""", "settings.bad.field", "runbooks.d.steps[0].path", DisplayName = "a path out of the base URL, escaped")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"http","api":"cmdb","path":"https://cmdb.contoso.example/v1"}]}}""", "settings.bad.field", "runbooks.d.steps[0].path", DisplayName = "a path that is an address")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"http","api":"cmdb","path":"//contoso.example/v1"}]}}""", "settings.bad.field", "runbooks.d.steps[0].path", DisplayName = "a path to another host")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"http","api":"cmdb","path":"v1/changes?site=LON"}]}}""", "settings.bad.field", "runbooks.d.steps[0].path", DisplayName = "a path with its own query")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"http","api":"cmdb","path":"v1","method":"POST"}]}}""", "settings.unknown.key", "runbooks.d.steps[0].method", DisplayName = "a method")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"http","api":"cmdb","path":"v1","headers":{"X-Api-Key":"k"}}]}}""", "settings.unknown.key", "runbooks.d.steps[0].headers", DisplayName = "headers")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"http","api":"cmdb","path":"v1","body":"{}"}]}}""", "settings.unknown.key", "runbooks.d.steps[0].body", DisplayName = "a body")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"http","api":"cmdb","path":"v1","query":{"api_key":"k"}}]}}""", "settings.bad.field", "runbooks.d.steps[0].query.api_key", DisplayName = "a key in the query")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"http","api":"cmdb","path":"v1","query":{"site id":"LON"}}]}}""", "settings.bad.field", "runbooks.d.steps[0].query.site id", DisplayName = "a parameter name with a space")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"http","api":"cmdb","path":"v1","query":{"site":"LON\nNYC"}}]}}""", "settings.bad.field", "runbooks.d.steps[0].query.site", DisplayName = "a value of two lines")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"http","api":"cmdb","path":"v1","query":{"top":5}}]}}""", "settings.bad.field", "runbooks.d.steps[0].query.top", DisplayName = "a value that isn't text")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"http","api":"cmdb","path":"v1","query":{}}]}}""", "settings.bad.field", "runbooks.d.steps[0].query", DisplayName = "an empty query")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"http","api":"cmdb","path":"v1","rows":" items"}]}}""", "settings.bad.field", "runbooks.d.steps[0].rows", DisplayName = "rows with a space at the start")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"http","api":"cmdb","path":"v1","columns":["id","id"]}]}}""", "settings.bad.field", "runbooks.d.steps[0].columns", DisplayName = "a column twice")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"http","api":"cmdb","path":"v1","columns":["id,title"]}]}}""", "settings.bad.field", "runbooks.d.steps[0].columns", DisplayName = "a column with a comma")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"http","api":"cmdb","path":"v1","expect":"any"}]}}""", "settings.bad.field", "runbooks.d.steps[0].expect", DisplayName = "an expectation it does not know")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"http","api":"cmdb","path":"v1/{site}"}]}}""", "settings.bad.field", "runbooks.d.steps[0].path", DisplayName = "a placeholder the runbook doesn't have")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"http","api":"cmdb","path":"v1","query":{"site":"{site}"}}]}}""", "settings.bad.field", "runbooks.d.steps[0].query.site", DisplayName = "a placeholder in the query the runbook doesn't have")]
    [DataRow("""{"d":{"name":"D","inputs":[{"as":"handover","kind":"note"}],"steps":[{"id":"a","kind":"http","api":"cmdb","path":"v1/{handover}"}]}}""", "settings.bad.field", "runbooks.d.steps[0].path", DisplayName = "a note in the path")]
    [DataRow("""{"d":{"name":"D","inputs":[{"as":"handover","kind":"note"}],"steps":[{"id":"a","kind":"http","api":"cmdb","path":"v1","query":{"q":"{handover}"}}]}}""", "settings.bad.field", "runbooks.d.steps[0].query.q", DisplayName = "a note in the query")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"http","api":"cmdb","path":"v1","columns":["id"]},{"id":"b","kind":"hunt","query":"T","use":[{"step":"a","column":"owner","as":"x"}]}]}}""", "settings.bad.field", "runbooks.d.steps[1].use[0].column", DisplayName = "a column the request doesn't show")]
    public void An_http_request_that_could_go_elsewhere_or_carry_a_secret_is_refused_naming_its_key(string runbooks, string code, string key)
    {
        ConfigException refused = Assert.ThrowsExactly<ConfigException>(() => RunbookSettings.AllFrom(File(runbooks)));

        Assert.AreEqual(code, refused.Code);
        Assert.Contains(key, refused.Message, StringComparison.Ordinal);
    }

    // A team's own words, as lines or as one string, and a page that helps: the spaces around the link
    // go, and its line breaks are \n whichever way they were written.
    [TestMethod]
    public void A_manual_check_takes_its_instructions_as_lines_or_one_string_and_an_optional_https_link()
    {
        RunbookSettings runbook = RunbookSettings.AllFrom(File("""
            {"d":{"name":"D","steps":[
              {"id":"mailbox","kind":"manual","instructions":["Open the SOC mailbox.","Review new reports."],"link":" https://contoso.sharepoint.com/sites/soc "},
              {"id":"log","kind":"manual","instructions":"Read the shift log.\r\nNote follow-ups.","after":["mailbox"],"only_if":{"step":"mailbox","needs_look":true}}]}}
            """)).Single();
        ManualStepSettings mailbox = (ManualStepSettings)runbook.Steps[0];
        ManualStepSettings log = (ManualStepSettings)runbook.Steps[1];

        Assert.AreEqual(("Open the SOC mailbox.\nReview new reports.", "https://contoso.sharepoint.com/sites/soc"), (mailbox.Instructions, mailbox.Link?.AbsoluteUri));
        Assert.AreEqual(("Read the shift log.\nNote follow-ups.", null), (log.Instructions, log.Link));
        Assert.AreEqual(new StepCondition("mailbox", StepTest.NeedsLook), log.Basics.OnlyIf);
        Assert.IsFalse(RunbookSettings.FindsRows(mailbox), "A manual check lists no rows.");
        Assert.IsNull(RunbookSettings.ColumnsOf(mailbox));
    }

    internal static SettingsTable File(string runbooks) => SettingsFile.Parse($$"""{"runbooks":{{runbooks}}}""", "settings.json");
}
