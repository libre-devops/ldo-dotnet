using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.Core.Settings;
using LibreDevOps.Ldo.MicrosoftCloud.Defender;
using LibreDevOps.Ldo.MicrosoftCloud.Incidents;

namespace LibreDevOps.Ldo.App.Tests.Runs;

[TestClass]
public sealed class RunbookJsonTests
{
    private const string EveryKind = /*lang=json,strict*/ """
        {
          "morning": {
            "name": "Morning",
            "inputs": [{ "as": "device", "kind": "device" }, { "as": "ip", "kind": "ip", "optional": true }, { "as": "case_id", "kind": "incident" }],
            "steps": [
              { "id": "sign-in", "kind": "sign-in", "name": "Signed in?", "profile": "contoso-soc" },
              { "id": "pim", "kind": "pim", "after": ["sign-in"], "area": "azure", "role": "Reader", "scope": "/subscriptions/0000", "reason": "Morning" },
              { "id": "roles", "kind": "pim-read", "after": ["pim"] },
              { "id": "queue", "kind": "incidents", "after": ["pim"], "window": "7d", "status": "any", "expect": "some" },
              { "id": "alerts", "kind": "alerts", "after": ["pim"], "window": "1h", "severity": "medium", "status": "open", "expect": "none" },
              { "id": "one-line", "kind": "hunt", "after": ["pim"], "only_if": { "step": "alerts", "found": "some" }, "name": "One line", "query": "DeviceInfo | where OSPlatform == 'Windows11' and Count > 2" },
              { "id": "sentinel", "kind": "hunt", "after": ["pim"], "query": "SigninLogs | take 1", "window": "24h", "workspace": "law-soc", "use": [{ "step": "alerts", "column": "Device", "as": "alerts_Device" }, { "step": "one-line", "column": "DeviceId", "as": "seen" }] },
              { "id": "jira-check", "kind": "jira-check", "only_if": { "step": "queue", "found": "none" } },
              { "id": "quiet", "kind": "devices", "after": ["pim"], "older_than": "45d", "expect": "none" },
              { "id": "ending", "kind": "expiry", "after": ["pim"], "within": "7d", "service_principals": true },
              { "id": "ending-apps", "kind": "expiry" },
              { "id": "waiting", "kind": "approvals", "after": ["pim"], "only_if": { "step": "roles", "needs_look": true } },
              { "id": "tables", "kind": "ingestion", "after": ["pim"], "workspace": "law-soc", "window": "90d", "quiet_after": "48h" },
              { "id": "tables-here", "kind": "ingestion", "window": "30d", "quiet_after": "24h" },
              { "id": "posture", "kind": "defender-for-cloud", "after": ["pim"], "only_if": { "step": "quiet", "needs_look": false }, "severity": "medium" },
              { "id": "unowned", "kind": "cases", "after": ["pim"], "show": "unassigned" },
              { "id": "due", "kind": "cases" },
              { "id": "seen", "kind": "pivot", "after": ["pim"], "type": "ip", "indicators": "{ip}", "window": "24h", "use": [{ "step": "alerts", "column": "Device", "as": "alerts_Device" }] },
              { "id": "users", "kind": "pivot", "type": "user", "use": [{ "step": "queue", "column": "Users", "as": "queue_Users" }] },
              { "id": "checked", "kind": "device-checks", "after": ["pim"], "devices": ["web01", "{device}"], "checks": ["entra", "antivirus"] },
              { "id": "found", "kind": "device-checks", "use": [{ "step": "alerts", "column": "Device", "as": "alerts_Device" }] },
              { "id": "case", "kind": "incident", "after": ["pim"], "incident": "{case_id}" },
              { "id": "rules", "kind": "detections", "after": ["pim"], "status": "any" },
              { "id": "rules-auto", "kind": "detections" },
              { "id": "policies", "kind": "conditional-access", "after": ["pim"], "window": "30d", "state": "report-only" },
              { "id": "policies-week", "kind": "conditional-access" },
              { "id": "mailbox", "kind": "manual", "instructions": ["Open the SOC mailbox.", "Review new reports."], "link": "https://contoso.sharepoint.com/sites/soc" },
              { "id": "log", "kind": "manual", "after": ["mailbox"], "only_if": { "step": "mailbox", "needs_look": true }, "instructions": "Read the shift log." },
              { "id": "jira", "kind": "jira", "after": ["queue", "one-line", "quiet"], "issue": "OPS-1" },
              { "id": "raise", "kind": "jira-issue", "after": ["queue"], "only_if": { "step": "queue", "found": "some" }, "project": "soc", "type": "Bug", "labels": ["morning", "queue"] },
              { "id": "raise-task", "kind": "jira-issue", "after": ["alerts"], "project": "SOC", "type": "Task" }
            ]
          }
        }
        """;

