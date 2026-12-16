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
        Assert.AreEqual("https://contoso.atlassian.net/rest/api/3/issue/OPS-123?fields=summary%2Cstatus%2Cassignee%2Cupdated", network.Sent.Single().Url.AbsoluteUri);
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
}
