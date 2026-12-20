using System.Globalization;
using System.Text.Json.Nodes;

namespace LibreDevOps.Ldo.Demo.Network;

/// <summary>
/// The made-up tenant's incident queue: eight incidents from the last week, six still open, from
/// Defender's own services and from Sentinel, each with its alerts and the devices and people
/// they name. Most open ones have no owner; one is the signed-in user's and one a colleague's.
/// Graph's filter on the window (when each was created or last updated), the status, the
/// severity and the owner is honoured, as far as the app writes one; anything else is refused, as
/// Graph refuses a filter it cannot read. A change (a PATCH of the fields Graph takes, or a
/// comment) is kept, and read back after. Graph's list of every service's alerts is answered too:
/// each incident's alerts, in its status, and two more from Entra ID Protection and Defender for
/// Identity in the password spray, filtered as the incidents are.
/// </summary>
public sealed class DemoIncidents
{
    private const string Graph = "graph.microsoft.com";
    private const string List = "/v1.0/security/incidents";
    private const string AlertList = "/v1.0/security/alerts_v2";
    private const string Endpoint = "microsoftDefenderForEndpoint";

    // What sort of attack each alert points to, as Graph's alert says it.
    private static readonly Dictionary<string, string> Categories = new(StringComparer.Ordinal)
    {
        ["da4127-1"] = "Execution",
        ["da4127-2"] = "Execution",
        ["sa4126-1"] = "CredentialAccess",
        ["fa4124-1"] = "Exfiltration",
        ["ca4121-1"] = "InitialAccess",
        ["da4118-1"] = "UnwantedSoftware",
        ["da4112-1"] = "Execution",
        ["da4109-1"] = "Ransomware",
        ["ca4101-1"] = "Exfiltration",
    };

    private static readonly string[] Changeable = ["assignedTo", "status", "classification", "determination", "resolvingComment", "customTags"];
    private readonly Lock gate = new();
    private readonly List<JsonObject> incidents;
    private readonly List<JsonObject> alertsAlone;
    private readonly List<string> changes = [];
    private readonly TimeProvider clock;

    internal DemoIncidents(TimeProvider clock)
    {
        this.clock = clock;
        DateTimeOffset now = clock.GetUtcNow();
        incidents =
        [
            Incident(4127, "Multi-stage incident involving Initial access & Execution on one endpoint", "high", "active", now.AddMinutes(-38), now.AddMinutes(-20), string.Empty,
                Alert("da4127-1", "Suspicious PowerShell download cradle", "high", Endpoint, "microsoftDefenderForEndpoint", now.AddMinutes(-38), Device("lt-con-0142"), User("morgan.lee")),
                Alert("da4127-2", "A file downloaded from the internet was run from a Downloads folder", "medium", Endpoint, "microsoftDefenderForEndpoint", now.AddMinutes(-36), Device("lt-con-0142"), User("morgan.lee"))),
            Incident(4126, "Password spray against several accounts", "high", "active", now.AddHours(-2).AddMinutes(-10), now.AddHours(-2), string.Empty,
                Alert("sa4126-1", "Password spray from one address", "high", "microsoftSentinel", "scheduledAlerts", now.AddHours(-2).AddMinutes(-10), User("morgan.lee"), User("riley.chen"), User("sam.okafor"))),
            Incident(4124, "Suspicious inbox forwarding rule", "medium", "inProgress", now.AddHours(-5), now.AddHours(-1), "avery.quinn@contoso.example",
                Alert("fa4124-1", "Suspicious inbox forwarding rule", "medium", "microsoftDefenderForOffice365", "microsoftDefenderForOffice365", now.AddHours(-5), User("riley.chen")))
                .With("customTags", "BEC"),
            Incident(4121, "Impossible travel activity", "medium", "active", now.AddHours(-9), now.AddHours(-9), string.Empty,
                Alert("ca4121-1", "Impossible travel activity", "medium", "microsoftDefenderForCloudApps", "microsoftDefenderForCloudApps", now.AddHours(-9), User("jordan.blake"))),
            Incident(4118, "Unwanted software was detected on one endpoint", "low", "active", now.AddHours(-20), now.AddHours(-20), "jordan.blake@contoso.example",
                Alert("da4118-1", "'Presenoker' unwanted software was detected", "low", Endpoint, "antivirus", now.AddHours(-20), Device("ws-con-0019"), User("priya.natarajan"))),
            Incident(4112, "Security tool test alert", "informational", "active", now.AddDays(-2), now.AddHours(-3), string.Empty,
                Alert("da4112-1", "[Test Alert] Suspicious PowerShell command line", "informational", Endpoint, "microsoftDefenderForEndpoint", now.AddDays(-2), Device("lt-con-0087"))),
            Incident(4109, "Ransomware behaviour was blocked on one endpoint", "high", "resolved", now.AddDays(-3), now.AddDays(-2), "avery.quinn@contoso.example",
                Alert("da4109-1", "Ransomware behaviour was detected in the file system", "high", Endpoint, "microsoftDefenderForEndpoint", now.AddDays(-3), Device("lt-con-0087"), User("jordan.blake")))
                .Resolved("truePositive", "malware", "The device was isolated and rebuilt."),
            Incident(4101, "Suspicious activity in a cloud app", "medium", "resolved", now.AddDays(-6), now.AddDays(-5), "avery.quinn@contoso.example",
                Alert("ca4101-1", "Mass download by a single user", "medium", "microsoftDefenderForCloudApps", "microsoftDefenderForCloudApps", now.AddDays(-6), User("sam.okafor")))
                .Resolved("falsePositive", "notMalicious", "A planned export for the audit."),
        ];

        // Alerts of the password spray from services its incident doesn't list.
        alertsAlone =
        [
            Listed(Alert("ia4126-2", "Unfamiliar sign-in properties", "medium", "azureAdIdentityProtection", "azureAdIdentityProtection", now.AddHours(-2).AddMinutes(-4), User("riley.chen")), "4126", "new", "InitialAccess"),
            Listed(Alert("ra4126-3", "Suspected brute-force attack (Kerberos, NTLM)", "medium", "microsoftDefenderForIdentity", "microsoftDefenderForIdentity", now.AddHours(-2).AddMinutes(-8), Device("dc-con-01"), User("sam.okafor")), "4126", "new", "CredentialAccess"),
        ];
    }

