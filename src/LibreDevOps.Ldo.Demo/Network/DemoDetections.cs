using System.Globalization;
using System.Text.Json.Nodes;

namespace LibreDevOps.Ldo.Demo.Network;

/// <summary>
/// The made-up tenant's custom detection rules, as Graph's beta lists them: the certutil and
/// cradle rules behind incident 4127, one Defender turned off itself after its query kept
/// failing, one turned off by hand, and one still in the legacy shape, which the export cannot
/// fully convert. Every name and address is made up.
/// </summary>
internal static class DemoDetections
{
    private const string Path = "/beta/security/rules/detectionRules";

    /// <summary>Answers a request for the rules, or null when it is not one.</summary>
    /// <param name="method">The method.</param>
    /// <param name="url">The address.</param>
    /// <param name="now">The time now.</param>
    /// <returns>The answer, or null.</returns>
    public static DemoAnswer? Answer(HttpMethod method, Uri url, DateTimeOffset now) =>
        method == HttpMethod.Get && url.Host == "graph.microsoft.com" && url.AbsolutePath == Path
            ? new DemoAnswer(200, new JsonObject { ["value"] = All(now) }.ToJsonString())
            : null;

    /// <summary>The rules, as Graph sends them.</summary>
    /// <param name="now">The time now.</param>
    /// <returns>The rules.</returns>
    public static JsonArray All(DateTimeOffset now) =>
    [
        Rule(
            "7506", "Certutil used to download remote content", "certutil fetching content from the internet, as in incident 4127.", "enabled", "PT3H", now.AddHours(2),
            "DeviceProcessEvents\n| where FileName =~ \"certutil.exe\"\n| where ProcessCommandLine has_any (\"urlcache\", \"http\")\n| project Timestamp, ReportId, DeviceId, DeviceName, AccountUpn, ProcessCommandLine",
            Template("Certutil download", "certutil fetched remote content.", "medium", "Recover and detonate what was downloaded.", Tactic("CommandAndControl", "T1105"), Hosts()),
            "avery.quinn@contoso.example", now.AddDays(-90), "avery.quinn@contoso.example", now.AddDays(-12)),
        Rule(
            "7511", "PowerShell download cradle", "An encoded PowerShell command that downloads and runs content.", "enabled", "PT0S", null,
            "DeviceProcessEvents\n| where FileName in~ (\"powershell.exe\", \"pwsh.exe\")\n| where ProcessCommandLine has_any (\"DownloadString\", \"IEX\", \"-enc\")\n| project Timestamp, ReportId, DeviceId, DeviceName, AccountUpn",
            Template("PowerShell download cradle", "PowerShell downloaded and ran content.", "high", "Isolate the device and reset the user's password.", Tactic("Execution", "T1059", "T1059.001"), Hosts(users: true)),
            "morgan.lee@contoso.example", now.AddDays(-30), "avery.quinn@contoso.example", now.AddHours(-20), automated: true),
        Rule(
            "7514", "Encoded command from an Office app", "An Office app starting PowerShell with an encoded command.", "autoDisabled", "PT1H", null,
            "DeviceProcessEvents\n| where InitiatingProcessFileName in~ (\"winword.exe\", \"excel.exe\")\n| where ProcessCommandLine matches regex @\"-e(nc|ncodedcommand)?\\s\"\n| project Timestamp, ReportId, DeviceId, DeviceName, AdditionalFields.Missing",
            Template("Office spawned encoded PowerShell", "An Office app started PowerShell with an encoded command.", "high", string.Empty, Tactic("Execution", "T1204", "T1204.002"), Hosts()),
            "jordan.blake@contoso.example", now.AddDays(-60), "jordan.blake@contoso.example", now.AddDays(-3)),
        Rule(
            "7520", "LSASS memory read by an unsigned process", "Credential theft from LSASS by a process nobody signed.", "enabled", "PT1H", now.AddMinutes(25),
            "DeviceEvents\n| where ActionType == \"OpenProcessApiCall\"\n| where FileName =~ \"lsass.exe\"\n| project Timestamp, ReportId, DeviceId, DeviceName, InitiatingProcessFileName",
            Template("LSASS read by an unsigned process", "A process without a signature read LSASS memory.", "high", "Investigate the process and the account it ran as.", Tactic("CredentialAccess", "T1003", "T1003.001"), Hosts()),
            "riley.chen@contoso.example", now.AddDays(-200), "riley.chen@contoso.example", now.AddDays(-45)),
        Rule(
            "7523", "RDP from outside the estate", "An interactive RDP sign-in from an address outside the estate.", "disabled", "PT24H", null,
            "DeviceLogonEvents\n| where LogonType == \"RemoteInteractive\"\n| where not(ipv4_is_private(RemoteIP))\n| project Timestamp, ReportId, DeviceId, DeviceName, AccountUpn, RemoteIP",
            Template("RDP from outside the estate", "A device took an RDP sign-in from outside.", "low", string.Empty, Tactic("LateralMovement", "T1021", "T1021.001"), Hosts(users: true)),
            "sam.okafor@contoso.example", now.AddDays(-150), "sam.okafor@contoso.example", now.AddDays(-20)),
        Legacy(now),
    ];

