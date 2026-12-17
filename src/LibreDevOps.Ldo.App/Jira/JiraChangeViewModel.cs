using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Incidents;
using LibreDevOps.Ldo.App.Pim;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Atlassian;
using LibreDevOps.Ldo.Atlassian.Jira;
using LibreDevOps.Ldo.Core.Changes;
using LibreDevOps.Ldo.Core.Tracing;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Jira;

/// <summary>
/// Changes one issue, or every issue ticked, as <c>ldo jira assign</c>, <c>transition</c>,
/// <c>label</c> and <c>comment</c> do: the form asks, each issue is read and the plan shown,
/// issues can be left out, and only then is anything sent, a request at a time, on the rules
/// every change keeps.
/// </summary>
public sealed partial class JiraChangeViewModel : ObservableObject
{
    // The assignee chips that are not people.
    private const string Me = "me";
    private const string Nobody = "nobody";
    private const string Named = "named";

    private static readonly SpanSite Spans = new(AppTelemetry.Source, typeof(JiraChangeViewModel));
    private static readonly char[] LabelBreaks = [',', ' ', '\t', '\r', '\n'];

    private readonly AtlassianSession session;
    private readonly TimeProvider clock;
    private readonly Func<Task> afterSend;
    private Plan<JiraChange>? plan;

    /// <summary>Makes the panel for some issues.</summary>
    /// <param name="rows">The issues: one at least.</param>
    /// <param name="session">The Jira site's session.</param>
    /// <param name="clock">Tells the time, for a plan gone stale.</param>
    /// <param name="afterSend">What to do once the changes are sent: read the issues again.</param>
    public JiraChangeViewModel(IReadOnlyList<JiraIssueRowViewModel> rows, AtlassianSession session, TimeProvider clock, Func<Task> afterSend)
    {
        ArgumentNullException.ThrowIfNull(rows);
        if (rows.Count == 0)
        {
            throw new ArgumentException("A change is to one issue at least.", nameof(rows));
        }

        Rows = rows;
        this.session = session;
        this.clock = clock;
        this.afterSend = afterSend;
        Title = rows.Count == 1
            ? AppTexts.JiraChangeTitle.Format(new TextValue("key", rows[0].Key), new TextValue("summary", rows[0].Summary))
            : AppTexts.JiraChangeTitleMany.Format(new TextValue("count", rows.Count));
        Assignees =
        [
            new(TriageGroup.Owner, null, AppTexts.TriageLeave.Format()) { IsChosen = true },
            new(TriageGroup.Owner, Me, AppTexts.TriageMe.Format()),
            new(TriageGroup.Owner, Nobody, AppTexts.TriageNobody.Format()),
            new(TriageGroup.Owner, Named, AppTexts.TriageNamed.Format()),
        ];
        SendText = AppTexts.TriageSend.FormatCount(rows.Count);
        foreach (JiraIssueRowViewModel row in rows)
        {
            Lines.Add(new JiraChangeLineViewModel(row));
        }
    }

    /// <summary>The issues.</summary>
    public IReadOnlyList<JiraIssueRowViewModel> Rows { get; }

    /// <summary>What the panel is changing.</summary>
    public string Title { get; }

    /// <summary>Each issue, with what the plan will do with it.</summary>
    public ObservableCollection<JiraChangeLineViewModel> Lines { get; } = [];

    /// <summary>Who gets them: left as it is, me, nobody or someone named.</summary>
    public IReadOnlyList<TriageChoice> Assignees { get; }

    /// <summary>Whether someone is to be named.</summary>
    [ObservableProperty]
    public partial bool IsPersonNamed { get; private set; }

    /// <summary>The start of the person's name, or their email.</summary>
    [ObservableProperty]
    public partial string PersonName { get; set; } = string.Empty;

    /// <summary>The status to move them to; empty leaves it.</summary>
    [ObservableProperty]
    public partial string StatusText { get; set; } = string.Empty;

    /// <summary>The transition to take there, when more than one leads there.</summary>
    [ObservableProperty]
    public partial string ViaText { get; set; } = string.Empty;

    /// <summary>Labels to add.</summary>
    [ObservableProperty]
    public partial string AddLabels { get; set; } = string.Empty;

    /// <summary>Labels to take away.</summary>
    [ObservableProperty]
    public partial string RemoveLabels { get; set; } = string.Empty;