    /// <summary>Every incident's id, newest first.</summary>
    public IReadOnlyList<string> Ids
    {
        get
        {
            lock (gate)
            {
                return [.. incidents.Select(incident => FixtureReplies.Text(incident, "id"))];
            }
        }
    }

    /// <summary>Whether a read is refused with 403, as Graph refuses one from a sign-in without the permission.</summary>
    public bool RefusesReads { get; set; }

    /// <summary>Whether a change is refused with 403, as Graph refuses one from a sign-in without the permission.</summary>
    public bool RefusesChanges { get; set; }

    /// <summary>The changes sent, in order: each PATCH's fields, and each comment.</summary>
    public IReadOnlyList<string> Changes
    {
        get
        {
            lock (gate)
            {
                return [.. changes];
            }
        }
    }

    /// <summary>Answers a request, or gives null when it is not one of these.</summary>
    internal DemoAnswer? Answer(HttpMethod method, Uri url, string? body)
    {
        string path = Uri.UnescapeDataString(url.AbsolutePath);
        if (url.Host != Graph)
        {
            return null;
        }

        if (method == HttpMethod.Get && path == "/v1.0/me")
        {
            return new DemoAnswer(200, new JsonObject { ["displayName"] = "Avery Quinn", ["userPrincipalName"] = "avery.quinn@contoso.example" }.ToJsonString());
        }

        if (method == HttpMethod.Get && path == AlertList)
        {
            if (RefusesReads)
            {
                return new DemoAnswer(403, Error("Forbidden", "Missing role permissions on the request."));
            }

            lock (gate)
            {
                return Alerts(FixtureReplies.QueryOf(url).GetValueOrDefault("$filter") ?? string.Empty);
            }
        }

        if (!path.StartsWith(List, StringComparison.Ordinal))
        {
            return null;
        }

        string[] parts = path[List.Length..].Trim('/').Split('/');
        if (method == HttpMethod.Get ? RefusesReads : RefusesChanges)
        {
            return new DemoAnswer(403, Error("Forbidden", "Missing role permissions on the request."));
        }

        lock (gate)
        {
            return (method.Method, parts) switch
            {
                ("GET", [""]) => Listed(FixtureReplies.QueryOf(url).GetValueOrDefault("$filter") ?? string.Empty),
                ("GET", [{ } id]) => One(id),
                ("PATCH", [{ } id]) => Change(id, body),
                ("POST", [{ } id, "comments"]) => Comment(id, body),
                _ => null,
            };
        }
    }

