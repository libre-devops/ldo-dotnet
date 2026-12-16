using System.Globalization;
using System.Text.Json;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Fields;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Entra;

/// <summary>
/// Reads users in Entra ID: one by their user principal name, object id or exact display name,
/// the groups they are in and the directory roles they hold (as <c>ldo entra user-groups</c> and
/// <c>user-roles</c> do), and their recent sign-ins (as <c>ldo entra sign-ins</c> does). It only
/// reads.
/// </summary>
/// <param name="graph">Microsoft Graph.</param>
public sealed class EntraUserReader(ApiClient graph)
{
    private const string Users = "/v1.0/users";
    private const string NextLink = "@odata.nextLink";
    private const string GroupType = "#microsoft.graph.group";
    private const string RoleType = "#microsoft.graph.directoryRole";

    /// <summary>
    /// A user by their user principal name, object id or exact display name. A name more than one
    /// user has is refused, since reading the wrong person is worse than asking which.
    /// </summary>
    /// <param name="reference">Their user principal name, object id or display name.</param>
    /// <param name="cancellationToken">Stops the read.</param>
    /// <returns>The user.</returns>
    /// <exception cref="InputException">It is none of those, or the name is more than one user's.</exception>
    /// <exception cref="NotFoundException">No user has it.</exception>
    public async Task<EntraUser> FindAsync(string reference, CancellationToken cancellationToken)
    {
        string asked = Checked(reference);
        if (Guids.IsGuid(asked) || asked.Contains('@', StringComparison.Ordinal))
        {
            // A guest's name holds #EXT#, so the segment is escaped; @ is left as Graph writes it.
            string segment = Guids.IsGuid(asked)
                ? Guids.Require(asked, "a user's object id")
                : Uri.EscapeDataString(asked).Replace("%40", "@", StringComparison.Ordinal);
            try
            {
                ApiResponse answer = await graph.GetAsync(new ReadRequest(Users + "/{user}", $"{Users}/{segment}", [new("$select", EntraUser.Select)]), cancellationToken).ConfigureAwait(false);
                return EntraUser.Read(answer.Body);
            }
            catch (ApiException error) when (error.Status == 404)
            {
                throw new NotFoundException(CloudTexts.EntraUserNotFound.With(new TextValue("user", asked)));
            }
            catch (ApiException error) when (Refusals.NeedsScopeHint(error))
            {
                throw Refusals.Explained(error, CloudTexts.EntraUserHintScope.With());
            }
        }

        IReadOnlyList<JsonElement> named = await ListAsync(
            new ReadRequest(Users, Users, [new("$filter", $"displayName eq {Quoted(asked)}"), new("$select", EntraUser.Select)]),
            int.MaxValue,
            CloudTexts.EntraUserHintScope,
            cancellationToken).ConfigureAwait(false);
        return named.Count switch
        {
            0 => throw new NotFoundException(CloudTexts.EntraUserNotFound.With(new TextValue("user", asked))),
            1 => EntraUser.Read(named[0]),
            _ => throw new InputException(
                CloudTexts.EntraUserAmbiguous.With(new TextValue("user", asked), new TextValue("count", named.Count)),
                CloudTexts.EntraUserAmbiguousHint.With()),
        };
    }

    /// <summary>
    /// The groups a user is in, those through other groups included and marked so, and the
    /// directory roles they hold now, those held through a role-assignable group included.
    /// </summary>
    /// <param name="user">The user.</param>
    /// <param name="cancellationToken">Stops the read.</param>
    /// <returns>Their groups and roles, each by name.</returns>
    public async Task<UserMemberships> MembershipsAsync(EntraUser user, CancellationToken cancellationToken)
    {
        string id = IdOf(user);
        IReadOnlyList<JsonElement> direct = await ListAsync(new ReadRequest(Users + "/{id}/memberOf", $"{Users}/{id}/memberOf", [new("$top", "999")]), int.MaxValue, CloudTexts.EntraMembershipHintScope, cancellationToken).ConfigureAwait(false);
        IReadOnlyList<JsonElement> all = await ListAsync(new ReadRequest(Users + "/{id}/transitiveMemberOf", $"{Users}/{id}/transitiveMemberOf", [new("$top", "999")]), int.MaxValue, CloudTexts.EntraMembershipHintScope, cancellationToken).ConfigureAwait(false);
        HashSet<string> directIds = [.. direct.Select(item => JsonFields.Text(item, "id"))];
        List<UserGroup> groups = [];
        List<UserRole> roles = [];
        foreach (JsonElement item in all)
        {
            string type = JsonFields.Text(item, "@odata.type");
            if (type == GroupType)
            {
                EntraGroup group = EntraGroup.Read(item);
                groups.Add(new UserGroup(group.Id, group.Name, group.IsDynamic, JsonFields.Flag(item, "securityEnabled"), directIds.Contains(group.Id)));
            }
            else if (type == RoleType)
            {
                roles.Add(new UserRole(JsonFields.Text(item, "displayName"), JsonFields.Text(item, "roleTemplateId"), UserRoleState.Active, "/", null));
            }
        }

        return new UserMemberships(
            [.. groups.OrderBy(group => group.Name, StringComparer.OrdinalIgnoreCase)],
            [.. roles.OrderBy(role => role.Name, StringComparer.OrdinalIgnoreCase)]);
    }

