using LibreDevOps.Ldo.Atlassian;
using LibreDevOps.Ldo.Atlassian.Jira;
using LibreDevOps.Ldo.Atlassian.SignIn;
using LibreDevOps.Ldo.Core.Changes;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Secrets;
using LibreDevOps.Ldo.Demo.Jira;
using LibreDevOps.Ldo.Demo.Network;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.Demo.Tests.Jira;

[TestClass]
public sealed class DemoJiraSiteTests : IDisposable
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 0, 0, TimeSpan.Zero));
    private readonly DemoNetwork network;

    public DemoJiraSiteTests() => network = new DemoNetwork(clock, strict: true);

    public void Dispose() => network.Dispose();

    [TestMethod]
    public async Task The_demo_starts_signed_in_as_its_made_up_account()
    {
        AtlassianSession session = new(DemoTenant.JiraProfile, DemoTenant.JiraParts(clock, network));

        AtlassianStatus status = await session.SignIn.CheckAsync(CancellationToken.None);

        Assert.AreEqual((AtlassianState.SignedIn, "Avery Quinn", DemoJiraSite.Email), (status.State, status.Who?.DisplayName, status.Who?.Email));
    }

    [TestMethod]
    public async Task Its_issues_are_read_as_jira_gives_them_and_changed_three_hours_ago()
    {
        AtlassianSession session = new(DemoTenant.JiraProfile, DemoTenant.JiraParts(clock, network));

        JiraIssue issue = await session.Jira.IssueAsync(DemoJiraSite.ChecksIssue, CancellationToken.None);

        Assert.AreEqual((DemoJiraSite.ChecksIssue, "In Progress", false, "Avery Quinn"), (issue.Key, issue.Status, issue.IsDone, issue.Assignee));
        Assert.AreEqual(clock.GetUtcNow().AddHours(-3), issue.Updated);
        Assert.IsTrue((await session.Jira.IssueAsync("SOC-1001", CancellationToken.None)).IsDone);
    }

    [TestMethod]
    public async Task An_issue_it_does_not_have_is_answered_as_jira_answers_it()
    {
        AtlassianSession session = new(DemoTenant.JiraProfile, DemoTenant.JiraParts(clock, network));

        ApiException missing = await Assert.ThrowsExactlyAsync<ApiException>(() => session.Jira.IssueAsync("SOC-9", CancellationToken.None));

        Assert.AreEqual(404, missing.Status);
        Assert.Contains("Issue does not exist", missing.Message);
    }

    [TestMethod]
    public async Task Any_other_token_is_refused_and_forgotten()
    {
        MemorySecretStore secrets = new();
        secrets.Write(DemoTenant.JiraProfile.SecretName, DemoTenant.JiraProfile.Email, "a-guess");
        AtlassianSession session = new(DemoTenant.JiraProfile, DemoTenant.JiraParts(clock, network) with { Secrets = secrets });

        AtlassianStatus status = await session.SignIn.CheckAsync(CancellationToken.None);

        Assert.AreEqual(AtlassianState.Refused, status.State);
        Assert.IsNull(secrets.Read(DemoTenant.JiraProfile.SecretName));
    }

    [TestMethod]
    public async Task A_request_it_has_no_answer_for_is_not_answered_for_it()
    {
        using HttpRequestMessage request = new(HttpMethod.Get, $"https://{DemoJiraSite.Host}/rest/api/3/filter/search");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes($"{DemoJiraSite.Email}:{DemoJiraSite.Token}")));

        // A strict network throws for what nothing answers: the site did not claim it.
        _ = await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => network.GetInvoker().SendAsync(request, CancellationToken.None));
    }

    [TestMethod]
    public async Task Its_first_read_of_comments_is_refused_as_a_lapsed_token_would_be_and_the_next_works()
    {
        AtlassianSession session = new(DemoTenant.JiraProfile, DemoTenant.JiraParts(clock, network));

        ApiException lapsed = await Assert.ThrowsExactlyAsync<ApiException>(() => session.Jira.CommentsAsync(DemoJiraSite.ChecksIssue, CancellationToken.None));

        Assert.AreEqual(401, lapsed.Status);
        Assert.IsEmpty(await session.Jira.CommentsAsync(DemoJiraSite.ChecksIssue, CancellationToken.None));
    }

    [TestMethod]
    public async Task A_comment_added_is_kept_and_read_back_a_page_at_a_time()
    {
        AtlassianSession session = new(DemoTenant.JiraProfile, DemoTenant.JiraParts(clock, network));
        _ = await Assert.ThrowsExactlyAsync<ApiException>(() => session.Jira.CommentsAsync(DemoJiraSite.ChecksIssue, CancellationToken.None));
        for (int comment = 1; comment <= 55; comment++)
        {
            Plan<JiraCommentChange> plan = await session.Comments.PlanAsync(DemoJiraSite.ChecksIssue, $"Comment {comment}", CancellationToken.None);
            ChangeReport<JiraCommentChange> report = await ChangeRunner.RunAsync(plan.Confirm(clock), session.Comments, new Progress<ChangeProgress>(), CancellationToken.None);
            Assert.AreEqual(ChangeResult.Changed, report.Rows[0].Outcome.Result);
        }

        IReadOnlyList<string> read = await session.Jira.CommentsAsync(DemoJiraSite.ChecksIssue, CancellationToken.None);

        Assert.AreEqual((55, "Comment 1", "Comment 55"), (read.Count, read[0], read[^1]));
        Assert.HasCount(55, network.Jira.CommentsOn(DemoJiraSite.ChecksIssue));
        Assert.IsEmpty(network.Jira.CommentsOn("SOC-1001"));
    }

    [TestMethod]
    public async Task Comments_on_an_issue_it_does_not_have_or_without_a_document_are_refused()
    {
        using HttpRequestMessage missing = Request(HttpMethod.Get, "/rest/api/3/issue/SOC-9/comment", null);
        using HttpRequestMessage nowhere = Request(HttpMethod.Post, "/rest/api/3/issue/SOC-9/comment", "{}");
        using HttpRequestMessage empty = Request(HttpMethod.Post, $"/rest/api/3/issue/{DemoJiraSite.ChecksIssue}/comment", """{"body":"just text"}""");
        using HttpRequestMessage none = Request(HttpMethod.Post, $"/rest/api/3/issue/{DemoJiraSite.ChecksIssue}/comment", null);
        using HttpRequestMessage broken = Request(HttpMethod.Post, $"/rest/api/3/issue/{DemoJiraSite.ChecksIssue}/comment", "{not json");
        using HttpRequestMessage other = Request(HttpMethod.Delete, $"/rest/api/3/issue/{DemoJiraSite.ChecksIssue}/comment", null);

        Assert.AreEqual(404, (int)(await Send(missing)).StatusCode);
        Assert.AreEqual(404, (int)(await Send(nowhere)).StatusCode);
        Assert.AreEqual(400, (int)(await Send(empty)).StatusCode);
        Assert.AreEqual(400, (int)(await Send(none)).StatusCode);
        Assert.AreEqual(400, (int)(await Send(broken)).StatusCode);
        _ = await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => Send(other));
    }

    [TestMethod]
    public async Task Its_search_gives_the_issues_not_done_newest_change_first()
    {
        AtlassianSession session = new(DemoTenant.JiraProfile, DemoTenant.JiraParts(clock, network));

        JiraSearch found = await session.Jira.SearchAsync(null, 50, CancellationToken.None);

        Assert.AreEqual("SOC-1051 SOC-1042 SOC-1050 OPS-212 SOC-1047 SOC-1049 OPS-210", string.Join(' ', found.Issues.Select(issue => issue.Key)));
        Assert.IsFalse(found.More);
        JiraIssue first = found.Issues[0];
        Assert.AreEqual(("Incident", "Highest", "Sam Patel", "Avery Quinn", "SOC", "indeterminate"), (first.Type, first.Priority, first.Assignee, first.Reporter, first.Project, first.StatusCategory));
        Assert.AreEqual("phishing finance", string.Join(' ', first.Labels));
        Assert.AreEqual((clock.GetUtcNow().AddDays(-2), clock.GetUtcNow().AddHours(-1)), (first.Created, first.Updated));
        Assert.IsNull(found.Issues.Single(issue => issue.Key == "SOC-1050").Assignee);
    }

    [TestMethod]
    [DataRow("project = OPS AND statusCategory != Done ORDER BY updated DESC", "OPS-212 OPS-210")]
    [DataRow("assignee = currentUser() order by updated", "SOC-1042 SOC-1049 SOC-1040 SOC-1001")]
    [DataRow("assignee = EMPTY", "SOC-1050 OPS-210")]
    [DataRow("labels = \"Finance\"", "SOC-1051")]
    [DataRow("status = \"In Review\"", "SOC-1047")]
    [DataRow("statusCategory = Done and project != soc", "OPS-205")]
    [DataRow("labels = nothing-has-this", "")]
    public async Task Its_search_reads_the_clauses_a_person_would_try(string jql, string keys)
    {
        AtlassianSession session = new(DemoTenant.JiraProfile, DemoTenant.JiraParts(clock, network));

        JiraSearch found = await session.Jira.SearchAsync(jql, 50, CancellationToken.None);

        Assert.AreEqual(keys, string.Join(' ', found.Issues.Select(issue => issue.Key)));
    }

    [TestMethod]
    [DataRow("colour = red", "Field 'colour' does not exist")]
    [DataRow("summary ~ phishing", "Expecting operator")]
    public async Task A_query_it_cannot_read_is_refused_as_jira_refuses_it(string jql, string said)
    {
        AtlassianSession session = new(DemoTenant.JiraProfile, DemoTenant.JiraParts(clock, network));

        ApiException refused = await Assert.ThrowsExactlyAsync<ApiException>(() => session.Jira.SearchAsync(jql, 50, CancellationToken.None));

        Assert.AreEqual(400, refused.Status);
        Assert.Contains(said, refused.Message);
    }

    [TestMethod]
    public async Task Its_search_reads_no_more_than_asked_and_says_there_are_more()
    {
        AtlassianSession session = new(DemoTenant.JiraProfile, DemoTenant.JiraParts(clock, network));

        JiraSearch found = await session.Jira.SearchAsync(null, 3, CancellationToken.None);

        Assert.AreEqual(("SOC-1051 SOC-1042 SOC-1050", true), (string.Join(' ', found.Issues.Select(issue => issue.Key)), found.More));
    }

    [TestMethod]
    public async Task Its_search_pages_by_token_and_refuses_a_query_with_no_restriction()
    {
        using HttpRequestMessage second = Request(HttpMethod.Get, "/rest/api/3/search/jql?jql=project%20%3D%20SOC&maxResults=4&nextPageToken=4", null);
        using HttpRequestMessage unbounded = Request(HttpMethod.Get, "/rest/api/3/search/jql?maxResults=4", null);

        using HttpResponseMessage page = await Send(second);
        string body = await page.Content.ReadAsStringAsync();

        Assert.Contains("\"isLast\":true", body);
        Assert.Contains("SOC-1040", body);
        Assert.DoesNotContain("nextPageToken", body);
        Assert.AreEqual(400, (int)(await Send(unbounded)).StatusCode);
    }

    [TestMethod]
    public async Task Its_projects_are_its_two()
    {
        AtlassianSession session = new(DemoTenant.JiraProfile, DemoTenant.JiraParts(clock, network));

        IReadOnlyList<JiraProject> projects = await session.Jira.ProjectsAsync(CancellationToken.None);

        Assert.AreEqual("OPS IT Operations service_desk, SOC Security Operations software", string.Join(", ", projects.Select(project => $"{project.Key} {project.Name} {project.Type}")));
    }

    private Task<HttpResponseMessage> Send(HttpRequestMessage request) => network.GetInvoker().SendAsync(request, CancellationToken.None);

    private static HttpRequestMessage Request(HttpMethod method, string path, string? body)
    {
        HttpRequestMessage request = new(method, $"https://{DemoJiraSite.Host}{path}");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes($"{DemoJiraSite.Email}:{DemoJiraSite.Token}")));
        if (body is not null)
        {
            request.Content = new StringContent(body, System.Text.Encoding.UTF8, "application/json");
        }

        return request;
    }
}
