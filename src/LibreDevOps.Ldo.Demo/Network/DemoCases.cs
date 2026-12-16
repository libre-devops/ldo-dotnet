using System.Globalization;
using System.Text.Json.Nodes;

namespace LibreDevOps.Ldo.Demo.Network;

/// <summary>
/// The made-up tenant's cases, as Graph's beta case management lists them: four Defender made for
/// incidents (4127 at risk of its service level, 4126 past it, 4124 in hand, 4109 closed) and two
/// people made, with their tasks, comments and audit logs. Every name and address is made up.
/// </summary>
internal static class DemoCases
{
    private const string Path = "/beta/security/caseManagement/cases";
    private const string Namespace = "#microsoft.graph.security.caseManagement.";

    /// <summary>The case for incident 4127.</summary>
    public const string Cradle = "6f1c2a40-4127-4b8e-9d3a-c0de00004127";

    /// <summary>The case for incident 4126, past its service level.</summary>
    public const string Spray = "6f1c2a40-4126-4b8e-9d3a-c0de00004126";

    /// <summary>The phishing case a person made.</summary>
    public const string Phishing = "a7d93e11-0001-4c55-8f20-5e1f0000a001";

    private const string Forwarding = "6f1c2a40-4124-4b8e-9d3a-c0de00004124";
    private const string Ransomware = "6f1c2a40-4109-4b8e-9d3a-c0de00004109";
    private const string Review = "a7d93e11-0002-4c55-8f20-5e1f0000a002";

    /// <summary>Answers a request for the cases, a case's tasks or its activity, or null when it is not one.</summary>
    /// <param name="method">The method.</param>
    /// <param name="url">The address.</param>
    /// <param name="now">The time now.</param>
    /// <returns>The answer, or null.</returns>
    public static DemoAnswer? Answer(HttpMethod method, Uri url, DateTimeOffset now)
    {
        if (method != HttpMethod.Get || url.Host != "graph.microsoft.com" || !url.AbsolutePath.StartsWith(Path, StringComparison.Ordinal))
        {
            return null;
        }

        string rest = url.AbsolutePath[Path.Length..];
        if (rest.Length == 0)
        {
            return List(All(now));
        }

        string[] parts = rest.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 2 || All(now).All(item => item?["id"]?.GetValue<string>() != parts[0]))
        {
            return new DemoAnswer(404, /*lang=json,strict*/ """{"error":{"code":"NotFound","message":"The case was not found."}}""");
        }

