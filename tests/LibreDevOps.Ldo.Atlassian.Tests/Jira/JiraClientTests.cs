using System.Net;
using System.Text;
using LibreDevOps.Ldo.Atlassian.Jira;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Secrets;
using LibreDevOps.Ldo.Testing.Http;

namespace LibreDevOps.Ldo.Atlassian.Tests.Jira;

[TestClass]
public sealed class JiraClientTests : IDisposable
{
    private readonly FakeTransport network = new();

    // The fields every read asks for, as ldo's own Jira commands ask, escaped as in a URL.
    private const string Fields = "summary%2Cstatus%2Cissuetype%2Cpriority%2Cassignee%2Creporter%2Ccreated%2Cupdated%2Clabels%2Cproject";

    public void Dispose() => network.Dispose();

    [TestMethod]
    public async Task Myself_asks_the_site_with_the_email_and_token_as_basic()
    {
        network.Answer(HttpStatusCode.OK, """{"accountId":"5b10a2844c20165700ede21g","displayName":"Ada Fraser","emailAddress":"a.fraser@contoso.example","active":true}""");

        JiraPerson me = await Sites.Session(network, Sites.WithToken()).Jira.MyselfAsync(CancellationToken.None);

        Assert.AreEqual(new JiraPerson("5b10a2844c20165700ede21g", "Ada Fraser", "a.fraser@contoso.example"), me);
        SentRequest sent = network.Sent.Single();
        Assert.AreEqual(("GET", "https://contoso.atlassian.net/rest/api/3/myself"), (sent.Method, sent.Url.AbsoluteUri));
        Assert.AreEqual("Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes($"a.fraser@contoso.example:{Sites.Token}")), sent.Authorization);
    }

    [TestMethod]
    public async Task An_account_that_hides_its_email_has_none()
    {
        network.Answer(HttpStatusCode.OK, """{"accountId":"x","displayName":"Ada Fraser","emailAddress":""}""");

        Assert.IsNull((await Sites.Session(network, Sites.WithToken()).Jira.MyselfAsync(CancellationToken.None)).Email);
    }

    [TestMethod]
    public async Task An_issue_is_read_with_only_the_fields_shown()
    {
        network.Answer(HttpStatusCode.OK, """
            {"key":"OPS-123","fields":{"summary":"Windows 11 daily checks","status":{"name":"Done","statusCategory":{"key":"done"}},
             "assignee":{"displayName":"Ada Fraser"},"updated":"2026-12-16T09:15:42.123+0000"}}
            """);

        JiraIssue issue = await Sites.Session(network, Sites.WithToken()).Jira.IssueAsync("ops-123", CancellationToken.None);

        Assert.AreEqual(("OPS-123", "Windows 11 daily checks", "Done", true, "Ada Fraser"), (issue.Key, issue.Summary, issue.Status, issue.IsDone, issue.Assignee));
        Assert.AreEqual(new DateTimeOffset(2026, 12, 16, 9, 15, 42, 123, TimeSpan.Zero), issue.Updated);
        Assert.AreEqual("https://contoso.atlassian.net/rest/api/3/issue/OPS-123?fields=" + Fields, network.Sent.Single().Url.AbsoluteUri);
    }

    [TestMethod]
    public async Task An_unassigned_issue_in_progress_says_so()
    {
        network.Answer(HttpStatusCode.OK, """{"key":"OPS-9","fields":{"summary":"s","status":{"name":"In Progress","statusCategory":{"key":"indeterminate"}},"assignee":null}}""");

        JiraIssue issue = await Sites.Session(network, Sites.WithToken()).Jira.IssueAsync("OPS-9", CancellationToken.None);

        Assert.AreEqual((false, null, null), (issue.IsDone, issue.Assignee, issue.Updated));
    }

    [TestMethod]
    public async Task A_key_that_is_not_a_key_never_reaches_the_site()
    {
        _ = await Assert.ThrowsExactlyAsync<InputException>(() => Sites.Session(network, Sites.WithToken()).Jira.IssueAsync("OPS-1/../../myself", CancellationToken.None));

        Assert.IsEmpty(network.Sent);
    }

    [TestMethod]
    public async Task A_missing_issue_says_what_jira_said_with_no_code()
    {
        network.Answer(HttpStatusCode.NotFound, """{"errorMessages":["Issue does not exist or you do not have permission to see it."],"errors":{}}""");

        ApiException missing = await Assert.ThrowsExactlyAsync<ApiException>(() => Sites.Session(network, Sites.WithToken()).Jira.IssueAsync("OPS-404", CancellationToken.None));

        Assert.AreEqual((404, null, JiraApi.Name), (missing.Status, missing.ServiceCode, missing.Api));
        Assert.Contains("Issue does not exist", missing.Message);
    }

    [TestMethod]
    public async Task Without_a_token_nothing_is_sent_and_the_person_is_told_where_to_make_one()
    {
        AuthException none = await Assert.ThrowsExactlyAsync<AuthException>(() => Sites.Session(network, new MemorySecretStore()).Jira.MyselfAsync(CancellationToken.None));

        Assert.AreEqual("atlassian.token.none", none.Code);
        Assert.Contains(JiraApi.TokenPage, none.Hint!.ToString());
        Assert.IsEmpty(network.Sent);
    }

    [TestMethod]
    public async Task An_issue_brings_its_type_priority_reporter_project_labels_and_when_it_was_made()
    {
        network.Answer(HttpStatusCode.OK, """
            {"key":"OPS-7","fields":{"summary":"s","status":{"name":"To Do","statusCategory":{"key":"new"}},
             "issuetype":{"name":"Bug"},"priority":{"name":"High"},"reporter":{"displayName":"Robin Shaw"},
             "project":{"key":"OPS","name":"IT Operations"},"labels":["printers","floor-3",7],"created":"2026-12-01T08:00:00.000+0000"}}
            """);

        JiraIssue issue = await Sites.Session(network, Sites.WithToken()).Jira.IssueAsync("OPS-7", CancellationToken.None);

        Assert.AreEqual(("new", "Bug", "High", "Robin Shaw", "OPS"), (issue.StatusCategory, issue.Type, issue.Priority, issue.Reporter, issue.Project));
        Assert.AreEqual("printers, floor-3", string.Join(", ", issue.Labels));
        Assert.AreEqual(new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero), issue.Created);
    }