    /// <summary>A comment to add.</summary>
    [ObservableProperty]
    public partial string Comment { get; set; } = string.Empty;

    /// <summary>What is wrong with the ask, or empty.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasAskProblem))]
    public partial string AskProblem { get; private set; } = string.Empty;

    /// <summary>Whether something is wrong with the ask.</summary>
    public bool HasAskProblem => AskProblem.Length > 0;

    /// <summary>Where it is: asking, reading, planned, sending or sent.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsAsking), nameof(IsPlanned), nameof(IsBusy), nameof(IsSent), nameof(ShowsLines), nameof(BusyText))]
    [NotifyCanExecuteChangedFor(nameof(ChooseCommand), nameof(ReviewCommand), nameof(SendCommand), nameof(BackCommand), nameof(LeaveOutCommand), nameof(PutBackCommand))]
    public partial TriageStage Stage { get; private set; }

    /// <summary>Whether the form is shown.</summary>
    public bool IsAsking => Stage == TriageStage.Asking;

    /// <summary>Whether the plan is shown, to send or go back.</summary>
    public bool IsPlanned => Stage == TriageStage.Planned;

    /// <summary>Whether it is reading or sending.</summary>
    public bool IsBusy => Stage is TriageStage.Reading or TriageStage.Sending;

    /// <summary>Whether it has sent.</summary>
    public bool IsSent => Stage == TriageStage.Sent;

    /// <summary>What it is busy with.</summary>
    public string BusyText => (Stage == TriageStage.Sending ? AppTexts.TriageSending : AppTexts.JiraChangeBusy).Format();

    /// <summary>Whether each issue's line is shown: always for several, and for one once planned.</summary>
    public bool ShowsLines => Rows.Count > 1 || Stage is TriageStage.Planned or TriageStage.Sending or TriageStage.Sent;

    /// <summary>What the plan or the send came to.</summary>
    [ObservableProperty]
    public partial string Said { get; private set; } = string.Empty;

    /// <summary>What to do about it, or empty.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSaidHint))]
    public partial string SaidHint { get; private set; } = string.Empty;

    /// <summary>Whether there is something to do about it.</summary>
    public bool HasSaidHint => SaidHint.Length > 0;

    /// <summary>How what was said reads.</summary>
    [ObservableProperty]
    public partial PageMark Tone { get; private set; }

    /// <summary>The send button's words, with how many changes.</summary>
    [ObservableProperty]
    public partial string SendText { get; private set; }

    /// <summary>Whether the plan can be sent.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SendCommand))]
    public partial bool CanSend { get; private set; }

    /// <summary>What the form asks, as the planner takes it.</summary>
    /// <returns>The ask.</returns>
    public JiraAsk Ask()
    {
        string? chosen = Assignees.FirstOrDefault(choice => choice.IsChosen)?.Value;
        return new JiraAsk
        {
            AssigneeIsMe = chosen == Me,
            Assignee = chosen switch
            {
                Nobody => string.Empty,
                Named => PersonName.Trim(),
                _ => null,
            },
            Status = StatusText.Trim().Length > 0 ? StatusText : null,
            Via = ViaText.Trim().Length > 0 ? ViaText : null,
            AddLabels = Labels(AddLabels),
            RemoveLabels = Labels(RemoveLabels),
            Comment = Comment.Trim().Length > 0 ? Comment : null,
        };
    }

    private bool CanChoose(TriageChoice? choice) => Stage == TriageStage.Asking && choice is not null;

    private bool CanReview() => Stage == TriageStage.Asking;

    private bool CanSendPlan() => Stage == TriageStage.Planned && CanSend;

    private bool CanGoBack() => Stage == TriageStage.Planned;

    private bool CanChangePlan(JiraChangeLineViewModel? line) => Stage == TriageStage.Planned && line is { CanLeaveOut: true };

    [RelayCommand(CanExecute = nameof(CanChoose))]
    private void Choose(TriageChoice? choice)
    {
        foreach (TriageChoice other in Assignees)
        {
            other.IsChosen = ReferenceEquals(other, choice);
        }

        IsPersonNamed = choice?.Value == Named;
    }

