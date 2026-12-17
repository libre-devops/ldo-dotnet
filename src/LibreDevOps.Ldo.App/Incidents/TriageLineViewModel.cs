using CommunityToolkit.Mvvm.ComponentModel;
using LibreDevOps.Ldo.App.Pim;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Changes;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Incidents;

namespace LibreDevOps.Ldo.App.Incidents;

/// <summary>
/// One incident in the triage overlay: what the plan would change on it, and afterwards what
/// became of it. An incident whose fields change and that gets a comment has two rows in the plan.
/// </summary>
public sealed partial class TriageLineViewModel : ObservableObject
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => Row.Title;

    /// <summary>What a screen reader says for its Leave out button, naming the line.</summary>
    public string LeaveOutName => AppTexts.SpokenAct.Format(new TextValue("action", AppTexts.PimLeaveOut.Format()), new TextValue("item", ToString()));

    /// <summary>What a screen reader says for its Put back button, naming the line.</summary>
    public string PutBackName => AppTexts.SpokenAct.Format(new TextValue("action", AppTexts.PimPutBack.Format()), new TextValue("item", ToString()));

    private string plannedWhat = string.Empty;
    private string plannedHint = string.Empty;
    private LineTone plannedTone = LineTone.Quiet;

    /// <summary>Makes the line, before anything is planned.</summary>
    /// <param name="row">The incident's row on the page.</param>
    public TriageLineViewModel(IncidentRowViewModel row)
    {
        ArgumentNullException.ThrowIfNull(row);
        Row = row;
    }

    /// <summary>The incident's row on the page.</summary>
    public IncidentRowViewModel Row { get; }

    /// <summary>The keys of its rows in the plan.</summary>
    public IReadOnlyList<string> Keys { get; private set; } = [];

    /// <summary>What the plan would do, or what was done.</summary>
    [ObservableProperty]
    public partial string What { get; private set; } = string.Empty;

    /// <summary>Why, or what to do about it.</summary>
    [ObservableProperty]
    public partial string Hint { get; private set; } = string.Empty;

    /// <summary>How the line is coloured.</summary>
    [ObservableProperty]
    public partial LineTone Tone { get; private set; } = LineTone.Quiet;

    /// <summary>Whether it would change, so it may be left out.</summary>
    [ObservableProperty]
    public partial bool CanLeaveOut { get; private set; }

    /// <summary>Whether it is left out of the plan.</summary>
    [ObservableProperty]
    public partial bool IsLeftOut { get; private set; }

    /// <summary>Shows what the plan would change on the incident.</summary>
    /// <param name="rows">The incident's rows in the plan.</param>
    public void Planned(IReadOnlyList<IncidentChange> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        Keys = [.. rows.Select(row => row.Key)];
        IncidentChange first = rows[0];
        (plannedWhat, plannedHint, plannedTone) = first.State switch
        {
            PlannedState.WillChange => (Changes(rows), string.Empty, LineTone.Change),
            PlannedState.AsAskedAlready => (AppTexts.TriageAsAsked.Format(), string.Empty, LineTone.Quiet),
            PlannedState.LeftAlone or PlannedState.CannotPlan or _ => (first.Problem?.Text ?? string.Empty, first.Problem?.Hint ?? string.Empty, LineTone.Problem),
        };
        CanLeaveOut = first.State is PlannedState.WillChange or PlannedState.CannotPlan;
        LeaveOut(false);
    }

    /// <summary>Leaves the incident out of the plan, or puts it back.</summary>
    /// <param name="leftOut">Whether it is left out.</param>
    public void LeaveOut(bool leftOut)
    {
        IsLeftOut = leftOut;
        (What, Hint, Tone) = leftOut ? (AppTexts.TriageLeftOut.Format(), string.Empty, LineTone.Quiet) : (plannedWhat, plannedHint, plannedTone);
    }

    /// <summary>Goes back to the form: nothing planned.</summary>
    public void Unplanned()
    {
        Keys = [];
        CanLeaveOut = IsLeftOut = false;
        (What, Hint, Tone) = (string.Empty, string.Empty, LineTone.Quiet);
    }

    /// <summary>Shows what became of the incident's rows that were sent.</summary>
    /// <param name="outcomes">Their outcomes, in the order sent.</param>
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

    // "status to Resolved · owner to nobody · tags BEC, Spray · a comment".
    private static string Changes(IReadOnlyList<IncidentChange> rows)
    {
        List<string> parts = [];
        foreach (IncidentChange row in rows)
        {
            if (row.Status is { } status)
            {
                parts.Add(AppTexts.TriageToStatus.Format(new TextValue("status", IncidentWords.Status(status))));
            }

            if (row.Owner is { } owner)
            {
                parts.Add(owner.Length == 0 ? AppTexts.TriageToNobody.Format() : AppTexts.TriageToOwner.Format(new TextValue("owner", owner)));
            }

            if (row.Classification is { } classification)
            {
                parts.Add(AppTexts.TriageToVerdict.Format(new TextValue("classification", IncidentWords.Verdict(classification)), new TextValue("determination", IncidentWords.Verdict(row.Determination ?? string.Empty))));
            }

            if (row.ResolvingComment is not null)
            {
                parts.Add(AppTexts.TriageToReason.Format());
            }

            if (row.Tags is { } tags)
            {
                parts.Add(tags.Count == 0 ? AppTexts.TriageToNoTags.Format() : AppTexts.TriageToTags.Format(new TextValue("tags", string.Join(", ", tags))));
            }

            if (row.IsComment)
            {
                parts.Add(AppTexts.TriageToComment.Format());
            }
        }

        return string.Join("  ·  ", parts);
    }
}
