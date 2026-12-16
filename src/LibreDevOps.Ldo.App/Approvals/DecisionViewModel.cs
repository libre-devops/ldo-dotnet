using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Changes;
using LibreDevOps.Ldo.Core.Tracing;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Pim;

namespace LibreDevOps.Ldo.App.Approvals;

/// <summary>Where a decision has got to.</summary>
public enum DecisionStage
{
    /// <summary>The reason is being typed.</summary>
    Asking,

    /// <summary>The request's approval is being read.</summary>
    Reading,

    /// <summary>The plan is shown, waiting to be sent.</summary>
    Planned,

    /// <summary>The decision is being sent.</summary>
    Sending,

    /// <summary>It was sent, or refused.</summary>
    Sent,
}

/// <summary>
/// Approving or denying one request, or several with one reason: the reason first, then the plan
/// read from each request's approval, then the decisions sent once each. Nothing is sent before the
/// plan is shown, a request that cannot be read is left out or nothing is sent, no more than the
/// most changes at once are sent, and a plan more than five minutes old is read again rather than
/// sent.
/// </summary>
public sealed partial class DecisionViewModel : ObservableObject
{
    private static readonly SpanSite Spans = new(AppTelemetry.Source, typeof(DecisionViewModel));
    private readonly ProfileSession session;
    private readonly TimeProvider clock;
    private readonly Func<Task> afterSend;
    private Plan<DecisionChange>? plan;

    /// <summary>Makes the decision for one request or several.</summary>
    /// <param name="rows">The requests, in the order shown.</param>
    /// <param name="decision">Approve or deny.</param>
    /// <param name="session">The profile's session.</param>
    /// <param name="clock">Tells the time.</param>
    /// <param name="afterSend">Called once it is sent, to read the page again.</param>
    /// <exception cref="ArgumentException">There is no request.</exception>
    public DecisionViewModel(IReadOnlyList<ApprovalRowViewModel> rows, PimDecision decision, ProfileSession session, TimeProvider clock, Func<Task> afterSend)
    {
        ArgumentNullException.ThrowIfNull(rows);
        if (rows.Count == 0)
        {
            throw new ArgumentException("A decision is on one request at least.", nameof(rows));
        }

        Rows = rows;
        Decision = decision;
        this.session = session;
        this.clock = clock;
        this.afterSend = afterSend;
        bool approve = decision == PimDecision.Approve;
        Title = IsOne
            ? (approve ? AppTexts.DecisionApproveTitle : AppTexts.DecisionDenyTitle).Format(new TextValue("who", Row.Who))
            : (approve ? AppTexts.DecisionApproveManyTitle : AppTexts.DecisionDenyManyTitle).FormatCount(rows.Count);
        SendText = SendWords(rows.Count);
        foreach (ApprovalRowViewModel row in rows)
        {
            Lines.Add(new DecisionLineViewModel(row));
        }
    }

    /// <summary>The requests.</summary>
    public IReadOnlyList<ApprovalRowViewModel> Rows { get; }

    /// <summary>The first request: the only one, when there is one.</summary>
    public ApprovalRowViewModel Row => Rows[0];

    /// <summary>Whether it is on one request.</summary>
    public bool IsOne => Rows.Count == 1;

    /// <summary>Whether it is on several.</summary>
    public bool IsMany => !IsOne;

    /// <summary>Each request, with what the plan will do with it, and afterwards what happened.</summary>
    public ObservableCollection<DecisionLineViewModel> Lines { get; } = [];

    /// <summary>Approve or deny.</summary>
    public PimDecision Decision { get; }

    /// <summary>Whether it approves.</summary>
    public bool IsApproval => Decision == PimDecision.Approve;

    /// <summary>What is being decided, as a heading.</summary>
    public string Title { get; }

    /// <summary>The send button's words: on several, with how many the plan sends.</summary>
    [ObservableProperty]
    public partial string SendText { get; private set; }

    /// <summary>The reason PIM records with the decision.</summary>
    [ObservableProperty]
    public partial string Reason { get; set; } = string.Empty;

    /// <summary>What is wrong with the reason, or empty.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasReasonProblem))]
    public partial string ReasonProblem { get; private set; } = string.Empty;

    /// <summary>Whether the reason has a problem.</summary>
    public bool HasReasonProblem => ReasonProblem.Length > 0;

