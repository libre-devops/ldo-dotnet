using LibreDevOps.Ldo.App.Approvals;
using LibreDevOps.Ldo.App.Hunt;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.Atlassian;
using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.Demo.Jira;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.MicrosoftCloud;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.App.Tests.Hunt;

[TestClass]
public sealed class HuntRecordViewModelTests : IDisposable
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
    private readonly DemoNetwork network;
    private readonly ProfileSessions sessions;
    private readonly AtlassianSession jira;

    public HuntRecordViewModelTests()
    {
        network = new DemoNetwork(clock, strict: true);
        sessions = new ProfileSessions(DemoTenant.Parts(clock, network));
        jira = new AtlassianSession(DemoTenant.JiraProfile, DemoTenant.JiraParts(clock, network));
    }

    public void Dispose()
    {
        sessions.Dispose();
        network.Dispose();
    }

    [TestMethod]
    public async Task A_hunts_results_are_recorded_once_on_an_issue_after_a_plan_read_from_its_comments()
    {
        HuntPageViewModel page = Page(jira);
        Assert.IsFalse(page.CanRecord);
        await page.RunCommand.ExecuteAsync(null);
        page.Query = "Edited since | take 1";
        page.OpenRecordCommand.Execute(null);
        HuntRecordViewModel record = page.Record!;
        page.OpenRecordCommand.Execute(null);
        Assert.AreSame(record, page.Record);

        string[] lines = record.Text.Split('\n');
        Assert.AreEqual(("Hunt results, 2026-12-16", "Looked back over the last 30 days.", "Query:"), (lines[0], lines[1], lines[2]));
        Assert.AreEqual("// Who signed in to the most devices in the last day?", lines[3]);
        Assert.IsFalse(record.Text.Contains("Edited since", StringComparison.Ordinal));
        Assert.Contains("4 rows.", lines);
        Assert.AreEqual("- AccountName: a.fraser; Logons: 41; Devices: 3; LastSeen: 2026-12-16T09:14:00Z", lines[^4]);

        record.Issue = "not a key";
        await record.ReviewCommand.ExecuteAsync(null);
        Assert.AreEqual((true, DecisionStage.Asking), (record.HasIssueProblem, record.Stage));

        // The made-up site refuses the first read of comments, as a token that ran out would be.
        record.Issue = " soc-1042 ";
        await record.ReviewCommand.ExecuteAsync(null);
        Assert.AreEqual((PageMark.Problem, DecisionStage.Asking, "SOC-1042"), (record.Tone, record.Stage, record.Issue));
        await record.ReviewCommand.ExecuteAsync(null);
        Assert.AreEqual((DecisionStage.Planned, true), (record.Stage, record.CanSend));
        Assert.AreEqual("This adds the comment to SOC-1042 on contoso-demo.atlassian.net.", record.Said);
        Assert.IsEmpty(network.Jira.CommentsOn(DemoJiraSite.ChecksIssue));

        await record.SendCommand.ExecuteAsync(null);

        Assert.AreEqual((PageMark.Good, "Added the comment to SOC-1042.", DecisionStage.Sent), (record.Tone, record.Said, record.Stage));
        Assert.AreEqual("https://contoso-demo.atlassian.net/browse/SOC-1042", record.Link);
        Assert.HasCount(1, network.Jira.CommentsOn(DemoJiraSite.ChecksIssue));
        page.CloseRecordCommand.Execute(null);
        Assert.IsFalse(page.HasRecord);
    }

    [TestMethod]
    public async Task The_same_record_twice_sends_nothing_and_the_issue_used_last_is_offered_again()
    {
        HuntPageViewModel page = Page(jira);
        await page.RunCommand.ExecuteAsync(null);
        page.OpenRecordCommand.Execute(null);
        HuntRecordViewModel first = page.Record!;
        first.Issue = DemoJiraSite.ChecksIssue;
        await first.ReviewCommand.ExecuteAsync(null);
        await first.ReviewCommand.ExecuteAsync(null);
        await first.SendCommand.ExecuteAsync(null);
        page.CloseRecordCommand.Execute(null);

        page.OpenRecordCommand.Execute(null);
        HuntRecordViewModel again = page.Record!;
        Assert.AreEqual(DemoJiraSite.ChecksIssue, again.Issue);
        await again.ReviewCommand.ExecuteAsync(null);

        Assert.AreEqual((PageMark.Attention, false), (again.Tone, again.CanSend));
        Assert.AreEqual("SOC-1042 has a comment saying exactly this already: nothing is sent.", again.Said);
        again.BackCommand.Execute(null);
        Assert.AreEqual((DecisionStage.Asking, string.Empty, PageMark.None), (again.Stage, again.Said, again.Tone));
        Assert.HasCount(1, network.Jira.CommentsOn(DemoJiraSite.ChecksIssue));
    }

    [TestMethod]
    public async Task An_issue_not_there_says_so_a_stale_plan_is_read_again_and_with_no_site_nothing_is_offered()
    {
        HuntPageViewModel page = Page(jira);
        await page.RunCommand.ExecuteAsync(null);
        page.OpenRecordCommand.Execute(null);
        HuntRecordViewModel record = page.Record!;
        record.Issue = "SOC-1001";
        await record.ReviewCommand.ExecuteAsync(null);
        await record.ReviewCommand.ExecuteAsync(null);
        clock.Advance(TimeSpan.FromMinutes(6));
        await record.SendCommand.ExecuteAsync(null);
        Assert.AreEqual((DecisionStage.Asking, false), (record.Stage, record.CanSend));
        Assert.StartsWith("This plan is more than", record.Said);

        record.Issue = "SOC-9999";
        await record.ReviewCommand.ExecuteAsync(null);
        Assert.AreEqual((PageMark.Problem, DecisionStage.Asking), (record.Tone, record.Stage));

        HuntPageViewModel without = Page(null);
        await without.RunCommand.ExecuteAsync(null);
        Assert.IsFalse(without.CanRecord);
        Assert.IsFalse(without.OpenRecordCommand.CanExecute(null));
    }

    private HuntPageViewModel Page(AtlassianSession? site) =>
        new(sessions.For(DemoTenant.Profile).Hunts, DemoTenant.SampleHunt, clock, jira: site);
}
