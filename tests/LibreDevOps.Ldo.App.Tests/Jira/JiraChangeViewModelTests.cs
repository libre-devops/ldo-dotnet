using LibreDevOps.Ldo.App.Incidents;
using LibreDevOps.Ldo.App.Jira;
using LibreDevOps.Ldo.App.Pim;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.Atlassian;
using LibreDevOps.Ldo.Atlassian.Jira;
using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.Demo.Network;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.App.Tests.Jira;

[TestClass]
public sealed class JiraChangeViewModelTests : IDisposable
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 0, 0, TimeSpan.Zero));
    private readonly DemoNetwork network;
    private readonly AtlassianSession session;
    private int sends;

    public JiraChangeViewModelTests()
    {
        network = new DemoNetwork(clock, strict: true);
        session = new AtlassianSession(DemoTenant.JiraProfile, DemoTenant.JiraParts(clock, network));
    }

    public void Dispose() => network.Dispose();

    [TestMethod]
    public async Task One_issue_is_asked_about_planned_and_sent_and_the_page_is_told()
    {
        JiraChangeViewModel change = await PanelAsync("SOC-1050");
        Assert.AreEqual(("Change SOC-1050: Renew the Defender API client secret before it ends", false, TriageStage.Asking), (change.Title, change.ShowsLines, change.Stage));
        Assert.AreEqual("Leave as it is|Me|Nobody|Someone else", string.Join('|', change.Assignees.Select(choice => choice.Text)));

        change.ChooseCommand.Execute(change.Assignees[3]);
        Assert.IsTrue(change.IsPersonNamed);
        change.PersonName = "robin";
        change.StatusText = "in progress";
        change.AddLabels = "triaged, secrets";
        change.RemoveLabels = "expiry";
        change.Comment = "Picked up.";
        await change.ReviewCommand.ExecuteAsync(null);

        Assert.AreEqual((TriageStage.Planned, true, true), (change.Stage, change.ShowsLines, change.SendCommand.CanExecute(null)));
        JiraChangeLineViewModel line = change.Lines.Single();
        Assert.AreEqual("assignee to Robin Shaw  ·  labels triaged, secrets added  ·  labels expiry taken away  ·  status to In Progress (by Start work)  ·  a comment", line.What);
        Assert.AreEqual((LineTone.Change, "Send 4 changes", "4 changes to send."), (line.Tone, change.SendText, change.Said));
        Assert.Contains("Jira emails an issue's watchers", change.SaidHint);

        await change.SendCommand.ExecuteAsync(null);

        Assert.AreEqual((TriageStage.Sent, PageMark.Good, "Sent 4 changes.", 1), (change.Stage, change.Tone, change.Said, sends));
        Assert.AreEqual((LineTone.Done, "Changed.", false), (line.Tone, line.What, line.Row.IsTicked));
        Assert.AreEqual("In Progress", (await session.Jira.IssueAsync("SOC-1050", CancellationToken.None)).Status);
        SpokenLines.AssertEachSaysWhatItIs(change);
    }

    [TestMethod]
    public async Task What_is_wrong_with_the_ask_is_said_before_anything_is_read()
    {
        JiraChangeViewModel change = await PanelAsync("SOC-1050");

        await change.ReviewCommand.ExecuteAsync(null);
        Assert.AreEqual((true, "Nothing is asked: choose who gets them, a status, labels or a comment."), (change.HasAskProblem, change.AskProblem));
        change.ChooseCommand.Execute(change.Assignees[3]);
        await change.ReviewCommand.ExecuteAsync(null);
        Assert.AreEqual("Give the person's name or email, or choose another assignee.", change.AskProblem);
        change.ChooseCommand.Execute(change.Assignees[0]);
        change.AddLabels = "a";
        change.RemoveLabels = "a";
        await change.ReviewCommand.ExecuteAsync(null);

        Assert.AreEqual(("A label cannot be both added and taken away: a.", TriageStage.Asking), (change.AskProblem, change.Stage));
    }

    [TestMethod]
    public async Task Several_issues_each_say_what_will_change_or_why_not_and_one_left_out_lets_the_rest_go()
    {
        JiraChangeViewModel change = await PanelAsync("SOC-1047", "SOC-1050", "SOC-1040");
        Assert.AreEqual(("Change 3 issues", true), (change.Title, change.ShowsLines));
        change.StatusText = "Done";

        await change.ReviewCommand.ExecuteAsync(null);

        Assert.AreEqual((LineTone.Problem, LineTone.Change, LineTone.Quiet), (change.Lines[0].Tone, change.Lines[1].Tone, change.Lines[2].Tone));
        Assert.AreEqual("2 transitions take SOC-1047 from In Review to Done.", change.Lines[0].What);
        Assert.AreEqual("Already as asked: nothing to change.", change.Lines[2].What);
        Assert.AreEqual((PageMark.Problem, false), (change.Tone, change.SendCommand.CanExecute(null)));
        Assert.IsFalse(change.LeaveOutCommand.CanExecute(change.Lines[2]));

        change.LeaveOutCommand.Execute(change.Lines[0]);
        Assert.AreEqual((true, "Left out.", "Send 1 change"), (change.Lines[0].IsLeftOut, change.Lines[0].What, change.SendText));
        change.PutBackCommand.Execute(change.Lines[0]);
        Assert.IsFalse(change.SendCommand.CanExecute(null));
        change.LeaveOutCommand.Execute(change.Lines[0]);
        await change.SendCommand.ExecuteAsync(null);

        Assert.AreEqual(("Left out.", "Changed."), (change.Lines[0].What, change.Lines[1].What));
    }

    [TestMethod]
    public async Task Going_back_forgets_the_plan_and_a_second_ask_uses_the_transition_named()
    {
        JiraChangeViewModel change = await PanelAsync("SOC-1047");
        change.StatusText = "Done";
        await change.ReviewCommand.ExecuteAsync(null);

        change.BackCommand.Execute(null);
        Assert.AreEqual((TriageStage.Asking, string.Empty, string.Empty, PageMark.None), (change.Stage, change.Lines[0].What, change.Said, change.Tone));
        change.ViaText = "Approve";
        await change.ReviewCommand.ExecuteAsync(null);

        Assert.AreEqual("status to Done (by Approve)", change.Lines[0].What);
    }

    [TestMethod]
    public async Task An_issue_already_as_asked_has_nothing_to_send()
    {
        JiraChangeViewModel change = await PanelAsync("SOC-1050");
        change.ChooseCommand.Execute(change.Assignees[2]);

        await change.ReviewCommand.ExecuteAsync(null);

        Assert.AreEqual((PageMark.Attention, "Nothing to send: every issue is already as asked.", false), (change.Tone, change.Said, change.SendCommand.CanExecute(null)));
    }

    [TestMethod]
    public async Task A_refusal_stops_the_rest_and_says_what_to_do()
    {
        JiraChangeViewModel change = await PanelAsync("OPS-212", "SOC-1051");
        change.AddLabels = "weekend";
        await change.ReviewCommand.ExecuteAsync(null);

        await change.SendCommand.ExecuteAsync(null);

        Assert.AreEqual((PageMark.Problem, "0 of 2 changes sent: one was refused, so the rest were not tried."), (change.Tone, change.Said));
        Assert.Contains("project's own permission", change.Lines[0].Hint);
        Assert.AreEqual(("Not sent: an earlier change was refused.", true), (change.Lines[1].What, change.Lines[1].Row.IsTicked));
    }

    [TestMethod]
    public async Task A_plan_gone_stale_is_read_again_rather_than_sent()
    {
        JiraChangeViewModel change = await PanelAsync("SOC-1050");
        change.Comment = "Seen.";
        await change.ReviewCommand.ExecuteAsync(null);
        clock.Advance(TimeSpan.FromMinutes(6));

        await change.SendCommand.ExecuteAsync(null);

        Assert.AreEqual(TriageStage.Asking, change.Stage);
        Assert.Contains("five minutes", change.Said);
        Assert.AreEqual(0, sends);
    }

    [TestMethod]
    public async Task A_plan_gone_stale_while_leaving_one_out_goes_back_too()
    {
        JiraChangeViewModel change = await PanelAsync("SOC-1050", "SOC-1049");
        change.Comment = "Seen.";
        await change.ReviewCommand.ExecuteAsync(null);
        clock.Advance(TimeSpan.FromMinutes(6));

        change.LeaveOutCommand.Execute(change.Lines[0]);

        Assert.AreEqual(TriageStage.Asking, change.Stage);
    }

    [TestMethod]
    public async Task More_changes_than_are_sent_at_once_are_refused_until_some_are_left_out()
    {
        JiraChangeViewModel change = await PanelAsync("SOC-1051", "SOC-1050", "SOC-1049", "SOC-1047", "SOC-1040", "SOC-1001", "OPS-212", "OPS-210", "OPS-205");
        change.AddLabels = "reviewed";
        change.Comment = "Reviewed in the weekly meeting.";
        change.ChooseCommand.Execute(change.Assignees[2]);

        await change.ReviewCommand.ExecuteAsync(null);

        Assert.AreEqual(PageMark.Problem, change.Tone);
        Assert.StartsWith("That is 25 changes", change.Said);
        Assert.IsFalse(change.SendCommand.CanExecute(null));
    }

    [TestMethod]
    public async Task Reviewing_that_is_stopped_goes_back_to_the_form()
    {
        // Each answer waits a second on the fake clock, so the review is still reading when stopped.
        using DemoNetwork slow = new(clock, strict: true, TimeSpan.FromSeconds(1));
        AtlassianSession waiting = new(DemoTenant.JiraProfile, DemoTenant.JiraParts(clock, slow));
        JiraIssue issue = new("SOC-1050", "s", "To Do", false, null, null);
        JiraChangeViewModel change = new([new JiraIssueRowViewModel(issue)], waiting, clock, () => Task.CompletedTask) { Comment = "Seen." };

        Task review = change.ReviewCommand.ExecuteAsync(null);
        Assert.AreEqual((TriageStage.Reading, true, "Reading each issue..."), (change.Stage, change.IsBusy, change.BusyText));
        change.ReviewCommand.Cancel();
        await review;

        Assert.AreEqual(TriageStage.Asking, change.Stage);
    }

    [TestMethod]
    public void A_change_is_to_one_issue_at_least() =>
        Assert.ThrowsExactly<ArgumentException>(() => new JiraChangeViewModel([], session, clock, () => Task.CompletedTask));

    // The panel for issues found by the demo site's search, as the page would open it.
    private async Task<JiraChangeViewModel> PanelAsync(params string[] keys)
    {
        JiraSearch found = await session.Jira.SearchAsync("labels != nothing ORDER BY updated DESC", 50, CancellationToken.None);
        JiraIssueRowViewModel[] rows = [.. keys.Select(key => new JiraIssueRowViewModel(found.Issues.Single(issue => issue.Key == key)) { IsTicked = true })];
        return new JiraChangeViewModel(rows, session, clock, () =>
        {
            sends++;
            return Task.CompletedTask;
        });
    }
}
