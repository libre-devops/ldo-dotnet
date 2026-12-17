using LibreDevOps.Ldo.App.Diagnostics;
using LibreDevOps.Ldo.App.Jira;
using LibreDevOps.Ldo.App.Pim;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Atlassian;
using LibreDevOps.Ldo.Core.Tracing;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.Demo.Jira;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.MicrosoftCloud;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.App.Tests.Diagnostics;

[TestClass]
public sealed class DiagnosticsPageViewModelTests : IDisposable
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 0, 0, TimeSpan.Zero));
    private readonly DemoNetwork network;
    private readonly DiagnosticsRecorder recorder = new(AppTelemetry.Sources);
    private readonly List<string> copied = [];

    public DiagnosticsPageViewModelTests() => network = new DemoNetwork(clock, strict: true);

    public void Dispose()
    {
        recorder.Dispose();
        network.Dispose();
    }

    [TestMethod]
    public async Task Each_requests_time_is_shown_in_the_zone_of_the_apps_clock()
    {
        FakeTimeProvider zoned = new(new DateTimeOffset(2026, 12, 16, 9, 0, 0, TimeSpan.Zero));
        zoned.SetLocalTimeZone(TimeZoneInfo.CreateCustomTimeZone("two-ahead", TimeSpan.FromHours(2), "two-ahead", "two-ahead"));
        DiagnosticsPageViewModel page = new(recorder, Copy, zoned);

        await Jira().CheckCommand.ExecuteAsync(null);

        RequestRow newest = page.Requests[0];
        Assert.AreEqual(newest.Exchange.At.UtcDateTime.AddHours(2).ToString("HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture), newest.TimeText);
    }

    [TestMethod]
    public async Task Each_request_shows_as_it_ends_newest_first_and_copies_as_curl_with_no_token()
    {
        DiagnosticsPageViewModel page = new(recorder, Copy);
        Assert.AreEqual(("diagnostics", true, false), (page.Id, page.HasNoRequests, page.CopyCurlCommand.CanExecute(null)));

        await Jira().CheckCommand.ExecuteAsync(null);

        Assert.IsTrue(page.HasRequests);
        RequestRow newest = page.Requests[0];
        Assert.AreSame(newest, page.Selected);
        Assert.AreEqual(("GET", $"https://{DemoJiraSite.Host}/rest/api/3/myself", "200"), (newest.Method, newest.Address, newest.StatusText));
        page.CopyCurlCommand.Execute(null);
        Assert.AreEqual($"curl 'https://{DemoJiraSite.Host}/rest/api/3/myself' -u \"$EMAIL:$TOKEN\" -H 'Accept: application/json'", copied.Single());
        Assert.DoesNotContain(DemoJiraSite.Token, copied.Single());
        Assert.AreEqual(AppTexts.DiagnosticsCopied.Format(), page.CopiedText);
        Assert.AreEqual(new SpanStep("jira check", new CodeSite("LibreDevOps.Ldo.App.Jira.JiraPageViewModel.CheckAsync", "src/LibreDevOps.Ldo.App/Jira/JiraPageViewModel.cs", newest.Recorded.ReachedBy[0].Code.Line)), newest.Recorded.ReachedBy.Single());
        SpokenLines.AssertEachSaysWhatItIs(page);
    }

    [TestMethod]
    public async Task A_failed_request_marks_the_page_in_the_rail_until_it_is_looked_at()
    {
        DiagnosticsPageViewModel page = new(recorder, Copy);
        JiraPageViewModel jira = Jira();
        ShellViewModel shell = new([jira, page], null, isDemo: true, "1.2.3");
        Assert.AreEqual((AppTexts.DiagnosticsCount.FormatCount(0), PageMark.None), (page.CountText, page.Mark));

        await jira.CheckCommand.ExecuteAsync(null);
        jira.IssueKey = "SOC-9999";
        await jira.LookUpCommand.ExecuteAsync(null);

        Assert.AreEqual(AppTexts.DiagnosticsCountFailed.FormatCount(2, new TextValue("failed", 1)), page.CountText);
        Assert.AreEqual((PageMark.Problem, AppTexts.DiagnosticsUnseen.FormatCount(1)), (page.Mark, page.MarkText));

        Assert.AreEqual((true, page), (shell.HasDiagnostics, shell.Diagnostics));
        shell.ShowDiagnosticsCommand.Execute(null);
        Assert.AreEqual((true, PageMark.None, string.Empty), (page.IsShown, page.Mark, page.MarkText));

        // A failure that comes while the page is on show is seen as it comes.
        await jira.LookUpCommand.ExecuteAsync(null);
        Assert.AreEqual(PageMark.None, page.Mark);

        shell.CurrentPage = jira;
        await jira.LookUpCommand.ExecuteAsync(null);
        Assert.AreEqual((false, PageMark.Problem, AppTexts.DiagnosticsUnseen.FormatCount(1)), (page.IsShown, page.Mark, page.MarkText));
        Assert.AreEqual(AppTexts.DiagnosticsCountFailed.FormatCount(4, new TextValue("failed", 3)), page.CountText);
    }

    [TestMethod]
    public async Task Each_page_command_is_where_its_requests_came_from()
    {
        DiagnosticsPageViewModel page = new(recorder, Copy);
        using ProfileSessions sessions = new(DemoTenant.Parts(clock, network));
        using PimPageViewModel pim = new(sessions.For(DemoTenant.Profile), clock);

        await pim.RefreshCommand.ExecuteAsync(null);

        Assert.IsTrue(page.Requests.Count > 1);
        Assert.IsTrue(page.Requests.All(row => row.Recorded.ReachedBy.Single().Name == "pim refresh"));
        Assert.AreEqual("LibreDevOps.Ldo.App.Pim.PimPageViewModel.RefreshAsync", page.Requests[0].Recorded.ReachedBy[0].Code.Function);
    }

    [TestMethod]
    public async Task The_request_chosen_stays_chosen_as_new_ones_come()
    {
        JiraPageViewModel jira = Jira();
        DiagnosticsPageViewModel page = new(recorder, Copy);
        await jira.CheckCommand.ExecuteAsync(null);
        RecordedExchange chosen = page.Requests[0].Recorded;

        await jira.CheckCommand.ExecuteAsync(null);

        Assert.AreEqual(2, page.Requests.Count);
        Assert.AreSame(chosen, page.Selected?.Recorded);
        Assert.AreSame(chosen, page.Requests[1].Recorded);
    }

    [TestMethod]
    public async Task A_busy_clipboard_is_said()
    {
        DiagnosticsPageViewModel page = new(recorder, _ => false);
        await Jira().CheckCommand.ExecuteAsync(null);

        page.CopyCurlCommand.Execute(null);

        Assert.AreEqual(AppTexts.DiagnosticsCopyFailed.Format(), page.CopiedText);
    }

    [TestMethod]
    public void It_needs_a_recorder_and_a_clipboard()
    {
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new DiagnosticsPageViewModel(null!, Copy));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new DiagnosticsPageViewModel(recorder, null!));
    }

    private bool Copy(string text)
    {
        copied.Add(text);
        return true;
    }

    private JiraPageViewModel Jira() => new(new AtlassianSession(DemoTenant.JiraProfile, DemoTenant.JiraParts(clock, network)), null, clock);
}
