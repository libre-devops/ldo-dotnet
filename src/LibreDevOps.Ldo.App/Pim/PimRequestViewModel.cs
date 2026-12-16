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

namespace LibreDevOps.Ldo.App.Pim;

/// <summary>Where a request stands.</summary>
public enum RequestStage
{
    /// <summary>The person is filling it in.</summary>
    Asking,

    /// <summary>The planner is reading what it needs.</summary>
    Reading,

    /// <summary>The plan is shown, waiting for the person to send it.</summary>
    Planned,

    /// <summary>It is being sent: it cannot be stopped or closed now.</summary>
    Sending,

    /// <summary>It was sent, and each role shows what became of it.</summary>
    Sent,
}

/// <summary>
/// Activating or deactivating one role or several: the person fills it in, reviews the plan the
/// real planner makes, leaves out what should wait, and sends it. Nothing is sent before Send,
/// and a plan is sent once.
/// </summary>
public sealed partial class PimRequestViewModel : ObservableObject
{
    private static readonly SpanSite Spans = new(AppTelemetry.Source, typeof(PimRequestViewModel));

    private readonly ProfileSession session;
    private readonly TimeProvider clock;
    private readonly Func<Task> afterSend;
    private Plan<PimChange>? plan;

    /// <summary>Makes the request for a row's action.</summary>
    /// <param name="row">The role.</param>
    /// <param name="session">The profile's session, whose planner and sender it uses.</param>
    /// <param name="clock">Tells the time, for when a plan is too old.</param>
    /// <param name="afterSend">What to do once it was sent: the page reads the roles again.</param>
    public PimRequestViewModel(PimRoleRowViewModel row, ProfileSession session, TimeProvider clock, Func<Task> afterSend)
        : this(One(row), row.Action, session, clock, afterSend)
    {
    }

    /// <summary>Makes the request for one action on several roles, planned and sent together.</summary>
    /// <param name="rows">The roles, in the order they are sent: Azure, Entra, then groups, as listed.</param>
    /// <param name="action">Activate or deactivate.</param>
    /// <param name="session">The profile's session, whose planner and sender it uses.</param>
    /// <param name="clock">Tells the time, for when a plan is too old.</param>
    /// <param name="afterSend">What to do once it was sent: the page reads the roles again.</param>
    public PimRequestViewModel(IReadOnlyList<PimRoleRowViewModel> rows, PimAction action, ProfileSession session, TimeProvider clock, Func<Task> afterSend)
    {
        ArgumentNullException.ThrowIfNull(rows);
        if (rows.Count == 0)
        {
            throw new ArgumentException("A request is for one role or more.", nameof(rows));
        }

        Rows = rows;
        this.session = session;
        this.clock = clock;
        this.afterSend = afterSend;
        Action = action;
        if (rows.Count == 1)
        {
            Title = (IsActivation ? AppTexts.PimRequestActivate : AppTexts.PimRequestDeactivate).Format(new TextValue("role", Row.Role));
            Where = AppTexts.PimRequestOn.Format(new TextValue("scope", Row.Scope));
            WhereDetail = Row.Place;
        }
        else
        {
            Title = (IsActivation ? AppTexts.PimRequestActivateMany : AppTexts.PimRequestDeactivateMany).FormatCount(rows.Count);
            Where = Names(rows);
            WhereDetail = string.Join(Environment.NewLine, rows.Select(each => $"{each.Role} ({each.Scope})"));
        }

        Reason = Duration = Ticket = TicketSystem = string.Empty;
        ReasonError = DurationError = TicketError = SystemError = Summary = Blocked = string.Empty;
        SendText = AppTexts.PimSend.Format();
        Note = AppTexts.PimSentOnce.Format();
    }

    /// <summary>The first role, or the only one.</summary>
    public PimRoleRowViewModel Row => Rows[0];

    /// <summary>The roles, in the order they are sent.</summary>
    public IReadOnlyList<PimRoleRowViewModel> Rows { get; }

    /// <summary>Every role asked for, with where each is held: shown when the pointer rests on <see cref="Where" />.</summary>
    public string WhereDetail { get; }

    /// <summary>The roles taken out of the plan: still chosen on the page once the request closes, for the next go.</summary>
    public IReadOnlySet<RoleKey> LeftOut => Lines.Where(line => line.IsLeftOut).Select(line => line.Role).ToHashSet();

    /// <summary>The send button's words: what it will do, once there is a plan.</summary>
    [ObservableProperty]
    public partial string SendText { get; private set; }

    /// <summary>Why the plan cannot be sent as it stands, or nothing.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsBlocked))]
    public partial string Blocked { get; private set; }

    /// <summary>Whether the plan cannot be sent as it stands.</summary>
    public bool IsBlocked => Blocked.Length > 0;

    /// <summary>Activate or deactivate.</summary>
    public PimAction Action { get; }

