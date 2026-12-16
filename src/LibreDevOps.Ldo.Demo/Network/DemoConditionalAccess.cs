using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace LibreDevOps.Ldo.Demo.Network;

/// <summary>
/// The made-up tenant's Conditional Access policies, counted back from now, and the names behind
/// their ids: people and groups (through getByIds), directory roles, apps and named locations.
/// Two policies were changed in the last week, one of them the policy for admins.
/// </summary>
internal static partial class DemoConditionalAccess
{
    private const string Graph = "graph.microsoft.com";
    private const string BreakGlass = "bbbbbbbb-0000-0000-0000-000000000007";
    private const string AllStaff = "eeeeeeee-1111-0000-0000-000000000005";
    private const string Finance = "eeeeeeee-1111-0000-0000-000000000004";
    private const string Service = "eeeeeeee-1111-0000-0000-000000000006";
    private const string GlobalAdmin = "62e90394-69f5-4237-9190-012177145e10";
    private const string SecurityAdmin = "194ae4cb-b126-40b2-bd5b-6091b380977d";
    private const string ExchangeAdmin = "29232cdf-9323-42fd-ade2-1d097af3e4de";
    private const string CaAdmin = "b1be1c3e-b65d-4f19-8427-f6fa0d97feb9";
    private const string Exchange = "00000002-0000-0ff1-ce00-000000000000";
    private const string Expenses = "a1a1a1a1-0000-0000-0000-000000000001";
    private const string UnitedKingdom = "9e9e9e9e-0000-0000-0000-000000000001";
    private const string HeadOffice = "9e9e9e9e-0000-0000-0000-000000000002";

    private static readonly Dictionary<string, string> RoleNames = new(StringComparer.OrdinalIgnoreCase)
    {
        [GlobalAdmin] = "Global Administrator",
        [SecurityAdmin] = "Security Administrator",
        [ExchangeAdmin] = "Exchange Administrator",
        [CaAdmin] = "Conditional Access Administrator",
    };

    private static readonly Dictionary<string, string> AppNames = new(StringComparer.OrdinalIgnoreCase)
    {
        [Exchange] = "Office 365 Exchange Online",
        [Expenses] = "Contoso Expenses",
    };

