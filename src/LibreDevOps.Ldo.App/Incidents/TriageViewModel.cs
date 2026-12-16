using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Pim;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Changes;
using LibreDevOps.Ldo.Core.Tracing;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Incidents;

namespace LibreDevOps.Ldo.App.Incidents;

/// <summary>Where the triage overlay is.</summary>
public enum TriageStage
{
    /// <summary>The form: what to change.</summary>
    Asking,

    /// <summary>Reading each incident to plan.</summary>
    Reading,

    /// <summary>The plan, to review before sending.</summary>
    Planned,

    /// <summary>Sending.</summary>
    Sending,

    /// <summary>Sent: what became of each incident.</summary>
    Sent,
}

/// <summary>
/// Changing one or more incidents: who owns them, their status, what they were, why they were
/// resolved, their tags, and a comment. Review reads each incident first and plans only what
/// differs, so an incident already as asked is left alone; Send sends each change once, at most
/// twenty in one go, and stops at the first refusal.
/// </summary>
public sealed partial class TriageViewModel : ObservableObject
{
    private static readonly SpanSite Spans = new(AppTelemetry.Source, typeof(TriageViewModel));
    private readonly ProfileSession session;
    private readonly TimeProvider clock;
    private readonly Func<Task> afterSend;
    private Plan<IncidentChange>? plan;

    /// <summary>Makes the overlay for incidents.</summary>
    /// <param name="rows">The incidents, one at least.</param>
    /// <param name="session">The profile's session, to plan and send with.</param>
    /// <param name="clock">The clock a plan goes stale by.</param>
    /// <param name="afterSend">What to do once sent: read the queue again.</param>
    public TriageViewModel(IReadOnlyList<IncidentRowViewModel> rows, ProfileSession session, TimeProvider clock, Func<Task> afterSend)
    {
        ArgumentNullException.ThrowIfNull(rows);
        if (rows.Count == 0)
        {
            throw new ArgumentException("A change is to one incident at least.", nameof(rows));
        }

        Rows = rows;
        this.session = session;
        this.clock = clock;
        this.afterSend = afterSend;
        Title = rows.Count == 1
            ? AppTexts.TriageTitle.Format(new TextValue("id", rows[0].Id), new TextValue("title", rows[0].Title))
            : AppTexts.TriageTitleMany.Format(new TextValue("count", rows.Count));
        Owners = Choices(TriageGroup.Owner, [(null, AppTexts.TriageLeave), (Me, AppTexts.TriageMe), (Nobody, AppTexts.TriageNobody), (Named, AppTexts.TriageNamed)]);
        Statuses = Choices(TriageGroup.Status, [(null, AppTexts.TriageLeave), .. IncidentVerdicts.Statuses.Select(status => ((string?)status, (TextEntry?)null))]);
        Classifications = Choices(TriageGroup.Classification, [(null, AppTexts.TriageLeave), .. IncidentVerdicts.Classifications.Where(value => value != IncidentVerdicts.NotSet).Select(value => ((string?)value, (TextEntry?)null))]);
        SendText = AppTexts.TriageSend.FormatCount(rows.Count);
        foreach (IncidentRowViewModel row in rows)
        {
            Lines.Add(new TriageLineViewModel(row));
        }
    }

    // The owner chips that are not Graph values.
    private const string Me = "me";
    private const string Nobody = "nobody";
    private const string Named = "named";

    /// <summary>The incidents.</summary>
    public IReadOnlyList<IncidentRowViewModel> Rows { get; }

    /// <summary>What the overlay says it is for.</summary>
    public string Title { get; }

    /// <summary>Each incident, and what the plan would do with it.</summary>
    public ObservableCollection<TriageLineViewModel> Lines { get; } = [];

    /// <summary>Who owns them: leave, me, nobody, or someone named.</summary>
    public IReadOnlyList<TriageChoice> Owners { get; }

    /// <summary>Their status.</summary>
    public IReadOnlyList<TriageChoice> Statuses { get; }

    /// <summary>What they were.</summary>
    public IReadOnlyList<TriageChoice> Classifications { get; }