    /// <summary>Where it has got to.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsAsking), nameof(IsPlanned), nameof(IsBusy), nameof(IsSent))]
    [NotifyCanExecuteChangedFor(nameof(ReviewCommand), nameof(SendCommand), nameof(BackCommand), nameof(LeaveOutCommand), nameof(PutBackCommand))]
    public partial DecisionStage Stage { get; private set; }

    /// <summary>Whether the reason can be typed.</summary>
    public bool IsAsking => Stage == DecisionStage.Asking;

    /// <summary>Whether the plan is shown.</summary>
    public bool IsPlanned => Stage == DecisionStage.Planned;

    /// <summary>Whether it is reading or sending.</summary>
    public bool IsBusy => Stage is DecisionStage.Reading or DecisionStage.Sending;

    /// <summary>Whether it was sent, or refused.</summary>
    public bool IsSent => Stage == DecisionStage.Sent;

    /// <summary>What the plan or the send came to, in words.</summary>
    [ObservableProperty]
    public partial string Said { get; private set; } = string.Empty;

    /// <summary>What to do about it, or empty.</summary>
    [ObservableProperty]
    public partial string SaidHint { get; private set; } = string.Empty;

    /// <summary>How it went: Good once sent, Attention when nothing will be sent, Problem when refused.</summary>
    [ObservableProperty]
    public partial PageMark Tone { get; private set; }

    /// <summary>Whether the plan can be sent.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SendCommand))]
    public partial bool CanSend { get; private set; }

    private bool CanReview() => Stage == DecisionStage.Asking;

    private bool CanSendPlan() => Stage == DecisionStage.Planned && CanSend;

    private bool CanGoBack() => Stage == DecisionStage.Planned;

    private bool CanChangePlan(DecisionLineViewModel? line) => Stage == DecisionStage.Planned && line is { CanLeaveOut: true };

