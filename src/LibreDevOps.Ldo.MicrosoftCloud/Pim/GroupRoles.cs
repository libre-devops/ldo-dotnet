using System.Collections.Concurrent;
using System.Text.Json;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Fields;
using LibreDevOps.Ldo.Core.Http;

namespace LibreDevOps.Ldo.MicrosoftCloud.Pim;

/// <summary>Reads the person's group memberships and ownerships through PIM for Groups, naming each group once.</summary>
internal sealed class GroupRoles(ApiClient graph)
{
    private const string Groups = "/v1.0/identityGovernance/privilegedAccess/group";
    private const string Mine = "/filterByCurrentUser(on='principal')";
    private const string Approver = "/filterByCurrentUser(on='approver')";
    private readonly ConcurrentDictionary<string, string> groupNames = new(StringComparer.Ordinal);

    public async Task<RoleLists> ReadAsync(CancellationToken cancellationToken)
    {
        // The three lists are asked for together; a group's name is then read once, and kept.
        Task<IReadOnlyList<JsonElement>> eligibleRead = ListAsync("eligibilityScheduleInstances", Mine, cancellationToken);
        Task<IReadOnlyList<JsonElement>> activeRead = ListAsync("assignmentScheduleInstances", Mine, cancellationToken);
        Task<IReadOnlyList<JsonElement>> requestsRead = ListAsync("assignmentScheduleRequests", Mine, cancellationToken);
        await Task.WhenAll(eligibleRead, activeRead, requestsRead).ConfigureAwait(false);

        List<PimAssignment> eligible = [];
        foreach (JsonElement item in await eligibleRead.ConfigureAwait(false))
        {
            eligible.Add(Assignment(item, PimState.Eligible, await GroupNameAsync(item, cancellationToken).ConfigureAwait(false)));
        }

        List<PimAssignment> active = [];
        foreach (JsonElement item in await activeRead.ConfigureAwait(false))
        {
            active.Add(Assignment(item, PimState.Active, await GroupNameAsync(item, cancellationToken).ConfigureAwait(false)));
        }

        IReadOnlyList<PimRequest> requests = await RequestsAsync(await requestsRead.ConfigureAwait(false), cancellationToken).ConfigureAwait(false);
        return new RoleLists(Sorted(eligible), Sorted(active), Standings.Newest(requests));
    }

    /// <summary>The requests waiting on the signed-in person to approve them, each with its group's name.</summary>
    public async Task<IReadOnlyList<PimRequest>> ApprovalsAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<JsonElement> listed = await ListAsync("assignmentScheduleRequests", Approver, cancellationToken).ConfigureAwait(false);
        return [.. (await RequestsAsync(listed, cancellationToken).ConfigureAwait(false)).Where(request => request.Waiting)];
    }

    private async Task<IReadOnlyList<PimRequest>> RequestsAsync(IReadOnlyList<JsonElement> listed, CancellationToken cancellationToken)
    {
        List<PimRequest> requests = [];
        foreach (JsonElement item in listed)
        {
            string access = JsonFields.Text(item, "accessId");
            RoleKey key = RoleKey.Of(PimArea.Groups, access, JsonFields.Text(item, "groupId"));
            requests.Add(GraphRequests.Read(item, key, access, await GroupNameAsync(item, cancellationToken).ConfigureAwait(false)));
        }

        return requests;
    }

    private async Task<IReadOnlyList<JsonElement>> ListAsync(string collection, string whose, CancellationToken cancellationToken)
    {
        string path = $"{Groups}/{collection}{whose}";
        return (await graph.ListAsync(new ReadRequest(path, path), GraphRequests.NextLink, cancellationToken).ConfigureAwait(false)).Items;
    }

    // A group's name is asked for once. An id that is not a GUID is never put in a path, and a
    // group whose name cannot be read is shown by its id, which is kept so it is not asked again.
    private async Task<string> GroupNameAsync(JsonElement item, CancellationToken cancellationToken)
    {
        string groupId = JsonFields.Text(item, "groupId");
        if (!Guids.IsGuid(groupId))
        {
            return groupId;
        }

        string id = Guids.Require(groupId, "a group's id");
        if (groupNames.TryGetValue(id, out string? known))
        {
            return known;
        }

        string name;
        try
        {
            ApiResponse group = await graph.GetAsync(new ReadRequest("/v1.0/groups/{id}", $"/v1.0/groups/{id}", [new("$select", "displayName")]), cancellationToken).ConfigureAwait(false);
            name = JsonFields.Text(group.Body, "displayName");
        }
        catch (ApiException)
        {
            name = string.Empty;
        }

        return groupNames[id] = name.Length > 0 ? name : groupId;
    }

    private static IReadOnlyList<PimAssignment> Sorted(IEnumerable<PimAssignment> roles) =>
        Standings.Sort(roles, role => Standings.Lower(role.Scope), role => role.Role);

    private static PimAssignment Assignment(JsonElement item, PimState state, string groupName)
    {
        string access = JsonFields.Text(item, "accessId");
        string groupId = JsonFields.Text(item, "groupId");
        return new PimAssignment(
            RoleKey.Of(PimArea.Groups, access, groupId),
            state,
            access,
            groupName,
            access,
            groupId,
            JsonFields.Text(item, "principalId"),
            string.Empty,
            JsonFields.Text(item, "memberType"),
            JsonFields.Text(item, "assignmentType"),
            JsonFields.When(item, "startDateTime"),
            JsonFields.When(item, "endDateTime"),
            item.Clone());
    }
}
