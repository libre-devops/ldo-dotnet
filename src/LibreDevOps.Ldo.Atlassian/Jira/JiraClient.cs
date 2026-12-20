using System.Buffers;
using System.Globalization;
using System.Text.Json;
using LibreDevOps.Ldo.Atlassian.Words;
using LibreDevOps.Ldo.Core.Changes;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Fields;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Atlassian.Jira;

/// <summary>Reads Jira Cloud as one account, through Jira's REST API version 3.</summary>
/// <param name="api">The client for the profile's site.</param>
public sealed class JiraClient(ApiClient api)
{
    private const string Myself = "/rest/api/3/myself";
    private const string IssueTemplate = "/rest/api/3/issue/{key}";
    private const string CommentTemplate = "/rest/api/3/issue/{key}/comment";
    private const string CommentPage = "100";
    private const string Search = "/rest/api/3/search/jql";
    private const string Assignable = "/rest/api/3/user/assignable/search";

    // The most people one search for an assignee gives.
    private const string People = "50";
    private const string ProjectSearch = "/rest/api/3/project/search";
    private const string ProjectTemplate = "/rest/api/3/project/{key}";
    private const string NewIssue = "/rest/api/3/issue";
    private const string CreateMetaTemplate = "/rest/api/3/issue/createmeta/{key}/issuetypes/{id}";

    // The most fields a page of an issue type's create screen gives, and people a page of those who
    // can be assigned.
    private const string FieldPage = "50";
    private const int AssignablePage = 100;

    // The most issues Jira gives in a page of a search, and projects in a page of theirs.
    private const int SearchPage = 100;
    private const string ProjectPage = "50";

    // What the other ldo tools read of an issue.
    private const string Fields = "summary,status,issuetype,priority,assignee,reporter,created,updated,labels,project";
    private static readonly KeyValuePair<string, string>[] IssueFields = [new("fields", Fields)];

    /// <summary>The most people <see cref="AssignableAsync(string, CancellationToken)" /> reads: a project with more says there are more.</summary>
    public const int MostAssignable = 500;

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

    /// <summary>Gives the issues a JQL query finds, in its order, up to the most asked for, as <c>ldo jira issues</c> does.</summary>
    /// <param name="jql">The query; empty for the issues not done, newest change first.</param>
    /// <param name="most">The most to read.</param>
    /// <param name="cancellationToken">Ends the search.</param>
    /// <returns>The issues, and whether there are more.</returns>
    /// <exception cref="InputException">The query holds a control character.</exception>
    /// <exception cref="ApiException">Jira would not search, such as for a query it cannot read.</exception>
    public async Task<JiraSearch> SearchAsync(string? jql, int most, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(most, 1);
        string query = JiraQueries.Require(jql);
        List<JiraIssue> found = [];
        HashSet<string> followed = new(StringComparer.Ordinal);
        string token = string.Empty;
        while (true)
        {
            List<KeyValuePair<string, string>> page = [new("jql", query), new("fields", Fields), new("maxResults", Math.Min(SearchPage, most - found.Count).ToString(CultureInfo.InvariantCulture))];
            if (token.Length > 0)
            {
                page.Add(new("nextPageToken", token));
            }

            ApiResponse answer = await api.GetAsync(new ReadRequest(Search, Search, page), cancellationToken).ConfigureAwait(false);
            int before = found.Count;
            found.AddRange(JsonFields.Items(answer.Body, "issues").Select(Issue));
            token = JsonFields.Text(answer.Body, "nextPageToken");

            // Jira's own description makes the token the sign of a further page (the last page has
            // none) and isLast an extra that need not be there: a page that gives a token and does
            // not say it is the last is read on.
            bool further = token.Length > 0 && !(JsonFields.Flag(answer.Body, "isLast") ?? false);

            // A page that says there is more must move the search on. One that added no issue, or
            // gave a token already followed, would be asked for again without end: the search
            // stops there with what it has, and says there is more, as Jira did.
            bool stuck = further && (found.Count == before || !followed.Add(token));
            if (!further || stuck || found.Count >= most)
            {
                return new JiraSearch([.. found.Take(most)], further || found.Count > most);
            }
        }
    }