    private static JsonObject Rule(string id, string name, string description, string status, string frequency, DateTimeOffset? next, string query, JsonObject template, string createdBy, DateTimeOffset created, string changedBy, DateTimeOffset changed, bool automated = false)
    {
        JsonObject action = new()
        {
            ["alertTemplate"] = template,
            ["organizationalScope"] = new JsonObject { ["deviceGroups"] = new JsonArray("Laptops", "Workstations") },
        };
        if (automated)
        {
            action["automatedActions"] = new JsonObject
            {
                ["devices"] = new JsonArray(new JsonObject { ["deviceIdColumn"] = "DeviceId", ["isolationType"] = "full" }),
            };
        }

        return new JsonObject
        {
            ["id"] = id,
            ["displayName"] = name,
            ["description"] = description,
            ["status"] = status,
            ["createdBy"] = createdBy,
            ["createdDateTime"] = Stamp(created),
            ["lastModifiedBy"] = changedBy,
            ["lastModifiedDateTime"] = Stamp(changed),
            ["schedule"] = new JsonObject { ["frequency"] = frequency, ["nextRunDateTime"] = next is { } when ? Stamp(when) : null },
            ["queryCondition"] = new JsonObject { ["queryText"] = query },
            ["detectionAction"] = action,
        };
    }

    // A rule written before the API's clean-up: isEnabled, a schedule period, a category,
    // impactedAssets and responseActions, which the export says to review.
    private static JsonObject Legacy(DateTimeOffset now) => new()
    {
        ["id"] = "6120",
        ["displayName"] = "Kiosk USB mass storage",
        ["isEnabled"] = true,
        ["createdBy"] = "priya.natarajan@contoso.example",
        ["createdDateTime"] = Stamp(now.AddDays(-400)),
        ["lastModifiedBy"] = "priya.natarajan@contoso.example",
        ["lastModifiedDateTime"] = Stamp(now.AddDays(-380)),
        ["schedule"] = new JsonObject { ["period"] = "12H" },
        ["queryCondition"] = new JsonObject { ["queryText"] = "DeviceEvents\n| where ActionType == \"UsbDriveMounted\"\n| where DeviceName startswith \"ws-con\"" },
        ["detectionAction"] = new JsonObject
        {
            ["alertTemplate"] = new JsonObject
            {
                ["title"] = "USB storage on a kiosk",
                ["severity"] = "medium",
                ["category"] = "Exfiltration",
                ["mitreTechniques"] = new JsonArray("T1052"),
                ["impactedAssets"] = new JsonArray(new JsonObject { ["@odata.type"] = "#microsoft.graph.security.impactedDeviceAsset", ["identifier"] = "deviceId" }),
            },
            ["responseActions"] = new JsonArray(new JsonObject { ["@odata.type"] = "#microsoft.graph.security.restrictAppExecutionResponseAction" }),
        },
    };

    private static JsonObject Template(string title, string description, string severity, string recommended, JsonObject tactic, JsonObject mappings) => new()
    {
        ["title"] = title,
        ["description"] = description,
        ["severity"] = severity,
        ["recommendedActions"] = recommended.Length > 0 ? recommended : null,
        ["tactics"] = new JsonArray(tactic),
        ["customDetails"] = new JsonObject(),
        ["entityMappings"] = mappings,
    };

    private static JsonObject Tactic(string tactic, string technique, string? sub = null)
    {
        JsonObject found = new() { ["technique"] = technique };
        if (sub is not null)
        {
            found["subTechniques"] = new JsonArray(sub);
        }

        return new JsonObject { ["tactic"] = tactic, ["techniques"] = new JsonArray(found) };
    }

    private static JsonObject Hosts(bool users = false)
    {
        JsonObject mappings = new() { ["hosts"] = new JsonArray(new JsonObject { ["deviceIdColumn"] = "DeviceId", ["nameColumn"] = "DeviceName" }) };
        if (users)
        {
            mappings["users"] = new JsonArray(new JsonObject { ["accountUpnColumn"] = "AccountUpn" });
        }

        return mappings;
    }

    private static string Stamp(DateTimeOffset when) => when.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
}