    [TestMethod]
    public void A_runbook_written_reads_back_the_same_and_writes_the_same_again()
    {
        IReadOnlyList<RunbookSettings> read = [.. RunbookSettings.AllFrom(RunbookSettingsTests.File(RunbookSettingsTests.DailyChecks)), .. RunbookSettings.AllFrom(RunbookSettingsTests.File(EveryKind))];

        string written = RunbookJson.Write(read);
        IReadOnlyList<RunbookSettings> again = RunbookSettings.AllFrom(SettingsFile.Parse(written, "my-runbooks.json"));

        Assert.AreEqual(written, RunbookJson.Write(again));
        Assert.AreEqual("windows-11-daily-checks morning", string.Join(' ', again.Select(runbook => runbook.Id)));
        Assert.AreEqual(read[0].Steps.OfType<HuntStepSettings>().Single().Query, again[0].Steps.OfType<HuntStepSettings>().Single().Query);
        Assert.AreEqual("SOC-1042", again[0].Steps.OfType<JiraStepSettings>().Single().Issue);
        Assert.AreEqual((null, "contoso-soc"), (again[0].Steps.OfType<SignInStepSettings>().Single().Profile, again[1].Steps.OfType<SignInStepSettings>().Single().Profile));
        Assert.DoesNotContain("\"profile\"", RunbookJson.Write([again[0]]), "A sign-in set to no profile writes no key.");
    }