    [TestMethod]
    public async Task An_issue_with_none_of_them_has_empty_ones()
    {
        network.Answer(HttpStatusCode.OK, """{"key":"OPS-8","fields":{"summary":"s","status":{"name":"To Do"},"priority":null,"reporter":null}}""");

        JiraIssue issue = await Sites.Session(network, Sites.WithToken()).Jira.IssueAsync("OPS-8", CancellationToken.None);

        Assert.AreEqual((string.Empty, string.Empty, string.Empty, null, string.Empty, 0, null), (issue.StatusCategory, issue.Type, issue.Priority, issue.Reporter, issue.Project, issue.Labels.Count, issue.Created));
    }

    [TestMethod]
    public async Task A_search_sends_the_query_with_the_fields_and_reads_the_pages_until_the_last()
    {
        network.Answer(HttpStatusCode.OK, """{"issues":[{"key":"OPS-2","fields":{"summary":"two"}}],"nextPageToken":"tok en/1","isLast":false}""");
        network.Answer(HttpStatusCode.OK, """{"issues":[{"key":"OPS-1","fields":{"summary":"one"}}],"isLast":true}""");

        JiraSearch found = await Sites.Session(network, Sites.WithToken()).Jira.SearchAsync("  project = OPS ORDER BY created  ", 50, CancellationToken.None);

        Assert.AreEqual("OPS-2 OPS-1", string.Join(' ', found.Issues.Select(issue => issue.Key)));
        Assert.IsFalse(found.More);
        Assert.AreEqual("https://contoso.atlassian.net/rest/api/3/search/jql?jql=project%20%3D%20OPS%20ORDER%20BY%20created&fields=" + Fields + "&maxResults=50", network.Sent[0].Url.AbsoluteUri);
        Assert.AreEqual("https://contoso.atlassian.net/rest/api/3/search/jql?jql=project%20%3D%20OPS%20ORDER%20BY%20created&fields=" + Fields + "&maxResults=49&nextPageToken=tok%20en%2F1", network.Sent[1].Url.AbsoluteUri);
    }

