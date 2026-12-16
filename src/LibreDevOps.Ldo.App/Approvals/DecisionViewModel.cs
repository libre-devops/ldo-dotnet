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
/// Approving or denying one request: the reason first, then the plan read from the request's
/// approval, then the decision sent once. Nothing is sent before the plan is shown, and a plan
/// more than five minutes old is read again rather than sent.
/// </summary>
public sealed partial class DecisionViewModel : ObservableObject
{
    private static readonly SpanSite Spans = new(AppTelemetry.Source, typeof(DecisionViewModel));
    private readonly ProfileSession session;
    private readonly TimeProvider clock;
    private readonly Func<Task> afterSend;
    private Plan<DecisionChange>? plan;

    /// <summary>Makes the decision for a request.</summary>
    /// <param name="row">The request.</param>
    /// <param name="decision">Approve or deny.</param>
    /// <param name="session">The profile's session.</param>
    /// <param name="clock">Tells the time.</param>
    /// <param name="afterSend">Called once it is sent, to read the page again.</param>
    public DecisionViewModel(ApprovalRowViewModel row, PimDecision decision, ProfileSession session, TimeProvider clock, Func<Task> afterSend)
    {
        ArgumentNullException.ThrowIfNull(row);
        Row = row;
        Decision = decision;
        this.session = session;
        this.clock = clock;
        this.afterSend = afterSend;
        TextValue who = new("who", row.Who);
        Title = (decision == PimDecision.Approve ? AppTexts.DecisionApproveTitle : AppTexts.DecisionDenyTitle).Format(who);
        SendText = (decision == PimDecision.Approve ? AppTexts.DecisionApprove : AppTexts.DecisionDeny).Format();
    }

    /// <summary>The request.</summary>
    public ApprovalRowViewModel Row { get; }

    /// <summary>Approve or deny.</summary>
    public PimDecision Decision { get; }

    /// <summary>Whether it approves.</summary>
    public bool IsApproval => Decision == PimDecision.Approve;

    /// <summary>What is being decided, as a heading.</summary>
    public string Title { get; }

    /// <summary>The send button's words.</summary>
    public string SendText { get; }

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
    [NotifyCanExecuteChangedFor(nameof(ReviewCommand), nameof(SendCommand), nameof(BackCommand))]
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
            plan = await session.PimDecisions.PlanAsync([Row.Request], Decision, Reason, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            Stage = DecisionStage.Asking;
            return;
        }

        ShowPlan(plan.Rows[0]);
        Stage = DecisionStage.Planned;
    }

    [RelayCommand(CanExecute = nameof(CanGoBack))]
    private void Back()
    {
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
        ChangeOutcome outcome = report.Rows[0].Outcome;
        if (outcome.Result == ChangeResult.Changed)
        {
            Show(PageMark.Good, (IsApproval ? AppTexts.DecisionApproved : AppTexts.DecisionDenied).Format(new TextValue("who", Row.Who)), null);
        }
        else
        {
            Show(PageMark.Problem, outcome.Problem?.Text ?? outcome.Result.ToString(), outcome.Problem?.Hint);
        }

        Stage = DecisionStage.Sent;
        await afterSend();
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
