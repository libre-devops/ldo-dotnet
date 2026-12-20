using System.Text.Json.Nodes;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.Demo.Hunting;
using LibreDevOps.Ldo.Demo.Jira;
using LibreDevOps.Ldo.Demo.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;

namespace LibreDevOps.Ldo.Demo.Runbooks;

/// <summary>The runbooks of the made-up tenant. Every name in them is invented, and nothing is sent.</summary>
public static class DemoRunbooks
{
    private const string UpdatesQuery = """
        DeviceTvmSoftwareVulnerabilities
        | where OSPlatform == "Windows11"
        | summarize Missing = dcount(CveId) by DeviceName
        | where Missing > 25
        """;

    private const string ProtectionQuery = """
        DeviceTvmSecureConfigurationAssessment
        | where OSPlatform == "Windows11"
        | where ConfigurationId == "scid-2012" and IsCompliant == 0
        | distinct DeviceName
        """;

    private const string AdminsQuery = """
        DeviceEvents
        | where Timestamp > ago(1d)
        | where ActionType == "UserAccountAddedToLocalGroup"
        | where AdditionalFields has "S-1-5-32-544"
        | project Timestamp, DeviceName, AccountName
        """;

    private const string AlertsQuery = """
        AlertInfo
        | where Timestamp > ago(1d)
        | project Timestamp, Title, Severity
        | order by Timestamp desc
        """;

    // The device runbook's hunts: device is what it asks for at Run, given before each as a string.
    private const string DeviceFixesQuery = """
        DeviceTvmSoftwareVulnerabilities
        | where DeviceName =~ device
        | summarize Missing = count() by DeviceName
        """;

    private const string DeviceProcessesQuery = """
        DeviceProcessEvents
        | where DeviceName =~ device
        | project Timestamp, DeviceName, AccountName, FileName, InitiatingProcessFileName, ProcessCommandLine
        | order by Timestamp desc
        """;

    private const string DeviceEventsQuery = """
        DeviceEvents
        | where DeviceName =~ device
        | project Timestamp, DeviceName, AccountName
        """;

    /// <summary>The made-up team's hunts, then the daily checks' own, as the settings file would give them.</summary>
    public static IReadOnlyList<DemoHunt> Hunts { get; } =
    [
        new("logons", DemoTexts.LogonsName.Format(), DemoTexts.LogonsPurpose.Format(), DemoHunts.SampleQuery, null, HuntWindow.LastDay),
        new("alerts", DemoTexts.AlertsName.Format(), DemoTexts.AlertsPurpose.Format(), AlertsQuery, null),
        new("script-hosts", DemoTexts.ScriptHostsName.Format(), DemoTexts.ScriptHostsPurpose.Format(), DemoHunts.ProcessQuery, null),
        new("updates", DemoTexts.UpdatesName.Format(), DemoTexts.UpdatesPurpose.Format(), UpdatesQuery, DemoTexts.DailyName.Format(), HuntWindow.LastWeek),
        new("protection", DemoTexts.ProtectionName.Format(), DemoTexts.ProtectionPurpose.Format(), ProtectionQuery, DemoTexts.DailyName.Format()),
        new("admins", DemoTexts.AdminsName.Format(), DemoTexts.AdminsPurpose.Format(), AdminsQuery, DemoTexts.DailyName.Format()),
    ];

    /// <summary>The made-up person's own runbook's id.</summary>
    public const string DailyChecksId = "windows-11-daily-checks";

    /// <summary>The id of the made-up person's weekly runbook.</summary>
    public const string HandoverId = "friday-handover";

    /// <summary>The id of the made-up person's runbook that asks for a device.</summary>
    public const string DeviceLookId = "look-into-a-device";

    /// <summary>The made-up person's rail: the daily checks pinned to the top, and the weekly runbook in a folder.</summary>
    public const string WeeklyFolder = "Weekly";

    /// <summary>
    /// The made-up person's own runbooks, as My runbooks keeps them: the Windows 11 daily checks,
    /// which sign in, activate a role, read the open high incidents and run three hunts side by
    /// side, then record what they found on the checks issue. It is one person's flow, not the
    /// app's: the demo starts with it saved, to be run, changed or deleted like any other.
    /// </summary>
    /// <returns>The file's JSON.</returns>
    public static string SavedRunbooks()
    {
        string[] checks = ["incidents", "updates", "protection", "admins"];
        JsonArray steps =
        [
            Step("sign-in", "sign-in", DemoTexts.SignInName, DemoTexts.SignInPurpose, []),
            With(
                Step("pim", "pim", DemoTexts.PimName, DemoTexts.PimPurpose, ["sign-in"]),
                ("area", "entra"),
                ("role", "Security Reader"),
                ("reason", DemoTexts.DailyName.Format()),
                ("duration", "1h")),
            With(
                Step("incidents", "incidents", DemoTexts.IncidentsName, DemoTexts.IncidentsPurpose, ["pim"]),
                ("window", "24h"),
                ("severity", "high"),
                ("status", "open"),
                ("expect", "none")),
            Hunt("updates", DemoTexts.UpdatesName, DemoTexts.UpdatesPurpose, UpdatesQuery, "7d", null),
            Hunt("protection", DemoTexts.ProtectionName, DemoTexts.ProtectionPurpose, ProtectionQuery, "30d", "none"),
            Hunt("admins", DemoTexts.AdminsName, DemoTexts.AdminsPurpose, AdminsQuery, "30d", "none"),
            With(Step("jira", "jira", DemoTexts.JiraName, DemoTexts.JiraPurpose, checks), ("issue", DemoJiraSite.ChecksIssue)),
        ];
        JsonObject runbook = new()
        {
            ["name"] = DemoTexts.DailyName.Format(),
            ["purpose"] = DemoTexts.DailyPurpose.Format(),
            ["steps"] = steps,
        };
        JsonObject file = new()
        {
            ["version"] = 1,
            ["runbooks"] = new JsonObject { [DailyChecksId] = runbook, [HandoverId] = Handover(), [DeviceLookId] = DeviceLook() },
        };
        return file.ToJsonString();
    }