    [TestMethod]
    public async Task An_empty_query_asks_for_the_issues_not_done_newest_change_first()
    {
        network.Answer(HttpStatusCode.OK, """{"issues":[],"isLast":true}""");

        JiraSearch found = await Sites.Session(network, Sites.WithToken()).Jira.SearchAsync(" ", 10, CancellationToken.None);

        Assert.AreEqual((0, false), (found.Issues.Count, found.More));
        Assert.Contains("jql=statusCategory%20%21%3D%20Done%20ORDER%20BY%20updated%20DESC&", network.Sent.Single().Url.AbsoluteUri);
    }

    [TestMethod]
    public async Task A_search_reads_no_more_than_the_most_asked_for_and_says_there_are_more()
    {
        network.Answer(HttpStatusCode.OK, """{"issues":[{"key":"OPS-3"},{"key":"OPS-2"}],"nextPageToken":"next","isLast":false}""");

        JiraSearch found = await Sites.Session(network, Sites.WithToken()).Jira.SearchAsync("project = OPS", 2, CancellationToken.None);

        Assert.AreEqual((2, true), (found.Issues.Count, found.More));
        Assert.HasCount(1, network.Sent);
    }

    [TestMethod]
    public async Task A_site_that_gives_more_than_asked_is_cut_to_the_most()
    {
        network.Answer(HttpStatusCode.OK, """{"issues":[{"key":"OPS-3"},{"key":"OPS-2"},{"key":"OPS-1"}],"isLast":true}""");

        JiraSearch found = await Sites.Session(network, Sites.WithToken()).Jira.SearchAsync("project = OPS", 2, CancellationToken.None);

        Assert.AreEqual((2, true), (found.Issues.Count, found.More));
    }

    [TestMethod]
    public async Task A_page_that_says_it_is_not_the_last_but_gives_no_token_ends_the_search()
    {
        network.Answer(HttpStatusCode.OK, """{"issues":[{"key":"OPS-1"}],"isLast":false}""");

        JiraSearch found = await Sites.Session(network, Sites.WithToken()).Jira.SearchAsync("project = OPS", 50, CancellationToken.None);

        Assert.AreEqual((1, false), (found.Issues.Count, found.More));
        Assert.HasCount(1, network.Sent);
    }

    [TestMethod]
    public async Task A_page_that_gives_a_token_and_does_not_say_it_is_the_last_is_read_on()
    {
        network.Answer(HttpStatusCode.OK, """{"issues":[{"key":"OPS-2"}],"nextPageToken":"next"}""");
        network.Answer(HttpStatusCode.OK, """{"issues":[{"key":"OPS-1"}]}""");

        JiraSearch found = await Sites.Session(network, Sites.WithToken()).Jira.SearchAsync("project = OPS", 50, CancellationToken.None);

        Assert.AreEqual("OPS-2 OPS-1", string.Join(' ', found.Issues.Select(issue => issue.Key)));
        Assert.IsFalse(found.More);
        Assert.HasCount(2, network.Sent);
    }

    [TestMethod]
    public async Task A_page_with_a_token_that_fills_the_most_asked_for_says_there_are_more_without_asking_again()
    {
        network.Answer(HttpStatusCode.OK, """{"issues":[{"key":"OPS-2"},{"key":"OPS-1"}],"nextPageToken":"next"}""");

        JiraSearch found = await Sites.Session(network, Sites.WithToken()).Jira.SearchAsync("project = OPS", 2, CancellationToken.None);

        Assert.AreEqual((2, true), (found.Issues.Count, found.More));
        Assert.HasCount(1, network.Sent);
    }