    /// <summary>Gives every project the account can see, as <c>ldo jira projects</c> does.</summary>
    /// <param name="cancellationToken">Ends the read.</param>
    /// <returns>The projects, by key.</returns>
    /// <exception cref="ApiException">Jira would not give them.</exception>
    public async Task<IReadOnlyList<JiraProject>> ProjectsAsync(CancellationToken cancellationToken)
    {
        List<JiraProject> found = [];
        while (true)
        {
            KeyValuePair<string, string>[] page = [new("startAt", found.Count.ToString(CultureInfo.InvariantCulture)), new("maxResults", ProjectPage)];
            ApiResponse answer = await api.GetAsync(new ReadRequest(ProjectSearch, ProjectSearch, page), cancellationToken).ConfigureAwait(false);
            IReadOnlyList<JsonElement> values = JsonFields.Items(answer.Body, "values");
            found.AddRange(values.Select(project => new JiraProject(JsonFields.Text(project, "key"), JsonFields.Text(project, "id"), JsonFields.Text(project, "name"), JsonFields.Text(project, "projectTypeKey"))));
            if (values.Count == 0 || (JsonFields.Flag(answer.Body, "isLast") ?? true))
            {
                return [.. found.OrderBy(project => project.Key, StringComparer.Ordinal)];
            }
        }
    }

    /// <summary>The kinds of issue a project takes, as its page gives them, leaving out sub-tasks, which need an issue above them.</summary>
    /// <param name="project">The project's key.</param>
    /// <param name="cancellationToken">Ends the read.</param>
    /// <returns>The kinds, in the project's order.</returns>
    /// <exception cref="InputException">The project is not a key.</exception>
    /// <exception cref="ApiException">Jira would not give the project, such as one that is not there.</exception>
    public async Task<IReadOnlyList<JiraIssueType>> IssueTypesAsync(string project, CancellationToken cancellationToken)
    {
        string key = JiraQueries.RequireProject(project);
        ApiResponse answer = await api.GetAsync(new ReadRequest(ProjectTemplate, $"/rest/api/3/project/{key}"), cancellationToken).ConfigureAwait(false);
        return [.. JsonFields.Items(answer.Body, "issueTypes")
            .Where(type => JsonFields.Flag(type, "subtask") != true)
            .Select(type => new JiraIssueType(JsonFields.Text(type, "id"), JsonFields.Text(type, "name")))];
    }

