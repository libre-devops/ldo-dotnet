using System.Text.Json.Nodes;

namespace LibreDevOps.Ldo.Demo.Network;

/// <summary>
/// The made-up tenant's requests waiting on Avery to approve them: one in each area, made by
/// three made-up colleagues a little before the demo starts, and the colleagues' names.
/// </summary>
public sealed class DemoApprovals
{
    /// <summary>The colleague asking for an Entra role.</summary>
    public const string EntraAsker = "bbbbbbbb-0000-0000-0000-000000000010";

    /// <summary>The colleague asking to join a group.</summary>
    public const string GroupAsker = "bbbbbbbb-0000-0000-0000-000000000011";

    /// <summary>The colleague asking for an Azure role.</summary>
    public const string AzureAsker = "bbbbbbbb-0000-0000-0000-000000000012";

    private const string Graph = "graph.microsoft.com";
    private const string ResourceManager = "management.azure.com";
    private const string EntraList = "/v1.0/roleManagement/directory/roleAssignmentScheduleRequests/filterByCurrentUser(on='approver')";
    private const string GroupList = "/v1.0/identityGovernance/privilegedAccess/group/assignmentScheduleRequests/filterByCurrentUser(on='approver')";
    private const string AzureList = "/providers/Microsoft.Authorization/roleAssignmentScheduleRequests";

    private static readonly Dictionary<string, (string Name, string Email)> People = new(StringComparer.Ordinal)
    {
        [EntraAsker] = ("Sam Okafor", "sam.okafor@contoso.example"),
        [GroupAsker] = ("Priya Natarajan", "priya.natarajan@contoso.example"),
        [AzureAsker] = ("Jordan Blake", "jordan.blake@contoso.example"),
    };

    private readonly Lock gate = new();
    private readonly JsonArray entra;
    private readonly JsonArray groups;
    private readonly JsonArray azure;

    internal DemoApprovals(TimeProvider clock)
    {
        DateTimeOffset now = clock.GetUtcNow();
        entra = [EntraRequest(now.AddMinutes(-35))];
        groups = [GroupRequest(now.AddMinutes(-12))];
        azure = [AzureRequest(now.AddMinutes(-80))];
    }

    /// <summary>How many requests still wait.</summary>
    public int Waiting
    {
        get
        {
            lock (gate)
            {
                return entra.Count + groups.Count + azure.Count;
            }
        }
    }

    /// <summary>Answers a request, or gives null when it is not one of these.</summary>
    internal DemoAnswer? Answer(HttpMethod method, Uri url)
    {
        if (method != HttpMethod.Get)
        {
            return null;
        }

        string path = Uri.UnescapeDataString(url.AbsolutePath);
        lock (gate)
        {
            return (url.Host, path) switch
            {
                (Graph, EntraList) => List(entra),
                (Graph, GroupList) => List(groups),
                (ResourceManager, AzureList) when FixtureReplies.QueryOf(url).GetValueOrDefault("$filter") == "asApprover()" => List(azure),
                (Graph, _) when path.StartsWith("/v1.0/users/", StringComparison.Ordinal) => Person(path["/v1.0/users/".Length..]),
                _ => null,
            };
        }
    }

    private static DemoAnswer List(JsonArray items) => new(200, new JsonObject { ["value"] = items.DeepClone() }.ToJsonString());

    private static DemoAnswer? Person(string id) => People.TryGetValue(id, out (string Name, string Email) person)
        ? new DemoAnswer(200, new JsonObject { ["displayName"] = person.Name, ["userPrincipalName"] = person.Email }.ToJsonString())
        : null;

