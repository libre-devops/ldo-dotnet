using System.Text.Json;
using LibreDevOps.Ldo.Core.Fields;
using LibreDevOps.Ldo.Core.Http;

namespace LibreDevOps.Ldo.MicrosoftCloud.Pim;

/// <summary>Reads the person's Azure resource roles from Resource Manager, at the root, for every scope at once.</summary>
internal sealed class AzureRoles(ApiClient resourceManager)
{
    private const string Authorization = "/providers/Microsoft.Authorization/";
    private const string NextLink = "nextLink";

    public async Task<RoleLists> ReadAsync(CancellationToken cancellationToken)
    {
        // Asked for together, as Entra's are; when one fails, the first in this order says why.
        Task<IReadOnlyList<JsonElement>> eligibleRead = ListAsync("roleEligibilityScheduleInstances", "asTarget()", cancellationToken);
        Task<IReadOnlyList<JsonElement>> activeRead = ListAsync("roleAssignmentScheduleInstances", "asTarget()", cancellationToken);
        // The person's own requests are those made for them: at the root Resource Manager takes
        // asTarget() from anyone, but refuses asRequestor() (400 InsufficientPermissions) even from
        // a Global Administrator. A role the person activates is a request with them as its target.
        Task<IReadOnlyList<JsonElement>> requestsRead = ListAsync("roleAssignmentScheduleRequests", "asTarget()", cancellationToken);
        await Task.WhenAll(eligibleRead, activeRead, requestsRead).ConfigureAwait(false);
        IReadOnlyList<JsonElement> eligible = await eligibleRead.ConfigureAwait(false);
        IReadOnlyList<JsonElement> active = await activeRead.ConfigureAwait(false);
        IReadOnlyList<JsonElement> requests = await requestsRead.ConfigureAwait(false);
        return new RoleLists(
            Sorted(Standings.FirstOfEachId(eligible, keepWithoutId: true).Select(item => Assignment(item, PimState.Eligible))),
            Sorted(Standings.FirstOfEachId(active, keepWithoutId: true).Select(item => Assignment(item, PimState.Active))),
            Standings.Newest(Standings.FirstOfEachId(requests, keepWithoutId: false).Select(Request)));
    }

    /// <summary>The requests waiting on the signed-in person to approve them, at every scope.</summary>
    public async Task<IReadOnlyList<PimRequest>> ApprovalsAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<JsonElement> requests = await ListAsync("roleAssignmentScheduleRequests", "asApprover()", cancellationToken).ConfigureAwait(false);
        return Standings.Newest(Standings.FirstOfEachId(requests, keepWithoutId: false).Select(Request).Where(request => request.Waiting));
    }

    private async Task<IReadOnlyList<JsonElement>> ListAsync(string collection, string filter, CancellationToken cancellationToken)
    {
        string path = Authorization + collection;
        ReadRequest first = new(path, path, [new("api-version", "2020-10-01"), new("$filter", filter)]);
        return (await resourceManager.ListAsync(first, NextLink, cancellationToken).ConfigureAwait(false)).Items;
    }

    private static IReadOnlyList<PimAssignment> Sorted(IEnumerable<PimAssignment> roles) =>
        Standings.Sort(roles, role => Standings.Lower(role.Role), role => role.Scope);

    private static PimAssignment Assignment(JsonElement item, PimState state)
    {
        JsonElement p = JsonFields.Mapping(item, "properties");
        JsonElement x = JsonFields.Mapping(p, "expandedProperties");
        JsonElement principal = JsonFields.Mapping(x, "principal");
        string roleId = JsonFields.Text(p, "roleDefinitionId");
        string place = JsonFields.Text(p, "scope");
        return new PimAssignment(
            RoleKey.Of(PimArea.Azure, roleId, place),
            state,
            Either(JsonFields.Text(JsonFields.Mapping(x, "roleDefinition"), "displayName"), roleId),
            Either(JsonFields.Text(JsonFields.Mapping(x, "scope"), "displayName"), place),
            roleId,
            place,
            JsonFields.Text(p, "principalId"),
            Either(JsonFields.Text(principal, "displayName"), JsonFields.Text(principal, "email")),
            JsonFields.Text(p, "memberType"),
            JsonFields.Text(p, "assignmentType"),
            JsonFields.When(p, "startDateTime"),
            JsonFields.When(p, "endDateTime"),
            item.Clone())
        {
            EligibilityScheduleId = OrNull(JsonFields.Text(p, "roleEligibilityScheduleId")),
            LinkedEligibilityScheduleId = OrNull(JsonFields.Text(p, "linkedRoleEligibilityScheduleId")),
            Condition = OrNull(JsonFields.Text(p, "condition")),
            ConditionVersion = OrNull(JsonFields.Text(p, "conditionVersion")),
        };
    }

    private static PimRequest Request(JsonElement item)
    {
        JsonElement p = JsonFields.Mapping(item, "properties");
        JsonElement x = JsonFields.Mapping(p, "expandedProperties");
        JsonElement schedule = JsonFields.Mapping(p, "scheduleInfo");
        JsonElement expiration = JsonFields.Mapping(schedule, "expiration");
        string roleId = JsonFields.Text(p, "roleDefinitionId");
        string place = JsonFields.Text(p, "scope");
        return new PimRequest(
            RoleKey.Of(PimArea.Azure, roleId, place),
            JsonFields.Text(item, "id"),
            JsonFields.Text(p, "requestType"),
            JsonFields.Text(p, "status"),
            Either(JsonFields.Text(JsonFields.Mapping(x, "roleDefinition"), "displayName"), roleId),
            Either(JsonFields.Text(JsonFields.Mapping(x, "scope"), "displayName"), place),
            JsonFields.Text(p, "principalId"),
            JsonFields.Text(JsonFields.Mapping(x, "principal"), "displayName"),
            JsonFields.Text(p, "justification"),
            JsonFields.When(p, "createdOn"),
            JsonFields.When(schedule, "startDateTime"),
            JsonFields.When(expiration, "endDateTime"),
            JsonFields.Text(expiration, "duration"),
            JsonFields.Text(JsonFields.Mapping(p, "ticketInfo"), "ticketNumber"),
            item.Clone());
    }

    private static string Either(string first, string second) => first.Length > 0 ? first : second;

    private static string? OrNull(string text) => text.Length > 0 ? text : null;
}