    [TestMethod]
    public void It_reads_as_a_person_would_write_it()
    {
        string written = RunbookJson.Write(RunbookSettings.AllFrom(RunbookSettingsTests.File(EveryKind)));

        Assert.StartsWith(
            "{\n  \"runbooks\": {\n    \"morning\": {\n      \"name\": \"Morning\",\n      \"inputs\": [\n        {\n          \"as\": \"device\",\n          \"kind\": \"device\"\n        },\n        {\n          \"as\": \"ip\",\n          \"kind\": \"ip\",\n          \"optional\": true\n        },\n        {\n          \"as\": \"case_id\",\n          \"kind\": \"incident\"\n        }\n      ],\n      \"steps\": [\n",
            written.ReplaceLineEndings("\n"));
        Assert.Contains("\"query\": \"DeviceInfo | where OSPlatform == 'Windows11' and Count > 2\"", written);
        Assert.Contains("\"status\": \"any\"", written);
        Assert.Contains("\"older_than\": \"45d\"", written);
        Assert.Contains("\"expect\": \"some\"", written);
        Assert.Contains("\"name\": \"One line\",\n          \"after\": [\n            \"pim\",\n            \"alerts\"\n          ],\n          \"only_if\": {\n            \"step\": \"alerts\",\n            \"found\": \"some\"\n          },", written.ReplaceLineEndings("\n"));
        Assert.Contains("\"after\": [\n            \"queue\"\n          ],\n          \"only_if\": {\n            \"step\": \"queue\",\n            \"found\": \"none\"", written.ReplaceLineEndings("\n"));
        Assert.Contains("\"step\": \"roles\",\n            \"needs_look\": true", written.ReplaceLineEndings("\n"));
        Assert.Contains("\"step\": \"quiet\",\n            \"needs_look\": false", written.ReplaceLineEndings("\n"));
        Assert.Contains("\"workspace\": \"law-soc\",\n          \"use\": [\n            {\n              \"step\": \"alerts\",\n              \"column\": \"Device\",\n              \"as\": \"alerts_Device\"\n            },", written.ReplaceLineEndings("\n"));
        Assert.Contains("\"kind\": \"jira-issue\",\n          \"after\": [\n            \"queue\"\n          ],\n          \"only_if\": {\n            \"step\": \"queue\",\n            \"found\": \"some\"\n          },\n          \"project\": \"SOC\",\n          \"type\": \"Bug\",\n          \"labels\": [\n            \"morning\",\n            \"queue\"\n          ]", written.ReplaceLineEndings("\n"));
        Assert.Contains("\"project\": \"SOC\"\n        }", written.ReplaceLineEndings("\n"), "A Task, the kind raised when none is given, is not written.");
        Assert.Contains("\"kind\": \"manual\",\n          \"instructions\": [\n            \"Open the SOC mailbox.\",\n            \"Review new reports.\"\n          ],\n          \"link\": \"https://contoso.sharepoint.com/sites/soc\"\n        }", written.ReplaceLineEndings("\n"));
        Assert.Contains("\"needs_look\": true\n          },\n          \"instructions\": \"Read the shift log.\"\n        }", written.ReplaceLineEndings("\n"), "Instructions of one line are one string, and no link is written when there is none.");
        Assert.Contains("\"kind\": \"cases\",\n          \"after\": [\n            \"pim\"\n          ],\n          \"show\": \"unassigned\"\n        }", written.ReplaceLineEndings("\n"));
        Assert.Contains("\"id\": \"due\",\n          \"kind\": \"cases\",\n          \"show\": \"sla\"\n        }", written.ReplaceLineEndings("\n"), "Cases overdue or due within a day, the kind shown when none is given, are written as such.");
        Assert.Contains("\"type\": \"ip\",\n          \"indicators\": \"{ip}\",\n          \"window\": \"24h\",\n          \"use\": [\n            {\n              \"step\": \"alerts\",\n              \"column\": \"Device\",\n              \"as\": \"alerts_Device\"\n            }\n          ]\n        }", written.ReplaceLineEndings("\n"));
        Assert.Contains("\"after\": [\n            \"queue\"\n          ],\n          \"type\": \"user\",\n          \"window\": \"7d\",\n          \"use\": [", written.ReplaceLineEndings("\n"), "A pivot given no input writes no indicators.");
        Assert.Contains("\"devices\": [\n            \"web01\",\n            \"{device}\"\n          ],\n          \"checks\": [\n            \"entra\",\n            \"antivirus\"\n          ]\n        }", written.ReplaceLineEndings("\n"));
        Assert.Contains("\"kind\": \"device-checks\",\n          \"after\": [\n            \"alerts\"\n          ],\n          \"use\": [", written.ReplaceLineEndings("\n"), "Every check, the checks made when none are given, writes no checks.");
        Assert.Contains("\"kind\": \"incident\",\n          \"after\": [\n            \"pim\"\n          ],\n          \"incident\": \"{case_id}\"\n        }", written.ReplaceLineEndings("\n"));
        Assert.Contains("\"id\": \"rules-auto\",\n          \"kind\": \"detections\",\n          \"status\": \"auto-disabled\"\n        }", written.ReplaceLineEndings("\n"), "A detection rules check writes the status it lists, the default too.");
        Assert.Contains("\"id\": \"policies-week\",\n          \"kind\": \"conditional-access\",\n          \"window\": \"7d\",\n          \"state\": \"any\"\n        }", written.ReplaceLineEndings("\n"));
        Assert.Contains("\"window\": \"30d\",\n          \"state\": \"report-only\"", written.ReplaceLineEndings("\n"));
        Assert.DoesNotContain("version", written);
        Assert.Contains("\"version\": 1", RunbookJson.Write([], version: true));
    }

