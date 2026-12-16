using System.Text.Json;
using LibreDevOps.Ldo.Core.Fields;
using LibreDevOps.Ldo.Core.Http;

namespace LibreDevOps.Ldo.Atlassian.Jira;

/// <summary>Reads Jira Cloud as one account, through Jira's REST API version 3.</summary>
/// <param name="api">The client for the profile's site.</param>
public sealed class JiraClient(ApiClient api)
{
    private const string Myself = "/rest/api/3/myself";
    private const string IssueTemplate = "/rest/api/3/issue/{key}";
    private static readonly KeyValuePair<string, string>[] IssueFields = [new("fields", "summary,status,assignee,updated")];

    /// <summary>Who the API token reads as.</summary>
    /// <param name="cancellationToken">Stops the read.</param>
    /// <returns>The account.</returns>
    /// <exception cref="Core.Errors.LdoException">The site refused, or could not be reached.</exception>
    public async Task<JiraPerson> MyselfAsync(CancellationToken cancellationToken)
    {
        ApiResponse answer = await api.GetAsync(new ReadRequest(Myself, Myself), cancellationToken).ConfigureAwait(false);
        JsonElement body = answer.Body;
        return new JiraPerson(JsonFields.Text(body, "accountId"), JsonFields.Text(body, "displayName"), Optional(body, "emailAddress"));
    }

    /// <summary>Reads one issue.</summary>
    /// <param name="key">Its key, such as OPS-123.</param>
    /// <param name="cancellationToken">Stops the read.</param>
    /// <returns>The issue.</returns>
    /// <exception cref="Core.Errors.InputException">The key is not a key.</exception>
    /// <exception cref="Core.Errors.LdoException">The site refused, or could not be reached.</exception>
    public async Task<JiraIssue> IssueAsync(string key, CancellationToken cancellationToken)
    {
        string checkedKey = IssueKeys.Require(key);
        ApiResponse answer = await api.GetAsync(new ReadRequest(IssueTemplate, $"/rest/api/3/issue/{checkedKey}", IssueFields), cancellationToken).ConfigureAwait(false);
        return Issue(answer.Body);
    }

    private static JiraIssue Issue(JsonElement body)
    {
        JsonElement fields = JsonFields.Mapping(body, "fields");
        JsonElement status = JsonFields.Mapping(fields, "status");
        JsonElement category = JsonFields.Mapping(status, "statusCategory");
        JsonElement assignee = JsonFields.Mapping(fields, "assignee");
        return new JiraIssue(
            JsonFields.Text(body, "key"),
            JsonFields.Text(fields, "summary"),
            JsonFields.Text(status, "name"),
            JsonFields.Text(category, "key") == "done",
            Optional(assignee, "displayName"),
            JsonFields.When(fields, "updated"));
    }

    private static string? Optional(JsonElement item, string name) => JsonFields.Text(item, name) is { Length: > 0 } text ? text : null;
}
