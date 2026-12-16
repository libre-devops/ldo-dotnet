using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace LibreDevOps.Ldo.Demo.Network;

/// <summary>
/// The made-up tenant's people in Entra ID: their accounts, groups, directory roles, the roles PIM
/// makes them eligible for, and their sign-ins over the last week, counted back from now. Avery
/// Quinn is the person signed in; Alex Fraser's password is being tried from abroad; the backup
/// account is disabled; two people share a name; and Kim is a guest.
/// </summary>
internal static partial class DemoUsers
{
    private const string Graph = "graph.microsoft.com";
    private const string Group = "#microsoft.graph.group";
    private const string Role = "#microsoft.graph.directoryRole";

    private static readonly Person[] People =
    [
        new("bbbbbbbb-0000-0000-0000-000000000001", "Avery Quinn", "avery.quinn@contoso.example", "avery.quinn@contoso.example", true, "Member", true, ["soc"], ["security-reader"], ["security-admin", "exchange-admin", "global-reader"]),
        new("bbbbbbbb-0000-0000-0000-000000000002", "Alex Fraser", "a.fraser@contoso.example", "a.fraser@contoso.example", true, "Member", true, ["finance"], [], []),
        new("bbbbbbbb-0000-0000-0000-000000000003", "Backup service", "svc-backup@contoso.example", string.Empty, false, "Member", null, ["service"], [], []),
        new("bbbbbbbb-0000-0000-0000-000000000004", "Sam Taylor", "sam.taylor@contoso.example", "sam.taylor@contoso.example", true, "Member", true, ["finance"], [], []),
        new("bbbbbbbb-0000-0000-0000-000000000005", "Sam Taylor", "sam.taylor2@contoso.example", "sam.taylor2@contoso.example", true, "Member", false, ["soc"], [], []),
        new("bbbbbbbb-0000-0000-0000-000000000006", "Kim Lee", "kim_fabrikam.example#EXT#@contoso.example", "kim@fabrikam.example", true, "Guest", null, [], [], []),
    ];

    // Each group: its id, name, whether its members come from a rule, whether it is for security,
    // and the groups it is nested in.
    private static readonly Dictionary<string, (string Id, string Name, bool Dynamic, bool Security, string[] In)> Groups = new(StringComparer.Ordinal)
    {
        ["soc"] = ("eeeeeeee-1111-0000-0000-000000000001", "SOC analysts", false, true, ["responders", "staff"]),
        ["responders"] = ("eeeeeeee-1111-0000-0000-000000000002", "Tier 1 responders", false, true, ["pim-readers"]),
        ["pim-readers"] = ("eeeeeeee-1111-0000-0000-000000000003", "PIM: Security Reader", false, true, []),
        ["finance"] = ("eeeeeeee-1111-0000-0000-000000000004", "Finance", false, true, ["staff"]),
        ["staff"] = ("eeeeeeee-1111-0000-0000-000000000005", "All staff", true, false, []),
        ["service"] = ("eeeeeeee-1111-0000-0000-000000000006", "Service accounts", false, true, []),
    };

    private static readonly Dictionary<string, (string Name, string Template)> Roles = new(StringComparer.Ordinal)
    {
        ["security-reader"] = ("Security Reader", "5d6b6bb7-de71-4623-b4af-96380a352509"),
        ["security-admin"] = ("Security Administrator", "194ae4cb-b126-40b2-bd5b-6091b380977d"),
        ["exchange-admin"] = ("Exchange Administrator", "29232cdf-9323-42fd-ade2-1d097af3e4de"),
        ["global-reader"] = ("Global Reader", "f2ef992c-3afb-46b9-b7cf-a126ee74c451"),
    };

