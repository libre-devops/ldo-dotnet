using System.Text.Json.Nodes;
using LibreDevOps.Ldo.MicrosoftCloud.Pim;

namespace LibreDevOps.Ldo.Demo.Network;

/// <summary>What the made-up tenant answers.</summary>
/// <param name="Status">The HTTP status.</param>
/// <param name="Json">The body.</param>
internal sealed record DemoAnswer(int Status, string Json);

/// <summary>
/// The made-up tenant's PIM. It answers what the specification recorded, keeps the role and
/// request lists live, and changes them as roles are activated and deactivated, refusing what
/// PIM refuses: a role active already, one waiting or still being provisioned, or one activated
/// less than five minutes ago. An activation can take a while to provision, as Microsoft's does:
/// until then it is answered and listed as PendingProvisioning, and the role is not active.
/// </summary>
internal sealed class DemoPimTenant
{
    private const string Graph = "graph.microsoft.com";
    private const string ResourceManager = "management.azure.com";
    private const string Policies = "/v1.0/policies/roleManagementPolicyAssignments";
    private const string AzureRequests = "/providers/Microsoft.Authorization/roleAssignmentScheduleRequests/";
    private static readonly TimeSpan TooSoon = TimeSpan.FromMinutes(5);

    private static readonly Dictionary<string, string> ListOf = new(StringComparer.Ordinal)
    {
        ["G2"] = "G2",
        ["G3"] = "G3",
        ["G4"] = "G4",
        ["G5"] = "G5",
        ["G6"] = "G6",
        ["G7"] = "G7",
        ["A1"] = "A1",
        ["A1b"] = "A1",
        ["A2"] = "A2",
        ["A3"] = "A3",
    };

    private readonly IReadOnlyList<FixtureReply> replies;
    private readonly Dictionary<string, JsonArray> live = new(StringComparer.Ordinal);
    private readonly TimeProvider clock;
    private readonly Lock gate = new();
    private readonly Area entra;
    private readonly Area groups;
    private readonly Area azure;
    private readonly TimeSpan provisioning;
    private readonly List<Provisioning> provisions = [];
    private int made;

    /// <summary>Makes the tenant, answering from what the specification recorded.</summary>
    /// <param name="replies">What the specification recorded.</param>
    /// <param name="clock">Tells the time.</param>
    /// <param name="provisioning">How long an activation takes to provision; zero for at once.</param>
    public DemoPimTenant(IReadOnlyList<FixtureReply> replies, TimeProvider clock, TimeSpan provisioning = default)
    {
        this.replies = replies;
        this.clock = clock;
        this.provisioning = provisioning;
        foreach (FixtureReply reply in replies.Where(reply => ListOf.ContainsKey(reply.Key)))
        {
            JsonArray list = live.TryGetValue(ListOf[reply.Key], out JsonArray? found) ? found : live[ListOf[reply.Key]] = [];
            foreach (JsonNode? item in reply.Body?["value"]?.AsArray() ?? [])
            {
                list.Add(item?.DeepClone());
            }
        }

        entra = new Area("G2", "G3", "G4", false, "roleDefinitionId", "directoryScopeId", wanted => Approval(GraphRules($"roleDefinitionId eq '{wanted.Role}'", "'DirectoryRole'")));
        groups = new Area("G5", "G6", "G7", false, "accessId", "groupId", wanted => Approval(GraphRules($"scopeId eq '{wanted.Place}'", $"roleDefinitionId eq '{wanted.Role}'")));
        azure = new Area("A1", "A2", "A3", true, "roleDefinitionId", "scope", wanted => Approval(AzureRules(wanted)));
    }

    /// <summary>Answers a request, or gives null when the made-up tenant has no answer for it.</summary>
    public DemoAnswer? Answer(HttpMethod method, Uri url, string? body)
    {
        string path = Uri.UnescapeDataString(url.AbsolutePath);
        lock (gate)
        {
            Provision();
            if (method == HttpMethod.Get)
            {
                return Read(url, path);
            }

            if (body is null || JsonNode.Parse(body) is not JsonObject sent)
            {
                return null;
            }

            return (method.Method, url.Host) switch
            {
                ("POST", Graph) when path == "/v1.0/roleManagement/directory/roleAssignmentScheduleRequests" => GraphChange(entra, sent),
                ("POST", Graph) when path == "/v1.0/identityGovernance/privilegedAccess/group/assignmentScheduleRequests" => GraphChange(groups, sent),
                ("PUT", ResourceManager) when path.Contains(AzureRequests, StringComparison.OrdinalIgnoreCase) => AzureChange(path, sent),
                _ => null,
            };
        }
    }

    private DemoAnswer? Read(Uri url, string path)
    {
        Dictionary<string, string> query = FixtureReplies.QueryOf(url);
        List<FixtureReply> same = [.. replies.Where(reply => reply.Method == "GET" && string.Equals(reply.Host, url.Host, StringComparison.OrdinalIgnoreCase) && string.Equals(reply.Path, path, StringComparison.OrdinalIgnoreCase))];
        FixtureReply? reply = same.Count == 1 ? same[0] : same.Find(candidate => SameQuery(candidate.Query, query));
        if (reply is null)
        {
            return null;
        }

        // A live list is one page: nothing more to follow.
        return ListOf.TryGetValue(reply.Key, out string? list)
            ? new DemoAnswer(200, new JsonObject { ["value"] = live[list].DeepClone() }.ToJsonString())
            : new DemoAnswer(reply.Status, reply.Body?.ToJsonString() ?? "{}");
    }

