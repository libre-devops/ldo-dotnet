using LibreDevOps.Ldo.App.Jira;
using LibreDevOps.Ldo.App.Pim;
using LibreDevOps.Ldo.Atlassian.Jira;
using LibreDevOps.Ldo.Core.Changes;

namespace LibreDevOps.Ldo.App.Tests.Jira;

[TestClass]
public sealed class JiraChangeLineViewModelTests
{
    private static readonly JiraIssue Issue = new("SOC-7", "s", "To Do", false, null, null);

    [TestMethod]
    public void Nobody_and_labels_only_taken_away_read_as_such()
    {
        JiraChangeLineViewModel line = new(new JiraIssueRowViewModel(Issue));

        line.Planned([Row(JiraChangeKind.Assignee), Row(JiraChangeKind.Labels) with { LabelsRemoved = ["a", "b"] }, Row(null)]);

        Assert.AreEqual("no assignee  ·  labels a, b taken away", line.What);
        Assert.AreEqual("SOC-7 assignee|SOC-7 labels|SOC-7 x", string.Join('|', line.Keys));
    }

    [TestMethod]
    public void A_line_with_nothing_back_or_a_refusal_without_words_still_reads()
    {
        JiraChangeLineViewModel line = new(new JiraIssueRowViewModel(Issue));
        line.Planned([Row(JiraChangeKind.Comment)]);

        line.Finished([]);
        Assert.AreEqual((LineTone.Change, false), (line.Tone, line.CanLeaveOut));
        line.Finished([new ChangeOutcome(ChangeResult.Failed, null, null)]);

        Assert.AreEqual((LineTone.Problem, "Failed", string.Empty), (line.Tone, line.What, line.Hint));
    }

    [TestMethod]
    public void A_row_that_cannot_be_planned_with_no_problem_reads_as_nothing()
    {
        JiraChangeLineViewModel line = new(new JiraIssueRowViewModel(Issue));

        line.Planned([Row(null) with { State = PlannedState.CannotPlan }]);

        Assert.AreEqual((LineTone.Problem, string.Empty, true), (line.Tone, line.What, line.CanLeaveOut));
    }

    private static JiraChange Row(JiraChangeKind? kind) => new()
    {
        Key = kind is { } known ? JiraChange.KeyOf("SOC-7", known) : "SOC-7 x",
        Name = "SOC-7 s",
        State = PlannedState.WillChange,
        Asked = "SOC-7",
        Issue = Issue,
        Kind = kind,
        AccountId = string.Empty,
        Transition = kind == JiraChangeKind.Status ? new JiraTransition("21", "Start work", "In Progress", []) : null,
    };
}