    // Sign-ins: hours ago, app, address, city, country, error code and why, device, Conditional Access.
    private static readonly Dictionary<string, (double HoursAgo, string App, string Address, string City, string Country, int Code, string Reason, string Device, string Access)[]> SignIns = new(StringComparer.Ordinal)
    {
        ["bbbbbbbb-0000-0000-0000-000000000001"] =
        [
            (0.3, "Microsoft Defender XDR", "203.0.113.24", "Leeds", "GB", 0, string.Empty, "LT-CON-0042", "success"),
            (2, "Azure Portal", "203.0.113.24", "Leeds", "GB", 0, string.Empty, "LT-CON-0042", "success"),
            (5, "Office 365 Exchange Online", "203.0.113.24", "Leeds", "GB", 50074, "Strong Authentication is required.", "LT-CON-0042", "notApplied"),
            (26, "Microsoft Teams", "198.51.100.8", "Manchester", "GB", 0, string.Empty, "LT-CON-0042", "success"),
            (74, "Azure Portal", "192.0.2.61", "Amsterdam", "NL", 53003, "Access has been blocked by Conditional Access policies.", string.Empty, "failure"),
            (150, "Microsoft Defender XDR", "203.0.113.24", "Leeds", "GB", 0, string.Empty, "LT-CON-0042", "success"),
        ],
        ["bbbbbbbb-0000-0000-0000-000000000002"] =
        [
            (0.5, "Office 365 Exchange Online", "192.0.2.200", "Lagos", "NG", 50126, "Invalid username or password or Invalid on-premise username or password.", string.Empty, "notApplied"),
            (0.6, "Office 365 Exchange Online", "192.0.2.200", "Lagos", "NG", 50126, "Invalid username or password or Invalid on-premise username or password.", string.Empty, "notApplied"),
            (0.7, "Office 365 Exchange Online", "192.0.2.201", "Lagos", "NG", 50053, "Account is locked because the user tried to sign in too many times with an incorrect user ID or password.", string.Empty, "notApplied"),
            (9, "Microsoft 365", "203.0.113.40", "York", "GB", 0, string.Empty, "LT-CON-0077", "success"),
            (33, "Microsoft 365", "203.0.113.40", "York", "GB", 0, string.Empty, "LT-CON-0077", "success"),
        ],
        ["bbbbbbbb-0000-0000-0000-000000000003"] =
        [
            (1, "Windows Azure Service Management API", "198.51.100.90", "London", "GB", 50057, "User account is disabled. The account has been disabled by an administrator.", "SRV-BACKUP-01", "notApplied"),
            (25, "Windows Azure Service Management API", "198.51.100.90", "London", "GB", 50057, "User account is disabled. The account has been disabled by an administrator.", "SRV-BACKUP-01", "notApplied"),
        ],
    };

    /// <summary>Every person and group, for a read of directory objects by id.</summary>
    /// <returns>Each one's id, name, kind (user or group) and user principal name.</returns>
    internal static IEnumerable<(string Id, string Name, string Type, string Principal)> Directory() =>
        People.Select(person => (person.Id, person.Name, "user", person.PrincipalName))
            .Concat(Groups.Values.Select(group => (group.Id, group.Name, "group", string.Empty)));