    private DemoAnswer GraphChange(Area area, JsonObject sent)
    {
        Wanted wanted = new(FixtureReplies.Text(sent, area.RoleField), FixtureReplies.Text(sent, area.PlaceField));
        bool activate = string.Equals(FixtureReplies.Text(sent, "action"), "selfActivate", StringComparison.OrdinalIgnoreCase);
        return Change(area, sent, wanted, activate, (status, now) =>
        {
            JsonObject entry = sent.DeepClone().AsObject();
            entry["id"] = NewId();
            entry["status"] = status;
            entry["createdDateTime"] = FixtureReplies.Stamp(now);
            return entry;
        });
    }

    private DemoAnswer AzureChange(string path, JsonObject sent)
    {
        int at = path.IndexOf(AzureRequests, StringComparison.OrdinalIgnoreCase);
        string scope = path[..at];
        JsonObject properties = sent["properties"] as JsonObject ?? [];
        Wanted wanted = new(FixtureReplies.Text(properties, azure.RoleField), scope);
        bool activate = string.Equals(FixtureReplies.Text(properties, "requestType"), "SelfActivate", StringComparison.OrdinalIgnoreCase);
        return Change(azure, properties, wanted, activate, (status, now) =>
        {
            JsonObject recorded = properties.DeepClone().AsObject();
            recorded["scope"] = scope;
            recorded["status"] = status;
            recorded["createdOn"] = FixtureReplies.Stamp(now);
            recorded["requestorId"] = FixtureReplies.Text(properties, "principalId");
            recorded["expandedProperties"] = (Find(azure.Eligible, azure, wanted) ?? Find(azure.Active, azure, wanted))?["properties"]?["expandedProperties"]?.DeepClone();
            return new JsonObject { ["id"] = path, ["name"] = path[(at + AzureRequests.Length)..], ["type"] = "Microsoft.Authorization/RoleAssignmentScheduleRequests", ["properties"] = recorded };
        });
    }

    private DemoAnswer Change(Area area, JsonObject sent, Wanted wanted, bool activate, Func<string, DateTimeOffset, JsonObject> record)
    {
        DateTimeOffset now = clock.GetUtcNow();
        JsonObject? eligible = Find(area.Eligible, area, wanted);
        JsonObject? active = Find(area.Active, area, wanted);
        string status;
        if (activate)
        {
            DemoAnswer? refused = eligible is null ? Refused("RoleEligibilityScheduleNotFound", "There is no eligibility for this role to activate.")
                : active is not null ? Refused("RoleAssignmentExists", "The role assignment already exists.")
                : Waits(area, wanted) ? Refused("PendingRoleAssignmentRequest", "There is already a request waiting for this role.")
                : null;
            if (refused is not null)
            {
                return refused;
            }

            status = area.NeedsApproval(wanted) ? "PendingApproval" : provisioning > TimeSpan.Zero ? "PendingProvisioning" : "Provisioned";
            if (status == "Provisioned")
            {
                live[area.Active].Add(Activated(area, eligible!, now, DurationOf(sent)));
            }
            else if (status == "PendingProvisioning")
            {
                JsonObject pending = record(status, now);
                live[area.Requests].Add(pending);
                provisions.Add(new Provisioning(now + provisioning, area, pending, Activated(area, eligible!, now, DurationOf(sent))));
                return new DemoAnswer(201, pending.ToJsonString());
            }
        }
        else
        {
            DemoAnswer? refused = active is null || FixtureReplies.Text(Fields(area, active), "assignmentType") != "Activated"
                ? Refused("RoleAssignmentDoesNotExist", "There is no activation of this role to deactivate.")
                : now - Starts(area, active) < TooSoon ? Refused("ActiveDurationTooShort", "The role cannot be deactivated in its first five minutes.")
                : null;
            if (refused is not null)
            {
                return refused;
            }

            live[area.Active].Remove(active);
            status = "Revoked";
        }

        JsonObject entry = record(status, now);
        live[area.Requests].Add(entry.DeepClone());
        return new DemoAnswer(201, entry.ToJsonString());
    }

    private JsonObject Activated(Area area, JsonObject eligible, DateTimeOffset now, TimeSpan span)
    {
        JsonObject item = eligible.DeepClone().AsObject();
        JsonObject fields = Fields(area, item);
        item["id"] = NewId();
        fields["assignmentType"] = "Activated";
        fields["memberType"] = "Direct";
        fields["startDateTime"] = FixtureReplies.Stamp(now);
        fields["endDateTime"] = FixtureReplies.Stamp(now + span);
        if (area.Nested)
        {
            fields["linkedRoleEligibilityScheduleId"] = fields["roleEligibilityScheduleId"]?.DeepClone();
            fields.Remove("roleEligibilityScheduleId");
            fields["status"] = "Provisioned";
        }

        return item;
    }

