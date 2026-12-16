using System.Text.Json;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Fields;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Pim;

/// <summary>Finds a listed role's PIM policy, from the ids its row already carries, and reads its rules.</summary>
internal sealed class PimPolicies(ApiClient resourceManager, ApiClient graph)
{
    private const string GraphPolicies = "/v1.0/policies/roleManagementPolicyAssignments";

    public async Task<PimSettings> ReadAsync(Standing role, CancellationToken cancellationToken)
    {
        IEnumerable<JsonElement> rules = role.Key.Area switch
        {
            PimArea.Entra => await GraphRulesAsync(role, "/", "DirectoryRole", Guids.Require(role.RoleId, "an Entra role's id"), cancellationToken).ConfigureAwait(false),
            PimArea.Groups => await GraphRulesAsync(role, Guids.Require(role.Place, "a group's id"), "Group", Access(role.RoleId), cancellationToken).ConfigureAwait(false),
            PimArea.Azure => await AzureRulesAsync(role, cancellationToken).ConfigureAwait(false),
            _ => throw new ArgumentOutOfRangeException(nameof(role), role.Key.Area, "Not a PIM area."),
        };
        return SettingsRules.Read(role.Key, rules);
    }

    // Microsoft requires the filter on the scope and its type; the nested expand brings the rules in the same reply.
    private async Task<IEnumerable<JsonElement>> GraphRulesAsync(Standing role, string scopeId, string scopeType, string roleId, CancellationToken cancellationToken)
    {
        string filter = $"scopeId eq {Quoted(scopeId)} and scopeType eq {Quoted(scopeType)} and roleDefinitionId eq {Quoted(roleId)}";
        ReadRequest first = new(GraphPolicies, GraphPolicies, [new("$filter", filter), new("$expand", "policy($expand=rules)")]);
        IReadOnlyList<JsonElement> assignments = (await graph.ListAsync(first, GraphRequests.NextLink, cancellationToken).ConfigureAwait(false)).Items;
        return assignments.Count > 0 ? JsonFields.Items(JsonFields.Mapping(assignments[0], "policy"), "rules") : throw None(role);
    }

    // Microsoft documents no filter on this list, so the answer is searched for the role's own
    // policy rather than trusting its first item.
    private async Task<IEnumerable<JsonElement>> AzureRulesAsync(Standing role, CancellationToken cancellationToken)
    {
        string scope = AzureScopes.Check(role.Place);
        string definition = role.RoleId.Trim();
        string definitionGuid = Guids.Require(definition[(definition.TrimEnd('/').LastIndexOf('/') + 1)..].TrimEnd('/'), "an Azure role definition's id");
        string path = scope + "/providers/Microsoft.Authorization/roleManagementPolicyAssignments";
        ReadRequest first = new("{scope}/providers/Microsoft.Authorization/roleManagementPolicyAssignments", path, [new("api-version", "2020-10-01"), new("$filter", $"roleDefinitionId eq {Quoted(definition)}")]);
        foreach (JsonElement assignment in (await resourceManager.ListAsync(first, "nextLink", cancellationToken).ConfigureAwait(false)).Items)
        {
            JsonElement properties = JsonFields.Mapping(assignment, "properties");
            if (JsonFields.Text(properties, "roleDefinitionId").TrimEnd('/').EndsWith("/" + definitionGuid, StringComparison.OrdinalIgnoreCase))
            {
                return JsonFields.Items(properties, "effectiveRules");
            }
        }

        throw None(role);
    }

    private static string Access(string access) =>
        access is "member" or "owner" ? access : throw new InputException(CloudTexts.PimAccessBad.With(new TextValue("value", access)));

    // A value inside an OData filter goes between single quotes, with each quote in it doubled.
    private static string Quoted(string value) => "'" + value.Replace("'", "''", StringComparison.Ordinal) + "'";

    private static NotFoundException None(Standing role) => new(CloudTexts.PimSettingsNone.With(new TextValue("name", role.Name)));
}
