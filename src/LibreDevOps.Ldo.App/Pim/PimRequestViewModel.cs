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

    // The slider's step, and its least: PIM takes an activation in whole minutes, and half hours
    // are what people ask for.
    private const double Step = 30;

    private readonly ProfileSession session;
    private readonly TimeProvider clock;
    private readonly Func<Task> afterSend;
    private readonly IDictionary<RoleKey, PimSettings> known;
    private Plan<PimChange>? plan;
    private IReadOnlyList<TimeSpan> longest = [];

    // Set while the slider is placed to match the duration, so placing it changes nothing asked.
    private bool placing;

    /// <summary>Makes the request for a row's action.</summary>
    /// <param name="row">The role.</param>
    /// <param name="session">The profile's session, whose planner and sender it uses.</param>
    /// <param name="clock">Tells the time, for when a plan is too old.</param>
    /// <param name="afterSend">What to do once it was sent: the page reads the roles again.</param>
    /// <param name="known">The roles' settings read already this session, shared by the page.</param>
    public PimRequestViewModel(PimRoleRowViewModel row, ProfileSession session, TimeProvider clock, Func<Task> afterSend, IDictionary<RoleKey, PimSettings> known)
        : this(One(row), row.Action, session, clock, afterSend, known)
    {
    }

    /// <summary>Makes the request for one action on several roles, planned and sent together.</summary>
    /// <param name="rows">The roles, in the order they are sent: Azure, Entra, then groups, as listed.</param>
    /// <param name="action">Activate or deactivate.</param>
    /// <param name="session">The profile's session, whose planner and sender it uses.</param>
    /// <param name="clock">Tells the time, for when a plan is too old.</param>
    /// <param name="afterSend">What to do once it was sent: the page reads the roles again.</param>
    /// <param name="known">The roles' settings read already this session, shared by the page.</param>
    public PimRequestViewModel(IReadOnlyList<PimRoleRowViewModel> rows, PimAction action, ProfileSession session, TimeProvider clock, Func<Task> afterSend, IDictionary<RoleKey, PimSettings> known)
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
        this.known = known ?? throw new ArgumentNullException(nameof(known));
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

        // An activation's duration is chosen on a slider once the roles' settings are read.
        HasSlider = IsReadingLimits = IsActivation;
        MostMinutes = Minutes = Step;
        DurationShown = IsActivation ? AppTexts.PimDurationReading.Format() : string.Empty;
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

    /// <summary>How long, as typed or as the slider sets it: empty for the role's longest.</summary>
    [ObservableProperty]
    public partial string Duration { get; set; }

    /// <summary>Whether the roles' settings are being read, for the longest each allows and whether it wants a ticket.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanSlide))]
    public partial bool IsReadingLimits { get; private set; }

    /// <summary>Whether the duration is chosen on the slider: unless a role's longest could not be read, when it is typed.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TypesDuration), nameof(CanSlide))]
    public partial bool HasSlider { get; private set; }

    /// <summary>Whether the duration is typed, as a role's longest could not be read.</summary>
    public bool TypesDuration => IsActivation && !HasSlider;

    /// <summary>Whether the slider can be moved: once the roles' settings are read, and while the request can be changed.</summary>
    public bool CanSlide => HasSlider && !IsReadingLimits && CanEdit;

    /// <summary>The slider's least, in minutes.</summary>
    public static double LeastMinutes => Step;

    /// <summary>The slider's step, in minutes.</summary>
    public static double StepMinutes => Step;

    /// <summary>The slider's top, in minutes: the longest the role allows, or the shortest of the roles' longest.</summary>
    [ObservableProperty]
    public partial double MostMinutes { get; private set; }

    /// <summary>Where the slider stands, in minutes: at its top, each role's longest.</summary>
    [ObservableProperty]
    public partial double Minutes { get; set; }

    /// <summary>The duration the slider stands at, in words.</summary>
    [ObservableProperty]
    public partial string DurationShown { get; private set; }

    /// <summary>Whether the ticket's fields show: when a role's settings want a ticket, or could not be read.</summary>
    [ObservableProperty]
    public partial bool NeedsTicket { get; private set; }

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
    [NotifyPropertyChangedFor(nameof(IsBusy), nameof(IsPlanned), nameof(IsSent), nameof(CanEdit), nameof(CanSlide), nameof(BusyText))]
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

    // Moving the slider sets the duration asked for: its top asks for each role's longest.
    partial void OnMinutesChanged(double value)
    {
        DurationShown = Shown(value);
        if (!placing)
        {
            Duration = value >= MostMinutes ? string.Empty : Durations.ToIso(TimeSpan.FromMinutes(value));
        }
    }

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

    /// <summary>
    /// Reads each role's settings, unless read already this session: the longest each allows sets
    /// the slider's top, and a role that wants a ticket shows the ticket's fields. A role whose
    /// settings cannot be read leaves the duration typed, and the ticket's fields shown, as the
    /// planner will read them again and say what is missing.
    /// </summary>
    /// <param name="cancellationToken">Stops the read.</param>
    /// <returns>When the slider is set.</returns>
    [RelayCommand]
    private async Task ReadLimitsAsync(CancellationToken cancellationToken)
    {
        if (!IsActivation)
        {
            return;
        }

        using RootSpan command = Spans.StartRoot("pim limits");
        IsReadingLimits = true;
        List<PimSettings> read = [];
        try
        {
            foreach (PimRoleRowViewModel row in Rows)
            {
                if (await SettingsAsync(row, cancellationToken) is { } settings)
                {
                    read.Add(settings);
                }
            }
        }
        catch (OperationCanceledException)
        {
            read.Clear();
        }
        finally
        {
            IsReadingLimits = false;
        }

        Limit(read);
    }

    private async Task<PimSettings?> SettingsAsync(PimRoleRowViewModel row, CancellationToken cancellationToken)
    {
        if (known.TryGetValue(row.Key, out PimSettings? settings))
        {
            return settings;
        }

        SettingsRead read = await session.Pim.ReadSettingsAsync(row.Standing, cancellationToken);
        if (read.Settings is { } fresh)
        {
            known[row.Key] = fresh;
        }

        return read.Settings;
    }

    // The slider runs in half hours from half an hour to the shortest of the roles' longest. It
    // starts where the duration already stands, so what was typed or asked before stays asked.
    private void Limit(List<PimSettings> read)
    {
        bool allRead = read.Count == Rows.Count;
        NeedsTicket = !allRead || read.Any(settings => settings.RequiresTicket);
        longest = [.. read.Select(settings => settings.Longest).OfType<TimeSpan>().Where(span => span > TimeSpan.Zero)];
        if (!allRead || longest.Count < read.Count)
        {
            HasSlider = false;
            DurationShown = string.Empty;
            return;
        }

        MostMinutes = Math.Max(Step, Math.Floor(longest.Min().TotalMinutes / Step) * Step);
        placing = true;
        try
        {
            Minutes = Asked() is { } asked ? Math.Clamp(Math.Round(asked.TotalMinutes / Step) * Step, Step, MostMinutes) : MostMinutes;
            DurationShown = Shown(Minutes);
        }
        finally
        {
            placing = false;
        }
    }

    // The duration typed so far, or null for the longest (or for what cannot be read as one).
    private TimeSpan? Asked()
    {
        if (string.IsNullOrWhiteSpace(Duration))
        {
            return null;
        }

        try
        {
            return Durations.Parse(Duration);
        }
        catch (Core.Errors.InputException)
        {
            return null;
        }
    }

    // The slider's place in words: at the top, the longest allowed, or each role's own when they differ.
    private string Shown(double minutes)
    {
        if (longest.Count == 0)
        {
            return DurationShown;
        }

        string top = Durations.Compact(TimeSpan.FromMinutes(MostMinutes));
        if (minutes < MostMinutes)
        {
            return Durations.Compact(TimeSpan.FromMinutes(minutes));
        }

        return longest.Distinct().Count() == 1
            ? AppTexts.PimDurationLongest.Format(new TextValue("duration", Durations.Compact(longest[0])))
            : AppTexts.PimDurationEachLongest.Format(new TextValue("duration", top));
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
