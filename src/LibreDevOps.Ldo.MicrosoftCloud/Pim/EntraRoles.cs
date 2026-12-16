using System.Text.Json;
using LibreDevOps.Ldo.Core.Fields;
using LibreDevOps.Ldo.Core.Http;

namespace LibreDevOps.Ldo.MicrosoftCloud.Pim;

/// <summary>Reads the person's Entra roles from Graph. Role names come from one list of every role definition, read once.</summary>
internal sealed class EntraRoles(ApiClient graph)
{
    private const string Directory = "/v1.0/roleManagement/directory";
    private const string Mine = "/filterByCurrentUser(on='principal')";
    private const string Approver = "/filterByCurrentUser(on='approver')";
    private readonly Lock gate = new();
    private Task<IReadOnlyDictionary<string, string>>? names;

    public async Task<RoleLists> ReadAsync(CancellationToken cancellationToken)
    {
        // The lists are asked for together: the area takes as long as its slowest, not their sum.
        // When one fails, the first in this order says why.
        Task<IReadOnlyList<JsonElement>> eligibleRead = ListAsync("roleEligibilityScheduleInstances", Mine, cancellationToken);
        Task<IReadOnlyDictionary<string, string>> namesRead = NamesAsync(cancellationToken);
        Task<IReadOnlyList<JsonElement>> activeRead = ListAsync("roleAssignmentScheduleInstances", Mine, cancellationToken);
        Task<IReadOnlyList<JsonElement>> requestsRead = ListAsync("roleAssignmentScheduleRequests", Mine, cancellationToken);
        await Task.WhenAll(eligibleRead, namesRead, activeRead, requestsRead).ConfigureAwait(false);
        IReadOnlyList<JsonElement> eligible = await eligibleRead.ConfigureAwait(false);
        IReadOnlyDictionary<string, string> roleNames = await namesRead.ConfigureAwait(false);
        IReadOnlyList<JsonElement> active = await activeRead.ConfigureAwait(false);
        IReadOnlyList<JsonElement> requests = await requestsRead.ConfigureAwait(false);
        return new RoleLists(
            Sorted(eligible.Select(item => Assignment(item, PimState.Eligible, roleNames))),
            Sorted(active.Select(item => Assignment(item, PimState.Active, roleNames))),
            Standings.Newest(requests.Select(item => Request(item, roleNames))));
    }

    /// <summary>The requests waiting on the signed-in person to approve them, each with its role's name.</summary>
    public async Task<IReadOnlyList<PimRequest>> ApprovalsAsync(CancellationToken cancellationToken)
    {
        Task<IReadOnlyList<JsonElement>> requestsRead = ListAsync("roleAssignmentScheduleRequests", Approver, cancellationToken);
        Task<IReadOnlyDictionary<string, string>> namesRead = NamesAsync(cancellationToken);
        await Task.WhenAll(requestsRead, namesRead).ConfigureAwait(false);
        IReadOnlyDictionary<string, string> roleNames = await namesRead.ConfigureAwait(false);
        return [.. (await requestsRead.ConfigureAwait(false)).Select(item => Request(item, roleNames)).Where(request => request.Waiting)];
    }

    private async Task<IReadOnlyList<JsonElement>> ListAsync(string collection, string whose, CancellationToken cancellationToken)
    {
        string path = $"{Directory}/{collection}{whose}";
        return (await graph.ListAsync(new ReadRequest(path, path), GraphRequests.NextLink, cancellationToken).ConfigureAwait(false)).Items;
    }

    // Read once for the client's life. A failed read keeps nothing, so the next one tries again.
    private async Task<IReadOnlyDictionary<string, string>> NamesAsync(CancellationToken cancellationToken)
    {
        Task<IReadOnlyDictionary<string, string>> reading;
        lock (gate)
        {
            reading = names ??= ReadNamesAsync();
        }

        try
        {
            return await reading.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception) when (reading.IsFaulted || reading.IsCanceled)
        {
            lock (gate)
            {
                if (names == reading)
                {
                    names = null;
                }
            }

            throw;
        }
    }

    private async Task<IReadOnlyDictionary<string, string>> ReadNamesAsync()
    {
        const string Path = Directory + "/roleDefinitions";
        PagedItems roles = await graph.ListAsync(new ReadRequest(Path, Path, [new("$select", "id,displayName")]), GraphRequests.NextLink, CancellationToken.None).ConfigureAwait(false);
        Dictionary<string, string> byId = new(StringComparer.Ordinal);
        foreach (JsonElement role in roles.Items)
        {
            // Where one id is listed twice, the last name listed is kept.
            byId[JsonFields.Text(role, "id")] = JsonFields.Text(role, "displayName");
        }

        return byId;
    }

    private static IReadOnlyList<PimAssignment> Sorted(IEnumerable<PimAssignment> roles) =>
        Standings.Sort(roles, role => Standings.Lower(role.Role), _ => string.Empty);

    private static PimAssignment Assignment(JsonElement item, PimState state, IReadOnlyDictionary<string, string> roleNames)
    {
        string roleId = JsonFields.Text(item, "roleDefinitionId");
        string place = Place(item);
        return new PimAssignment(
            RoleKey.Of(PimArea.Entra, roleId, place),
            state,
            NameOf(roleId, roleNames),
            place,
            roleId,
            place,
            JsonFields.Text(item, "principalId"),
            string.Empty,
            JsonFields.Text(item, "memberType"),
            JsonFields.Text(item, "assignmentType"),
            JsonFields.When(item, "startDateTime"),
            JsonFields.When(item, "endDateTime"),
            item.Clone());
    }

    private static PimRequest Request(JsonElement item, IReadOnlyDictionary<string, string> roleNames)
    {
        string roleId = JsonFields.Text(item, "roleDefinitionId");
        string place = Place(item);
        return GraphRequests.Read(item, RoleKey.Of(PimArea.Entra, roleId, place), NameOf(roleId, roleNames), place);
    }

    private static string Place(JsonElement item)
    {
        string place = JsonFields.Text(item, "directoryScopeId");
        return place.Length > 0 ? place : "/";
    }

    private static string NameOf(string roleId, IReadOnlyDictionary<string, string> roleNames) =>
        roleNames.TryGetValue(roleId, out string? name) && name.Length > 0 ? name : roleId;
}
