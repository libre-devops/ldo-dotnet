using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using LibreDevOps.Ldo.Demo.Network;

namespace LibreDevOps.Ldo.Demo.Jira;

/// <summary>
/// A made-up Jira Cloud site: it answers who the token reads as and reads its issues, as Jira's
/// REST API version 3 does. It takes only its own made-up token, so the demo can show a token
/// being refused too.
/// </summary>
/// <param name="clock">Tells the time, for when an issue changed.</param>
public sealed partial class DemoJiraSite(TimeProvider clock)
{
    /// <summary>The site's host.</summary>
    public const string Host = "contoso-demo.atlassian.net";

    /// <summary>The made-up account's email.</summary>
    public const string Email = "avery.quinn@contoso.example";

    /// <summary>The only API token the site takes. Nothing in it is real.</summary>
    public const string Token = "demo-token-not-real";

    /// <summary>The issue the daily checks record in.</summary>
    public const string ChecksIssue = "SOC-1042";

    private const string AccountId = DemoJiraPeople.AveryId;
    private const string Person = "Avery Quinn";
    private const int PageSize = 50;

    private readonly Dictionary<string, List<JsonNode>> said = new(StringComparer.Ordinal);
    private int expiredReads = 2;

    // The made-up site's issues: two projects, the runbook's issue first, and a little of everything a search shows.
    private readonly Dictionary<string, DemoIssue> issues = new DemoIssue[]
    {
        new(ChecksIssue, "Windows 11 daily checks: findings", "In Progress", "indeterminate", "Task", "Medium", Person, Person, ["daily-checks", "windows"], 40, 3),
        new("SOC-1001", "Onboard the new hunting workspace", "Done", "done", "Story", "High", Person, "Robin Shaw", ["sentinel"], 90, 300),
        new("SOC-1051", "Phishing campaign against finance: contain and report", "In Progress", "indeterminate", "Incident", "Highest", "Sam Patel", Person, ["phishing", "finance"], 2, 1),
        new("SOC-1050", "Renew the Defender API client secret before it ends", "To Do", "new", "Task", "High", null, Person, ["expiry"], 3, 5),
        new("SOC-1049", "Tune the impossible travel detection", "To Do", "new", "Task", "Low", Person, "Sam Patel", ["detections"], 8, 30),
        new("SOC-1047", "Review Conditional Access changes from last week", "In Review", "indeterminate", "Task", "Medium", "Robin Shaw", Person, ["conditional-access"], 6, 20),
        new("SOC-1040", "Quarterly access review for admins", "Done", "done", "Task", "Medium", Person, "Robin Shaw", ["pim"], 50, 200),
        new("OPS-212", "Patch Tuesday: pilot ring reboots", "In Progress", "indeterminate", "Change", "Medium", "Jordan Lee", "Jordan Lee", ["patching"], 1, 6),
        new("OPS-210", "Laptop for the new starter in HR", "To Do", "new", "Service request", "Low", null, "Casey Morgan", [], 4, 50),
        new("OPS-205", "Printer on floor 3 drops off the network", "Done", "done", "Incident", "Low", "Jordan Lee", "Casey Morgan", ["printers"], 20, 100),
    }.ToDictionary(issue => issue.Key, StringComparer.Ordinal);

    // The kinds of issue each project takes.
    private static readonly (string Id, string Name, bool Subtask)[] IssueTypes =
    [
        ("10001", "Task", false),
        ("10002", "Bug", false),
        ("10003", "Story", false),
        ("10004", "Incident", false),
        ("10005", "Sub-task", true),
    ];

    // The issues raised while it ran, oldest first.
    private readonly List<string> raised = [];

    // The priorities every issue type takes, in Jira's order.
    private static readonly (string Id, string Name)[] Priorities = [("1", "Highest"), ("2", "High"), ("3", "Medium"), ("4", "Low"), ("5", "Lowest")];

    private static readonly (string Key, string Id, string Name, string Type)[] Projects =
    [
        ("OPS", "10001", "IT Operations", "service_desk"),
        ("SOC", "10000", "Security Operations", "software"),
    ];