    /// <summary>The directory roles PIM makes a user eligible for, held directly. It needs Entra ID P2.</summary>
    /// <param name="user">The user.</param>
    /// <param name="cancellationToken">Stops the read.</param>
    /// <returns>The roles, by name.</returns>
    public async Task<IReadOnlyList<UserRole>> EligibleRolesAsync(EntraUser user, CancellationToken cancellationToken)
    {
        string id = IdOf(user);
        const string Path = "/v1.0/roleManagement/directory/roleEligibilitySchedules";
        IReadOnlyList<JsonElement> items;
        try
        {
            PagedItems read = await graph.ListAsync(new ReadRequest(Path, Path, [new("$filter", $"principalId eq {Quoted(id)}"), new("$expand", "roleDefinition")]), NextLink, cancellationToken).ConfigureAwait(false);
            items = read.Items;
        }
        catch (ApiException error) when ((error.Status == 400 || Refusals.NeedsScopeHint(error)) && error.Challenge is null)
        {
            throw Refusals.Explained(error, CloudTexts.EntraEligibleHintScope.With());
        }

        return [.. items.Select(Eligible).OrderBy(role => role.Name, StringComparer.OrdinalIgnoreCase)];
    }

    /// <summary>A user's sign-ins since a time, the newest first, as many as asked for at most. It needs Entra ID P1.</summary>
    /// <param name="user">The user.</param>
    /// <param name="since">The earliest to read.</param>
    /// <param name="failuresOnly">Whether to read only those that failed.</param>
    /// <param name="most">The most to read.</param>
    /// <param name="cancellationToken">Stops the read.</param>
    /// <returns>The sign-ins.</returns>
    public async Task<IReadOnlyList<SignInEvent>> SignInsAsync(EntraUser user, DateTimeOffset since, bool failuresOnly, int most, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(most, 1);
        string id = IdOf(user);
        const string Path = "/v1.0/auditLogs/signIns";
        string filter = $"userId eq {Quoted(id)} and createdDateTime ge {since.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture)}";
        if (failuresOnly)
        {
            filter += " and status/errorCode ne 0";
        }

        ReadRequest first = new(Path, Path, [new("$filter", filter), new("$top", Math.Min(most, 999).ToString(CultureInfo.InvariantCulture))]);
        try
        {
            PagedItems read = await graph.ListAsync(first, NextLink, most, cancellationToken).ConfigureAwait(false);
            return [.. read.Items.Select(SignInEvent.Read)];
        }
        catch (ApiException error) when (Refusals.NeedsScopeHint(error))
        {
            Phrase hint = error.ServiceCode == "Authentication_RequestFromNonPremiumTenantOrB2CTenant" ? CloudTexts.SignInsHintPremium.With() : CloudTexts.SignInsHintScope.With();
            throw Refusals.Explained(error, hint);
        }
    }

    private static UserRole Eligible(JsonElement item)
    {
        JsonElement definition = JsonFields.Mapping(item, "roleDefinition");
        JsonElement expiration = JsonFields.Mapping(JsonFields.Mapping(item, "scheduleInfo"), "expiration");
        string roleId = JsonFields.Text(item, "roleDefinitionId");
        string name = JsonFields.Text(definition, "displayName");
        string template = JsonFields.Text(definition, "templateId");
        string scope = JsonFields.Text(item, "directoryScopeId");
        return new UserRole(
            name.Length > 0 ? name : roleId,
            template.Length > 0 ? template : roleId,
            UserRoleState.Eligible,
            scope.Length > 0 ? scope : "/",
            JsonFields.When(expiration, "endDateTime"));
    }

    private static string IdOf(EntraUser user)
    {
        ArgumentNullException.ThrowIfNull(user);
        return Guids.Require(user.Id, "a user's object id");
    }

    private static string Checked(string? reference)
    {
        string asked = (reference ?? string.Empty).Trim();
        return asked.Length is > 0 and <= 256 && !asked.Any(char.IsControl) && !asked.Contains('/', StringComparison.Ordinal)
            ? asked
            : throw new InputException(CloudTexts.EntraUserBad.With(new TextValue("user", asked)));
    }

    private static string Quoted(string value) => "'" + value.Replace("'", "''", StringComparison.Ordinal) + "'";

    private async Task<IReadOnlyList<JsonElement>> ListAsync(ReadRequest request, int most, TextEntry hint, CancellationToken cancellationToken)
    {
        try
        {
            PagedItems read = await graph.ListAsync(request, NextLink, most, cancellationToken).ConfigureAwait(false);
            return read.Items;
        }
        catch (ApiException error) when (Refusals.NeedsScopeHint(error))
        {
            throw Refusals.Explained(error, hint.With());
        }
    }
}