    private DemoAnswer Listed(string filter)
    {
        List<Func<JsonObject, bool>> tests = [];
        foreach (string term in filter.Split(" and ", StringSplitOptions.RemoveEmptyEntries))
        {
            if (Test(term) is not { } test)
            {
                return new DemoAnswer(400, Error("BadRequest", $"Invalid filter clause: {term}"));
            }

            tests.Add(test);
        }

        JsonArray value = [.. incidents.Where(incident => tests.All(test => test(incident))).Select(incident => incident.DeepClone())];
        return new DemoAnswer(200, new JsonObject { ["value"] = value }.ToJsonString());
    }

    // Every service's alerts, filtered as the incidents are: each incident's, then those alone.
    private DemoAnswer Alerts(string filter)
    {
        List<Func<JsonObject, bool>> tests = [];
        foreach (string term in filter.Split(" and ", StringSplitOptions.RemoveEmptyEntries))
        {
            if (Test(term) is not { } test)
            {
                return new DemoAnswer(400, Error("BadRequest", $"Invalid filter clause: {term}"));
            }

            tests.Add(test);
        }

        IEnumerable<JsonObject> every = incidents
            .SelectMany(incident => (incident["alerts"] as JsonArray ?? []).OfType<JsonObject>().Select(alert => Listed(
                (JsonObject)alert.DeepClone(),
                FixtureReplies.Text(incident, "id"),
                FixtureReplies.Text(incident, "status") switch
                {
                    "resolved" => "resolved",
                    "active" => "new",
                    _ => "inProgress",
                },
                Categories.GetValueOrDefault(FixtureReplies.Text(alert, "id"), "SuspiciousActivity"))))
            .Concat(alertsAlone.Select(alert => (JsonObject)alert.DeepClone()));
        JsonArray value = [.. every.Where(alert => tests.All(test => test(alert)))];
        return new DemoAnswer(200, new JsonObject { ["value"] = value }.ToJsonString());
    }

    private DemoAnswer One(string id) =>
        Find(id) is { } incident
            ? new DemoAnswer(200, incident.ToJsonString())
            : new DemoAnswer(404, Error("NotFound", $"Incident {id} was not found."));

    private JsonObject? Find(string id) => incidents.FirstOrDefault(incident => FixtureReplies.Text(incident, "id") == id);

    // Only the fields Graph's update takes, and Graph's answer: the incident as it now is.
    private DemoAnswer Change(string id, string? body)
    {
        if (Find(id) is not { } incident)
        {
            return new DemoAnswer(404, Error("NotFound", $"Incident {id} was not found."));
        }

        if (JsonNode.Parse(body ?? "null") is not JsonObject sent || sent.Count == 0 || sent.Any(field => !Changeable.Contains(field.Key)))
        {
            return new DemoAnswer(400, Error("BadRequest", "The update holds a property that cannot be changed."));
        }

        foreach (KeyValuePair<string, JsonNode?> field in sent)
        {
            incident[field.Key] = field.Value?.DeepClone();
        }

        incident["lastUpdateDateTime"] = Time(clock.GetUtcNow());
        changes.Add($"{id} {sent.ToJsonString()}");
        return new DemoAnswer(200, incident.ToJsonString());
    }

    private DemoAnswer Comment(string id, string? body)
    {
        if (Find(id) is not { } incident)
        {
            return new DemoAnswer(404, Error("NotFound", $"Incident {id} was not found."));
        }

        if (JsonNode.Parse(body ?? "null") is not JsonObject sent || FixtureReplies.Text(sent, "@odata.type") != "microsoft.graph.security.alertComment" || FixtureReplies.Text(sent, "comment").Length == 0)
        {
            return new DemoAnswer(400, Error("BadRequest", "A comment is an alertComment with its text."));
        }

        JsonArray comments = incident["comments"] as JsonArray ?? [];
        comments.Add(new JsonObject { ["comment"] = FixtureReplies.Text(sent, "comment"), ["createdByDisplayName"] = "Avery Quinn", ["createdDateTime"] = Time(clock.GetUtcNow()) });
        incident["comments"] = comments;
        changes.Add($"{id} comment {FixtureReplies.Text(sent, "comment")}");
        return new DemoAnswer(200, new JsonObject { ["value"] = comments.DeepClone() }.ToJsonString());
    }