    // Jira said there is more and gave none of it: asking again could go on for ever.
    [TestMethod]
    public async Task A_page_that_says_there_is_more_but_gives_no_issues_ends_the_search_saying_there_is_more()
    {
        network.Answer(HttpStatusCode.OK, """{"issues":[{"key":"OPS-1"}],"nextPageToken":"next"}""");
        network.Answer(HttpStatusCode.OK, """{"issues":[],"nextPageToken":"further"}""");

        JiraSearch found = await Sites.Session(network, Sites.WithToken()).Jira.SearchAsync("project = OPS", 50, CancellationToken.None);

        Assert.AreEqual(("OPS-1", true), (string.Join(' ', found.Issues.Select(issue => issue.Key)), found.More));
        Assert.HasCount(2, network.Sent);
    }

    // The same token again would give the same page again, and the same issues a second time.
    [TestMethod]
    public async Task A_token_given_a_second_time_ends_the_search_saying_there_is_more()
    {
        network.Answer(HttpStatusCode.OK, """{"issues":[{"key":"OPS-3"}],"nextPageToken":"same"}""");
        network.Answer(HttpStatusCode.OK, """{"issues":[{"key":"OPS-2"}],"nextPageToken":"same"}""");

        JiraSearch found = await Sites.Session(network, Sites.WithToken()).Jira.SearchAsync("project = OPS", 50, CancellationToken.None);

        Assert.AreEqual(("OPS-3 OPS-2", true), (string.Join(' ', found.Issues.Select(issue => issue.Key)), found.More));
        Assert.HasCount(2, network.Sent);
    }

    [TestMethod]
    public async Task A_page_that_says_it_is_the_last_ends_the_search_whatever_token_it_gives()
    {
        network.Answer(HttpStatusCode.OK, """{"issues":[{"key":"OPS-1"}],"nextPageToken":"next","isLast":true}""");

        JiraSearch found = await Sites.Session(network, Sites.WithToken()).Jira.SearchAsync("project = OPS", 50, CancellationToken.None);

        Assert.AreEqual((1, false), (found.Issues.Count, found.More));
        Assert.HasCount(1, network.Sent);
    }

    [TestMethod]
    public async Task A_query_holding_a_control_character_never_reaches_the_site()
    {
        InputException bad = await Assert.ThrowsExactlyAsync<InputException>(() => Sites.Session(network, Sites.WithToken()).Jira.SearchAsync("project = OPS\nAND x", 50, CancellationToken.None));

        Assert.AreEqual("jira.query.control", bad.Code);
        Assert.IsEmpty(network.Sent);
    }

    [TestMethod]
    public async Task A_search_asking_for_none_is_a_mistake() =>
        _ = await Assert.ThrowsExactlyAsync<ArgumentOutOfRangeException>(() => Sites.Session(network, Sites.WithToken()).Jira.SearchAsync("project = OPS", 0, CancellationToken.None));

    [TestMethod]
    public async Task A_query_jira_cannot_read_says_what_jira_said()
    {
        network.Answer(HttpStatusCode.BadRequest, """{"errorMessages":["Field 'colour' does not exist or you do not have permission to view it."],"errors":{}}""");

        ApiException refused = await Assert.ThrowsExactlyAsync<ApiException>(() => Sites.Session(network, Sites.WithToken()).Jira.SearchAsync("colour = red", 50, CancellationToken.None));

        Assert.AreEqual(400, refused.Status);
        Assert.Contains("Field 'colour' does not exist", refused.Message);
    }

    [TestMethod]
    public async Task Projects_are_read_page_by_page_and_given_by_key()
    {
        network.Answer(HttpStatusCode.OK, """{"values":[{"key":"SOC","id":"10000","name":"Security Operations","projectTypeKey":"software"}],"isLast":false}""");
        network.Answer(HttpStatusCode.OK, """{"values":[{"key":"OPS","id":"10001","name":"IT Operations","projectTypeKey":"service_desk"}],"isLast":true}""");

        IReadOnlyList<JiraProject> projects = await Sites.Session(network, Sites.WithToken()).Jira.ProjectsAsync(CancellationToken.None);

        CollectionAssert.AreEqual(
            new[] { new JiraProject("OPS", "10001", "IT Operations", "service_desk"), new JiraProject("SOC", "10000", "Security Operations", "software") },
            projects.ToArray());
        Assert.AreEqual("https://contoso.atlassian.net/rest/api/3/project/search?startAt=0&maxResults=50", network.Sent[0].Url.AbsoluteUri);
        Assert.AreEqual("https://contoso.atlassian.net/rest/api/3/project/search?startAt=1&maxResults=50", network.Sent[1].Url.AbsoluteUri);
    }