    // The made-up person's weekly runbook, which they keep in a folder of their own. Its manual check
    // waits for the person: no click-through test runs it to the end.
    private static JsonObject Handover() => new()
    {
        ["name"] = DemoTexts.HandoverName.Format(),
        ["purpose"] = DemoTexts.HandoverPurpose.Format(),
        ["steps"] = new JsonArray(
            Step("sign-in", "sign-in", DemoTexts.SignInName, DemoTexts.SignInPurpose, []),
            With(Step("incidents", "incidents", DemoTexts.WeekIncidentsName, DemoTexts.WeekIncidentsPurpose, ["sign-in"]), ("window", "7d"), ("status", "open")),
            Hunt("updates", DemoTexts.UpdatesName, DemoTexts.UpdatesPurpose, UpdatesQuery, "7d", null, "sign-in"),
            With(Step("sentinel", "ingestion", DemoTexts.IngestionName, DemoTexts.IngestionPurpose, ["sign-in"]), ("window", "7d"), ("quiet_after", "24h")),
            With(Step("posture", "defender-for-cloud", DemoTexts.PostureName, DemoTexts.PosturePurpose, ["sign-in"]), ("severity", "high")),
            With(Step("mailbox", "manual", DemoTexts.MailboxName, DemoTexts.MailboxPurpose, []), ("instructions", DemoTexts.MailboxInstructions.Format()), ("link", "https://outlook.office.com/mail/"))),
    };

    // The made-up person's runbook for one device: it asks which at Run, and its hunts call it device.
    private static JsonObject DeviceLook() => new()
    {
        ["name"] = DemoTexts.DeviceLookName.Format(),
        ["purpose"] = DemoTexts.DeviceLookPurpose.Format(),
        ["inputs"] = new JsonArray(new JsonObject { ["as"] = "device", ["kind"] = "device" }),
        ["steps"] = new JsonArray(
            Step("sign-in", "sign-in", DemoTexts.SignInName, DemoTexts.SignInPurpose, []),
            Hunt("fixes", DemoTexts.DeviceFixesName, DemoTexts.DeviceFixesPurpose, DeviceFixesQuery, "7d", null, "sign-in"),
            Hunt("processes", DemoTexts.DeviceProcessesName, DemoTexts.DeviceProcessesPurpose, DeviceProcessesQuery, "24h", null, "sign-in"),
            Hunt("events", DemoTexts.DeviceEventsName, DemoTexts.DeviceEventsPurpose, DeviceEventsQuery, "24h", null, "sign-in"),
            RaiseWhenFound()),
    };

    // Raises an issue in the SOC project with what the hunts found, but only when any of them found
    // something (a run condition on every step it waits for): a summary and a description of its
    // own that name the device, a priority, and someone to give it to.
    private static JsonObject RaiseWhenFound()
    {
        TextValue device = new("device", RunText.Placeholder("device"));
        JsonObject step = With(
            Step("raise", "jira-issue", DemoTexts.DeviceRaiseName, DemoTexts.DeviceRaisePurpose, ["fixes", "processes", "events"]),
            ("project", "SOC"),
            ("summary", DemoTexts.DeviceRaiseSummary.Format(device)));
        step["description"] = new JsonArray(DemoTexts.DeviceRaiseDescription.Format(device), DemoTexts.DeviceRaiseNext.Format());
        step["priority"] = "High";
        step["assignee"] = DemoJiraPeople.SamId;
        step["assignee_name"] = DemoJiraPeople.WithId(DemoJiraPeople.SamId)!.Name;
        step["only_if"] = new JsonObject { ["found"] = "some" };
        step["labels"] = new JsonArray("device-review");
        return step;
    }

    private static JsonObject Step(string id, string kind, TextEntry name, TextEntry purpose, string[] after)
    {
        JsonObject step = new()
        {
            ["id"] = id,
            ["kind"] = kind,
            ["name"] = name.Format(),
            ["purpose"] = purpose.Format(),
        };
        if (after.Length > 0)
        {
            step["after"] = new JsonArray([.. after.Select(each => (JsonNode)JsonValue.Create(each))]);
        }

        return step;
    }

    private static JsonObject Hunt(string id, TextEntry name, TextEntry purpose, string query, string window, string? expect, string after = "pim")
    {
        JsonObject step = With(Step(id, "hunt", name, purpose, [after]), ("query", query), ("window", window));
        if (expect is not null)
        {
            step["expect"] = expect;
        }

        return step;
    }

    private static JsonObject With(JsonObject step, params (string Key, string Value)[] values)
    {
        foreach ((string key, string value) in values)
        {
            step[key] = value;
        }

        return step;
    }
}
