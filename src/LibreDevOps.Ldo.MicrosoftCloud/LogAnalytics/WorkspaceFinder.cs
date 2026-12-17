using System.Buffers;
using System.Text.Json;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Fields;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.ResourceManager;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.LogAnalytics;

/// <summary>A workspace as Resource Manager knows it.</summary>
/// <param name="Name">Its name.</param>
/// <param name="ResourceId">Its resource id.</param>
/// <param name="WorkspaceId">Its Workspace ID, which the query API wants.</param>
public sealed record Workspace(string Name, string ResourceId, string WorkspaceId);

/// <summary>
/// Looks a workspace's Workspace ID up from its resource id or its name, in Resource Manager. A
/// resource id is read directly; a name is looked for with Resource Graph in every subscription
/// the person can read. Either needs Reader on the workspace. It only reads.
/// </summary>
/// <param name="resourceManager">A client for Resource Manager.</param>
public sealed class WorkspaceFinder(ApiClient resourceManager)
{
    private const string WorkspacesApi = "2023-09-01";
    private const string ResourceGraphApi = "2022-10-01";
    private const string ResourceGraph = "/providers/Microsoft.ResourceGraph/resources";

    // The most workspaces a list holds: far more than a team's tenant has.
    private const int MostListed = 1000;

    /// <summary>Finds the workspace a person named.</summary>
    /// <param name="named">The workspace, as named.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    /// <returns>The workspace; a Workspace ID is given back as it is, with nothing read.</returns>
    /// <exception cref="NotFoundException">There is none, or none the person can read.</exception>
    /// <exception cref="InputException">More than one workspace has the name.</exception>
    /// <exception cref="ApiException">Resource Manager refused, or did not answer.</exception>
    public async Task<Workspace> FindAsync(WorkspaceRef named, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(named);
        return named.Kind switch
        {
            WorkspaceNaming.WorkspaceId => new Workspace(string.Empty, string.Empty, named.Value),
            WorkspaceNaming.ResourceId => await ByIdAsync(named, cancellationToken).ConfigureAwait(false),
            WorkspaceNaming.Name or _ => await ByNameAsync(named, cancellationToken).ConfigureAwait(false),
        };
    }

    /// <summary>Lists the workspaces the person can read, in every subscription, by name.</summary>
    /// <param name="cancellationToken">Stops the reading.</param>
    /// <returns>The workspaces, in order of name; one without a Workspace ID is left out.</returns>
    /// <exception cref="ApiException">Resource Manager refused, or did not answer.</exception>
    public async Task<IReadOnlyList<Workspace>> ListAsync(CancellationToken cancellationToken)
    {
        const string Query = "resources | where type =~ 'microsoft.operationalinsights/workspaces' | project id, name, properties | order by name asc";
        ApiResponse answer = await resourceManager.GetAsync(
            ReadRequest.Post(ResourceGraph, ResourceGraph, Body(Query, MostListed), [new("api-version", ResourceGraphApi)]),
            cancellationToken).ConfigureAwait(false);
        List<Workspace> found = [];
        foreach (JsonElement row in JsonFields.Items(answer.Body, "data").Where(row => row.ValueKind == JsonValueKind.Object))
        {
            if (Guid.TryParseExact(JsonFields.Text(JsonFields.Mapping(row, "properties"), "customerId"), "D", out Guid workspaceId))
            {
                found.Add(new Workspace(JsonFields.Text(row, "name"), JsonFields.Text(row, "id"), workspaceId.ToString("D")));
            }
        }

        return found;
    }

    private async Task<Workspace> ByIdAsync(WorkspaceRef named, CancellationToken cancellationToken)
    {
        ApiResponse answer;
        try
        {
            answer = await resourceManager.GetAsync(new ReadRequest("{workspace}", named.Value, [new("api-version", WorkspacesApi)]), cancellationToken).ConfigureAwait(false);
        }
        catch (ApiException error) when (error.Status == 404)
        {
            throw NotFound(named);
        }

        return Read(answer.Body, named);
    }

    private async Task<Workspace> ByNameAsync(WorkspaceRef named, CancellationToken cancellationToken)
    {
        // The name has been checked: letters, digits and hyphens only, so it cannot end the string.
        string query = $"resources | where type =~ 'microsoft.operationalinsights/workspaces' and name =~ '{named.Value}' | project id, name, properties";
        ApiResponse answer = await resourceManager.GetAsync(
            ReadRequest.Post(ResourceGraph, ResourceGraph, Body(query, 10), [new("api-version", ResourceGraphApi)]),
            cancellationToken).ConfigureAwait(false);
        List<JsonElement> found = [.. JsonFields.Items(answer.Body, "data").Where(row => row.ValueKind == JsonValueKind.Object)];
        if (found.Count == 0)
        {
            throw NotFound(named);
        }

        if (found.Count > 1)
        {
            string places = string.Join(", ", found.Select(row => JsonFields.Text(row, "id")).Order(StringComparer.OrdinalIgnoreCase));
            throw new InputException(
                CloudTexts.WorkspaceAmbiguous.With(new TextValue("count", found.Count), new TextValue("value", named.Value), new TextValue("places", places)),
                CloudTexts.WorkspaceAmbiguousHint.With());
        }

        return Read(found[0], named);
    }

    private static Workspace Read(JsonElement workspace, WorkspaceRef named)
    {
        string id = JsonFields.Text(JsonFields.Mapping(workspace, "properties"), "customerId");
        return Guid.TryParseExact(id, "D", out Guid workspaceId)
            ? new Workspace(JsonFields.Text(workspace, "name"), JsonFields.Text(workspace, "id"), workspaceId.ToString("D"))
            : throw new ApiException(CloudTexts.WorkspaceNoId.With(new TextValue("value", named.Value))) { Api = ResourceManagerApi.Name };
    }

    private static NotFoundException NotFound(WorkspaceRef named) => new(
        CloudTexts.WorkspaceNotFound.With(new TextValue("kind", (named.Kind == WorkspaceNaming.ResourceId ? CloudTexts.WorkspaceKindResourceId : CloudTexts.WorkspaceKindName).Format()), new TextValue("value", named.Value)),
        CloudTexts.WorkspaceNotFoundHint.With());

    private static byte[] Body(string query, int top)
    {
        ArrayBufferWriter<byte> buffer = new();
        using (Utf8JsonWriter writer = new(buffer))
        {
            writer.WriteStartObject();
            writer.WriteString("query", query);
            writer.WriteStartObject("options");
            writer.WriteNumber("$top", top);
            writer.WriteEndObject();
            writer.WriteEndObject();
        }

        return buffer.WrittenSpan.ToArray();
    }
}