    /// <summary>The determinations of the classification chosen.</summary>
    public ObservableCollection<TriageChoice> Determinations { get; } = [];

    /// <summary>Whether a classification is chosen, so its determinations show.</summary>
    [ObservableProperty]
    public partial bool HasClassification { get; private set; }

    /// <summary>Whether "someone else" is the owner chosen, so their name is asked for.</summary>
    [ObservableProperty]
    public partial bool IsOwnerNamed { get; private set; }

    /// <summary>Whether resolved is the status chosen, so why is asked for.</summary>
    [ObservableProperty]
    public partial bool IsResolving { get; private set; }

    /// <summary>The owner's name, when someone else.</summary>
    [ObservableProperty]
    public partial string OwnerName { get; set; } = string.Empty;

    /// <summary>Why they were resolved.</summary>
    [ObservableProperty]
    public partial string ResolvingComment { get; set; } = string.Empty;

    /// <summary>Tags to add, with commas between.</summary>
    [ObservableProperty]
    public partial string AddTags { get; set; } = string.Empty;

    /// <summary>Tags to take away, with commas between.</summary>
    [ObservableProperty]
    public partial string RemoveTags { get; set; } = string.Empty;

    /// <summary>A comment to add.</summary>
    [ObservableProperty]
    public partial string Comment { get; set; } = string.Empty;

    /// <summary>What is wrong with the form, or empty.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasAskProblem))]
    public partial string AskProblem { get; private set; } = string.Empty;

    /// <summary>Whether the form has a problem to show.</summary>
    public bool HasAskProblem => AskProblem.Length > 0;

    /// <summary>Where the overlay is.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsAsking), nameof(IsPlanned), nameof(IsBusy), nameof(IsSent), nameof(ShowsLines), nameof(BusyText))]
    [NotifyCanExecuteChangedFor(nameof(ChooseCommand), nameof(ReviewCommand), nameof(SendCommand), nameof(BackCommand), nameof(LeaveOutCommand), nameof(PutBackCommand))]
    public partial TriageStage Stage { get; private set; }

    /// <summary>Whether the form is being filled in.</summary>
    public bool IsAsking => Stage == TriageStage.Asking;

    /// <summary>Whether the plan is shown.</summary>
    public bool IsPlanned => Stage == TriageStage.Planned;

    /// <summary>Whether it is reading or sending.</summary>
    public bool IsBusy => Stage is TriageStage.Reading or TriageStage.Sending;

    /// <summary>Whether it was sent.</summary>
    public bool IsSent => Stage == TriageStage.Sent;

    /// <summary>What it says while busy: reading, or sending.</summary>
    public string BusyText => (Stage == TriageStage.Sending ? AppTexts.TriageSending : AppTexts.TriageBusy).Format();

    /// <summary>Whether each incident's line shows: always for several, and for one once planned.</summary>
    public bool ShowsLines => Rows.Count > 1 || Stage is TriageStage.Planned or TriageStage.Sending or TriageStage.Sent;

    /// <summary>What the plan or the send came to.</summary>
    [ObservableProperty]
    public partial string Said { get; private set; } = string.Empty;

    /// <summary>What to do about it.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSaidHint))]
    public partial string SaidHint { get; private set; } = string.Empty;

    /// <summary>Whether there is anything to do about it.</summary>
    public bool HasSaidHint => SaidHint.Length > 0;

    /// <summary>How the summary is coloured.</summary>
    [ObservableProperty]
    public partial PageMark Tone { get; private set; }

    /// <summary>What the send button says.</summary>
    [ObservableProperty]
    public partial string SendText { get; private set; }

    /// <summary>Whether the plan may be sent.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SendCommand))]
    public partial bool CanSend { get; private set; }

