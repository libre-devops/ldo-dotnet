using System.Text.Json.Nodes;

namespace LibreDevOps.Ldo.Demo.Network;

/// <summary>
/// The made-up tenant's Log Analytics workspaces as Resource Graph finds them: the Sentinel workspace
/// in production, and a platform workspace in development.
/// </summary>
internal static class DemoWorkspaces
{
    private const string ResourceManager = "management.azure.com";
    private const string ResourceGraph = "/providers/Microsoft.ResourceGraph/resources";

    private static readonly (string Name, string Group, string Subscription, string WorkspaceId)[] All =
    [
        ("law-contoso-platform", "rg-contoso-platform", DemoDefenderForCloud.Development, "aaaaaaaa-0000-0000-0000-00000000a002"),
        ("law-contoso-sentinel", "rg-contoso-soc", DemoDefenderForCloud.Production, DemoTenant.WorkspaceId),
    ];

    /// <summary>Answers a Resource Graph query for the workspaces, or for one by name; null for anything else.</summary>
    /// <param name="method">The request's method.</param>
    /// <param name="url">Its address.</param>
    /// <param name="body">The request's body.</param>
    /// <returns>The answer, or null.</returns>
    public static DemoAnswer? Answer(HttpMethod method, Uri url, string? body)
    {
        if (method != HttpMethod.Post || !string.Equals(url.Host, ResourceManager, StringComparison.OrdinalIgnoreCase) || url.AbsolutePath != ResourceGraph)
        {
            return null;
        }

        string query = JsonNode.Parse(body ?? "{}")?["query"]?.GetValue<string>() ?? string.Empty;
        if (!query.Contains("microsoft.operationalinsights/workspaces", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        // A lookup by name names it as name =~ 'law-x'; a list names none.
        const string Named = "name =~ '";
        int at = query.IndexOf(Named, StringComparison.Ordinal);
        string? name = at < 0 ? null : query[(at + Named.Length)..query.IndexOf('\'', at + Named.Length)];
        JsonArray data = [];
        foreach ((string workspace, string group, string subscription, string workspaceId) in All.Where(each => name is null || string.Equals(each.Name, name, StringComparison.OrdinalIgnoreCase)))
        {
            data.Add(new JsonObject
            {
                ["id"] = $"/subscriptions/{subscription}/resourceGroups/{group}/providers/Microsoft.OperationalInsights/workspaces/{workspace}",
                ["name"] = workspace,
                ["properties"] = new JsonObject { ["customerId"] = workspaceId },
            });
        }

        return new DemoAnswer(200, new JsonObject { ["totalRecords"] = data.Count, ["data"] = data }.ToJsonString());
    }
}