    // Its API, path and query as written, placeholders and all, in the file's order; where its rows
    // are, the fields shown and what it expects only when given.
    [TestMethod]
    public void An_http_requests_api_path_query_and_rows_are_written_and_read_back_the_same()
    {
        IReadOnlyList<RunbookSettings> read = RunbookSettings.AllFrom(RunbookSettingsTests.File("""
            {"d":{"name":"D","inputs":[{"as":"site","kind":"text"}],"steps":[
              {"id":"changes","kind":"http","api":"cmdb","path":"v1/changes","query":{"site":"{site}","date":"{date}"},"rows":"items","columns":["id","owner.name"],"expect":"none"},
              {"id":"ping","kind":"http","after":["changes"],"api":"status","path":"health"}]}}
            """));

        string written = RunbookJson.Write(read);
        IReadOnlyList<RunbookSettings> again = RunbookSettings.AllFrom(SettingsFile.Parse(written, "my-runbooks.json"));

        Assert.AreEqual(written, RunbookJson.Write(again));
        Assert.Contains("\"kind\": \"http\",\n          \"api\": \"cmdb\",\n          \"path\": \"v1/changes\",\n          \"query\": {\n            \"site\": \"{site}\",\n            \"date\": \"{date}\"\n          },\n          \"rows\": \"items\",\n          \"columns\": [\n            \"id\",\n            \"owner.name\"\n          ],\n          \"expect\": \"none\"\n        }", written.ReplaceLineEndings("\n"));
        Assert.Contains("\"api\": \"status\",\n          \"path\": \"health\"\n        }", written.ReplaceLineEndings("\n"), "A request with no query, rows, columns or expectation writes none.");
        HttpStepSettings changes = (HttpStepSettings)again[0].Steps[0];
        Assert.AreEqual(("cmdb", "v1/changes", "site={site} date={date}", "items", "id owner.name"), (changes.Api, changes.Path, string.Join(' ', changes.Query!.Select(parameter => $"{parameter.Key}={parameter.Value}")), changes.Rows, string.Join(' ', changes.Columns!)));
    }

    // A condition on one step is written with step, on several with steps, and on every step it
    // waits for with neither; each reads back as it was.
    [TestMethod]
    public void A_condition_is_written_as_it_names_its_steps_and_reads_back_the_same()
    {
        RunbookSettings read = RunbookSettings.AllFrom(RunbookSettingsTests.File("""
            {"d":{"name":"D","steps":[
              {"id":"alerts","kind":"alerts"},
              {"id":"queue","kind":"incidents"},
              {"id":"deep","kind":"hunt","query":"T","only_if":{"step":"alerts","found":"some"}},
              {"id":"wide","kind":"hunt","query":"T","only_if":{"steps":["alerts","queue"],"needs_look":true}},
              {"id":"note","kind":"jira","issue":"OPS-1","after":["alerts","queue"],"only_if":{"found":"none"}}]}}
            """)).Single();

        string written = RunbookJson.Write([read]).ReplaceLineEndings("\n");
        RunbookSettings again = RunbookSettings.AllFrom(SettingsFile.Parse(written, "my-runbooks.json")).Single();

        Assert.Contains("\"only_if\": {\n            \"step\": \"alerts\",\n            \"found\": \"some\"\n          }", written);
        Assert.Contains("\"only_if\": {\n            \"steps\": [\n              \"alerts\",\n              \"queue\"\n            ],\n            \"needs_look\": true\n          }", written);
        Assert.Contains("\"only_if\": {\n            \"found\": \"none\"\n          }", written);
        Assert.AreEqual(written, RunbookJson.Write([again]).ReplaceLineEndings("\n"));
        Assert.IsTrue(read.Steps.Select(step => step.Basics.OnlyIf).SequenceEqual(again.Steps.Select(step => step.Basics.OnlyIf)));
    }

    // A role's ticket information is written after its duration, and only when the step has it.
    [TestMethod]
    public void A_pim_steps_ticket_information_is_written_and_read_back()
    {
        const string Ticketed = /*lang=json,strict*/ """
            {"deploy": {"name": "Deploy", "steps": [
              {"id": "pim", "kind": "pim", "area": "azure", "role": "Contributor", "reason": "Deploy", "duration": "1h", "ticket": "OPS-123", "ticket_system": "Jira"},
              {"id": "plain", "kind": "pim", "area": "azure", "role": "Contributor", "reason": "Deploy"}
            ]}}
            """;

        string written = RunbookJson.Write(RunbookSettings.AllFrom(RunbookSettingsTests.File(Ticketed)));
        IReadOnlyList<PimStepSettings> again = [.. RunbookSettings.AllFrom(SettingsFile.Parse(written, "my-runbooks.json")).Single().Steps.OfType<PimStepSettings>()];

        Assert.Contains("\"duration\": \"1h\",\n          \"ticket\": \"OPS-123\",\n          \"ticket_system\": \"Jira\"\n        }", written.ReplaceLineEndings("\n"));
        Assert.AreEqual(("OPS-123", "Jira"), (again[0].Role.Ticket, again[0].Role.TicketSystem));
        Assert.AreEqual((null, null), (again[1].Role.Ticket, again[1].Role.TicketSystem));
        Assert.AreEqual(1, written.Split("\"ticket\"").Length - 1);
    }