    private static JsonObject EntraRequest(DateTimeOffset made) => new()
    {
        ["id"] = "93939393-0000-0000-0000-000000000001",
        ["status"] = "PendingApproval",
        ["createdDateTime"] = FixtureReplies.Stamp(made),
        ["approvalId"] = "93939393-0000-0000-0000-000000000001",
        ["action"] = "selfActivate",
        ["principalId"] = EntraAsker,
        ["roleDefinitionId"] = "dddddddd-0000-0000-0000-000000000002",
        ["directoryScopeId"] = "/",
        ["justification"] = "Rotate the device onboarding package after the agent update",
        ["scheduleInfo"] = Schedule(made, "PT4H"),
        ["ticketInfo"] = new JsonObject { ["ticketNumber"] = "INC-20431", ["ticketSystem"] = "ServiceNow" },
    };

    private static JsonObject GroupRequest(DateTimeOffset made) => new()
    {
        ["id"] = "94949494-0000-0000-0000-000000000001",
        ["status"] = "PendingApproval",
        ["createdDateTime"] = FixtureReplies.Stamp(made),
        ["approvalId"] = "94949494-0000-0000-0000-000000000001",
        ["action"] = "selfActivate",
        ["accessId"] = "member",
        ["principalId"] = GroupAsker,
        ["groupId"] = "eeeeeeee-0000-0000-0000-000000000003",
        ["justification"] = "Cover the night triage shift",
        ["scheduleInfo"] = Schedule(made, "PT8H"),
        ["ticketInfo"] = new JsonObject { ["ticketNumber"] = null, ["ticketSystem"] = null },
    };

    private static JsonObject AzureRequest(DateTimeOffset made)
    {
        const string Subscription = "/subscriptions/cccccccc-0000-0000-0000-000000000002";
        const string Role = Subscription + "/providers/Microsoft.Authorization/roleDefinitions/ffffffff-0000-0000-0000-000000000002";
        const string Name = "95959595-0000-0000-0000-000000000001";
        return new JsonObject
        {
            ["properties"] = new JsonObject
            {
                ["scope"] = Subscription,
                ["roleDefinitionId"] = Role,
                ["principalId"] = AzureAsker,
                ["principalType"] = "User",
                ["requestType"] = "SelfActivate",
                ["status"] = "PendingApproval",
                ["approvalId"] = "/providers/Microsoft.Authorization/roleAssignmentApprovals/96969696-0000-0000-0000-000000000001",
                ["scheduleInfo"] = new JsonObject
                {
                    ["startDateTime"] = FixtureReplies.Stamp(made),
                    ["expiration"] = new JsonObject { ["type"] = "AfterDuration", ["endDateTime"] = null, ["duration"] = "PT2H" },
                },
                ["ticketInfo"] = new JsonObject { ["ticketNumber"] = "CHG-1187", ["ticketSystem"] = "ServiceNow" },
                ["justification"] = "Hotfix the application gateway rule in dev",
                ["requestorId"] = AzureAsker,
                ["createdOn"] = FixtureReplies.Stamp(made),
                ["expandedProperties"] = new JsonObject
                {
                    ["scope"] = new JsonObject { ["id"] = Subscription, ["displayName"] = "sub-contoso-platform-dev", ["type"] = "subscription" },
                    ["roleDefinition"] = new JsonObject { ["id"] = Role, ["displayName"] = "Contributor", ["type"] = "BuiltInRole" },
                    ["principal"] = new JsonObject { ["id"] = AzureAsker, ["displayName"] = People[AzureAsker].Name, ["email"] = People[AzureAsker].Email, ["type"] = "User" },
                },
            },
            ["name"] = Name,
            ["id"] = $"{Subscription}/providers/Microsoft.Authorization/roleAssignmentScheduleRequests/{Name}",
            ["type"] = "Microsoft.Authorization/roleAssignmentScheduleRequests",
        };
    }

    private static JsonObject Schedule(DateTimeOffset made, string duration) => new()
    {
        ["startDateTime"] = FixtureReplies.Stamp(made),
        ["recurrence"] = null,
        ["expiration"] = new JsonObject { ["type"] = "afterDuration", ["endDateTime"] = null, ["duration"] = duration },
    };
}