    /// <summary>The ask the form makes.</summary>
    /// <returns>The ask.</returns>
    public IncidentAsk Ask() => new()
    {
        OwnerIsMe = Chosen(Owners) == Me,
        Owner = Chosen(Owners) switch
        {
            Nobody => string.Empty,
            Named => OwnerName.Trim(),
            _ => null,
        },
        Status = Chosen(Statuses),
        Classification = Chosen(Classifications),
        Determination = HasClassification ? Chosen(Determinations) : null,
        ResolvingComment = IsResolving && ResolvingComment.Trim().Length > 0 ? ResolvingComment : null,
        AddTags = Tags(AddTags),
        RemoveTags = Tags(RemoveTags),
        Comment = Comment.Trim().Length > 0 ? Comment : null,
    };

    private bool CanChoose(TriageChoice? choice) => Stage == TriageStage.Asking && choice is not null;

    private bool CanReview() => Stage == TriageStage.Asking;

    private bool CanSendPlan() => Stage == TriageStage.Planned && CanSend;

    private bool CanGoBack() => Stage == TriageStage.Planned;

    private bool CanChangePlan(TriageLineViewModel? line) => Stage == TriageStage.Planned && line is { CanLeaveOut: true };

    [RelayCommand(CanExecute = nameof(CanChoose))]
    private void Choose(TriageChoice? choice)
    {
        if (choice is null)
        {
            return;
        }

        IEnumerable<TriageChoice> row = choice.Group switch
        {
            TriageGroup.Owner => Owners,
            TriageGroup.Status => Statuses,
            TriageGroup.Classification => Classifications,
            TriageGroup.Determination or _ => Determinations,
        };
        foreach (TriageChoice other in row)
        {
            other.IsChosen = ReferenceEquals(other, choice);
        }

        IsOwnerNamed = Chosen(Owners) == Named;
        IsResolving = Chosen(Statuses) == "resolved";
        if (choice.Group == TriageGroup.Classification)
        {
            Determinations.Clear();
            foreach (string value in choice.Value is { } classification ? IncidentVerdicts.DeterminationsOf(classification) : [])
            {
                Determinations.Add(new TriageChoice(TriageGroup.Determination, value, IncidentWords.Verdict(value)));
            }

            HasClassification = Determinations.Count > 0;
        }
    }

