using System.Text.Json.Nodes;

namespace LibreDevOps.Ldo.Demo.Network;

/// <summary>
/// The made-up tenant's requests waiting on Avery to approve them: one in each area, made by
/// three made-up colleagues a little before the demo starts, and the colleagues' names. Each has
/// an approval with one step assigned to Avery; a decision recorded on it takes the request off
/// the list, and a second one is refused as Graph refuses it, with 409.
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
    private const string EntraApprovals = "/beta/roleManagement/directory/roleAssignmentApprovals/";
    private const string GroupApprovals = "/beta/identityGovernance/privilegedAccess/group/assignmentApprovals/";
    private const string AzureApprovals = "/providers/Microsoft.Authorization/roleAssignmentApprovals/";
    private const string EntraRequestId = "93939393-0000-0000-0000-000000000001";
    private const string GroupRequestId = "94949494-0000-0000-0000-000000000001";
    private const string AzureApprovalId = "96969696-0000-0000-0000-000000000001";

    private static readonly Dictionary<string, (string Name, string Email)> People = new(StringComparer.Ordinal)
    {
        [EntraAsker] = ("Sam Okafor", "sam.okafor@contoso.example"),
        [GroupAsker] = ("Priya Natarajan", "priya.natarajan@contoso.example"),
        [AzureAsker] = ("Jordan Blake", "jordan.blake@contoso.example"),
    };

    private readonly Lock gate = new();
    private readonly Pending entra;
    private readonly Pending groups;
    private readonly Pending azure;
    private readonly List<string> decisions = [];

    internal DemoApprovals(TimeProvider clock)
    {
        DateTimeOffset now = clock.GetUtcNow();
        entra = new Pending(EntraRequest(now.AddMinutes(-35)), EntraApprovals + EntraRequestId, "steps", "97979797-0000-0000-0000-000000000001");
        groups = new Pending(GroupRequest(now.AddMinutes(-12)), GroupApprovals + GroupRequestId, "steps", "97979797-0000-0000-0000-000000000002");
        azure = new Pending(AzureRequest(now.AddMinutes(-80)), AzureApprovals + AzureApprovalId, "stages", "97979797-0000-0000-0000-000000000003");
    }

    /// <summary>How many requests still wait.</summary>
    public int Waiting
    {
        get
        {
            lock (gate)
            {
                return new[] { entra, groups, azure }.Count(pending => pending.Decided is null);
            }
        }
    }

    /// <summary>The decisions recorded, each as its result and reason, in the order they came.</summary>
    public IReadOnlyList<string> Decisions
    {
        get
        {
            lock (gate)
            {
                return [.. decisions];
            }
        }
    }

    /// <summary>
    /// Has the person who asked withdraw their request, as if between the list being read and the
    /// decision being planned: it leaves the list, and its approval can no longer be read.
    /// </summary>
    /// <param name="asker">The asker's id: <see cref="EntraAsker" />, <see cref="GroupAsker" /> or <see cref="AzureAsker" />.</param>
    /// <exception cref="ArgumentException">No request is theirs.</exception>
    public void Withdraw(string asker)
    {
        Pending pending = asker switch
        {
            EntraAsker => entra,
            GroupAsker => groups,
            AzureAsker => azure,
            _ => throw new ArgumentException($"No request is {asker}'s.", nameof(asker)),
        };
        lock (gate)
        {
            pending.Withdrawn = true;
        }
    }

    /// <summary>Answers a request, or gives null when it is not one of these.</summary>
    internal DemoAnswer? Answer(HttpMethod method, Uri url, string? body)
    {
        string path = Uri.UnescapeDataString(url.AbsolutePath);
        lock (gate)
        {
            if (method == HttpMethod.Patch)
            {
                return Decide(url.Host, path, body);
            }

            return method == HttpMethod.Get ? Read(url, path) : null;
        }
    }

    private DemoAnswer? Read(Uri url, string path) => (url.Host, path) switch
    {
        _ when Withdrawn(path) => Gone(),
        (Graph, EntraList) => entra.List(),
        (Graph, GroupList) => groups.List(),
        (ResourceManager, AzureList) when FixtureReplies.QueryOf(url).GetValueOrDefault("$filter") == "asApprover()" => azure.List(),
        (Graph, _) when path == entra.Approval => entra.GraphApproval(),
        (Graph, _) when path == groups.Approval => groups.GraphApproval(),
        (ResourceManager, _) when path == azure.Approval + "/stages" => azure.AzureStages(),
        (Graph, _) when path.StartsWith("/v1.0/users/", StringComparison.Ordinal) => Person(path["/v1.0/users/".Length..]),
        _ => null,
    };

    // The approvals' paths differ between Graph and Resource Manager, so the path alone says whose it is.
    private bool Withdrawn(string path) => new[] { entra, groups, azure }.Any(pending =>
        pending.Withdrawn && (path == pending.Approval || path == pending.Approval + "/stages"));

    private static DemoAnswer Gone() =>
        new(404, new JsonObject { ["error"] = new JsonObject { ["code"] = "ResourceNotFound", ["message"] = "The approval was not found: the request may have been withdrawn." } }.ToJsonString());

    private DemoAnswer? Decide(string host, string path, string? body)
    {
        Pending? pending = (host, path) switch
        {
            (Graph, _) when path == entra.StepPath => entra,
            (Graph, _) when path == groups.StepPath => groups,
            (ResourceManager, _) when path == azure.StepPath => azure,
            _ => null,
        };
        if (pending is null || body is null || JsonNode.Parse(body) is not JsonObject sent)
        {
            return null;
        }

        if (pending.Decided is not null)
        {
            return new DemoAnswer(409, new JsonObject { ["error"] = new JsonObject { ["code"] = "Conflict", ["message"] = "The request has already been approved by another approver in the same approval stage." } }.ToJsonString());
        }

        string result = FixtureReplies.Text(sent, "reviewResult");
        pending.Decided = result;
        decisions.Add($"{result}: {FixtureReplies.Text(sent, "justification")}");
        return host == Graph ? new DemoAnswer(204, string.Empty) : new DemoAnswer(200, "{}");
    }

    private static DemoAnswer? Person(string id) => People.TryGetValue(id, out (string Name, string Email) person)
        ? new DemoAnswer(200, new JsonObject { ["displayName"] = person.Name, ["userPrincipalName"] = person.Email }.ToJsonString())
        : null;

    private static JsonObject EntraRequest(DateTimeOffset made) => new()
    {
        ["id"] = EntraRequestId,
        ["status"] = "PendingApproval",
        ["createdDateTime"] = FixtureReplies.Stamp(made),
        ["approvalId"] = EntraRequestId,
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
        ["id"] = GroupRequestId,
        ["status"] = "PendingApproval",
        ["createdDateTime"] = FixtureReplies.Stamp(made),
        ["approvalId"] = GroupRequestId,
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
                ["approvalId"] = AzureApprovals + AzureApprovalId,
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

    // One request and its approval's single step, which is Avery's.
    private sealed class Pending(JsonObject request, string approval, string steps, string stepId)
    {
        public string Approval { get; } = approval;

        public string StepPath { get; } = $"{approval}/{steps}/{stepId}";

        public string? Decided { get; set; }

        public bool Withdrawn { get; set; }

        public DemoAnswer List()
        {
            JsonArray waiting = Decided is null && !Withdrawn ? [request.DeepClone()] : [];
            return new(200, new JsonObject { ["value"] = waiting }.ToJsonString());
        }

        public DemoAnswer GraphApproval() => new(200, new JsonObject
        {
            ["id"] = Approval[(Approval.LastIndexOf('/') + 1)..],
            ["steps"] = new JsonArray(Step()),
        }.ToJsonString());

        public DemoAnswer AzureStages() => new(200, new JsonObject
        {
            ["value"] = new JsonArray(new JsonObject { ["id"] = StepPath, ["name"] = stepId, ["properties"] = Step() }),
        }.ToJsonString());

        private JsonObject Step() => new()
        {
            ["id"] = stepId,
            ["displayName"] = "Security operations approvers",
            ["assignedToMe"] = true,
            ["status"] = Decided is null ? "InProgress" : "Completed",
            ["reviewResult"] = Decided is null ? "NotReviewed" : Decided,
            ["justification"] = string.Empty,
        };
    }
}