        return parts[1] switch
        {
            "tasks" => List(Tasks(parts[0], now)),
            "activities" => List(Activity(parts[0], now)),
            _ => new DemoAnswer(404, /*lang=json,strict*/ """{"error":{"code":"NotFound","message":"The resource was not found."}}"""),
        };
    }

    /// <summary>The cases, as Graph sends them.</summary>
    /// <param name="now">The time now.</param>
    /// <returns>The cases.</returns>
    public static JsonArray All(DateTimeOffset now) =>
    [
        Incident(Cradle, 4127, "Multi-stage incident involving Initial access & Execution on one endpoint", "Triage", "high", string.Empty, now.AddMinutes(-38), now.AddMinutes(-12), "morgan.lee@contoso.example",
            "A PowerShell download cradle ran on lt-con-0142 after a file from the internet was opened.", Sla("High severity: contain in 1 hour", "atRisk", now.AddMinutes(22)), 2, 2, 3),
        Incident(Spray, 4126, "Password spray against several accounts", "Triage", "high", string.Empty, now.AddHours(-2).AddMinutes(-10), now.AddHours(-2), "Microsoft Defender XDR",
            "Failed sign-ins to five accounts from one address.", Sla("High severity: contain in 1 hour", "breached", now.AddHours(-1).AddMinutes(-10)), 1, 1, 5),
        Incident(Forwarding, 4124, "Suspicious inbox forwarding rule", "Investigating", "medium", "avery.quinn@contoso.example", now.AddHours(-5), now.AddHours(-1), "avery.quinn@contoso.example",
            "A rule forwarding riley.chen's mail to an outside address.", Sla("Medium severity: resolve in 1 day", "active", now.AddHours(19)), 1, 1, 2),
        Generic(Phishing, "Phishing campaign against finance", "Open", "high", "jordan.blake@contoso.example", now.AddDays(-1).AddHours(-3), now.AddHours(-3), "jordan.blake@contoso.example",
            "Invoices from a look-alike supplier domain reached six people in finance. Two opened the link.", now.AddDays(2), Sla("Generic: respond in 2 days", "active", now.AddDays(1).AddHours(-3))),
        Generic(Review, "Quarterly review of privileged roles", "Open", "low", "sam.okafor@contoso.example", now.AddDays(-9), now.AddDays(-4), "sam.okafor@contoso.example",
            "Check every permanent Global Administrator and Security Administrator, and move what can be to PIM.", now.AddDays(12), null),
        Incident(Ransomware, 4109, "Ransomware behaviour was blocked on one endpoint", "Closed - Fixed", "high", "avery.quinn@contoso.example", now.AddDays(-3), now.AddDays(-2), "avery.quinn@contoso.example",
            "Ransomware behaviour on lt-con-0087 was blocked; the device was isolated and rebuilt.", Sla("High severity: contain in 1 hour", "completedMet", null), 1, 0, 2)
            .With("classification", "truePositive").With("determination", "malware"),
    ];

    private static DemoAnswer List(JsonArray items) => new(200, new JsonObject { ["value"] = items }.ToJsonString());

    private static JsonObject Incident(string id, long incident, string name, string status, string severity, string assignedTo, DateTimeOffset created, DateTimeOffset changed, string changedBy, string summary, JsonObject sla, int alerts, int active, int assets) => new()
    {
        ["@odata.type"] = Namespace + "incidentCase",
        ["id"] = id,
        ["displayName"] = name,
        ["status"] = status,
        ["severity"] = severity,
        ["assignedTo"] = assignedTo,
        ["summary"] = summary,
        ["incidentId"] = incident,
        ["incidentWebUrl"] = $"https://security.microsoft.com/incidents/{incident.ToString(CultureInfo.InvariantCulture)}?tid=00000000-0000-0000-0000-00000000c0de",
        ["classification"] = "unknown",
        ["determination"] = "unknown",
        ["createdDateTime"] = When(created),
        ["createdBy"] = "Microsoft Defender XDR",
        ["lastModifiedDateTime"] = When(changed),
        ["lastModifiedBy"] = changedBy,
        ["slaPolicies"] = new JsonArray(sla),
        ["alertCounts"] = new JsonObject { ["total"] = alerts, ["active"] = active },
        ["impactedAssets"] = new JsonObject { ["total"] = assets },
    };

    private static JsonObject Generic(string id, string name, string status, string priority, string assignedTo, DateTimeOffset created, DateTimeOffset changed, string changedBy, string description, DateTimeOffset due, JsonObject? sla)
    {
        JsonArray slas = sla is null ? [] : [sla];
        return new JsonObject
        {
            ["@odata.type"] = Namespace + "genericCase",
            ["id"] = id,
            ["displayName"] = name,
            ["status"] = status,
            ["priority"] = priority,
            ["assignedTo"] = assignedTo,
            ["description"] = description,
            ["dueDateTime"] = When(due),
            ["createdDateTime"] = When(created),
            ["createdBy"] = assignedTo,
            ["lastModifiedDateTime"] = When(changed),
            ["lastModifiedBy"] = changedBy,
            ["slaPolicies"] = slas,
        };
    }

    private static JsonObject Sla(string name, string status, DateTimeOffset? breachAt) => new()
    {
        ["@odata.type"] = Namespace + "caseSlaPolicyEntry",
        ["policyId"] = "sla-" + name.Split(':')[0].Replace(' ', '-').ToUpperInvariant(),
        ["policyDisplayName"] = name,
        ["status"] = status,
        ["breachTargetDateTime"] = breachAt is { } at ? When(at) : null,
    };

    private static JsonArray Tasks(string id, DateTimeOffset now) => id switch
    {
        Cradle =>
        [
            Task("t1", "Confirm what ran on lt-con-0142", "completed", "high", "triage", "morgan.lee@contoso.example", now.AddMinutes(-20), "The cradle fetched a script from 203.0.113.66; it ran once.", "Confirmed from the timeline."),
            Task("t2", "Isolate lt-con-0142", "inProgress", "critical", "contain", "morgan.lee@contoso.example", now.AddMinutes(22), "Isolate the device in Defender for Endpoint until it is cleaned.", string.Empty),
            Task("t3", "Find where 203.0.113.66 was seen", "new", "high", "investigate", string.Empty, now.AddHours(4), "Pivot on the address across devices, mail and sign-ins.", string.Empty),
            Task("t4", "Reset morgan.lee's password", "new", "medium", "remediate", string.Empty, now.AddHours(6), "Reset the password and revoke the sessions.", string.Empty),
        ],
        Phishing =>
        [
            Task("p1", "Pull the six messages from mailboxes", "completed", "high", "contain", "jordan.blake@contoso.example", now.AddHours(-20), "Soft delete every copy of the message.", "Removed from all six."),
            Task("p2", "Block the look-alike domain", "completed", "high", "prevent", "jordan.blake@contoso.example", now.AddHours(-18), "Add the domain to the tenant block list.", "Blocked."),
            Task("p3", "Check the two people who opened the link", "inProgress", "high", "investigate", "jordan.blake@contoso.example", now.AddHours(5), "Look at their sign-ins and devices since they clicked.", string.Empty),
        ],
        _ => [],
    };

    private static JsonObject Task(string id, string title, string status, string priority, string category, string assignedTo, DateTimeOffset due, string description, string notes) => new()
    {
        ["@odata.type"] = Namespace + "task",
        ["id"] = id,
        ["displayName"] = title,
        ["status"] = status,
        ["priority"] = priority,
        ["category"] = category,
        ["assignedTo"] = assignedTo,
        ["dueDateTime"] = When(due),
        ["description"] = description,
        ["closingNotes"] = notes,
        ["createdBy"] = "morgan.lee@contoso.example",
    };

    private static JsonArray Activity(string id, DateTimeOffset now) => id switch
    {
        Cradle =>
        [
            Comment("a1", "Isolating now. The script only ran once, from Downloads.", "morgan.lee@contoso.example", now.AddMinutes(-12)),
            Audit("a2", "update", "morgan.lee@contoso.example", now.AddMinutes(-15)),
            Comment("a3", "Taking this one.", "morgan.lee@contoso.example", now.AddMinutes(-30)),
            Audit("a4", "create", "Microsoft Defender XDR", now.AddMinutes(-38)),
        ],
        Phishing =>
        [
            Comment("b1", "Both people who clicked were on managed devices; nothing ran so far.", "jordan.blake@contoso.example", now.AddHours(-3)),
            Audit("b2", "update", "jordan.blake@contoso.example", now.AddHours(-18)),
            Audit("b3", "create", "jordan.blake@contoso.example", now.AddDays(-1).AddHours(-3)),
        ],
        _ => [Audit("z1", "create", "Microsoft Defender XDR", now.AddDays(-1))],
    };

    private static JsonObject Comment(string id, string message, string who, DateTimeOffset when) => new()
    {
        ["@odata.type"] = Namespace + "comment",
        ["id"] = id,
        ["message"] = message,
        ["createdBy"] = who,
        ["createdDateTime"] = When(when),
    };

    private static JsonObject Audit(string id, string action, string who, DateTimeOffset when) => new()
    {
        ["@odata.type"] = Namespace + "auditLog",
        ["id"] = id,
        ["action"] = action,
        ["createdBy"] = who,
        ["createdDateTime"] = When(when),
    };

    private static JsonObject With(this JsonObject item, string name, string value)
    {
        item[name] = value;
        return item;
    }

    private static string When(DateTimeOffset at) => at.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
}