    private bool Waits(Area area, Wanted wanted) =>
        live[area.Requests].OfType<JsonObject>().Any(request =>
        {
            JsonObject fields = Fields(area, request);
            string action = FixtureReplies.Text(fields, area.Nested ? "requestType" : "action");
            string status = FixtureReplies.Text(fields, "status");
            return Matches(area, fields, wanted)
                && string.Equals(action, "SelfActivate", StringComparison.OrdinalIgnoreCase)
                && (status is "PendingApproval" or "PendingAdminDecision" or "PendingProvisioning");
        });

    // The activations whose time has come are provisioned: the role is active, and its request says so.
    private void Provision()
    {
        DateTimeOffset now = clock.GetUtcNow();
        foreach (Provisioning due in provisions.Where(each => each.Due <= now).ToList())
        {
            provisions.Remove(due);
            Fields(due.Area, due.Request)["status"] = "Provisioned";
            live[due.Area.Active].Add(due.Instance);
        }
    }

    private JsonObject? Find(string list, Area area, Wanted wanted) =>
        live[list].OfType<JsonObject>().FirstOrDefault(item => Matches(area, Fields(area, item), wanted));

    private JsonArray? GraphRules(string first, string second)
    {
        FixtureReply? policy = replies.FirstOrDefault(reply => reply.Path == Policies
            && reply.Query.TryGetValue("$filter", out string? filter)
            && filter.Contains(first, StringComparison.OrdinalIgnoreCase)
            && filter.Contains(second, StringComparison.OrdinalIgnoreCase));
        return policy?.Body?["value"]?[0]?["policy"]?["rules"] as JsonArray;
    }

    private JsonArray? AzureRules(Wanted wanted)
    {
        string definition = wanted.Role[(wanted.Role.LastIndexOf('/') + 1)..];
        string path = wanted.Place + "/providers/Microsoft.Authorization/roleManagementPolicyAssignments";
        IEnumerable<JsonObject> assignments = replies
            .Where(reply => string.Equals(reply.Path, path, StringComparison.OrdinalIgnoreCase))
            .SelectMany(reply => reply.Body?["value"]?.AsArray() ?? [])
            .OfType<JsonObject>();
        JsonObject? assignment = assignments.FirstOrDefault(item => FixtureReplies.Text(item["properties"] as JsonObject, "roleDefinitionId").EndsWith(definition, StringComparison.OrdinalIgnoreCase));
        return assignment?["properties"]?["effectiveRules"] as JsonArray;
    }

    private static bool SameQuery(IReadOnlyDictionary<string, string> recorded, Dictionary<string, string> sent) =>
        recorded.Count == sent.Count && recorded.All(pair => sent.TryGetValue(pair.Key, out string? value) && value == pair.Value);

    private static bool Approval(JsonArray? rules) =>
        (rules ?? []).OfType<JsonObject>().Any(rule => FixtureReplies.Text(rule, "id") == "Approval_EndUser_Assignment"
            && rule["setting"]?["isApprovalRequired"] is JsonValue value && value.TryGetValue(out bool required) && required);

    private static TimeSpan DurationOf(JsonObject sent) =>
        Durations.TryParseIso(FixtureReplies.Text(sent["scheduleInfo"]?["expiration"] as JsonObject, "duration"), out TimeSpan span) && span > TimeSpan.Zero ? span : TimeSpan.FromHours(1);

    private static DateTimeOffset Starts(Area area, JsonObject active) =>
        DateTimeOffset.TryParse(FixtureReplies.Text(Fields(area, active), "startDateTime"), System.Globalization.CultureInfo.InvariantCulture, out DateTimeOffset when) ? when : DateTimeOffset.MinValue;

    private static bool Matches(Area area, JsonObject fields, Wanted wanted) =>
        string.Equals(FixtureReplies.Text(fields, area.RoleField), wanted.Role, StringComparison.OrdinalIgnoreCase)
        && string.Equals(FixtureReplies.Text(fields, area.PlaceField), wanted.Place, StringComparison.OrdinalIgnoreCase);

    private static JsonObject Fields(Area area, JsonObject item) => area.Nested ? item["properties"] as JsonObject ?? [] : item;

    private static DemoAnswer Refused(string code, string message) =>
        new(400, new JsonObject { ["error"] = new JsonObject { ["code"] = code, ["message"] = message } }.ToJsonString());

    private string NewId() => $"dededede-0000-4000-8000-{++made:D12}";

    /// <summary>The role a request is about: its definition, or a group's access, and where it is held.</summary>
    private sealed record Wanted(string Role, string Place);

    /// <summary>An activation being provisioned: when it is done, its request, and the role's record once it is active.</summary>
    private sealed record Provisioning(DateTimeOffset Due, Area Area, JsonObject Request, JsonObject Instance);

    /// <summary>An area's three lists, how its items are laid out, and whether its role wants approval.</summary>
    private sealed record Area(string Eligible, string Active, string Requests, bool Nested, string RoleField, string PlaceField, Func<Wanted, bool> NeedsApproval);
}
