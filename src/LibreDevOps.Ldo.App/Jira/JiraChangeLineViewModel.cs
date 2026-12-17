using CommunityToolkit.Mvvm.ComponentModel;
using LibreDevOps.Ldo.App.Pim;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Atlassian.Jira;
using LibreDevOps.Ldo.Core.Changes;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Jira;

/// <summary>One issue on the change panel: what the plan will do with it, then what became of it.</summary>
public sealed partial class JiraChangeLineViewModel : ObservableObject
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => Row.ToString();

    /// <summary>What a screen reader says for its Leave out button, naming the line.</summary>
    public string LeaveOutName => AppTexts.SpokenAct.Format(new TextValue("action", AppTexts.PimLeaveOut.Format()), new TextValue("item", ToString()));

    /// <summary>What a screen reader says for its Put back button, naming the line.</summary>
    public string PutBackName => AppTexts.SpokenAct.Format(new TextValue("action", AppTexts.PimPutBack.Format()), new TextValue("item", ToString()));

    private string plannedWhat = string.Empty;
    private string plannedHint = string.Empty;
    private LineTone plannedTone = LineTone.Quiet;

    /// <summary>Makes the line for an issue.</summary>
    /// <param name="row">The issue, as the search found it.</param>
    public JiraChangeLineViewModel(JiraIssueRowViewModel row)
    {
        ArgumentNullException.ThrowIfNull(row);
        Row = row;
    }

    /// <summary>The issue.</summary>
    public JiraIssueRowViewModel Row { get; }

    /// <summary>The keys of the plan's rows for it.</summary>
    public IReadOnlyList<string> Keys { get; private set; } = [];

    /// <summary>What will change, or what became of it.</summary>
    [ObservableProperty]
    public partial string What { get; private set; } = string.Empty;

    /// <summary>What to do about a problem, or empty.</summary>
    [ObservableProperty]
    public partial string Hint { get; private set; } = string.Empty;

    /// <summary>How it reads: a change, quiet, a problem or done.</summary>
    [ObservableProperty]
    public partial LineTone Tone { get; private set; } = LineTone.Quiet;

    /// <summary>Whether it can be left out of the plan.</summary>
    [ObservableProperty]
    public partial bool CanLeaveOut { get; private set; }

    /// <summary>Whether it is left out.</summary>
    [ObservableProperty]
    public partial bool IsLeftOut { get; private set; }

    /// <summary>Shows what the plan will do with it.</summary>
    /// <param name="rows">The plan's rows for it; one at least.</param>
    public void Planned(IReadOnlyList<JiraChange> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        Keys = [.. rows.Select(row => row.Key)];
        JiraChange first = rows[0];
        (plannedWhat, plannedHint, plannedTone) = first.State switch
        {
            PlannedState.WillChange => (Changes(rows), string.Empty, LineTone.Change),
            PlannedState.AsAskedAlready => (AppTexts.TriageAsAsked.Format(), string.Empty, LineTone.Quiet),
            PlannedState.LeftAlone or PlannedState.CannotPlan or _ => (first.Problem?.Text ?? string.Empty, first.Problem?.Hint ?? string.Empty, LineTone.Problem),
        };
        CanLeaveOut = first.State is PlannedState.WillChange or PlannedState.CannotPlan;
        LeaveOut(false);
    }

    /// <summary>Leaves it out of the plan, or puts it back.</summary>
    /// <param name="leftOut">Whether it is left out.</param>
    public void LeaveOut(bool leftOut)
    {
        IsLeftOut = leftOut;
        (What, Hint, Tone) = leftOut ? (AppTexts.TriageLeftOut.Format(), string.Empty, LineTone.Quiet) : (plannedWhat, plannedHint, plannedTone);
    }

    /// <summary>Forgets the plan, back to the form.</summary>
    public void Unplanned()
    {
        Keys = [];
        CanLeaveOut = IsLeftOut = false;
        (What, Hint, Tone) = (string.Empty, string.Empty, LineTone.Quiet);
    }

    /// <summary>Shows what became of its changes.</summary>
    /// <param name="outcomes">What became of each of its rows sent.</param>
    public void Finished(IReadOnlyList<ChangeOutcome> outcomes)
    {
        ArgumentNullException.ThrowIfNull(outcomes);
        CanLeaveOut = false;
        if (outcomes.Count == 0)
        {
            return;
        }

        ChangeOutcome? failed = outcomes.FirstOrDefault(outcome => outcome.Result == ChangeResult.Failed);
        (What, Hint, Tone) = (failed, outcomes.All(outcome => outcome.Result is ChangeResult.Changed or ChangeResult.AcceptedAnswerUnread)) switch
        {
            ({ } refused, _) => (refused.Problem?.Text ?? refused.Result.ToString(), refused.Problem?.Hint ?? string.Empty, LineTone.Problem),
            (null, true) => (AppTexts.TriageChanged.Format(), string.Empty, LineTone.Done),
            _ => (AppTexts.TriageNotSent.Format(), string.Empty, LineTone.Quiet),
        };
    }

    // "assignee to Sam Patel · labels phishing added · status to Done (by Approve) · a comment".
    private static string Changes(IReadOnlyList<JiraChange> rows)
    {
        List<string> parts = [];
        foreach (JiraChange row in rows)
        {
            switch (row.Kind)
            {
                case JiraChangeKind.Assignee:
                    parts.Add(row.AssigneeName is { } name ? AppTexts.JiraToAssignee.Format(new TextValue("name", name)) : AppTexts.JiraToNobody.Format());
                    break;
                case JiraChangeKind.Labels:
                    if (row.LabelsAdded.Count > 0)
                    {
                        parts.Add(AppTexts.JiraToLabelsAdded.Format(new TextValue("labels", string.Join(", ", row.LabelsAdded))));
                    }

                    if (row.LabelsRemoved.Count > 0)
                    {
                        parts.Add(AppTexts.JiraToLabelsRemoved.Format(new TextValue("labels", string.Join(", ", row.LabelsRemoved))));
                    }

                    break;
                case JiraChangeKind.Status:
                    parts.Add(AppTexts.JiraToStatus.Format(new TextValue("status", row.Transition?.To ?? string.Empty), new TextValue("move", row.Transition?.Name ?? string.Empty)));
                    break;
                case JiraChangeKind.Comment:
                    parts.Add(AppTexts.JiraToComment.Format());
                    break;
                case null:
                default:
                    break;
            }
        }

        return string.Join("  ·  ", parts);
    }
}
