using System.Collections.Concurrent;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Fields;
using LibreDevOps.Ldo.Core.Http;

namespace LibreDevOps.Ldo.MicrosoftCloud.Pim;

/// <summary>
/// Names the people who made requests that Graph lists by id only. Each person is asked for
/// once; one whose name cannot be read is shown by the id, and kept so, for the client's life.
/// </summary>
internal sealed class Requesters(ApiClient graph)
{
    private readonly ConcurrentDictionary<string, string> names = new(StringComparer.Ordinal);

    public async Task<IReadOnlyList<PimRequest>> NameAsync(IEnumerable<PimRequest> requests, CancellationToken cancellationToken)
    {
        List<PimRequest> named = [];
        foreach (PimRequest request in requests)
        {
            named.Add(request.PrincipalName.Length > 0 ? request : request with { PrincipalName = await NameOfAsync(request.PrincipalId, cancellationToken).ConfigureAwait(false) });
        }

        return named;
    }

    // An id that is not a GUID is never put in a path.
    private async Task<string> NameOfAsync(string principalId, CancellationToken cancellationToken)
    {
        if (!Guids.IsGuid(principalId))
        {
            return string.Empty;
        }

        string id = Guids.Require(principalId, "a person's id");
        if (names.TryGetValue(id, out string? known))
        {
            return known;
        }

        string name;
        try
        {
            ApiResponse person = await graph.GetAsync(new ReadRequest("/v1.0/users/{id}", $"/v1.0/users/{id}", [new("$select", "displayName,userPrincipalName")]), cancellationToken).ConfigureAwait(false);
            string shown = JsonFields.Text(person.Body, "displayName");
            name = shown.Length > 0 ? shown : JsonFields.Text(person.Body, "userPrincipalName");
        }
        catch (ApiException)
        {
            name = string.Empty;
        }

        return names[id] = name;
    }
}
