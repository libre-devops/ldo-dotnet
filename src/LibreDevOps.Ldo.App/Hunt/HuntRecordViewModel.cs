using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Approvals;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Atlassian;
using LibreDevOps.Ldo.Atlassian.Jira;
using LibreDevOps.Ldo.Core.Changes;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Tracing;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Hunt;

/// <summary>
/// Recording a hunt's results as a comment on a Jira issue: the issue first, with the comment shown
/// as it will be sent, then the plan read from the issue's comments (one saying exactly this
/// already is left alone), then the comment sent once. A plan more than five minutes old is read
/// again rather than sent.
/// </summary>
public sealed partial class HuntRecordViewModel : ObservableObject
{
    private static readonly SpanSite Spans = new(AppTelemetry.Source, typeof(HuntRecordViewModel));
    private readonly AtlassianSession session;
    private readonly TimeProvider clock;
    private Plan<JiraCommentChange>? plan;

    /// <summary>Makes the record.</summary>
    /// <param name="session">The Atlassian site's session.</param>
    /// <param name="text">The comment.</param>
    /// <param name="issue">The issue's key to start with, or empty.</param>
    /// <param name="clock">Tells the time.</param>
    public HuntRecordViewModel(AtlassianSession session, string text, string issue, TimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(session);
        this.session = session;
        this.clock = clock;
        Text = text;
        Issue = issue;
        Site = session.Profile.Site.Host;
    }

    /// <summary>The comment, as it will be sent.</summary>
    public string Text { get; }

    /// <summary>The Jira site's host.</summary>
    public string Site { get; }

    /// <summary>The issue's key.</summary>
    [ObservableProperty]
    public partial string Issue { get; set; }

    /// <summary>What is wrong with the issue's key, or empty.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasIssueProblem))]
    public partial string IssueProblem { get; private set; } = string.Empty;

    /// <summary>Whether the key has a problem.</summary>
    public bool HasIssueProblem => IssueProblem.Length > 0;

    /// <summary>Where it has got to.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsAsking), nameof(IsPlanned), nameof(IsBusy), nameof(IsSent))]
    [NotifyCanExecuteChangedFor(nameof(ReviewCommand), nameof(SendCommand), nameof(BackCommand))]
    public partial DecisionStage Stage { get; private set; }

    /// <summary>Whether the issue can be typed.</summary>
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

    /// <summary>The issue's address once the comment is on it, or empty.</summary>
    [ObservableProperty]
    public partial string Link { get; private set; } = string.Empty;

    private bool CanReview() => Stage == DecisionStage.Asking;

    private bool CanSendPlan() => Stage == DecisionStage.Planned && CanSend;

    private bool CanGoBack() => Stage == DecisionStage.Planned;

    // A key that is not one is said before anything is read; a site that cannot be read says why
    // and leaves the key to be tried again.
    [RelayCommand(CanExecute = nameof(CanReview))]
    private async Task ReviewAsync(CancellationToken cancellationToken)
    {
        string key;
        try
        {
            key = IssueKeys.Require(Issue);
        }
        catch (InputException error)
        {
            IssueProblem = Problem.From(error).Text;
            return;
        }

        (IssueProblem, Issue) = (string.Empty, key);
        using RootSpan command = Spans.StartRoot("hunt record review");
        Stage = DecisionStage.Reading;
        try
        {
            plan = await session.Comments.PlanAsync(key, Text, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            Stage = DecisionStage.Asking;
            return;
        }
        catch (LdoException error)
        {
            Problem problem = Problem.From(error);
            Show(PageMark.Problem, problem.Text, problem.Hint);
            Stage = DecisionStage.Asking;
            return;
        }

        bool already = plan.Rows[0].State == PlannedState.AsAskedAlready;
        TextValue issue = new("issue", key);
        if (already)
        {
            Show(PageMark.Attention, AppTexts.HuntRecordAlready.Format(issue), null);
        }
        else
        {
            Show(PageMark.None, AppTexts.HuntRecordWill.Format(issue, new TextValue("site", Site)), AppTexts.HuntRecordOnce.Format());
        }

        CanSend = !already;
        Stage = DecisionStage.Planned;
    }

    [RelayCommand(CanExecute = nameof(CanGoBack))]
    private void Back()
    {
        plan = null;
        CanSend = false;
        Show(PageMark.None, string.Empty, null);
        Stage = DecisionStage.Asking;
    }

    [RelayCommand(CanExecute = nameof(CanSendPlan))]
    private async Task SendAsync()
    {
        if (plan is null)
        {
            return;
        }

        using RootSpan command = Spans.StartRoot("hunt record send");
        if (plan.Check(clock) != PlanCheck.Ready)
        {
            Back();
            Said = AppTexts.PimPlanStale.Format();
            return;
        }

        Stage = DecisionStage.Sending;
        ChangeReport<JiraCommentChange> report = await ChangeRunner.RunAsync(plan.Confirm(clock), session.Comments, new Progress<ChangeProgress>(), CancellationToken.None);
        plan = null;
        CanSend = false;
        ChangeOutcome outcome = report.Rows[0].Outcome;
        if (outcome.Result == ChangeResult.Changed)
        {
            Show(PageMark.Good, AppTexts.HuntRecorded.Format(new TextValue("issue", Issue)), null);
            Link = $"https://{Site}/browse/{Issue}";
        }
        else
        {
            Show(PageMark.Problem, outcome.Problem?.Text ?? outcome.Result.ToString(), outcome.Problem?.Hint);
        }

        Stage = DecisionStage.Sent;
    }

    private void Show(PageMark tone, string said, string? hint)
    {
        Tone = tone;
        Said = said;
        SaidHint = hint ?? string.Empty;
    }
}