    /// <summary>Answers a read of policies or of the names behind them; null for anything else.</summary>
    /// <param name="method">The request's method.</param>
    /// <param name="url">Its address.</param>
    /// <param name="body">Its body, for getByIds.</param>
    /// <param name="now">The time now.</param>
    /// <returns>The answer, or null.</returns>
    public static DemoAnswer? Answer(HttpMethod method, Uri url, string? body, DateTimeOffset now)
    {
        if (!string.Equals(url.Host, Graph, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        Dictionary<string, string> query = FixtureReplies.QueryOf(url);
        return (method.Method, url.AbsolutePath) switch
        {
            ("GET", "/v1.0/identity/conditionalAccess/policies") => Ok(List(Policies(now))),
            ("GET", "/v1.0/identity/conditionalAccess/namedLocations") => Ok(List([Named(UnitedKingdom, "United Kingdom"), Named(HeadOffice, "Head office")])),

            // The PIM fixture answers role names asked for without template ids.
            ("GET", "/v1.0/roleManagement/directory/roleDefinitions") when query.GetValueOrDefault("$select", string.Empty).Contains("templateId", StringComparison.Ordinal) =>
                Ok(List(RoleNames.Select(role => new JsonObject { ["id"] = role.Key, ["templateId"] = role.Key, ["displayName"] = role.Value }))),
            ("GET", "/v1.0/servicePrincipals") => Apps(query.GetValueOrDefault("$filter", string.Empty)),
            ("POST", "/v1.0/directoryObjects/getByIds") => ByIds(body),
            _ => null,
        };
    }

    private static List<JsonObject> Policies(DateTimeOffset now) =>
    [
        Policy("10000000-0000-0000-0000-000000000001", "Block legacy authentication", "enabled", now.AddDays(-400), now.AddDays(-120),
            Users(["All"], [BreakGlass]), Apps(["All"]), ["exchangeActiveSync", "other"], Controls("OR", "block")),
        Policy("10000000-0000-0000-0000-000000000002", "Require phishing-resistant MFA for admins", "enabled", now.AddDays(-300), now.AddDays(-2).AddHours(-3),
            Users([], [BreakGlass], roles: [GlobalAdmin, SecurityAdmin, ExchangeAdmin, CaAdmin]), Apps(["All"]), ["all"], Strength("Phishing-resistant MFA")),
        Policy("10000000-0000-0000-0000-000000000003", "Require a compliant or hybrid joined device", "enabledForReportingButNotEnforced", now.AddDays(-45), now.AddDays(-30),
            Users([], [], groups: [AllStaff], excludeUsers: ["GuestsOrExternalUsers"]), Apps(["Office365"]), ["all"], Controls("OR", "compliantDevice", "domainJoinedDevice"),
            platforms: (["all"], ["linux"])),
        Policy("10000000-0000-0000-0000-000000000004", "Block sign-ins from outside the UK", "enabled", now.AddDays(-200), now.AddDays(-5),
            Users(["All"], [BreakGlass], excludeGroups: [Service]), Apps(["All"]), ["all"], Controls("OR", "block"),
            locations: (["All"], [UnitedKingdom, HeadOffice])),
        Policy("10000000-0000-0000-0000-000000000005", "Risky sign-ins need MFA every time", "enabled", now.AddDays(-150), now.AddDays(-60),
            Users(["All"], [BreakGlass]), Apps(["All"]), ["all"], Controls("OR", "mfa"),
            signInRisk: ["high", "medium"], session: new JsonObject { ["signInFrequency"] = new JsonObject { ["isEnabled"] = true, ["frequencyInterval"] = "everyTime", ["authenticationType"] = "primaryAndSecondaryAuthentication" } }),
        Policy("10000000-0000-0000-0000-000000000006", "Admin portals: sign in every 4 hours", "enabled", now.AddDays(-150), now.AddDays(-90),
            Users([], [BreakGlass], roles: [GlobalAdmin, SecurityAdmin]), Apps(["MicrosoftAdminPortals"]), ["all"], Controls("OR", "mfa"),
            session: new JsonObject
            {
                ["signInFrequency"] = new JsonObject { ["isEnabled"] = true, ["value"] = 4, ["type"] = "hours", ["frequencyInterval"] = "timeBased" },
                ["persistentBrowser"] = new JsonObject { ["isEnabled"] = true, ["mode"] = "never" },
            }),
        Policy("10000000-0000-0000-0000-000000000007", "Guests accept the terms of use", "disabled", now.AddDays(-500), null,
            Users(["GuestsOrExternalUsers"], []), Apps(["All"]), ["all"], TermsOfUse()),
        Policy("10000000-0000-0000-0000-000000000008", "Register security info only from trusted places", "enabled", now.AddDays(-250), now.AddDays(-100),
            Users(["All"], ["GuestsOrExternalUsers"]), Apps([], actions: ["urn:user:registersecurityinfo"]), ["all"], Controls("OR", "block"),
            locations: (["All"], ["AllTrusted"])),
        Policy("10000000-0000-0000-0000-000000000009", "Expenses on phones: approved apps only", "enabledForReportingButNotEnforced", now.AddDays(-20), now.AddDays(-12),
            Users([], [], groups: [Finance]), Apps([Expenses, Exchange]), ["mobileAppsAndDesktopClients"], Controls("OR", "approvedApplication", "compliantApplication"),
            platforms: (["iOS", "android"], []),
            session: new JsonObject { ["cloudAppSecurity"] = new JsonObject { ["isEnabled"] = true, ["cloudAppSecurityType"] = "monitorOnly" } },
            deviceFilter: "device.trustType -eq \"ServerAD\""),
    ];

    private static JsonObject Policy(
        string id,
        string name,
        string state,
        DateTimeOffset created,
        DateTimeOffset? modified,
        JsonObject users,
        JsonObject apps,
        string[] clients,
        JsonObject grant,
        (string[] Include, string[] Exclude)? platforms = null,
        (string[] Include, string[] Exclude)? locations = null,
        string[]? signInRisk = null,
        JsonObject? session = null,
        string? deviceFilter = null)
    {
        JsonObject conditions = new()
        {
            ["users"] = users,
            ["applications"] = apps,
            ["clientAppTypes"] = Strings(clients),
            ["signInRiskLevels"] = Strings(signInRisk ?? []),
            ["userRiskLevels"] = new JsonArray(),
            ["platforms"] = platforms is { } on ? new JsonObject { ["includePlatforms"] = Strings(on.Include), ["excludePlatforms"] = Strings(on.Exclude) } : null,
            ["locations"] = locations is { } at ? new JsonObject { ["includeLocations"] = Strings(at.Include), ["excludeLocations"] = Strings(at.Exclude) } : null,
            ["devices"] = deviceFilter is null ? null : new JsonObject { ["deviceFilter"] = new JsonObject { ["mode"] = "exclude", ["rule"] = deviceFilter } },
        };
        return new JsonObject
        {
            ["id"] = id,
            ["displayName"] = name,
            ["state"] = state,
            ["createdDateTime"] = Written(created),
            ["modifiedDateTime"] = modified is { } changed ? Written(changed) : null,
            ["conditions"] = conditions,
            ["grantControls"] = grant,
            ["sessionControls"] = session,
        };
    }

    private static JsonObject Users(string[] include, string[] exclude, string[]? groups = null, string[]? excludeGroups = null, string[]? roles = null, string[]? excludeUsers = null) => new()
    {
        ["includeUsers"] = Strings(include),
        ["excludeUsers"] = Strings([.. exclude, .. excludeUsers ?? []]),
        ["includeGroups"] = Strings(groups ?? []),
        ["excludeGroups"] = Strings(excludeGroups ?? []),
        ["includeRoles"] = Strings(roles ?? []),
        ["excludeRoles"] = new JsonArray(),
    };

    private static JsonObject Apps(string[] include, string[]? actions = null) => new()
    {
        ["includeApplications"] = Strings(include),
        ["excludeApplications"] = new JsonArray(),
        ["includeUserActions"] = Strings(actions ?? []),
    };

    private static JsonObject Controls(string joined, params string[] controls) => Grant(joined, controls, null, false);

    private static JsonObject Strength(string strength) => Grant("OR", [], strength, false);

    private static JsonObject TermsOfUse() => Grant("OR", [], null, true);

    private static JsonObject Grant(string joined, string[] controls, string? strength, bool terms) => new()
    {
        ["operator"] = joined,
        ["builtInControls"] = Strings(controls),
        ["customAuthenticationFactors"] = new JsonArray(),
        ["termsOfUse"] = terms ? new JsonArray("dddddddd-7777-0000-0000-000000000001") : [],
        ["authenticationStrength"] = strength is null ? null : new JsonObject { ["displayName"] = strength },
    };

    private static JsonObject Named(string id, string name) => new() { ["id"] = id, ["displayName"] = name };

    private static DemoAnswer Apps(string filter)
    {
        if (AppIdsShape().Match(filter) is not { Success: true } match)
        {
            return new DemoAnswer(400, Error("BadRequest", "Invalid filter clause."));
        }

        IEnumerable<JsonObject> found = match.Groups[1].Value.Split(',')
            .Select(value => value.Trim().Trim('\''))
            .Where(AppNames.ContainsKey)
            .Select(appId => new JsonObject { ["appId"] = appId, ["displayName"] = AppNames[appId] });
        return Ok(List(found));
    }

    // getByIds answers what it has, in no set order, and leaves out what it has not.
    private static DemoAnswer ByIds(string? body)
    {
        if (JsonNode.Parse(body ?? "{}")?["ids"] is not JsonArray ids)
        {
            return new DemoAnswer(400, Error("Request_BadRequest", "The ids are missing."));
        }

        Dictionary<string, (string Name, string Type, string Principal)> directory = DemoUsers.Directory()
            .Append((Id: BreakGlass, Name: "Emergency access", Type: "user", Principal: "breakglass01@contoso.example"))
            .ToDictionary(entry => entry.Id, entry => (entry.Name, entry.Type, entry.Principal), StringComparer.OrdinalIgnoreCase);
        List<JsonObject> found = [];
        foreach (string id in ids.Select(id => id?.GetValue<string>() ?? string.Empty))
        {
            if (directory.TryGetValue(id, out (string Name, string Type, string Principal) entry))
            {
                found.Add(new JsonObject
                {
                    ["@odata.type"] = $"#microsoft.graph.{entry.Type}",
                    ["id"] = id,
                    ["displayName"] = entry.Name,
                    ["userPrincipalName"] = entry.Principal.Length > 0 ? entry.Principal : null,
                });
            }
        }

        return Ok(List(found));
    }

    private static JsonArray Strings(IEnumerable<string> values) => new([.. values.Select(value => (JsonNode)JsonValue.Create(value))]);

    private static string Written(DateTimeOffset time) => time.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);

    private static JsonObject List(IEnumerable<JsonObject> items) => new() { ["value"] = new JsonArray([.. items]) };

    private static DemoAnswer Ok(JsonObject body) => new(200, body.ToJsonString());

    private static string Error(string code, string message) =>
        new JsonObject { ["error"] = new JsonObject { ["code"] = code, ["message"] = message } }.ToJsonString();

    [GeneratedRegex("^appId in \\(((?:'[0-9a-f-]{36}',?)+)\\)\\z")]
    private static partial Regex AppIdsShape();
}