    [RelayCommand(CanExecute = nameof(CanReview))]
    private async Task ReviewAsync(CancellationToken cancellationToken)
    {
        JiraAsk ask = Ask();
        if ((IsPersonNamed && PersonName.Trim().Length == 0 ? AppTexts.JiraChangePersonMissing.With() : ask.Problem()) is { } problem)
        {
            AskProblem = problem.ToString();
            return;
        }

        AskProblem = string.Empty;
        using RootSpan command = Spans.StartRoot("jira review");
        Stage = TriageStage.Reading;
        try
        {
            plan = await session.Plans.PlanAsync([.. Rows.Select(row => row.Key)], ask, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            Stage = TriageStage.Asking;
            return;
        }

        foreach (JiraChangeLineViewModel line in Lines)
        {
            line.Planned([.. plan.Rows.Where(change => change.Asked == line.Row.Key)]);
        }

        Stage = TriageStage.Planned;
        ShowPlan();
    }

    [RelayCommand(CanExecute = nameof(CanChangePlan))]
    private void LeaveOut(JiraChangeLineViewModel? line) => Change(line, true);

    [RelayCommand(CanExecute = nameof(CanChangePlan))]
    private void PutBack(JiraChangeLineViewModel? line) => Change(line, false);

    [RelayCommand(CanExecute = nameof(CanGoBack))]
    private void Back()
    {
        foreach (JiraChangeLineViewModel line in Lines)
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
        using RootSpan command = Spans.StartRoot("jira send");

        // A plan more than five minutes old is read again rather than sent.
        if (plan!.Check(clock) != PlanCheck.Ready)
        {
            Back();
            Said = AppTexts.PimPlanStale.Format();
            return;
        }

        Stage = TriageStage.Sending;
        ChangeReport<JiraChange> report = await ChangeRunner.RunAsync(plan.Confirm(clock), session.Changes, new Progress<ChangeProgress>(), CancellationToken.None);
        plan = null;
        CanSend = false;
        foreach (JiraChangeLineViewModel line in Lines.Where(line => !line.IsLeftOut))
        {
            line.Finished([.. report.Rows.Where(row => line.Keys.Contains(row.Change.Key)).Select(row => row.Outcome)]);

            // An issue changed is unticked; one refused stays ticked, to try again.
            if (line.Tone == LineTone.Done)
            {
                line.Row.IsTicked = false;
            }
        }

        int sent = report.Rows.Count(row => row.Outcome.Result is ChangeResult.Changed or ChangeResult.AcceptedAnswerUnread);
        if (report.Rows.Any(row => row.Outcome.Result == ChangeResult.Failed))
        {
            Show(PageMark.Problem, AppTexts.TriageRefused.Format(new TextValue("sent", sent), new TextValue("count", report.Rows.Count)), AppTexts.JiraChangeRefusedHint.Format());
        }
        else
        {
            Show(PageMark.Good, AppTexts.TriageSent.FormatCount(sent), null);
        }

        Stage = TriageStage.Sent;
        await afterSend();
    }

    private void Change(JiraChangeLineViewModel? line, bool leaveOut)
    {
        foreach (string key in line!.Keys)
        {
            plan = leaveOut ? plan!.LeaveOut(key) : plan!.PutBack(key);
        }

        line.LeaveOut(leaveOut);
        ShowPlan();
    }

    private void ShowPlan()
    {
        Plan<JiraChange> planned = plan!;
        CanSend = false;
        SendText = AppTexts.TriageSend.FormatCount(Math.Max(planned.ToChange, 1));
        switch (planned.Check(clock))
        {
            case PlanCheck.Ready:
                Show(PageMark.None, AppTexts.TriageWill.FormatCount(planned.ToChange), AppTexts.JiraChangeOnce.Format());
                CanSend = true;
                break;
            case PlanCheck.HasProblems:
                Show(PageMark.Problem, AppTexts.JiraChangeProblems.Format(), AppTexts.JiraChangeProblemsHint.Format());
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
                Show(PageMark.Attention, AppTexts.JiraChangeNothing.Format(), null);
                break;
        }
    }

    private void Show(PageMark tone, string said, string? hint) => (Tone, Said, SaidHint) = (tone, said, hint ?? string.Empty);

    // Labels are single words, so commas and spaces both part them.
    private static List<string> Labels(string typed) => [.. typed.Split(LabelBreaks, StringSplitOptions.RemoveEmptyEntries)];
}
