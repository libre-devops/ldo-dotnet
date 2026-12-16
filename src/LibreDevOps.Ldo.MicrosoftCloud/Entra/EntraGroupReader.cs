using System.Text.Json;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Fields;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Defender;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Entra;

/// <summary>Reads groups in Entra ID, and the devices in them. It only reads.</summary>
/// <param name="graph">Microsoft Graph.</param>
public sealed class EntraGroupReader(ApiClient graph)
{
    private const string Path = "/v1.0/groups";
    private const string NextLink = "@odata.nextLink";
    private const string Select = "id,displayName,groupTypes";
    private const string DeviceType = "#microsoft.graph.device";

    /// <summary>
    /// A group by its object id or its exact name. A name more than one group has is refused,
    /// since checking against the wrong group is worse than asking for its id.
    /// </summary>
    /// <param name="reference">Its object id or name.</param>
    /// <param name="cancellationToken">Stops the read.</param>
    /// <returns>The group.</returns>
    /// <exception cref="InputException">It is neither, or the name is more than one group's.</exception>
    /// <exception cref="NotFoundException">No group has it.</exception>
    public async Task<EntraGroup> FindAsync(string reference, CancellationToken cancellationToken)
    {
        string asked = (reference ?? string.Empty).Trim();
        if (Guids.IsGuid(asked))
        {
            string id = Guids.Require(asked, "a group's object id");
            try
            {
                ApiResponse answer = await graph.GetAsync(new ReadRequest(Path + "/{id}", $"{Path}/{id}", [new("$select", Select)]), cancellationToken).ConfigureAwait(false);
                return EntraGroup.Read(answer.Body);
            }
            catch (ApiException error) when (error.Status == 404)
            {
                throw new NotFoundException(CloudTexts.EntraGroupNotFound.With(new TextValue("group", id)));
            }
            catch (ApiException error) when (Refusals.NeedsScopeHint(error))
            {
                throw Refusals.Explained(error, CloudTexts.EntraGroupHintScope.With());
            }
        }

        IReadOnlyList<JsonElement> named = await ListAsync(new ReadRequest(Path, Path, [new("$filter", $"displayName eq {MachineNames.Quoted(Name(asked))}"), new("$select", Select)]), cancellationToken).ConfigureAwait(false);
        return named.Count switch
        {
            0 => throw new NotFoundException(CloudTexts.EntraGroupNotFound.With(new TextValue("group", asked))),
            1 => EntraGroup.Read(named[0]),
            _ => throw new InputException(CloudTexts.EntraGroupAmbiguous.With(new TextValue("group", asked), new TextValue("count", named.Count)), CloudTexts.EntraGroupAmbiguousHint.With()),
        };
    }

    /// <summary>The object ids of the devices in a group, nested groups' included.</summary>
    /// <param name="group">The group.</param>
    /// <param name="cancellationToken">Stops the read.</param>
    /// <returns>The devices' object ids.</returns>
    public async Task<IReadOnlySet<string>> DeviceIdsAsync(EntraGroup group, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(group);
        string id = Guids.Require(group.Id, "a group's object id");
        IReadOnlyList<JsonElement> members;
        try
        {
            members = await ListAsync(new ReadRequest(Path + "/{id}/transitiveMembers", $"{Path}/{id}/transitiveMembers", []), cancellationToken).ConfigureAwait(false);
        }
        catch (ApiException error) when (error.Status == 404)
        {
            throw new NotFoundException(CloudTexts.EntraGroupNotFound.With(new TextValue("group", group.Name)));
        }

        return members
            .Where(member => JsonFields.Text(member, "@odata.type") == DeviceType)
            .Select(member => JsonFields.Text(member, "id"))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    // A group's name as typed: anything but a line break or other control character, which
    // never belongs in a name and should not reach a query.
    private static string Name(string name) =>
        name.Length is > 0 and <= 256 && !name.Any(char.IsControl)
            ? name
            : throw new InputException(CloudTexts.EntraGroupBad.With(new TextValue("group", name)));

    private async Task<IReadOnlyList<JsonElement>> ListAsync(ReadRequest request, CancellationToken cancellationToken)
    {
        try
        {
            PagedItems read = await graph.ListAsync(request, NextLink, cancellationToken).ConfigureAwait(false);
            return read.Items;
        }
        catch (ApiException error) when (Refusals.NeedsScopeHint(error))
        {
            throw Refusals.Explained(error, CloudTexts.EntraGroupHintScope.With());
        }
    }
}
