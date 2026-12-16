using LibreDevOps.Ldo.Atlassian;
using LibreDevOps.Ldo.Atlassian.Jira;
using LibreDevOps.Ldo.Atlassian.SignIn;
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
        using HttpRequestMessage request = new(HttpMethod.Get, $"https://{DemoJiraSite.Host}/rest/api/3/project/search");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes($"{DemoJiraSite.Email}:{DemoJiraSite.Token}")));

        // A strict network throws for what nothing answers: the site did not claim it.
        _ = await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => network.GetInvoker().SendAsync(request, CancellationToken.None));
    }
}