    [RelayCommand(CanExecute = nameof(CanReview))]
    private async Task ReviewAsync(CancellationToken cancellationToken)
    {
        if (DecisionPlanner.ReasonProblem(Reason) is { } problem)
        {
            ReasonProblem = problem.ToString();
            return;
        }

        ReasonProblem = string.Empty;
        using RootSpan command = Spans.StartRoot("approvals review");
        Stage = DecisionStage.Reading;
        try
        {
            plan = await session.PimDecisions.PlanAsync([.. Rows.Select(row => row.Request)], Decision, Reason, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            Stage = DecisionStage.Asking;
            return;
        }

        foreach (DecisionLineViewModel line in Lines)
        {
            line.Planned(plan.Rows.First(change => change.Request.Id == line.Row.Request.Id));
        }

        Stage = DecisionStage.Planned;
        if (IsOne)
        {
            ShowPlan(plan.Rows[0]);
        }
        else
        {
            ShowPlanOfMany();
        }
    }

    [RelayCommand(CanExecute = nameof(CanChangePlan))]
    private void LeaveOut(DecisionLineViewModel? line)
    {
        if (plan is not null && line is not null)
        {
            plan = plan.LeaveOut(line.Key);
            line.LeaveOut(true);
            ShowPlanOfMany();
        }
    }

    [RelayCommand(CanExecute = nameof(CanChangePlan))]
    private void PutBack(DecisionLineViewModel? line)
    {
        if (plan is not null && line is not null)
        {
            plan = plan.PutBack(line.Key);
            line.LeaveOut(false);
            ShowPlanOfMany();
        }
    }

    [RelayCommand(CanExecute = nameof(CanGoBack))]
    private void Back()
    {
        foreach (DecisionLineViewModel line in Lines)
        {
            line.Unplanned();
        }

        SendText = SendWords(Rows.Count);
        plan = null;
        CanSend = false;
        Said = SaidHint = string.Empty;
        Tone = PageMark.None;
        Stage = DecisionStage.Asking;
    }

    [RelayCommand(CanExecute = nameof(CanSendPlan))]
    private async Task SendAsync()
    {
        if (plan is null)
        {
            return;
        }

        using RootSpan command = Spans.StartRoot("approvals send");

        // A plan more than five minutes old is read again rather than sent.
        if (plan.Check(clock) != PlanCheck.Ready)
        {
            Back();
            Said = AppTexts.PimPlanStale.Format();
            return;
        }

        Stage = DecisionStage.Sending;
        ChangeReport<DecisionChange> report = await ChangeRunner.RunAsync(plan.Confirm(clock), session.PimDecisionSender, new Progress<ChangeProgress>(), CancellationToken.None);
        plan = null;
        CanSend = false;
        foreach (ChangeRow<DecisionChange> row in report.Rows)
        {
            Lines.First(line => line.Key == row.Change.Key).Finished(row.Outcome, Decision);
        }

        if (IsOne)
        {
            ShowSent(report.Rows[0].Outcome);
        }
        else
        {
            ShowSentOfMany(report);
        }

        Stage = DecisionStage.Sent;
        await afterSend();
    }

    private void ShowSent(ChangeOutcome outcome)
    {
        if (outcome.Result == ChangeResult.Changed)
        {
            Show(PageMark.Good, (IsApproval ? AppTexts.DecisionApproved : AppTexts.DecisionDenied).Format(new TextValue("who", Row.Who)), null);
        }
        else
        {
            Show(PageMark.Problem, outcome.Problem?.Text ?? outcome.Result.ToString(), outcome.Problem?.Hint);
        }
    }

    // Each request says what became of it; the summary says how many were sent, and whether one was refused.
    private void ShowSentOfMany(ChangeReport<DecisionChange> report)
    {
        int sent = report.Rows.Count(row => row.Outcome.Result is not (ChangeResult.Failed or ChangeResult.NotAttempted or ChangeResult.Stopped));
        if (report.Rows.Any(row => row.Outcome.Result == ChangeResult.Failed))
        {
            Show(PageMark.Problem, AppTexts.DecisionManyRefused.Format(new TextValue("sent", sent), new TextValue("count", report.Rows.Count)), AppTexts.DecisionManyRefusedHint.Format());
        }
        else
        {
            Show(PageMark.Good, (IsApproval ? AppTexts.DecisionManyApproved : AppTexts.DecisionManyDenied).FormatCount(sent), null);
        }
    }

    private string SendWords(int count) => IsOne
        ? (IsApproval ? AppTexts.DecisionApprove : AppTexts.DecisionDeny).Format()
        : (IsApproval ? AppTexts.DecisionApproveMany : AppTexts.DecisionDenyMany).FormatCount(count);

    // The plan as a whole: ready to send, or the first reason it is not.
    private void ShowPlanOfMany()
    {
        Plan<DecisionChange> planned = plan!;
        CanSend = false;
        SendText = SendWords(planned.ToChange > 0 ? planned.ToChange : Rows.Count);
        switch (planned.Check(clock))
        {
            case PlanCheck.Ready:
                Show(PageMark.None, (IsApproval ? AppTexts.DecisionManyWillApprove : AppTexts.DecisionManyWillDeny).FormatCount(planned.ToChange), AppTexts.DecisionManyOnce.Format());
                CanSend = true;
                break;
            case PlanCheck.HasProblems:
                Show(PageMark.Problem, AppTexts.DecisionManyProblems.Format(), AppTexts.DecisionManyProblemsHint.Format());
                break;
            case PlanCheck.TooMany:
                Show(PageMark.Problem, AppTexts.DecisionManyTooMany.Format(new TextValue("count", planned.ToChange), new TextValue("most", ChangeRules.MaxChanges)), null);
                break;
            case PlanCheck.Stale:
                Back();
                Said = AppTexts.PimPlanStale.Format();
                break;
            case PlanCheck.NothingToChange:
            case PlanCheck.AlreadyConfirmed:
            default:
                Show(PageMark.Attention, AppTexts.DecisionManyNothing.Format(), null);
                break;
        }
    }

    private void ShowPlan(DecisionChange row)
    {
        switch (row.State)
        {
            case PlannedState.WillChange:
                Show(PageMark.None, (IsApproval ? AppTexts.DecisionWillApprove : AppTexts.DecisionWillDeny).Format(new TextValue("who", Row.Who)), AppTexts.DecisionOnce.Format());
                CanSend = true;
                break;
            case PlannedState.AsAskedAlready:
                Show(PageMark.Attention, AppTexts.DecisionAsAsked.Format(), null);
                break;
            case PlannedState.LeftAlone:
            case PlannedState.CannotPlan:
            default:
                Show(PageMark.Problem, row.Problem?.Text ?? string.Empty, row.Problem?.Hint);
                break;
        }
    }

    private void Show(PageMark tone, string said, string? hint)
    {
        Tone = tone;
        Said = said;
        SaidHint = hint ?? string.Empty;
    }
}