    [TestMethod]
    public async Task A_projects_kinds_of_issue_are_read_from_its_page_leaving_out_sub_tasks()
    {
        network.Answer(HttpStatusCode.OK, """{"key":"SOC","issueTypes":[{"id":"1","name":"Task"},{"id":"5","name":"Sub-task","subtask":true},{"id":"2","name":"Bug","subtask":false}]}""");

        IReadOnlyList<JiraIssueType> types = await Sites.Session(network, Sites.WithToken()).Jira.IssueTypesAsync("soc", CancellationToken.None);

        CollectionAssert.AreEqual(new[] { new JiraIssueType("1", "Task"), new JiraIssueType("2", "Bug") }, types.ToArray());
        Assert.AreEqual("https://contoso.atlassian.net/rest/api/3/project/SOC", network.Sent[0].Url.AbsoluteUri);
    }

    [TestMethod]
    public async Task A_project_that_is_not_a_key_is_refused_before_its_kinds_are_asked_for()
    {
        _ = await Assert.ThrowsExactlyAsync<InputException>(() => Sites.Session(network, Sites.WithToken()).Jira.IssueTypesAsync("SOC/../x", CancellationToken.None));

        Assert.IsEmpty(network.Sent);
    }

    [TestMethod]
    public async Task An_empty_page_of_projects_ends_the_read()
    {
        network.Answer(HttpStatusCode.OK, """{"values":[],"isLast":false}""");

        Assert.IsEmpty(await Sites.Session(network, Sites.WithToken()).Jira.ProjectsAsync(CancellationToken.None));
        Assert.HasCount(1, network.Sent);
    }

    [TestMethod]
    public async Task People_who_can_be_given_a_project_s_issues_are_searched_for_by_the_start_of_a_name()
    {
        network.Answer(HttpStatusCode.OK, """[{"accountId":"a2","displayName":"Sam Patel","emailAddress":"sam.patel@contoso.example","active":true},{"accountId":"a7","displayName":"Sam Gone","active":false},{"accountId":"a8","displayName":"Sam Hidden"},"not a person"]""");

        IReadOnlyList<JiraPerson> found = await Sites.Session(network, Sites.WithToken()).Jira.AssignableAsync(" soc ", "  sam p ", CancellationToken.None);

        Assert.AreEqual("Sam Patel sam.patel@contoso.example True|Sam Gone  False|Sam Hidden  True", string.Join('|', found.Select(person => $"{person.DisplayName} {person.Email} {person.Active}")));
        Assert.AreEqual("https://contoso.atlassian.net/rest/api/3/user/assignable/search?project=SOC&query=sam%20p&maxResults=50", network.Sent.Single().Url.AbsoluteUri);
    }

    [TestMethod]
    public async Task A_search_for_people_that_is_not_a_list_finds_nobody()
    {
        network.Answer(HttpStatusCode.OK, """{"values":[]}""");

        Assert.IsEmpty(await Sites.Session(network, Sites.WithToken()).Jira.AssignableAsync("SOC", "sam", CancellationToken.None));
    }

    [TestMethod]
    [DataRow("SOC OR x", "sam", "jira.project.key.bad")]
    [DataRow("SOC", "  ", "jira.ask.person")]
    [DataRow("SOC", "sa\nm", "jira.ask.person")]
    public async Task A_search_for_people_with_a_bad_project_or_name_never_reaches_the_site(string project, string query, string code)
    {
        InputException bad = await Assert.ThrowsExactlyAsync<InputException>(() => Sites.Session(network, Sites.WithToken()).Jira.AssignableAsync(project, query, CancellationToken.None));

        Assert.AreEqual(code, bad.Code);
        Assert.IsEmpty(network.Sent);
    }

