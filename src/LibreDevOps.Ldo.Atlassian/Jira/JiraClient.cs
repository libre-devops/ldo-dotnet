using System.Buffers;
using System.Globalization;
using System.Text.Json;
using LibreDevOps.Ldo.Core.Changes;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Fields;
using LibreDevOps.Ldo.Core.Http;

namespace LibreDevOps.Ldo.Atlassian.Jira;

/// <summary>Reads Jira Cloud as one account, through Jira's REST API version 3.</summary>
/// <param name="api">The client for the profile's site.</param>
public sealed class JiraClient(ApiClient api)
{
    private const string Myself = "/rest/api/3/myself";
    private const string IssueTemplate = "/rest/api/3/issue/{key}";
    private const string CommentTemplate = "/rest/api/3/issue/{key}/comment";
    private const string CommentPage = "100";
    private static readonly KeyValuePair<string, string>[] IssueFields = [new("fields", "summary,status,assignee,updated")];

    /// <summary>Who the API token reads as.</summary>
    /// <param name="cancellationToken">Stops the read.</param>
    /// <returns>The account.</returns>
    /// <exception cref="LdoException">The site refused, or could not be reached.</exception>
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
    /// <exception cref="InputException">The key is not a key.</exception>
    /// <exception cref="LdoException">The site refused, or could not be reached.</exception>
    public async Task<JiraIssue> IssueAsync(string key, CancellationToken cancellationToken)
    {
        string checkedKey = IssueKeys.Require(key);
        ApiResponse answer = await api.GetAsync(new ReadRequest(IssueTemplate, $"/rest/api/3/issue/{checkedKey}", IssueFields), cancellationToken).ConfigureAwait(false);
        return Issue(answer.Body);
    }

    /// <summary>The text of every comment on an issue, oldest first, each as plain lines (<see cref="AdfText.Text"/>).</summary>
    /// <param name="key">The issue's key.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    /// <returns>The comments' text.</returns>
    /// <exception cref="InputException">The key is not an issue key.</exception>
    public async Task<IReadOnlyList<string>> CommentsAsync(string key, CancellationToken cancellationToken)
    {
        string path = $"/rest/api/3/issue/{IssueKeys.Require(key)}/comment";
        List<string> found = [];
        while (true)
        {
            KeyValuePair<string, string>[] page = [new("startAt", found.Count.ToString(CultureInfo.InvariantCulture)), new("maxResults", CommentPage)];
            ApiResponse answer = await api.GetAsync(new ReadRequest(CommentTemplate, path, page), cancellationToken).ConfigureAwait(false);
            IReadOnlyList<JsonElement> comments = JsonFields.Items(answer.Body, "comments");
            found.AddRange(comments.Select(comment => AdfText.Text(JsonFields.Mapping(comment, "body"))));
            double? total = JsonFields.Number(answer.Body, "total");
            if (comments.Count == 0 || total is null || found.Count >= total)
            {
                return found;
            }
        }
    }

    /// <summary>Adds a comment to an issue: sent once, never again on a timeout, since a second would be a second comment.</summary>
    /// <param name="key">The issue's key.</param>
    /// <param name="text">The comment, cleaned (<see cref="JiraComments.Clean"/>).</param>
    /// <param name="permit">Leave to send it.</param>
    /// <returns>Jira's answer: the comment made.</returns>
    internal Task<ApiResponse> AddCommentAsync(string key, string text, WritePermit permit)
    {
        ArrayBufferWriter<byte> buffer = new();
        using (Utf8JsonWriter json = new(buffer))
        {
            json.WriteStartObject();
            AdfText.Write(json, "body", text);
            json.WriteEndObject();
        }

        WriteRequest request = new(HttpMethod.Post, CommentTemplate, $"/rest/api/3/issue/{IssueKeys.Require(key)}/comment", buffer.WrittenMemory);
        return api.WriteAsync(request, permit);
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