    /// <summary>The fields on an issue type's create screen in a project, every page of them: what a new issue of the type can be sent with.</summary>
    /// <param name="project">The project's key.</param>
    /// <param name="issueTypeId">The issue type's ID, as <see cref="IssueTypesAsync" /> gives it.</param>
    /// <param name="cancellationToken">Ends the read.</param>
    /// <returns>The fields, in Jira's order.</returns>
    /// <exception cref="InputException">The project is not a key, or the ID not an issue type's.</exception>
    /// <exception cref="ApiException">Jira would not give them, such as to an account that can't create issues in the project.</exception>
    public async Task<IReadOnlyList<JiraField>> CreateFieldsAsync(string project, string issueTypeId, CancellationToken cancellationToken)
    {
        string key = JiraQueries.RequireProject(project);
        ArgumentNullException.ThrowIfNull(issueTypeId);
        if (issueTypeId.Length is 0 or > 18 || !issueTypeId.All(char.IsAsciiDigit))
        {
            throw new InputException(AtlassianTexts.IssueTypeIdBad.With(new TextValue("id", issueTypeId)));
        }

        string path = $"/rest/api/3/issue/createmeta/{key}/issuetypes/{issueTypeId}";
        List<JiraField> found = [];
        while (true)
        {
            KeyValuePair<string, string>[] page = [new("startAt", found.Count.ToString(CultureInfo.InvariantCulture)), new("maxResults", FieldPage)];
            ApiResponse answer = await api.GetAsync(new ReadRequest(CreateMetaTemplate, path, page), cancellationToken).ConfigureAwait(false);
            IReadOnlyList<JsonElement> fields = JsonFields.Items(answer.Body, "fields");
            found.AddRange(fields.Select(Field));
            double? total = JsonFields.Number(answer.Body, "total");
            if (fields.Count == 0 || total is null || found.Count >= total)
            {
                return found;
            }
        }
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

    /// <summary>Gives the people a search finds who can be given a project's issues: those whose name or email starts with it.</summary>
    /// <param name="project">The project's key.</param>
    /// <param name="query">The start of a name or an email.</param>
    /// <param name="cancellationToken">Ends the read.</param>
    /// <returns>The people, as Jira gives them.</returns>
    /// <exception cref="InputException">The project is not a key, or the query is not one line of text.</exception>
    /// <exception cref="ApiException">Jira would not give them.</exception>
    public async Task<IReadOnlyList<JiraPerson>> AssignableAsync(string project, string query, CancellationToken cancellationToken)
    {
        string key = JiraQueries.RequireProject(project);
        ArgumentNullException.ThrowIfNull(query);
        string text = query.Trim();
        if (text.Length == 0 || text.Any(char.IsControl))
        {
            throw new InputException(AtlassianTexts.AskPerson.With());
        }

        KeyValuePair<string, string>[] asked = [new("project", key), new("query", text), new("maxResults", People)];
        ApiResponse answer = await api.GetAsync(new ReadRequest(Assignable, Assignable, asked) { AnswerIsList = true }, cancellationToken).ConfigureAwait(false);
        IEnumerable<JsonElement> found = answer.Body.ValueKind == JsonValueKind.Array ? answer.Body.EnumerateArray() : [];
        return [.. found.Where(person => person.ValueKind == JsonValueKind.Object).Select(person => new JiraPerson(JsonFields.Text(person, "accountId"), JsonFields.Text(person, "displayName"), Optional(person, "emailAddress")) { Active = JsonFields.Flag(person, "active") ?? true })];
    }

    /// <summary>
    /// Gives the people who can be given a project's issues, page by page until a page comes back
    /// short or <see cref="MostAssignable" /> have been read. Apps and accounts that can no longer
    /// sign in are left out.
    /// </summary>
    /// <param name="project">The project's key.</param>
    /// <param name="cancellationToken">Ends the read.</param>
    /// <returns>The people, in Jira's order, and whether there may be more.</returns>
    /// <exception cref="InputException">The project is not a key.</exception>
    /// <exception cref="ApiException">Jira would not give them.</exception>
    public async Task<JiraPeople> AssignableAsync(string project, CancellationToken cancellationToken)
    {
        string key = JiraQueries.RequireProject(project);
        List<JiraPerson> found = [];
        int read = 0;
        while (read < MostAssignable)
        {
            KeyValuePair<string, string>[] asked = [new("project", key), new("startAt", read.ToString(CultureInfo.InvariantCulture)), new("maxResults", AssignablePage.ToString(CultureInfo.InvariantCulture))];
            ApiResponse answer = await api.GetAsync(new ReadRequest(Assignable, Assignable, asked) { AnswerIsList = true }, cancellationToken).ConfigureAwait(false);
            JsonElement[] page = answer.Body.ValueKind == JsonValueKind.Array ? [.. answer.Body.EnumerateArray().Where(person => person.ValueKind == JsonValueKind.Object)] : [];
            read += page.Length;

            // A person's account is atlassian; an app's is app, and a customer's of a service desk is
            // customer. An account that does not say is taken for a person.
            found.AddRange(page
                .Where(person => JsonFields.Text(person, "accountType") is "" or "atlassian" && JsonFields.Flag(person, "active") != false)
                .Select(person => new JiraPerson(JsonFields.Text(person, "accountId"), JsonFields.Text(person, "displayName"), Optional(person, "emailAddress"))));
            if (page.Length < AssignablePage)
            {
                return new JiraPeople(found, false);
            }
        }

        return new JiraPeople(found, true);
    }

    /// <summary>Gives the moves an issue can make from where it stands, as this account, each with the fields its screen will not go without.</summary>
    /// <param name="key">The issue's key.</param>
    /// <param name="cancellationToken">Ends the read.</param>
    /// <returns>The moves available.</returns>
    /// <exception cref="InputException">It is not an issue key.</exception>
    /// <exception cref="ApiException">Jira would not give them.</exception>
    public async Task<IReadOnlyList<JiraTransition>> TransitionsAsync(string key, CancellationToken cancellationToken)
    {
        string path = $"/rest/api/3/issue/{IssueKeys.Require(key)}/transitions";
        ApiResponse answer = await api.GetAsync(new ReadRequest(IssueTemplate + "/transitions", path, [new("expand", "transitions.fields")]), cancellationToken).ConfigureAwait(false);
        return [.. JsonFields.Items(answer.Body, "transitions").Where(move => JsonFields.Flag(move, "isAvailable") != false).Select(Transition)];
    }

    // Gives an issue to someone, or to nobody with an empty account.
    internal Task<ApiResponse> AssignAsync(string key, string accountId, WritePermit permit) =>
        api.WriteAsync(new WriteRequest(HttpMethod.Put, IssueTemplate + "/assignee", $"/rest/api/3/issue/{IssueKeys.Require(key)}/assignee", Json(json =>
        {
            if (accountId.Length == 0)
            {
                json.WriteNull("accountId");
            }
            else
            {
                json.WriteString("accountId", accountId);
            }
        }), emptyAnswerAllowed: true), permit);

    // Each label is its own operation, so a label someone else adds meanwhile is kept.
    internal Task<ApiResponse> LabelAsync(string key, IReadOnlyList<string> removed, IReadOnlyList<string> added, WritePermit permit) =>
        api.WriteAsync(new WriteRequest(HttpMethod.Put, IssueTemplate, $"/rest/api/3/issue/{IssueKeys.Require(key)}", Json(json =>
        {
            json.WriteStartObject("update");
            json.WriteStartArray("labels");
            foreach (string label in removed)
            {
                json.WriteStartObject();
                json.WriteString("remove", label);
                json.WriteEndObject();
            }

            foreach (string label in added)
            {
                json.WriteStartObject();
                json.WriteString("add", label);
                json.WriteEndObject();
            }

            json.WriteEndArray();
            json.WriteEndObject();
        }), emptyAnswerAllowed: true), permit);

    // Takes a transition by its id.
    internal Task<ApiResponse> TransitionAsync(string key, string transitionId, WritePermit permit) =>
        api.WriteAsync(new WriteRequest(HttpMethod.Post, IssueTemplate + "/transitions", $"/rest/api/3/issue/{IssueKeys.Require(key)}/transitions", Json(json =>
        {
            json.WriteStartObject("transition");
            json.WriteString("id", transitionId);
            json.WriteEndObject();
        }), emptyAnswerAllowed: true), permit);

    /// <summary>Adds a comment to an issue: sent once, never again on a timeout, since a second would be a second comment.</summary>
    /// <param name="key">The issue's key.</param>
    /// <param name="body">The comment, checked (<see cref="JiraComments.Clean"/>, <see cref="JiraComments.Checked"/>).</param>
    /// <param name="permit">Leave to send it.</param>
    /// <returns>Jira's answer: the comment made.</returns>
    internal Task<ApiResponse> AddCommentAsync(string key, AdfDocument body, WritePermit permit)
    {
        ArrayBufferWriter<byte> buffer = new();
        using (Utf8JsonWriter json = new(buffer))
        {
            json.WriteStartObject();
            body.Write(json, "body");
            json.WriteEndObject();
        }

        WriteRequest request = new(HttpMethod.Post, CommentTemplate, $"/rest/api/3/issue/{IssueKeys.Require(key)}/comment", buffer.WrittenMemory);
        return api.WriteAsync(request, permit);
    }

    /// <summary>Raises an issue: a POST, sent once.</summary>
    /// <param name="change">The issue, as planned.</param>
    /// <param name="permit">Leave to send it.</param>
    /// <returns>Jira's answer: the issue's id and key.</returns>
    internal Task<ApiResponse> CreateIssueAsync(JiraIssueChange change, WritePermit permit) =>
        api.WriteAsync(new WriteRequest(HttpMethod.Post, NewIssue, NewIssue, Json(json =>
        {
            json.WriteStartObject("fields");
            json.WriteStartObject("project");
            json.WriteString("key", change.Project);
            json.WriteEndObject();
            json.WriteStartObject("issuetype");
            json.WriteString("id", change.Type.Id);
            json.WriteEndObject();
            json.WriteString("summary", change.Summary);

            // A field left out is the project's to fill: no description, priority or assignee is
            // sent unless the step gives one. Unassigned is a null assignee.
            if (change.Text.Length > 0)
            {
                change.Body.Write(json, "description");
            }

            if (change.Priority is { } priority)
            {
                json.WriteStartObject("priority");
                json.WriteString("id", priority.Id);
                json.WriteEndObject();
            }

            if (change.Assignee is { IsNobody: true })
            {
                json.WriteNull("assignee");
            }
            else if (change.Assignee is { } assignee)
            {
                json.WriteStartObject("assignee");
                json.WriteString("accountId", assignee.AccountId);
                json.WriteEndObject();
            }

            json.WriteStartArray("labels");
            foreach (string label in change.Labels)
            {
                json.WriteStringValue(label);
            }

            json.WriteEndArray();
            json.WriteEndObject();
        })), permit);

    private static JiraTransition Transition(JsonElement move)
    {
        JsonElement screen = JsonFields.Mapping(move, "fields");
        List<string> needs = [];
        if (screen.ValueKind == JsonValueKind.Object)
        {
            foreach (JsonProperty field in screen.EnumerateObject().Where(field => JsonFields.Flag(field.Value, "required") == true && JsonFields.Flag(field.Value, "hasDefaultValue") != true))
            {
                string name = JsonFields.Text(field.Value, "name");
                needs.Add(name.Length > 0 ? name : field.Name);
            }
        }

        return new JiraTransition(JsonFields.Text(move, "id"), JsonFields.Text(move, "name"), JsonFields.Text(JsonFields.Mapping(move, "to"), "name"), needs);
    }

    // A field of a create screen. A choice is named by name, or by value for a custom field's.
    private static JiraField Field(JsonElement field)
    {
        string id = JsonFields.Text(field, "fieldId") is { Length: > 0 } fieldId ? fieldId : JsonFields.Text(field, "key");
        JiraFieldValue fallback = Choice(JsonFields.Mapping(field, "defaultValue"));
        return new JiraField(
            id,
            JsonFields.Text(field, "name"),
            JsonFields.Flag(field, "required") ?? false,
            JsonFields.Flag(field, "hasDefaultValue") ?? false,
            JsonFields.Text(JsonFields.Mapping(field, "schema"), "type"),
            [.. JsonFields.Items(field, "allowedValues").Where(choice => choice.ValueKind == JsonValueKind.Object).Select(Choice)])
        {
            Default = fallback.Name.Length > 0 ? fallback : null,
        };
    }

    private static JiraFieldValue Choice(JsonElement choice) =>
        new(JsonFields.Text(choice, "id"), JsonFields.Text(choice, "name") is { Length: > 0 } name ? name : JsonFields.Text(choice, "value"));

    // A request's JSON body, an object holding what the writer puts in it.
    private static ReadOnlyMemory<byte> Json(Action<Utf8JsonWriter> write)
    {
        ArrayBufferWriter<byte> buffer = new();
        using (Utf8JsonWriter json = new(buffer))
        {
            json.WriteStartObject();
            write(json);
            json.WriteEndObject();
        }

        return buffer.WrittenMemory;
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
            JsonFields.When(fields, "updated"))
        {
            StatusCategory = JsonFields.Text(category, "key"),
            Type = JsonFields.Text(JsonFields.Mapping(fields, "issuetype"), "name"),
            Priority = JsonFields.Text(JsonFields.Mapping(fields, "priority"), "name"),
            Reporter = Optional(JsonFields.Mapping(fields, "reporter"), "displayName"),
            AssigneeId = Optional(assignee, "accountId"),
            Project = JsonFields.Text(JsonFields.Mapping(fields, "project"), "key"),
            Labels = [.. JsonFields.Items(fields, "labels").Where(label => label.ValueKind == JsonValueKind.String).Select(label => label.GetString() ?? string.Empty)],
            Created = JsonFields.When(fields, "created"),
        };
    }

    private static string? Optional(JsonElement item, string name) => JsonFields.Text(item, name) is { Length: > 0 } text ? text : null;
}