    // Without a search, the whole list a page of 100 at a time: apps and accounts that can't sign in are left out.
    [TestMethod]
    public async Task Everyone_who_can_be_given_a_project_s_issues_is_read_page_by_page_without_apps_or_closed_accounts()
    {
        string full = "[" + string.Join(',', Enumerable.Range(0, 100).Select(n => Person($"p{n}", n == 0 ? "app" : "atlassian", active: n != 1))) + "]";
        network.Answer(HttpStatusCode.OK, full).Answer(HttpStatusCode.OK, $"[{Person("last", null, active: true)}]");

        JiraPeople people = await Sites.Session(network, Sites.WithToken()).Jira.AssignableAsync(" soc ", CancellationToken.None);

        Assert.AreEqual((99, "p2", "last", false), (people.People.Count, people.People[0].AccountId, people.People[^1].AccountId, people.More));
        Assert.AreEqual(
            "https://contoso.atlassian.net/rest/api/3/user/assignable/search?project=SOC&startAt=0&maxResults=100 https://contoso.atlassian.net/rest/api/3/user/assignable/search?project=SOC&startAt=100&maxResults=100",
            string.Join(' ', network.Sent.Select(sent => sent.Url.AbsoluteUri)));
    }

    [TestMethod]
    public async Task A_project_with_more_people_than_are_read_says_so()
    {
        string full = "[" + string.Join(',', Enumerable.Range(0, 100).Select(n => Person($"p{n}", "atlassian", active: true))) + "]";
        for (int page = 0; page < JiraClient.MostAssignable / 100; page++)
        {
            _ = network.Answer(HttpStatusCode.OK, full);
        }

        JiraPeople people = await Sites.Session(network, Sites.WithToken()).Jira.AssignableAsync("SOC", CancellationToken.None);

        Assert.AreEqual((JiraClient.MostAssignable, true), (people.People.Count, people.More));
        Assert.AreEqual(0, network.Left);
    }

    [TestMethod]
    public async Task An_answer_of_people_that_is_not_a_list_ends_the_read_with_nobody()
    {
        network.Answer(HttpStatusCode.OK, """{"values":[]}""");

        JiraPeople people = await Sites.Session(network, Sites.WithToken()).Jira.AssignableAsync("SOC", CancellationToken.None);

        Assert.AreEqual((0, false), (people.People.Count, people.More));
    }

    // The create screen comes in pages: each field with whether it is required, whether Jira fills it in, and its choices.
    [TestMethod]
    public async Task An_issue_type_s_create_screen_is_read_page_by_page_with_each_field_s_choices_and_default()
    {
        network.Answer(HttpStatusCode.OK, """{"startAt":0,"maxResults":2,"total":3,"fields":[{"fieldId":"summary","name":"Summary","required":true,"hasDefaultValue":false,"schema":{"type":"string"}},{"key":"customfield_10001","name":"Team","required":true,"schema":{"type":"team"},"allowedValues":[{"id":"7","value":"Blue"},"not a choice"]}]}""");
        network.Answer(HttpStatusCode.OK, $$"""{"startAt":2,"maxResults":2,"total":3,"fields":[{{CreateScreens.Priority}}]}""");

        IReadOnlyList<JiraField> fields = await Sites.Session(network, Sites.WithToken()).Jira.CreateFieldsAsync("soc", "10001", CancellationToken.None);

        Assert.AreEqual(
            "summary Summary True False string|customfield_10001 Team True False team Blue|priority Priority False True priority High Medium Low",
            string.Join('|', fields.Select(field => string.Join(' ', new[] { field.Id, field.Name, $"{field.Required}", $"{field.HasDefault}", field.Type }.Concat(field.Allowed.Select(choice => choice.Name))))));
        Assert.AreEqual((null, new JiraFieldValue("3", "Medium")), (fields[0].Default, fields[2].Default));
        Assert.AreEqual(
            "https://contoso.atlassian.net/rest/api/3/issue/createmeta/SOC/issuetypes/10001?startAt=0&maxResults=50 https://contoso.atlassian.net/rest/api/3/issue/createmeta/SOC/issuetypes/10001?startAt=2&maxResults=50",
            string.Join(' ', network.Sent.Select(sent => sent.Url.AbsoluteUri)));
    }