    // An incidents step's owner, time and services are written after its expectation, and only
    // when they are not the defaults, so a step written before them is written as it was.
    [TestMethod]
    public void An_incidents_steps_owner_time_and_services_are_written_and_read_back_and_an_older_step_is_written_as_before()
    {
        const string Queues = /*lang=json,strict*/ """
            {"queues": {"name": "Queues", "steps": [
              {"id": "mine", "kind": "incidents", "window": "7d", "status": "any", "owner": "me", "by": "updated", "sources": ["sentinel", "endpoint"]},
              {"id": "open", "kind": "incidents", "window": "any", "owner": "unassigned", "expect": "none"},
              {"id": "older", "kind": "incidents", "window": "24h", "severity": "high", "owner": "anyone", "by": "created"}
            ]}}
            """;

        string written = RunbookJson.Write(RunbookSettings.AllFrom(RunbookSettingsTests.File(Queues))).ReplaceLineEndings("\n");
        IReadOnlyList<IncidentsStepSettings> again = [.. RunbookSettings.AllFrom(SettingsFile.Parse(written, "my-runbooks.json")).Single().Steps.OfType<IncidentsStepSettings>()];

        Assert.Contains("\"window\": \"7d\",\n          \"status\": \"any\",\n          \"owner\": \"me\",\n          \"by\": \"updated\",\n          \"sources\": [\n            \"endpoint\",\n            \"sentinel\"\n          ]\n        }", written);
        Assert.Contains("\"window\": \"any\",\n          \"status\": \"open\",\n          \"expect\": \"none\",\n          \"owner\": \"unassigned\"\n        }", written);
        Assert.Contains("\"id\": \"older\",\n          \"kind\": \"incidents\",\n          \"window\": \"24h\",\n          \"severity\": \"high\",\n          \"status\": \"open\"\n        }", written, "The defaults are not written.");
        Assert.AreEqual(written, RunbookJson.Write(RunbookSettings.AllFrom(SettingsFile.Parse(written, "my-runbooks.json"))).ReplaceLineEndings("\n"));
        Assert.AreEqual((IncidentOwner.Me, true, "endpoint sentinel"), (again[0].Owner, again[0].ByUpdated, string.Join(' ', again[0].Sources)));
        Assert.AreEqual((IncidentOwner.Unassigned, true, false), (again[1].Owner, again[1].AnyTime, again[1].ByUpdated));
        Assert.AreEqual((IncidentOwner.Anyone, false, false, 0), (again[2].Owner, again[2].AnyTime, again[2].ByUpdated, again[2].Sources.Count));
    }

    // Every service's alerts are written so; Defender for Endpoint's, the default, as a step from before there was a choice.
    [TestMethod]
    public void An_alerts_steps_source_is_written_only_for_every_service_and_read_back()
    {
        const string Alerts = /*lang=json,strict*/ """
            {"alerts": {"name": "Alerts", "steps": [
              {"id": "every", "kind": "alerts", "source": "all"},
              {"id": "endpoint", "kind": "alerts", "source": "endpoint"}
            ]}}
            """;

        string written = RunbookJson.Write(RunbookSettings.AllFrom(RunbookSettingsTests.File(Alerts))).ReplaceLineEndings("\n");
        IReadOnlyList<AlertsStepSettings> again = [.. RunbookSettings.AllFrom(SettingsFile.Parse(written, "my-runbooks.json")).Single().Steps.OfType<AlertsStepSettings>()];

        Assert.Contains("\"id\": \"every\",\n          \"kind\": \"alerts\",\n          \"window\": \"24h\",\n          \"status\": \"open\",\n          \"source\": \"all\"\n        }", written);
        Assert.Contains("\"id\": \"endpoint\",\n          \"kind\": \"alerts\",\n          \"window\": \"24h\",\n          \"status\": \"open\"\n        }", written);
        Assert.AreEqual((AlertSource.All, AlertSource.Endpoint), (again[0].Source, again[1].Source));
    }