    /// <summary>Whether it is an activation, which takes a reason, a duration and a ticket.</summary>
    public bool IsActivation => Action == PimAction.Activate;

    /// <summary>The panel's title.</summary>
    public string Title { get; }

    /// <summary>Where the role is held.</summary>
    public string Where { get; }

    /// <summary>The reason PIM records.</summary>
    [ObservableProperty]
    public partial string Reason { get; set; }

    /// <summary>How long, as typed: empty for the role's longest.</summary>
    [ObservableProperty]
    public partial string Duration { get; set; }

    /// <summary>The ticket's number.</summary>
    [ObservableProperty]
    public partial string Ticket { get; set; }

    /// <summary>The ticket system's name.</summary>
    [ObservableProperty]
    public partial string TicketSystem { get; set; }

    /// <summary>What is wrong with the reason, or nothing.</summary>
    [ObservableProperty]
    public partial string ReasonError { get; set; }

    /// <summary>What is wrong with the duration, or nothing.</summary>
    [ObservableProperty]
    public partial string DurationError { get; set; }

    /// <summary>What is wrong with the ticket, or nothing.</summary>
    [ObservableProperty]
    public partial string TicketError { get; set; }

    /// <summary>What is wrong with the ticket system, or nothing.</summary>
    [ObservableProperty]
    public partial string SystemError { get; set; }

    /// <summary>Where it stands.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsBusy), nameof(IsPlanned), nameof(IsSent), nameof(CanEdit), nameof(BusyText))]
    [NotifyCanExecuteChangedFor(nameof(ReviewCommand), nameof(SendCommand), nameof(LeaveOutCommand), nameof(PutBackCommand))]
    public partial RequestStage Stage { get; set; }

    /// <summary>Whether something is being read or sent.</summary>
    public bool IsBusy => Stage is RequestStage.Reading or RequestStage.Sending;

    /// <summary>What is being done, in words.</summary>
    public string BusyText => Stage == RequestStage.Sending ? AppTexts.PimSending.Format() : AppTexts.PimReading.Format();

    /// <summary>Whether a plan is shown.</summary>
    public bool IsPlanned => Stage == RequestStage.Planned;

    /// <summary>Whether it was sent.</summary>
    public bool IsSent => Stage == RequestStage.Sent;

    /// <summary>Whether the fields can be changed.</summary>
    public bool CanEdit => Stage is RequestStage.Asking or RequestStage.Planned;

    /// <summary>Whether the panel may be closed: never while a request is in flight.</summary>
    public bool CanClose => Stage != RequestStage.Sending;

    /// <summary>The plan's roles, and afterwards what became of each.</summary>
    public ObservableCollection<PlanLineViewModel> Lines { get; } = [];

    /// <summary>How many roles the plan changes, in words.</summary>
    [ObservableProperty]
    public partial string Summary { get; set; }

    /// <summary>What the person should know before sending.</summary>
    [ObservableProperty]
    public partial string Note { get; set; }

    partial void OnReasonChanged(string value) => Edited();

    partial void OnDurationChanged(string value) => Edited();

    partial void OnTicketChanged(string value) => Edited();

    partial void OnTicketSystemChanged(string value) => Edited();

    partial void OnStageChanged(RequestStage value) => OnPropertyChanged(nameof(CanClose));

    // A change to what is asked makes the plan shown no longer the one that would be sent.
    private void Edited()
    {
        if (Stage == RequestStage.Planned)
        {
            plan = null;
            Lines.Clear();
            Summary = Blocked = string.Empty;
            SendText = AppTexts.PimSend.Format();
            Stage = RequestStage.Asking;
        }
    }

    private bool CanReview() => Stage is RequestStage.Asking or RequestStage.Planned;

    [RelayCommand(CanExecute = nameof(CanReview))]
    private async Task ReviewAsync(CancellationToken cancellationToken)
    {
        PimAsk ask = new(Action, [.. Rows.Select(row => row.Key)], IsActivation ? Reason : string.Empty, Typed(Duration), Typed(Ticket), Typed(TicketSystem));
        IReadOnlyList<AskProblem> problems = AskRules.Check(ask, PimOptions.Default);
        ShowProblems(problems);
        if (problems.Count > 0)
        {
            return;
        }

        using RootSpan command = Spans.StartRoot("pim review");
        Stage = RequestStage.Reading;
        Lines.Clear();
        try
        {
            plan = await session.PimPlans.PlanAsync(ask, new Progress<PlanReadStep>(), cancellationToken);
        }
        catch (OperationCanceledException)
        {
            Stage = RequestStage.Asking;
            return;
        }

        foreach (PimChange change in plan.Rows)
        {
            Lines.Add(PlanLineViewModel.Of(change));
        }

        Note = AppTexts.PimSentOnce.Format();
        Stage = RequestStage.Planned;
        Recount();
    }