    [TestMethod]
    public async Task A_create_screen_page_with_no_fields_or_no_total_ends_the_read()
    {
        network.Answer(HttpStatusCode.OK, """{"total":9,"fields":[]}""").Answer(HttpStatusCode.OK, """{"fields":[{"fieldId":"summary","name":"Summary"}]}""");

        IReadOnlyList<JiraField> none = await Sites.Session(network, Sites.WithToken()).Jira.CreateFieldsAsync("SOC", "1", CancellationToken.None);
        IReadOnlyList<JiraField> one = await Sites.Session(network, Sites.WithToken()).Jira.CreateFieldsAsync("SOC", "1", CancellationToken.None);

        Assert.AreEqual((0, 1, false, false), (none.Count, one.Count, one[0].Required, one[0].HasDefault));
        Assert.HasCount(2, network.Sent);
    }

    [TestMethod]
    [DataRow("SOC/../x", "1", "jira.project.key.bad")]
    [DataRow("SOC", "", "jira.issue.type.id.bad")]
    [DataRow("SOC", "1/../2", "jira.issue.type.id.bad")]
    [DataRow("SOC", "1234567890123456789", "jira.issue.type.id.bad")]
    public async Task A_create_screen_for_a_bad_project_or_issue_type_never_reaches_the_site(string project, string type, string code)
    {
        InputException bad = await Assert.ThrowsExactlyAsync<InputException>(() => Sites.Session(network, Sites.WithToken()).Jira.CreateFieldsAsync(project, type, CancellationToken.None));

        Assert.AreEqual(code, bad.Code);
        Assert.IsEmpty(network.Sent);
    }

    [TestMethod]
    public async Task An_issue_s_moves_come_with_the_fields_their_screens_will_not_go_without()
    {
        network.Answer(HttpStatusCode.OK, """
            {"transitions":[
              {"id":"51","name":"Approve","to":{"name":"Done"},"isAvailable":true,"fields":{"resolution":{"required":true,"hasDefaultValue":true,"name":"Resolution"}}},
              {"id":"61","name":"Resolve","to":{"name":"Done"},"fields":{"resolution":{"required":true,"hasDefaultValue":false,"name":"Resolution"},"customfield_1":{"required":true},"comment":{"required":false}}},
              {"id":"9","name":"Hidden","to":{"name":"Done"},"isAvailable":false},
              {"id":"21","name":"Start work","to":{"name":"In Progress"},"fields":[]}]}
            """);

        IReadOnlyList<JiraTransition> moves = await Sites.Session(network, Sites.WithToken()).Jira.TransitionsAsync("ops-7", CancellationToken.None);

        Assert.AreEqual("51 Approve Done []|61 Resolve Done [Resolution, customfield_1]|21 Start work In Progress []", string.Join('|', moves.Select(move => $"{move.Id} {move.Name} {move.To} [{string.Join(", ", move.Needs)}]")));
        Assert.AreEqual("https://contoso.atlassian.net/rest/api/3/issue/OPS-7/transitions?expand=transitions.fields", network.Sent.Single().Url.AbsoluteUri);
    }

    [TestMethod]
    public async Task An_issue_s_assignee_comes_with_their_account()
    {
        network.Answer(HttpStatusCode.OK, """{"key":"OPS-9","fields":{"summary":"s","status":{"name":"To Do"},"assignee":{"accountId":"a2","displayName":"Sam Patel"}}}""");

        Assert.AreEqual("a2", (await Sites.Session(network, Sites.WithToken()).Jira.IssueAsync("OPS-9", CancellationToken.None)).AssigneeId);
    }

    private static string Person(string id, string? type, bool active) =>
        type is null
            ? $$"""{"accountId":"{{id}}","displayName":"Person {{id}}","active":{{(active ? "true" : "false")}}}"""
            : $$"""{"accountId":"{{id}}","accountType":"{{type}}","displayName":"Person {{id}}","active":{{(active ? "true" : "false")}}}""";
}