    // The team runbook a copy came from goes in the person's own file alone: never in the code the
    // builder shows, nor in a file it exports.
    [TestMethod]
    public void A_copys_link_to_its_team_runbook_is_written_only_when_asked_for_and_read_back()
    {
        RunbookSettings team = RunbookSettings.AllFrom(RunbookSettingsTests.File(RunbookSettingsTests.DailyChecks)).Single();
        RunbookSettings copy = team with { Id = "my-daily", CopiedFrom = CopiedFrom.Of(team) };

        string kept = RunbookJson.Write([copy], version: true, copiedFrom: true).ReplaceLineEndings("\n");

        Assert.Contains($"\"purpose\": \"Checks the Windows 11 estate and records what it found.\",\n      \"copied_from\": {{\n        \"id\": \"windows-11-daily-checks\",\n        \"name\": \"Windows 11 daily checks\",\n        \"hash\": \"{copy.CopiedFrom!.Hash}\"\n      }},\n      \"steps\"", kept);
        Assert.AreEqual(copy.CopiedFrom, RunbookSettings.AllFrom(SettingsFile.Parse(kept, "my-runbooks.json")).Single().CopiedFrom);
        Assert.DoesNotContain("copied_from", RunbookJson.Write([copy], version: true), StringComparison.Ordinal);
    }

    // A Jira step's text: one line as a string, more as a list; only what differs from the defaults is written.
    [TestMethod]
    public void A_jira_step_s_own_text_and_fields_are_written_and_read_back_the_same()
    {
        const string Runbooks = """
            {"device":{"name":"Device","inputs":[{"as":"device","kind":"device"}],"steps":[
              {"id":"sign-in","kind":"sign-in"},
              {"id":"note","kind":"jira","after":["sign-in"],"issue":"OPS-1","comment":["Checked {device}.","Raised by {runbook}."],"results":false},
              {"id":"plain","kind":"jira","after":["sign-in"],"issue":"OPS-1","comment":"One line"},
              {"id":"raise","kind":"jira-issue","after":["sign-in"],"project":"SOC","summary":"Investigate {device}","description":"Line one\nLine two","results":false,"once":"open","priority":"High","assignee":"712020:aaaaaaaa-0000-0000-0000-0000000000a2","assignee_name":"Sam Patel","labels":["device-review"]},
              {"id":"plain-raise","kind":"jira-issue","after":["sign-in"],"project":"SOC","once":"day"}]}}
            """;
        IReadOnlyList<RunbookSettings> read = RunbookSettings.AllFrom(RunbookSettingsTests.File(Runbooks));

        string written = RunbookJson.Write(read).ReplaceLineEndings("\n");

        Assert.AreEqual(written, RunbookJson.Write(RunbookSettings.AllFrom(SettingsFile.Parse(written, "my-runbooks.json"))).ReplaceLineEndings("\n"));
        Assert.Contains("\"issue\": \"OPS-1\",\n          \"comment\": [\n            \"Checked {device}.\",\n            \"Raised by {runbook}.\"\n          ],\n          \"results\": false\n", written);
        Assert.Contains("\"issue\": \"OPS-1\",\n          \"comment\": \"One line\"\n        }", written);
        Assert.Contains("\"project\": \"SOC\",\n          \"summary\": \"Investigate {device}\",\n          \"description\": [\n            \"Line one\",\n            \"Line two\"\n          ],\n          \"results\": false,\n          \"once\": \"open\",\n          \"priority\": \"High\",\n          \"assignee\": \"712020:aaaaaaaa-0000-0000-0000-0000000000a2\",\n          \"assignee_name\": \"Sam Patel\",\n          \"labels\": [", written);
        Assert.Contains("\"project\": \"SOC\"\n        }", written, "Once a day, the default, is not written.");
    }

    [TestMethod]
    public void A_query_of_many_lines_is_written_a_line_to_an_item()
    {
        string written = RunbookJson.Write(RunbookSettings.AllFrom(RunbookSettingsTests.File(RunbookSettingsTests.DailyChecks)));

        Assert.Contains("\"query\": [\n", written.ReplaceLineEndings("\n"));
        Assert.Contains("\"| where OSPlatform == \\\"Windows11\\\"\",", written);
        Assert.Contains("\"| where Missing > 25\"", written);
    }
}