    [RelayCommand(CanExecute = nameof(CanReview))]
    private async Task ReviewAsync(CancellationToken cancellationToken)
    {
        IncidentAsk ask = Ask();
        if ((IsOwnerNamed && OwnerName.Trim().Length == 0 ? AppTexts.TriageOwnerMissing.With() : ask.Problem()) is { } problem)
        {
            AskProblem = problem.ToString();
            return;
        }

        AskProblem = string.Empty;
        using RootSpan command = Spans.StartRoot("incidents review");
        Stage = TriageStage.Reading;
        try
        {
            plan = await session.IncidentPlans.PlanAsync([.. Rows.Select(row => row.Id)], ask, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            Stage = TriageStage.Asking;
            return;
        }

        foreach (TriageLineViewModel line in Lines)
        {
            line.Planned([.. plan.Rows.Where(change => change.Incident.Id == line.Row.Id || (change.State == PlannedState.CannotPlan && change.Key == line.Row.Id))]);
        }

        Stage = TriageStage.Planned;
        ShowPlan();
    }

    [RelayCommand(CanExecute = nameof(CanChangePlan))]
    private void LeaveOut(TriageLineViewModel? line) => Change(line, true);

    [RelayCommand(CanExecute = nameof(CanChangePlan))]
    private void PutBack(TriageLineViewModel? line) => Change(line, false);

    [RelayCommand(CanExecute = nameof(CanGoBack))]
    private void Back()
    {
        foreach (TriageLineViewModel line in Lines)
        {
            line.Unplanned();
        }

        SendText = AppTexts.TriageSend.FormatCount(Rows.Count);
        plan = null;
        CanSend = false;
        Said = SaidHint = string.Empty;
        Tone = PageMark.None;
        Stage = TriageStage.Asking;
    }

    [RelayCommand(CanExecute = nameof(CanSendPlan))]
    private async Task SendAsync()
    {
        if (plan is null)
        {
            return;
        }

        using RootSpan command = Spans.StartRoot("incidents send");

        // A plan more than five minutes old is read again rather than sent.
        if (plan.Check(clock) != PlanCheck.Ready)
        {
            Back();
            Said = AppTexts.PimPlanStale.Format();
            return;
        }

        Stage = TriageStage.Sending;
        ChangeReport<IncidentChange> report = await ChangeRunner.RunAsync(plan.Confirm(clock), session.IncidentChanges, new Progress<ChangeProgress>(), CancellationToken.None);
        plan = null;
        CanSend = false;
        foreach (TriageLineViewModel line in Lines.Where(line => !line.IsLeftOut))
        {
            line.Finished([.. report.Rows.Where(row => line.Keys.Contains(row.Change.Key)).Select(row => row.Outcome)]);

            // An incident changed is unticked; one refused stays ticked, to try again.
            if (line.Tone == LineTone.Done)
            {
                line.Row.IsTicked = false;
            }
        }

        ShowSent(report);
        Stage = TriageStage.Sent;
        await afterSend();
    }

    private void Change(TriageLineViewModel? line, bool leaveOut)
    {
        if (plan is null || line is null)
        {
            return;
        }

        foreach (string key in line.Keys)
        {
            plan = leaveOut ? plan.LeaveOut(key) : plan.PutBack(key);
        }

        line.LeaveOut(leaveOut);
        ShowPlan();
    }

    private void ShowPlan()
    {
        Plan<IncidentChange> planned = plan!;
        CanSend = false;
        SendText = AppTexts.TriageSend.FormatCount(Math.Max(planned.ToChange, 1));
        switch (planned.Check(clock))
        {
            case PlanCheck.Ready:
                Show(PageMark.None, AppTexts.TriageWill.FormatCount(planned.ToChange), AppTexts.TriageOnce.Format());
                CanSend = true;
                break;
            case PlanCheck.HasProblems:
                Show(PageMark.Problem, AppTexts.TriageProblems.Format(), AppTexts.TriageProblemsHint.Format());
                break;
            case PlanCheck.TooMany:
                Show(PageMark.Problem, AppTexts.TriageTooMany.Format(new TextValue("count", planned.ToChange), new TextValue("most", ChangeRules.MaxChanges)), null);
                break;
            case PlanCheck.Stale:
                Back();
                Said = AppTexts.PimPlanStale.Format();
                break;
            case PlanCheck.NothingToChange:
            case PlanCheck.AlreadyConfirmed:
            default:
                Show(PageMark.Attention, AppTexts.TriageNothing.Format(), null);
                break;
        }
    }

    // How many were sent, and whether one was refused.
    private void ShowSent(ChangeReport<IncidentChange> report)
    {
        int sent = report.Rows.Count(row => row.Outcome.Result is ChangeResult.Changed or ChangeResult.AcceptedAnswerUnread);
        if (report.Rows.Any(row => row.Outcome.Result == ChangeResult.Failed))
        {
            Show(PageMark.Problem, AppTexts.TriageRefused.Format(new TextValue("sent", sent), new TextValue("count", report.Rows.Count)), AppTexts.TriageRefusedHint.Format());
        }
        else
        {
            Show(PageMark.Good, AppTexts.TriageSent.FormatCount(sent), null);
        }
    }

    private void Show(PageMark tone, string said, string? hint)
    {
        Tone = tone;
        Said = said;
        SaidHint = hint ?? string.Empty;
    }

    private static List<TriageChoice> Choices(TriageGroup group, IEnumerable<(string? Value, TextEntry? Text)> choices)
    {
        List<TriageChoice> made = [];
        foreach ((string? value, TextEntry? text) in choices)
        {
            string words = text?.Format() ?? (group == TriageGroup.Status ? IncidentWords.Status(value!) : IncidentWords.Verdict(value!));
            made.Add(new TriageChoice(group, value, words) { IsChosen = made.Count == 0 });
        }

        return made;
    }

    private static string? Chosen(IEnumerable<TriageChoice> row) => row.FirstOrDefault(choice => choice.IsChosen)?.Value;

    private static List<string> Tags(string typed) =>
        [.. typed.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Distinct(StringComparer.OrdinalIgnoreCase)];
}
