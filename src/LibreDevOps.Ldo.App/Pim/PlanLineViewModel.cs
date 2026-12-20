using CommunityToolkit.Mvvm.ComponentModel;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Changes;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Pim;

namespace LibreDevOps.Ldo.App.Pim;

/// <summary>How a line of a plan should look.</summary>
public enum LineTone
{
    /// <summary>It will change.</summary>
    Change,

    /// <summary>Nothing will be sent for it.</summary>
    Quiet,

    /// <summary>It cannot be planned, or it failed.</summary>
    Problem,

    /// <summary>It was done.</summary>
    Done,

    /// <summary>It was sent and waits.</summary>
    Waiting,
}

/// <summary>One role of a plan: what will happen to it, what Microsoft will check, and afterwards what happened.</summary>
public sealed partial class PlanLineViewModel : ObservableObject
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => Name;

    /// <summary>What a screen reader says for its Leave out button, naming the role.</summary>
    public string LeaveOutName => AppTexts.SpokenAct.Format(new TextValue("action", AppTexts.PimLeaveOut.Format()), new TextValue("item", ToString()));

    /// <summary>What a screen reader says for its Put back button, naming the role.</summary>
    public string PutBackName => AppTexts.SpokenAct.Format(new TextValue("action", AppTexts.PimPutBack.Format()), new TextValue("item", ToString()));

    // What the line said when planned, for a line put back after it was left out.
    private readonly string plannedWhat;
    private readonly LineTone plannedTone;
    private readonly IReadOnlyList<string> plannedNotes;

    private PlanLineViewModel(PimChange change, string what, LineTone tone)
    {
        Key = change.Key;
        Role = change.Role;
        Name = change.Name;
        Notes = plannedNotes = change.Problem is { } problem ? [.. Shown(problem)] : change.Notes;
        What = plannedWhat = what;
        Tone = plannedTone = tone;
        CanLeaveOut = change.State is PlannedState.WillChange or PlannedState.CannotPlan;
    }

    /// <summary>The change's key in the plan.</summary>
    public string Key { get; }

    /// <summary>The role's key.</summary>
    public RoleKey Role { get; }

    /// <summary>Whether the line can be taken out of the plan: one that would change, or that could not be planned, before it is sent.</summary>
    [ObservableProperty]
    public partial bool CanLeaveOut { get; private set; }

    /// <summary>Whether the line was taken out of the plan.</summary>
    [ObservableProperty]
    public partial bool IsLeftOut { get; private set; }

    /// <summary>Takes the line out of the plan, or puts it back as it was planned.</summary>
    /// <param name="leftOut">Whether it is left out.</param>
    public void LeaveOut(bool leftOut)
    {
        IsLeftOut = leftOut;
        What = leftOut ? AppTexts.PimLineLeftOut.Format() : plannedWhat;
        Tone = leftOut ? LineTone.Quiet : plannedTone;
        Notes = leftOut ? [] : plannedNotes;
    }

    /// <summary>The role, by name.</summary>
    public string Name { get; }

    /// <summary>What will happen, or why nothing will.</summary>
    [ObservableProperty]
    public partial string What { get; set; }

    /// <summary>How it should look.</summary>
    [ObservableProperty]
    public partial LineTone Tone { get; set; }

    /// <summary>What Microsoft will check that the app cannot, or what to do about a problem.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<string> Notes { get; set; }

    /// <summary>Whether the change was sent, or left unsent once others were: it has an outcome.</summary>
    public bool IsFinished { get; private set; }

    /// <summary>Makes the line for a planned role.</summary>
    /// <param name="change">The role's plan.</param>
    /// <returns>The line.</returns>
    public static PlanLineViewModel Of(PimChange change)
    {
        ArgumentNullException.ThrowIfNull(change);
        return change.State switch
        {
            PlannedState.WillChange when change.Action == PimAction.Deactivate => new(change, AppTexts.PimLineDeactivate.Format(), LineTone.Change),
            PlannedState.WillChange => new(change, Activation(change), LineTone.Change),
            PlannedState.AsAskedAlready => new(change, (change.Action == PimAction.Activate ? AppTexts.PimLineActiveAlready : AppTexts.PimLineInactiveAlready).Format(), LineTone.Quiet),
            PlannedState.LeftAlone => new(change, LeftAlone(change.Why), LineTone.Quiet),
            PlannedState.CannotPlan => new(change, change.Problem?.Text ?? string.Empty, LineTone.Problem),
            _ => new(change, change.State.ToString(), LineTone.Quiet),
        };
    }

    /// <summary>Once the plan has gone, nothing can be left out of it or put back.</summary>
    public void Seal() => CanLeaveOut = false;

    /// <summary>Shows what became of the role once it was sent.</summary>
    /// <param name="outcome">What became of it.</param>
    public void Finished(ChangeOutcome outcome)
    {
        ArgumentNullException.ThrowIfNull(outcome);
        (TextEntry words, LineTone tone) = outcome.Result switch
        {
            ChangeResult.Changed => (AppTexts.PimResultChanged, LineTone.Done),
            ChangeResult.WaitingForApproval => (AppTexts.PimResultWaiting, LineTone.Waiting),
            ChangeResult.AcceptedAnswerUnread => (AppTexts.PimResultUnread, LineTone.Waiting),
            ChangeResult.Failed => (AppTexts.PimResultFailed, LineTone.Problem),
            ChangeResult.NotAttempted => (AppTexts.PimResultNotAttempted, LineTone.Quiet),
            ChangeResult.Stopped => (AppTexts.PimResultStopped, LineTone.Quiet),
            _ => (AppTexts.PimResultFailed, LineTone.Problem),
        };
        What = words.Format();
        Tone = tone;
        IsFinished = true;
        CanLeaveOut = false;
        List<string> notes = [];
        if (outcome.ServiceStatus is { Length: > 0 } status)
        {
            notes.Add(AppTexts.PimResultStatus.Format(new TextValue("status", status)));
        }

        if (outcome.Problem is { } problem)
        {
            notes.AddRange(Shown(problem));
        }

        Notes = notes;
    }

    private static string Activation(PimChange change)
    {
        TextValue duration = new("duration", Durations.Compact(change.Duration ?? TimeSpan.Zero));
        return (change.DurationWasChosen ? AppTexts.PimLineActivate : AppTexts.PimLineActivateLongest).Format(duration);
    }

    private static string LeftAlone(LeftAloneWhy why) => why switch
    {
        LeftAloneWhy.WaitingForApproval => AppTexts.PimLineWaiting.Format(),
        LeftAloneWhy.AssignedOutright => AppTexts.PimLineAssigned.Format(),
        LeftAloneWhy.ActivatedTooRecently => AppTexts.PimLineTooSoon.Format(),
        LeftAloneWhy.ActivationInProgress => AppTexts.PimLineInProgress.Format(),
        LeftAloneWhy.None => string.Empty,
        _ => why.ToString(),
    };

    private static IEnumerable<string> Shown(Problem problem)
    {
        yield return problem.Text;
        if (problem.Hint is { Length: > 0 } hint)
        {
            yield return hint;
        }
    }
}
