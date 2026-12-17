using CommunityToolkit.Mvvm.ComponentModel;
using LibreDevOps.Ldo.App.Pim;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Changes;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Pim;

namespace LibreDevOps.Ldo.App.Approvals;

/// <summary>One request of a decision on several: what the plan will do with it, and afterwards what happened.</summary>
public sealed partial class DecisionLineViewModel : ObservableObject
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => Row.ToString();

    /// <summary>What a screen reader says for its Leave out button, naming the line.</summary>
    public string LeaveOutName => AppTexts.SpokenAct.Format(new TextValue("action", AppTexts.PimLeaveOut.Format()), new TextValue("item", ToString()));

    /// <summary>What a screen reader says for its Put back button, naming the line.</summary>
    public string PutBackName => AppTexts.SpokenAct.Format(new TextValue("action", AppTexts.PimPutBack.Format()), new TextValue("item", ToString()));

    // What the line said when planned, for a line put back after it was left out.
    private string plannedWhat = string.Empty;
    private string plannedHint = string.Empty;
    private LineTone plannedTone = LineTone.Quiet;

    /// <summary>Makes the line for a request, before anything is planned.</summary>
    /// <param name="row">The request.</param>
    public DecisionLineViewModel(ApprovalRowViewModel row) => Row = row;

    /// <summary>The request.</summary>
    public ApprovalRowViewModel Row { get; }

    /// <summary>Its key in the plan, once planned.</summary>
    public string Key { get; private set; } = string.Empty;

    /// <summary>What will happen, why nothing will, or what happened.</summary>
    [ObservableProperty]
    public partial string What { get; private set; } = string.Empty;

    /// <summary>What to do about a problem, or empty.</summary>
    [ObservableProperty]
    public partial string Hint { get; private set; } = string.Empty;

    /// <summary>How it should look.</summary>
    [ObservableProperty]
    public partial LineTone Tone { get; private set; } = LineTone.Quiet;

    /// <summary>Whether it can be taken out of the plan: one that would be sent, or that could not be planned.</summary>
    [ObservableProperty]
    public partial bool CanLeaveOut { get; private set; }

    /// <summary>Whether it was taken out of the plan.</summary>
    [ObservableProperty]
    public partial bool IsLeftOut { get; private set; }

    /// <summary>Shows what the plan will do with the request.</summary>
    /// <param name="change">The plan's row for it.</param>
    internal void Planned(DecisionChange change)
    {
        Key = change.Key;
        (plannedWhat, plannedTone) = change.State switch
        {
            PlannedState.WillChange => ((change.Decision == PimDecision.Approve ? AppTexts.DecisionLineApprove : AppTexts.DecisionLineDeny).Format(), LineTone.Change),
            PlannedState.AsAskedAlready => (AppTexts.DecisionAsAsked.Format(), LineTone.Quiet),
            PlannedState.CannotPlan => (change.Problem?.Text ?? string.Empty, LineTone.Problem),
            PlannedState.LeftAlone or _ => (change.Problem?.Text ?? string.Empty, LineTone.Quiet),
        };
        plannedHint = change.Problem?.Hint ?? string.Empty;
        CanLeaveOut = change.State is PlannedState.WillChange or PlannedState.CannotPlan;
        LeaveOut(false);
    }

    /// <summary>Takes the line out of the plan, or puts it back as it was planned.</summary>
    /// <param name="leftOut">Whether it is left out.</param>
    internal void LeaveOut(bool leftOut)
    {
        IsLeftOut = leftOut;
        What = leftOut ? AppTexts.PimLineLeftOut.Format() : plannedWhat;
        Hint = leftOut ? string.Empty : plannedHint;
        Tone = leftOut ? LineTone.Quiet : plannedTone;
    }

    /// <summary>Shows what became of the request once the plan was sent.</summary>
    /// <param name="outcome">What became of it.</param>
    /// <param name="decision">What was sent.</param>
    internal void Finished(ChangeOutcome outcome, PimDecision decision)
    {
        CanLeaveOut = false;
        (What, Tone) = outcome.Result switch
        {
            ChangeResult.Changed or ChangeResult.WaitingForApproval => ((decision == PimDecision.Approve ? AppTexts.DecisionLineApproved : AppTexts.DecisionLineDenied).Format(), LineTone.Done),
            ChangeResult.AcceptedAnswerUnread => (AppTexts.PimResultUnread.Format(), LineTone.Waiting),
            ChangeResult.Failed => (outcome.Problem?.Text ?? AppTexts.DecisionLineRefused.Format(), LineTone.Problem),
            ChangeResult.NotAttempted or ChangeResult.Stopped or _ => (AppTexts.DecisionLineNotSent.Format(), LineTone.Quiet),
        };
        Hint = outcome.Problem?.Hint ?? string.Empty;
    }

    /// <summary>Clears the plan from the line, for the reason to be changed.</summary>
    internal void Unplanned()
    {
        Key = plannedWhat = plannedHint = string.Empty;
        plannedTone = LineTone.Quiet;
        CanLeaveOut = false;
        LeaveOut(false);
    }
}