    internal DemoAnswer? Answer(HttpMethod method, Uri url, string? authorization, string? body)
    {
        if (url.Host != Host)
        {
            return null;
        }

        if (authorization != "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes($"{Email}:{Token}")))
        {
            return Refusal(401, "Client must be authenticated to access this resource.");
        }

        if (method == HttpMethod.Get && url.AbsolutePath == "/rest/api/3/myself")
        {
            return new DemoAnswer(200, new JsonObject { ["accountId"] = AccountId, ["displayName"] = Person, ["emailAddress"] = Email, ["active"] = true }.ToJsonString());
        }

        if (CommentsPath().Match(url.AbsolutePath) is { Success: true } comments)
        {
            string key = comments.Groups[1].Value;
            return method == HttpMethod.Get ? Comments(key, url.Query)
                : method == HttpMethod.Post ? AddComment(key, body)
                : null;
        }

        if (method == HttpMethod.Get && url.AbsolutePath == "/rest/api/3/user/assignable/search")
        {
            Dictionary<string, string> asked = FixtureReplies.QueryOf(url);
            string project = asked.GetValueOrDefault("project", string.Empty);
            string query = asked.GetValueOrDefault("query", string.Empty);

            // With no search, everyone who can be given the project's issues, a page at a time.
            IEnumerable<DemoPerson> people = query.Length > 0
                ? DemoJiraPeople.Assignable(project, query)
                : DemoJiraPeople.Assignable(project).Skip(Number(asked, "startAt", 0, 0, int.MaxValue)).Take(Number(asked, "maxResults", 50, 1, 1000));
            return new DemoAnswer(200, new JsonArray([.. people.Select(person => (JsonNode)DemoJiraPeople.Json(person))]).ToJsonString());
        }

        if (method == HttpMethod.Get && CreateMetaPath().Match(url.AbsolutePath) is { Success: true } meta)
        {
            return CreateFields(meta.Groups[1].Value, meta.Groups[2].Value, FixtureReplies.QueryOf(url));
        }

        if (TransitionsPath().Match(url.AbsolutePath) is { Success: true } transitions)
        {
            string key = transitions.Groups[1].Value;
            return method == HttpMethod.Get ? Transitions(key)
                : method == HttpMethod.Post ? Move(key, body)
                : null;
        }

        if (method == HttpMethod.Put && AssigneePath().Match(url.AbsolutePath) is { Success: true } assignee)
        {
            return Assign(assignee.Groups[1].Value, body);
        }

        if (method == HttpMethod.Put && IssuePath().Match(url.AbsolutePath) is { Success: true } edited)
        {
            return Label(edited.Groups[1].Value, body);
        }

        if (method == HttpMethod.Get && url.AbsolutePath == "/rest/api/3/search/jql")
        {
            return Search(FixtureReplies.QueryOf(url));
        }

        if (method == HttpMethod.Get && ProjectPath().Match(url.AbsolutePath) is { Success: true } projectPage)
        {
            return Project(projectPage.Groups[1].Value);
        }

        if (method == HttpMethod.Post && url.AbsolutePath == "/rest/api/3/issue")
        {
            return Raise(body);
        }

        if (method == HttpMethod.Get && url.AbsolutePath == "/rest/api/3/project/search")
        {
            return new DemoAnswer(200, new JsonObject
            {
                ["values"] = new JsonArray([.. Projects.Select(project => (JsonNode)new JsonObject { ["key"] = project.Key, ["id"] = project.Id, ["name"] = project.Name, ["projectTypeKey"] = project.Type })]),
                ["isLast"] = true,
            }.ToJsonString());
        }

        return method == HttpMethod.Get && IssuePath().Match(url.AbsolutePath) is { Success: true } match
            ? Issue(match.Groups[1].Value)
            : null;
    }

    /// <summary>The comments on an issue, as Jira's adf documents, oldest first.</summary>
    /// <param name="key">The issue's key.</param>
    /// <returns>Each comment's body.</returns>
    public IReadOnlyList<string> CommentsOn(string key)
    {
        lock (said)
        {
            return said.TryGetValue(key, out List<JsonNode>? found) ? [.. found.Select(node => node.ToJsonString())] : [];
        }
    }

    private DemoAnswer Comments(string key, string query)
    {
        if (!issues.ContainsKey(key))
        {
            return Refusal(404, "Issue does not exist or you do not have permission to see it.");
        }

        // The first read of the runbook's issue's comments is refused, twice since a refused token is
        // sent once more, as a token that has run out would be: the record step fails the first time
        // and works when run again. Other issues are read as they are, so a change elsewhere works.
        if (key == ChecksIssue && Interlocked.Decrement(ref expiredReads) >= 0)
        {
            return Refusal(401, "Client must be authenticated to access this resource.");
        }

        int startAt = StartAt().Match(query) is { Success: true } start ? int.Parse(start.Groups[1].Value, CultureInfo.InvariantCulture) : 0;
        JsonArray page = [];
        int total;
        lock (said)
        {
            List<JsonNode> found = said.TryGetValue(key, out List<JsonNode>? list) ? list : [];
            total = found.Count;
            foreach ((JsonNode comment, int index) in found.Select((comment, index) => (comment, index)).Skip(startAt).Take(PageSize))
            {
                page.Add(new JsonObject { ["id"] = (10000 + index).ToString(CultureInfo.InvariantCulture), ["body"] = comment.DeepClone() });
            }
        }

        return new DemoAnswer(200, new JsonObject { ["startAt"] = startAt, ["maxResults"] = PageSize, ["total"] = total, ["comments"] = page }.ToJsonString());
    }

    private DemoAnswer AddComment(string key, string? body)
    {
        if (!issues.ContainsKey(key))
        {
            return Refusal(404, "Issue does not exist or you do not have permission to see it.");
        }

        if (Document(body) is not { } document)
        {
            return new DemoAnswer(400, new JsonObject { ["errorMessages"] = new JsonArray(), ["errors"] = new JsonObject { ["comment"] = "Comment body can not be empty!" } }.ToJsonString());
        }

        int id;
        lock (said)
        {
            if (!said.TryGetValue(key, out List<JsonNode>? found))
            {
                found = [];
                said[key] = found;
            }

            found.Add(document.DeepClone());
            id = 10000 + found.Count - 1;
        }

        return new DemoAnswer(201, new JsonObject { ["id"] = id.ToString(CultureInfo.InvariantCulture), ["body"] = document.DeepClone() }.ToJsonString());
    }

    // A project's page, with the kinds of issue it takes: a sub-task among them, as Jira gives one.
    private static DemoAnswer Project(string key) =>
        Projects.FirstOrDefault(project => project.Key == key) is { Key: not null } found
            ? new DemoAnswer(200, new JsonObject
            {
                ["key"] = found.Key,
                ["id"] = found.Id,
                ["name"] = found.Name,
                ["issueTypes"] = new JsonArray([.. IssueTypes.Select(type => (JsonNode)new JsonObject { ["id"] = type.Id, ["name"] = type.Name, ["subtask"] = type.Subtask })]),
            }.ToJsonString())
            : Refusal(404, $"No project could be found with key '{key}'.");

    /// <summary>The description an issue raised while it ran was sent with, as Jira's adf document; null for none.</summary>
    /// <param name="key">The issue's key.</param>
    /// <returns>The document, or null.</returns>
    public string? DescriptionOf(string key)
    {
        lock (issues)
        {
            return issues.GetValueOrDefault(key)?.Description;
        }
    }

    // An issue type's create screen: what each field is, whether it must be given, and a priority's
    // choices. SOC's Incident requires a team, which a runbook can't set, so a step that picks it can
    // be seen refused; a sub-task requires the issue above it.
    private static DemoAnswer CreateFields(string project, string typeId, Dictionary<string, string> query)
    {
        if (Projects.All(known => known.Key != project))
        {
            return Refusal(404, $"No project could be found with key '{project}'.");
        }

        if (IssueTypes.All(type => type.Id != typeId))
        {
            return Refusal(404, "The issue type selected is invalid.");
        }

        string name = IssueTypes.Single(type => type.Id == typeId).Name;
        List<JsonObject> fields =
        [
            Field("summary", "Summary", required: true, hasDefault: false, "string"),
            Field("issuetype", "Issue Type", required: true, hasDefault: false, "issuetype"),
            Field("project", "Project", required: true, hasDefault: false, "project"),
            Field("description", "Description", required: false, hasDefault: false, "string"),
            Field("assignee", "Assignee", required: false, hasDefault: false, "user"),
            Field("labels", "Labels", required: false, hasDefault: false, "array"),
            Priority(),
            Field("duedate", "Due date", required: false, hasDefault: false, "date"),
            Field("parent", "Parent", required: name == "Sub-task", hasDefault: false, "issuelink"),
            Field("reporter", "Reporter", required: true, hasDefault: true, "user"),
            Field("customfield_10021", "Flagged", required: false, hasDefault: false, "array"),
        ];
        if (project == "SOC" && name == "Incident")
        {
            fields.Add(Field("customfield_10001", "Team", required: true, hasDefault: false, "team"));
        }

        int start = Number(query, "startAt", 0, 0, int.MaxValue);
        int size = Number(query, "maxResults", 50, 1, 200);
        return new DemoAnswer(200, new JsonObject
        {
            ["maxResults"] = size,
            ["startAt"] = start,
            ["total"] = fields.Count,
            ["fields"] = new JsonArray([.. fields.Skip(start).Take(size)]),
        }.ToJsonString());
    }

    private static JsonObject Field(string id, string name, bool required, bool hasDefault, string type) => new()
    {
        ["required"] = required,
        ["schema"] = new JsonObject { ["type"] = type, ["system"] = id },
        ["name"] = name,
        ["key"] = id,
        ["hasDefaultValue"] = hasDefault,
        ["operations"] = new JsonArray("set"),
        ["fieldId"] = id,
    };

    // Jira's own five priorities, Medium the default.
    private static JsonObject Priority()
    {
        JsonObject field = Field("priority", "Priority", required: false, hasDefault: true, "priority");
        field["allowedValues"] = new JsonArray([.. Priorities.Select(priority => (JsonNode)PriorityJson(priority.Id, priority.Name))]);
        field["defaultValue"] = PriorityJson("3", "Medium");
        return field;
    }

    private static JsonObject PriorityJson(string id, string name) =>
        new() { ["self"] = $"https://{Host}/rest/api/3/priority/{id}", ["name"] = name, ["id"] = id };

    // A number in a request's query, within bounds; the default when it isn't there or isn't one.
    private static int Number(Dictionary<string, string> query, string name, int otherwise, int least, int most) =>
        int.TryParse(query.GetValueOrDefault(name, string.Empty), NumberStyles.None, CultureInfo.InvariantCulture, out int number) ? Math.Clamp(number, least, most) : otherwise;

    /// <summary>The issues raised on the site while it ran, by key, oldest first.</summary>
    /// <returns>Each issue's key and summary.</returns>
    public IReadOnlyList<(string Key, string Summary, IReadOnlyList<string> Labels)> Raised()
    {
        lock (issues)
        {
            return [.. raised.Select(key => (key, issues[key].Summary, issues[key].Labels))];
        }
    }

    // A new issue in the SOC project. The account may not raise issues in OPS, as it may not edit
    // them, so a refusal can be seen there too. A description, a priority and an assignee may be
    // left out, for the project's own: Medium, and nobody.
    private DemoAnswer Raise(string? body)
    {
        JsonObject? fields = Body(body)?["fields"] as JsonObject;
        string project = fields?["project"]?["key"]?.GetValue<string>() ?? string.Empty;
        string typeId = fields?["issuetype"]?["id"]?.GetValue<string>() ?? string.Empty;
        string summary = fields?["summary"]?.GetValue<string>() ?? string.Empty;
        if (project == "OPS")
        {
            return Refusal(403, "You do not have permission to create issues in this project.");
        }

        if (fields is null || project != "SOC" || IssueTypes.All(type => type.Id != typeId || type.Subtask) || summary.Trim().Length == 0
            || (fields.TryGetPropertyValue("description", out JsonNode? description) && (description as JsonObject)?["type"]?.ToString() != "doc"))
        {
            return Invalid("summary", "The issue could not be created as given.");
        }

        string type = IssueTypes.Single(each => each.Id == typeId).Name;
        if (type == "Incident" && fields["customfield_10001"] is null)
        {
            return Invalid("customfield_10001", "Team is required.");
        }

        string priority = "Medium";
        if (fields["priority"] is JsonNode asked)
        {
            string id = (asked as JsonObject)?["id"]?.ToString() ?? string.Empty;
            if (Priorities.All(each => each.Id != id))
            {
                return Invalid("priority", "The priority selected is invalid.");
            }

            priority = Priorities.Single(each => each.Id == id).Name;
        }

        // An assignee of null is nobody; one given must be someone who can be given SOC's issues.
        string? assignee = null;
        if (fields["assignee"] is JsonNode given)
        {
            string accountId = (given as JsonObject)?["accountId"]?.ToString() ?? string.Empty;
            if (DemoJiraPeople.WithId(accountId) is not { Active: true, AccountType: "atlassian" } person || !person.Projects.Contains(project, StringComparer.Ordinal))
            {
                return Invalid("assignee", $"User '{accountId}' cannot be assigned issues.");
            }

            assignee = person.Name;
        }

        string[] labels = [.. fields["labels"]?.AsArray().Select(label => label?.GetValue<string>() ?? string.Empty) ?? []];
        lock (issues)
        {
            int number = issues.Keys.Where(key => key.StartsWith("SOC-", StringComparison.Ordinal)).Max(key => int.Parse(key[4..], CultureInfo.InvariantCulture)) + 1;
            string key = string.Create(CultureInfo.InvariantCulture, $"SOC-{number}");
            issues[key] = new DemoIssue(key, summary, "To Do", "new", type, priority, assignee, Person, labels, 0, 0)
            {
                ChangedAt = clock.GetUtcNow(),
                Description = fields["description"]?.ToJsonString(),
            };
            raised.Add(key);
            return new DemoAnswer(201, new JsonObject { ["id"] = (20000 + number).ToString(CultureInfo.InvariantCulture), ["key"] = key, ["self"] = $"https://{Host}/rest/api/3/issue/{20000 + number}" }.ToJsonString());
        }
    }

    private DemoAnswer Issue(string key) =>
        Find(key) is { } issue
            ? new DemoAnswer(200, Json(issue).ToJsonString())
            : Missing();

    private DemoIssue? Find(string key)
    {
        lock (issues)
        {
            return issues.GetValueOrDefault(key);
        }
    }

    // Makes a change to an issue, which changed it now: what the change gives, or why it is refused.
    private DemoAnswer Change(string key, Func<DemoIssue, (DemoIssue? Changed, DemoAnswer? Refused)> change)
    {
        lock (issues)
        {
            if (!issues.TryGetValue(key, out DemoIssue? issue))
            {
                return Missing();
            }

            (DemoIssue? changed, DemoAnswer? refused) = change(issue);
            if (refused is not null)
            {
                return refused;
            }

            issues[key] = changed! with { ChangedAt = clock.GetUtcNow() };
            return new DemoAnswer(204, string.Empty);
        }
    }

    private DemoAnswer Transitions(string key) =>
        Find(key) is { } issue
            ? new DemoAnswer(200, new JsonObject { ["transitions"] = new JsonArray([.. DemoJiraPeople.From(issue.Status).Select(move => (JsonNode)DemoJiraPeople.Json(move))]) }.ToJsonString())
            : Missing();

    // Takes a transition: one the issue has from where it stands, with a resolution when its screen needs one.
    private DemoAnswer Move(string key, string? body) => Change(key, issue =>
    {
        JsonObject? request = Body(body);
        string id = request?["transition"]?["id"]?.GetValue<string>() ?? string.Empty;
        (string Id, string Name, string To, bool NeedsResolution)[] moves = DemoJiraPeople.From(issue.Status);
        if (!moves.Any(move => move.Id == id))
        {
            return (null, Refusal(400, $"Transition id '{id}' is not valid for this issue."));
        }

        (string _, string _, string to, bool needsResolution) = moves.First(move => move.Id == id);
        return needsResolution && request?["fields"]?["resolution"] is null
            ? (null, new DemoAnswer(400, new JsonObject { ["errorMessages"] = new JsonArray(), ["errors"] = new JsonObject { ["resolution"] = "Resolution is required." } }.ToJsonString()))
            : (issue with { Status = to, Category = DemoJiraPeople.Category(to) }, null);
    });

    // Gives an issue to someone who can be given the project's issues, or to nobody.
    private DemoAnswer Assign(string key, string? body) => Change(key, issue =>
    {
        JsonNode? account = Body(body)?["accountId"];
        if (account is null)
        {
            return (issue with { Assignee = null }, null);
        }

        string id = account.GetValue<string>();
        string project = issue.Key.Split('-')[0];
        return DemoJiraPeople.WithId(id) is { Active: true } person && person.Projects.Contains(project, StringComparer.Ordinal)
            ? (issue with { Assignee = person.Name }, null)
            : (null, new DemoAnswer(400, new JsonObject { ["errorMessages"] = new JsonArray(), ["errors"] = new JsonObject { ["assignee"] = $"User '{id}' cannot be assigned issues." } }.ToJsonString()));
    });

    // Adds and takes away labels, each on its own. The account may not edit the OPS project's
    // issues, so that a refusal for want of a project's permission can be seen.
    private DemoAnswer Label(string key, string? body) => Change(key, issue =>
    {
        if (issue.Key.StartsWith("OPS-", StringComparison.Ordinal))
        {
            return (null, Refusal(403, "You do not have permission to edit issues in this project."));
        }

        List<string> labels = [.. issue.Labels];
        foreach (JsonNode? operation in Body(body)?["update"]?["labels"]?.AsArray() ?? [])
        {
            if (operation?["remove"]?.GetValue<string>() is { } removed)
            {
                labels.Remove(removed);
            }

            if (operation?["add"]?.GetValue<string>() is { } added && !labels.Contains(added))
            {
                labels.Add(added);
            }
        }

        return (issue with { Labels = labels }, null);
    });

    private static DemoAnswer Missing() => Refusal(404, "Issue does not exist or you do not have permission to see it.");

    private static DemoAnswer Invalid(string field, string message) =>
        new(400, new JsonObject { ["errorMessages"] = new JsonArray(), ["errors"] = new JsonObject { [field] = message } }.ToJsonString());

    private static JsonObject? Body(string? body)
    {
        try
        {
            return body is null ? null : JsonNode.Parse(body) as JsonObject;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    // A search, as the made-up site reads JQL: clauses joined by AND, on a project, a status category, the
    // assignee being the caller, or a label; newest change first. A clause it cannot read is refused as Jira
    // refuses a field it does not have.
    private DemoAnswer Search(Dictionary<string, string> query)
    {
        string jql = query.GetValueOrDefault("jql", string.Empty).Trim();
        if (jql.Length == 0)
        {
            return Refusal(400, "Unbounded JQL queries are not allowed here. Please add a search restriction to your query.");
        }

        string where = OrderBy().Split(jql)[0];
        IEnumerable<DemoIssue> found;
        lock (issues)
        {
            found = [.. issues.Values];
        }

        foreach (string clause in And().Split(where).Select(clause => clause.Trim()).Where(clause => clause.Length > 0))
        {
            if (Clause().Match(clause) is not { Success: true } match)
            {
                return Refusal(400, $"Error in the JQL Query: Expecting operator but got '{clause}'.");
            }

            string field = match.Groups["field"].Value.ToUpperInvariant();
            bool not = match.Groups["op"].Value == "!=";
            string value = match.Groups["value"].Value.Trim('"');
            Func<DemoIssue, bool>? test = field switch
            {
                "PROJECT" => issue => string.Equals(issue.Key.Split('-')[0], value, StringComparison.OrdinalIgnoreCase),
                "STATUSCATEGORY" => issue => string.Equals(Category(issue.Category), value, StringComparison.OrdinalIgnoreCase),
                "STATUS" => issue => string.Equals(issue.Status, value, StringComparison.OrdinalIgnoreCase),
                "ASSIGNEE" when value.Equals("currentUser()", StringComparison.OrdinalIgnoreCase) => issue => issue.Assignee == Person,
                "ASSIGNEE" when value.Equals("EMPTY", StringComparison.OrdinalIgnoreCase) => issue => issue.Assignee is null,
                "LABELS" => issue => issue.Labels.Contains(value, StringComparer.OrdinalIgnoreCase),
                _ => null,
            };
            if (test is null)
            {
                return Refusal(400, $"Field '{match.Groups["field"].Value}' does not exist or you do not have permission to view it.");
            }

            found = [.. found.Where(issue => test(issue) != not)];
        }

        DateTimeOffset now = clock.GetUtcNow();
        List<DemoIssue> ordered = [.. found.OrderByDescending(issue => issue.Updated(now)).ThenBy(issue => issue.Key, StringComparer.Ordinal)];
        int start = int.TryParse(query.GetValueOrDefault("nextPageToken", "0"), NumberStyles.None, CultureInfo.InvariantCulture, out int token) ? token : 0;
        int size = int.TryParse(query.GetValueOrDefault("maxResults", "50"), NumberStyles.None, CultureInfo.InvariantCulture, out int asked) ? Math.Clamp(asked, 1, 100) : 50;
        List<DemoIssue> page = [.. ordered.Skip(start).Take(size)];
        bool last = start + page.Count >= ordered.Count;
        JsonObject answer = new() { ["issues"] = new JsonArray([.. page.Select(issue => (JsonNode)Json(issue))]), ["isLast"] = last };
        if (!last)
        {
            answer["nextPageToken"] = (start + page.Count).ToString(CultureInfo.InvariantCulture);
        }

        return new DemoAnswer(200, answer.ToJsonString());
    }

    private static string Category(string key) => key switch
    {
        "new" => "To Do",
        "indeterminate" => "In Progress",
        _ => "Done",
    };

    private JsonObject Json(DemoIssue issue)
    {
        DateTimeOffset now = clock.GetUtcNow();
        string project = issue.Key.Split('-')[0];
        JsonObject fields = new()
        {
            ["summary"] = issue.Summary,
            ["status"] = new JsonObject { ["name"] = issue.Status, ["statusCategory"] = new JsonObject { ["key"] = issue.Category } },
            ["issuetype"] = new JsonObject { ["name"] = issue.Type },
            ["priority"] = new JsonObject { ["name"] = issue.Priority },
            ["assignee"] = DemoJiraPeople.Named(issue.Assignee) is { } assignee ? new JsonObject { ["accountId"] = assignee.AccountId, ["displayName"] = assignee.Name } : null,
            ["reporter"] = new JsonObject { ["displayName"] = issue.Reporter },
            ["project"] = new JsonObject { ["key"] = project, ["name"] = Projects.Single(known => known.Key == project).Name },
            ["labels"] = new JsonArray([.. issue.Labels.Select(label => (JsonNode)JsonValue.Create(label))]),
            ["created"] = Written(now.AddDays(-issue.CreatedDaysAgo)),
            ["updated"] = Written(issue.Updated(now)),
        };
        // A made-up id, the same each run: a string's hash code is not.
        int number = int.Parse(issue.Key.Split('-')[1], CultureInfo.InvariantCulture);
        string id = ((project == "SOC" ? 20000 : 30000) + number).ToString(CultureInfo.InvariantCulture);
        return new JsonObject { ["id"] = id, ["key"] = issue.Key, ["fields"] = fields };
    }

    private static string Written(DateTimeOffset time) => time.ToString("yyyy-MM-dd'T'HH:mm:ss.fffzzz", CultureInfo.InvariantCulture);

    // The comment's document, or null for a body that holds none.
    private static JsonObject? Document(string? body)
    {
        try
        {
            return body is not null
                && JsonNode.Parse(body) is JsonObject request
                && request["body"] is JsonObject document
                && document["type"] is JsonValue type
                && type.TryGetValue(out string? kind)
                && kind == "doc"
                ? document
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static DemoAnswer Refusal(int status, string message) =>
        new(status, new JsonObject { ["errorMessages"] = new JsonArray(message), ["errors"] = new JsonObject() }.ToJsonString());

    [GeneratedRegex("^/rest/api/3/issue/([A-Z][A-Z0-9_]*-[0-9]+)/transitions\\z")]
    private static partial Regex TransitionsPath();

    [GeneratedRegex("^/rest/api/3/issue/([A-Z][A-Z0-9_]*-[0-9]+)/assignee\\z")]
    private static partial Regex AssigneePath();

    [GeneratedRegex("\\s+ORDER\\s+BY\\s+", RegexOptions.IgnoreCase)]
    private static partial Regex OrderBy();

    [GeneratedRegex("\\s+AND\\s+", RegexOptions.IgnoreCase)]
    private static partial Regex And();

    [GeneratedRegex("^(?<field>[A-Za-z]+)\\s*(?<op>!=|=)\\s*(?<value>\"[^\"]*\"|[^\\s]+)\\z")]
    private static partial Regex Clause();

    [GeneratedRegex("^/rest/api/3/issue/([A-Z][A-Z0-9_]*-[0-9]+)\\z")]
    private static partial Regex IssuePath();

    [GeneratedRegex("^/rest/api/3/project/([A-Z][A-Z0-9_]*)\\z")]
    private static partial Regex ProjectPath();

    [GeneratedRegex("^/rest/api/3/issue/([A-Z][A-Z0-9_]*-[0-9]+)/comment\\z")]
    private static partial Regex CommentsPath();

    [GeneratedRegex("[?&]startAt=([0-9]{1,6})(?:&|\\z)")]
    private static partial Regex StartAt();

    [GeneratedRegex("^/rest/api/3/issue/createmeta/([A-Z][A-Z0-9_]*)/issuetypes/([0-9]+)\\z")]
    private static partial Regex CreateMetaPath();
}