    private bool CanChangePlan(PlanLineViewModel? line) => Stage == RequestStage.Planned && line is { CanLeaveOut: true };

    // Leaving a role out reads nothing and sends nothing: the plan shown is the one that will be sent.
    [RelayCommand(CanExecute = nameof(CanChangePlan))]
    private void LeaveOut(PlanLineViewModel? line)
    {
        if (plan is not null && line is { IsLeftOut: false })
        {
            plan = plan.LeaveOut(line.Key);
            line.LeaveOut(true);
            Recount();
        }
    }

    [RelayCommand(CanExecute = nameof(CanChangePlan))]
    private void PutBack(PlanLineViewModel? line)
    {
        if (plan is not null && line is { IsLeftOut: true })
        {
            plan = plan.PutBack(line.Key);
            line.LeaveOut(false);
            Recount();
        }
    }

    // The summary, the send button's words and why it cannot be sent, as the plan now stands.
    private void Recount()
    {
        if (plan is null)
        {
            return;
        }

        int already = plan.Rows.Count(change => change.State == PlannedState.AsAskedAlready);
        Summary = AppTexts.PimPlanCount.Format(new TextValue("count", plan.ToChange), new TextValue("already", already));
        SendText = plan.ToChange == 0
            ? AppTexts.PimSend.Format()
            : (IsActivation ? AppTexts.PimSendActivate : AppTexts.PimSendDeactivate).FormatCount(plan.ToChange);
        int cannot = plan.Rows.Count(change => change.State == PlannedState.CannotPlan && !plan.LeftOut.Contains(change.Key));
        Blocked = plan.Check(clock) switch
        {
            PlanCheck.HasProblems => AppTexts.PimPlanProblems.FormatCount(cannot),
            PlanCheck.TooMany => AppTexts.PimPlanTooMany.FormatCount(plan.ToChange, new TextValue("most", ChangeRules.MaxChanges), new TextValue("over", plan.ToChange - ChangeRules.MaxChanges)),
            PlanCheck.NothingToChange => AppTexts.PimPlanNothing.Format(),

            // A stale plan is read again when Send is pressed, and a confirmed one is being sent.
            PlanCheck.Ready or PlanCheck.Stale or PlanCheck.AlreadyConfirmed => string.Empty,
            _ => string.Empty,
        };
        SendCommand.NotifyCanExecuteChanged();
    }

    private bool CanSend() => Stage == RequestStage.Planned && plan?.Check(clock) is PlanCheck.Ready or PlanCheck.Stale;

    [RelayCommand(CanExecute = nameof(CanSend))]
    private async Task SendAsync()
    {
        if (plan is null)
        {
            return;
        }

        using RootSpan command = Spans.StartRoot("pim send");

        // A plan more than five minutes old is read again rather than sent.
        if (plan.Check(clock) != PlanCheck.Ready)
        {
            Note = AppTexts.PimPlanStale.Format();
            plan = null;
            Lines.Clear();
            Stage = RequestStage.Asking;
            return;
        }

        Stage = RequestStage.Sending;
        ChangeReport<PimChange> report = await ChangeRunner.RunAsync(plan.Confirm(clock), session.PimChanges, new Progress<ChangeProgress>(), CancellationToken.None);
        plan = null;
        foreach (PlanLineViewModel line in Lines)
        {
            line.Seal();
        }

        foreach (ChangeRow<PimChange> row in report.Rows)
        {
            Lines.FirstOrDefault(line => line.Key == row.Change.Key)?.Finished(row.Outcome);
        }

        Note = AppTexts.PimSentDone.Format();
        Stage = RequestStage.Sent;
        await afterSend();
    }

    private void ShowProblems(IReadOnlyList<AskProblem> problems)
    {
        ReasonError = Problem(problems, AskField.Reason);
        DurationError = Problem(problems, AskField.Duration);
        TicketError = Problem(problems, AskField.Ticket);
        SystemError = Problem(problems, AskField.TicketSystem);
    }

    private static string Problem(IReadOnlyList<AskProblem> problems, AskField field) =>
        string.Join(' ', problems.Where(problem => problem.Field == field).Select(problem => problem.Problem.Text));

    private static string? Typed(string text) => string.IsNullOrWhiteSpace(text) ? null : text;

    private static PimRoleRowViewModel[] One(PimRoleRowViewModel row)
    {
        ArgumentNullException.ThrowIfNull(row);
        return [row];
    }

    // Three roles by name, then how many more.
    private static string Names(IReadOnlyList<PimRoleRowViewModel> rows)
    {
        string named = string.Join(", ", rows.Take(3).Select(row => row.Role));
        return rows.Count <= 3 ? named : AppTexts.PimRequestMore.FormatCount(rows.Count - 3, new TextValue("names", named));
    }
}