    /// <summary>Answers a read of users, their memberships, eligibility or sign-ins; null for anything else.</summary>
    /// <param name="method">The request's method.</param>
    /// <param name="url">Its address.</param>
    /// <param name="now">The time now.</param>
    /// <returns>The answer, or null.</returns>
    public static DemoAnswer? Answer(HttpMethod method, Uri url, DateTimeOffset now)
    {
        if (method != HttpMethod.Get || !string.Equals(url.Host, Graph, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        string filter = FixtureReplies.QueryOf(url).GetValueOrDefault("$filter") ?? string.Empty;
        string[] path = [.. url.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries).Select(Uri.UnescapeDataString)];
        return path switch
        {
            ["v1.0", "users"] => Named(filter),
            ["v1.0", "users", string who] => Find(who) is { } person ? Ok(person.Json()) : Missing(who),
            ["v1.0", "users", string id, "memberOf"] => Find(id) is { } person ? Ok(List(Memberships(person, transitive: false))) : Missing(id),
            ["v1.0", "users", string id, "transitiveMemberOf"] => Find(id) is { } person ? Ok(List(Memberships(person, transitive: true))) : Missing(id),
            ["v1.0", "roleManagement", "directory", "roleEligibilitySchedules"] => Eligible(filter, now),
            ["v1.0", "auditLogs", "signIns"] => SignedIn(filter, FixtureReplies.QueryOf(url).GetValueOrDefault("$top"), now),
            _ => null,
        };
    }

    private static Person? Find(string who) =>
        People.FirstOrDefault(person => string.Equals(person.Id, who, StringComparison.OrdinalIgnoreCase) || string.Equals(person.PrincipalName, who, StringComparison.OrdinalIgnoreCase));

    private static DemoAnswer Named(string filter)
    {
        const string Start = "displayName eq ";
        return filter.StartsWith(Start, StringComparison.Ordinal) && DemoDefender.Literal(filter[Start.Length..]) is { } name
            ? Ok(List(People.Where(person => string.Equals(person.Name, name, StringComparison.OrdinalIgnoreCase)).Select(person => person.Json())))
            : new DemoAnswer(400, Error("BadRequest", "Invalid filter clause."));
    }

    // A person's groups (and those they are in through them, when transitive) and roles, with an
    // administrative unit as Graph's list can hold one too.
    private static List<JsonObject> Memberships(Person person, bool transitive)
    {
        List<string> held = [.. person.Groups];
        for (int at = 0; transitive && at < held.Count; at++)
        {
            held.AddRange(Groups[held[at]].In.Where(outer => !held.Contains(outer)));
        }

        List<JsonObject> found = [.. held.Select(key => Groups[key]).Select(group => new JsonObject
        {
            ["@odata.type"] = Group,
            ["id"] = group.Id,
            ["displayName"] = group.Name,
            ["groupTypes"] = group.Dynamic ? new JsonArray("DynamicMembership") : [],
            ["securityEnabled"] = group.Security,
        })];
        found.AddRange(person.Roles.Select(key => new JsonObject
        {
            ["@odata.type"] = Role,
            ["id"] = $"ffffffff-0000-0000-0000-{Roles[key].Template[^12..]}",
            ["displayName"] = Roles[key].Name,
            ["roleTemplateId"] = Roles[key].Template,
        }));
        if (transitive && person.Groups.Length > 0)
        {
            found.Add(new JsonObject { ["@odata.type"] = "#microsoft.graph.administrativeUnit", ["id"] = "7b1d0c3e-1111-4a5b-8c6d-000000000098", ["displayName"] = "UK staff" });
        }

        return found;
    }

    private static DemoAnswer Eligible(string filter, DateTimeOffset now)
    {
        if (PrincipalShape().Match(filter) is not { Success: true } match)
        {
            return new DemoAnswer(400, Error("BadRequest", "Invalid filter clause."));
        }

        Person? person = Find(match.Groups[1].Value);
        IEnumerable<JsonObject> schedules = (person?.Eligible ?? []).Select((key, at) => new JsonObject
        {
            ["principalId"] = person!.Id,
            ["roleDefinitionId"] = Roles[key].Template,
            ["directoryScopeId"] = "/",
            ["memberType"] = "Direct",
            ["roleDefinition"] = new JsonObject { ["displayName"] = Roles[key].Name, ["templateId"] = Roles[key].Template },
            ["scheduleInfo"] = new JsonObject
            {
                ["expiration"] = at == 0
                    ? new JsonObject { ["type"] = "afterDateTime", ["endDateTime"] = Written(now.AddDays(105)) }
                    : new JsonObject { ["type"] = "noExpiration" },
            },
        });
        return Ok(List(schedules));
    }

    private static DemoAnswer SignedIn(string filter, string? top, DateTimeOffset now)
    {
        if (SignInShape().Match(filter) is not { Success: true } match
            || !DateTimeOffset.TryParse(match.Groups[2].Value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out DateTimeOffset since))
        {
            return new DemoAnswer(400, Error("BadRequest", "Invalid filter clause."));
        }

        string id = match.Groups[1].Value;
        bool failures = match.Groups[3].Success;
        int most = int.TryParse(top, NumberStyles.None, CultureInfo.InvariantCulture, out int asked) ? asked : 1000;
        Person? person = Find(id);
        IEnumerable<JsonObject> events = SignIns.GetValueOrDefault(id, [])
            .Select((signIn, at) => (signIn, at, when: now.AddHours(-signIn.HoursAgo)))
            .Where(item => item.when >= since && (!failures || item.signIn.Code != 0))
            .Take(most)
            .Select(item => new JsonObject
            {
                ["id"] = $"{id[^4..]}-{item.at.ToString(CultureInfo.InvariantCulture)}",
                ["createdDateTime"] = Written(item.when),
                ["userPrincipalName"] = person?.PrincipalName,
                ["appDisplayName"] = item.signIn.App,
                ["ipAddress"] = item.signIn.Address,
                ["clientAppUsed"] = "Browser",
                ["conditionalAccessStatus"] = item.signIn.Access,
                ["status"] = new JsonObject { ["errorCode"] = item.signIn.Code, ["failureReason"] = item.signIn.Reason },
                ["deviceDetail"] = new JsonObject { ["displayName"] = item.signIn.Device, ["operatingSystem"] = item.signIn.Device.Length > 0 ? "Windows" : string.Empty },
                ["location"] = new JsonObject { ["city"] = item.signIn.City, ["countryOrRegion"] = item.signIn.Country },
            });
        return Ok(List(events));
    }

    private static string Written(DateTimeOffset time) => time.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);

    private static JsonObject List(IEnumerable<JsonObject> items) => new() { ["value"] = new JsonArray([.. items]) };

    private static DemoAnswer Ok(JsonObject body) => new(200, body.ToJsonString());

    private static DemoAnswer Missing(string who) => new(404, Error("Request_ResourceNotFound", $"Resource '{who}' does not exist or one of its queried reference-property objects are not present."));

    private static string Error(string code, string message) =>
        new JsonObject { ["error"] = new JsonObject { ["code"] = code, ["message"] = message } }.ToJsonString();

    [GeneratedRegex("^principalId eq '([0-9a-f-]{36})'\\z")]
    private static partial Regex PrincipalShape();

    [GeneratedRegex("^userId eq '([0-9a-f-]{36})' and createdDateTime ge ([0-9T:Z-]+)( and status/errorCode ne 0)?\\z")]
    private static partial Regex SignInShape();

    private sealed record Person(string Id, string Name, string PrincipalName, string Mail, bool Enabled, string Type, bool? Synced, string[] Groups, string[] Roles, string[] Eligible)
    {
        public JsonObject Json() => new()
        {
            ["id"] = Id,
            ["displayName"] = Name,
            ["userPrincipalName"] = PrincipalName,
            ["mail"] = Mail.Length > 0 ? Mail : null,
            ["accountEnabled"] = Enabled,
            ["userType"] = Type,
            ["onPremisesSyncEnabled"] = Synced,
        };
    }
}
