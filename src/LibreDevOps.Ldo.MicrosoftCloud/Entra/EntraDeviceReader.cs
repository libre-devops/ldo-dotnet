using System.Text.Json;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Fields;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Defender;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Entra;

/// <summary>Reads device objects in Entra ID through Graph, and the groups they are in. It only reads.</summary>
/// <param name="graph">Microsoft Graph.</param>
public sealed class EntraDeviceReader(ApiClient graph)
{
    private const string Path = "/v1.0/devices";
    private const string NextLink = "@odata.nextLink";
    private const string GroupType = "#microsoft.graph.group";

    /// <summary>
    /// The devices with a name, the most recently signed in first: by the name as given, then
    /// for an FQDN by its first label, and for a short name by those whose first label it is.
    /// Several are normal: a device joined again keeps its old object.
    /// </summary>
    /// <param name="name">A host name or FQDN.</param>
    /// <param name="cancellationToken">Stops the read.</param>
    /// <returns>The devices, or none.</returns>
    /// <exception cref="InputException">It is not a device name.</exception>
    public async Task<IReadOnlyList<EntraDevice>> FindAsync(string name, CancellationToken cancellationToken)
    {
        IReadOnlyList<string> candidates = MachineNames.Candidates(name);
        foreach (string candidate in candidates)
        {
            IReadOnlyList<EntraDevice> named = await ListAsync($"displayName eq {MachineNames.Quoted(candidate)}", cancellationToken).ConfigureAwait(false);
            if (named.Count > 0)
            {
                return named;
            }
        }

        // A short name, where Entra holds the FQDN: web01 finds web01.corp.example, never web010.
        string full = candidates[0];
        if (full.Contains('.', StringComparison.Ordinal))
        {
            return [];
        }

        IReadOnlyList<EntraDevice> starting = await ListAsync($"startswith(displayName,{MachineNames.Quoted(full + ".")})", cancellationToken).ConfigureAwait(false);
        return [.. starting.Where(device => string.Equals(MachineNames.FirstLabel(device.Name), full, StringComparison.OrdinalIgnoreCase))];
    }

    /// <summary>
    /// The groups a device is in, nested ones included, by name. Graph's list holds other
    /// directory objects too; only groups are kept, which asks nothing of Graph's advanced queries.
    /// </summary>
    /// <param name="device">The device.</param>
    /// <param name="cancellationToken">Stops the read.</param>
    /// <returns>The groups.</returns>
    /// <exception cref="InputException">Its object id is not a GUID.</exception>
    /// <exception cref="NotFoundException">Entra has no object with its id: it was deleted.</exception>
    public async Task<IReadOnlyList<EntraGroup>> GroupsAsync(EntraDevice device, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(device);
        string id = Guids.Require(device.Id, "an Entra object id");
        try
        {
            PagedItems read = await graph.ListAsync(new ReadRequest(Path + "/{id}/transitiveMemberOf", $"{Path}/{id}/transitiveMemberOf", [new("$top", "999")]), NextLink, cancellationToken).ConfigureAwait(false);
            return [.. read.Items.Where(IsGroup).Select(EntraGroup.Read).OrderBy(group => group.Name, StringComparer.OrdinalIgnoreCase)];
        }
        catch (ApiException error) when (error.Status == 404)
        {
            throw new NotFoundException(CloudTexts.EntraDeviceNotFound.With(new TextValue("id", id)));
        }
        catch (ApiException error) when (Refusals.NeedsScopeHint(error))
        {
            throw Refusals.Explained(error, CloudTexts.EntraDeviceHintScope.With());
        }
    }

    private static bool IsGroup(JsonElement item) => JsonFields.Text(item, "@odata.type") == GroupType;

    private async Task<IReadOnlyList<EntraDevice>> ListAsync(string filter, CancellationToken cancellationToken)
    {
        try
        {
            PagedItems read = await graph.ListAsync(new ReadRequest(Path, Path, [new("$filter", filter), new("$select", EntraDevice.Select)]), NextLink, cancellationToken).ConfigureAwait(false);
            return [.. read.Items.Select(EntraDevice.Read).OrderByDescending(device => device.LastSignIn ?? DateTimeOffset.MinValue)];
        }
        catch (ApiException error) when (Refusals.NeedsScopeHint(error))
        {
            throw Refusals.Explained(error, CloudTexts.EntraDeviceHintScope.With());
        }
    }
}