    // The terms the app writes: a time from which, or one value of several. An owner is a name,
    // matched whatever its case; an incident with none has a null owner, which no name matches.
    private static Func<JsonObject, bool>? Test(string term)
    {
        string[] parts = term.Trim().Trim('(', ')').Split(' ');
        if (parts.Length == 3 && parts[0] is "createdDateTime" or "lastUpdateDateTime" && parts[1] == "ge"
            && DateTimeOffset.TryParse(parts[2], CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out DateTimeOffset since))
        {
            string field = parts[0];
            return incident => DateTimeOffset.Parse(FixtureReplies.Text(incident, field), CultureInfo.InvariantCulture) >= since;
        }

        List<(string Field, string Value)> either = [];
        foreach (string[] words in term.Trim().Trim('(', ')').Split(" or ").Select(choice => choice.Split(' ', 3)))
        {
            if (words.Length != 3 || words[0] is not ("status" or "severity" or "assignedTo") || words[1] != "eq" || DemoDefender.Literal(words[2]) is not { } value)
            {
                return null;
            }

            either.Add((words[0], value));
        }

        return incident => either.Any(pair => string.Equals(
            FixtureReplies.Text(incident, pair.Field),
            pair.Value,
            pair.Field == "assignedTo" ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal));
    }

    private static JsonObject Incident(int id, string title, string severity, string status, DateTimeOffset created, DateTimeOffset updated, string owner, params JsonObject[] alerts) => new()
    {
        ["id"] = id.ToString(CultureInfo.InvariantCulture),
        ["incidentWebUrl"] = $"https://security.microsoft.com/incidents/{id}?tid={DemoTenant.TenantId}",
        ["displayName"] = title,
        ["severity"] = severity,
        ["status"] = status,
        ["createdDateTime"] = Time(created),
        ["lastUpdateDateTime"] = Time(updated),
        ["assignedTo"] = owner.Length > 0 ? owner : null,
        ["classification"] = "unknown",
        ["determination"] = "unknown",
        ["customTags"] = new JsonArray(),
        ["systemTags"] = new JsonArray(),
        ["comments"] = new JsonArray(),
        ["alerts"] = new JsonArray([.. alerts]),
    };

    private static JsonObject Alert(string id, string title, string severity, string source, string detection, DateTimeOffset created, params JsonObject[] evidence) => new()
    {
        ["id"] = id,
        ["alertWebUrl"] = $"https://security.microsoft.com/alerts/{id}?tid={DemoTenant.TenantId}",
        ["title"] = title,
        ["severity"] = severity,
        ["status"] = "new",
        ["serviceSource"] = source,
        ["detectionSource"] = detection,
        ["createdDateTime"] = Time(created),
        ["evidence"] = new JsonArray([.. evidence]),
    };

    // An alert as Graph lists it on its own: with the incident it is in, its status, its category,
    // and when it was last updated, which is when it was raised here.
    private static JsonObject Listed(JsonObject alert, string incident, string status, string category)
    {
        alert["incidentId"] = incident;
        alert["status"] = status;
        alert["category"] = category;
        alert["lastUpdateDateTime"] = alert["createdDateTime"]?.DeepClone();
        return alert;
    }

    private static JsonObject Device(string name) => new()
    {
        ["@odata.type"] = "#microsoft.graph.security.deviceEvidence",
        ["deviceDnsName"] = $"{name}.contoso.example",
    };

    private static JsonObject User(string name) => new()
    {
        ["@odata.type"] = "#microsoft.graph.security.userEvidence",
        ["userAccount"] = new JsonObject { ["accountName"] = name, ["userPrincipalName"] = $"{name}@contoso.example" },
    };

    private static string Time(DateTimeOffset at) => at.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture);

    private static string Error(string code, string message) =>
        new JsonObject { ["error"] = new JsonObject { ["code"] = code, ["message"] = message } }.ToJsonString();
}

/// <summary>Sets what a made-up incident holds beyond the usual.</summary>
internal static class DemoIncidentFields
{
    /// <summary>Gives it the tags people gave it.</summary>
    public static JsonObject With(this JsonObject incident, string field, params string[] values)
    {
        incident[field] = new JsonArray([.. values.Select(value => (JsonNode?)value)]);
        return incident;
    }

    /// <summary>Records what it was found to be, and why it was closed.</summary>
    public static JsonObject Resolved(this JsonObject incident, string classification, string determination, string comment)
    {
        incident["classification"] = classification;
        incident["determination"] = determination;
        incident["resolvingComment"] = comment;
        return incident;
    }
}
