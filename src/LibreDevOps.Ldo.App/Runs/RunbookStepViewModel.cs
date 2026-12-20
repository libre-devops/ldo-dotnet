using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Atlassian.Words;
using LibreDevOps.Ldo.Core.Apis;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Cases;
using LibreDevOps.Ldo.MicrosoftCloud.Defender;
using LibreDevOps.Ldo.MicrosoftCloud.Detections;
using LibreDevOps.Ldo.MicrosoftCloud.Devices;
using LibreDevOps.Ldo.MicrosoftCloud.Entra;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.Incidents;
using LibreDevOps.Ldo.MicrosoftCloud.LogAnalytics;
using LibreDevOps.Ldo.MicrosoftCloud.Pim;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.App.Runs;

/// <summary>One step of a runbook as the diagram and the detail pane show it.</summary>
public sealed partial class RunbookStepViewModel : ObservableObject, IDiagramStep
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => StatusLine.Length > 0 ? AppTexts.SpokenStep.Format(new TextValue("name", Name), new TextValue("status", StatusLine)) : Name;

    private readonly TimeProvider? clock;

    // Where the person's answer goes while a manual check waits for it; null at any other time.
    private TaskCompletionSource<ManualAnswer>? asked;

    /// <summary>Makes the step, not yet run.</summary>
    /// <param name="step">The step.</param>
    /// <param name="stage">Which column of the diagram the step is in, counted from zero.</param>
    /// <param name="lane">Which place in its column the step has, counted from zero.</param>
    /// <param name="lanesInStage">How many steps share its column.</param>
    /// <param name="onlyIf">What it runs only if, in words, such as Read the alerts found some; null when it always runs.</param>
    /// <param name="clock">The app's clock, whose time zone its table's times are shown in; UTC when null.</param>
    public RunbookStepViewModel(RunbookStep step, int stage, int lane, int lanesInStage, string? onlyIf = null, TimeProvider? clock = null)
    {
        this.clock = clock;
        Step = step;
        Id = step.Id;
        Name = step.Name.ToString();
        Kind = step.Kind;
        Block = BlockOf(step);
        KindText = KindName(step.Kind);
        Purpose = step.Purpose.ToString();
        DependsOn = step.DependsOn;
        Stage = stage;
        Lane = lane;
        LanesInStage = lanesInStage;
        OnlyIfText = onlyIf ?? string.Empty;
        PlanFacts =
        [
            .. onlyIf is null ? Array.Empty<StepFactViewModel>() : [new StepFactViewModel(new StepFact(AppTexts.RunsOnlyIf.With(), onlyIf))],
            .. step.Plan.Select(fact => new StepFactViewModel(fact)),
        ];
        Instructions = (step as ManualStep)?.Instructions ?? string.Empty;
        LinkFacts = step is ManualStep { Link: { } link }
            ? [new StepFactViewModel(new StepFact(AppTexts.RunsManualLink.With(), link.AbsoluteUri) { Link = link, LinkName = AppTexts.RunsManualLinkName.Format() })]
            : [];
        StateText = string.Empty;
        StatusLine = string.Empty;
        Summary = string.Empty;
        Hint = string.Empty;
        Note = string.Empty;
        ResultFacts = [];
        Reset();
    }

    /// <summary>The step itself, for what can be done with what it found.</summary>
    public RunbookStep Step { get; }

    /// <summary>The query a hunt sent in the last run, its lists and all; null before a run, or for a hunt given no lists.</summary>
    public string? SentQuery { get; private set; }

    /// <summary>What it runs only if, in words; empty when it always runs.</summary>
    public string OnlyIfText { get; }

    /// <summary>Whether it runs only if an earlier step ended a certain way.</summary>
    public bool HasOnlyIf => OnlyIfText.Length > 0;

    /// <summary>Whether it is a hunt, whose query can be opened on the Hunting page.</summary>
    public bool IsHunt => Step is HuntStep;

    /// <summary>Whether it is a manual check: its panel shows its instructions and, while it runs, asks for the person's answer.</summary>
    public bool IsManual => Step is ManualStep;

    /// <summary>A manual check's instructions, as the team wrote them; empty for a step of another sort.</summary>
    public string Instructions { get; }

    /// <summary>A manual check's link, as a line its panel draws as Open link; none when it has none, or for a step of another sort.</summary>
    public IReadOnlyList<StepFactViewModel> LinkFacts { get; }

    /// <summary>Whether it is a manual check waiting for the person's answer: Done, Found something or Skip.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(DoneCommand))]
    [NotifyCanExecuteChangedFor(nameof(FoundCommand))]
    [NotifyCanExecuteChangedFor(nameof(SkipCommand))]
    public partial bool IsAsking { get; private set; }

    /// <summary>
    /// The person's note on a manual check, in their own words, at most <see cref="ManualAnswer.LongestNote" />
    /// characters: the check's result, which the run report and the Jira record carry. Found something requires one.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(DoneCommand))]
    [NotifyCanExecuteChangedFor(nameof(FoundCommand))]
    public partial string Note { get; set; }

    /// <summary>Asks the person for a manual check's answer: its panel shows the note and the three answers until one is chosen, or the run stops.</summary>
    /// <param name="answer">Where the answer goes; one already ended, by a stop, is not asked.</param>
    internal void Ask(TaskCompletionSource<ManualAnswer> answer)
    {
        if (answer.Task.IsCompleted)
        {
            return;
        }

        asked = answer;
        IsAsking = true;
        StateText = AppTexts.RunsStateAsking.Format();
        StatusLine = StateText;
        Summary = AppTexts.RunsWhyAsking.Format();
    }

    // Done takes the note as the check's result when there is one.
    private bool CanSayDone() => IsAsking && ManualAnswer.Plain(Note).Length <= ManualAnswer.LongestNote;

    // Found something requires a note: it is what the next shift, the report and the Jira record act on.
    private bool CanSayFound() => CanSayDone() && ManualAnswer.Plain(Note).Length > 0;

    [RelayCommand(CanExecute = nameof(CanSayDone))]
    private void Done() => Answer(new ManualAnswer(ManualVerdict.Done, Note));

    [RelayCommand(CanExecute = nameof(CanSayFound))]
    private void Found() => Answer(new ManualAnswer(ManualVerdict.Found, Note));

    [RelayCommand(CanExecute = nameof(IsAsking))]
    private void Skip() => Answer(new ManualAnswer(ManualVerdict.Skipped));

    // The note goes with the answer, so the next time the check asks it starts empty; one stopped
    // before an answer keeps what was typed for the run again.
    private void Answer(ManualAnswer answer)
    {
        TaskCompletionSource<ManualAnswer>? waiting = asked;
        asked = null;
        IsAsking = false;
        Note = string.Empty;
        _ = waiting?.TrySetResult(answer);
    }

    /// <summary>
    /// The id of the page that shows what it read and can act on it, such as the Alerts page for an
    /// alerts check; null when there is none, as for an alerts check of every service, which the
    /// Alerts page, of Defender for Endpoint's alone, can't show.
    /// </summary>
    public string? PageId => Step switch
    {
        IncidentsStep => "incidents",
        AlertsStep { Source: AlertSource.All } => null,
        AlertsStep => "alerts",
        DevicesStep => "devices",
        ExpiryStep => "expiry",
        ApprovalsStep => "approvals",
        PimReadStep => "pim",
        DetectionsStep => "detections",
        ConditionalAccessStep => "conditional-access",
        _ => null,
    };

    /// <summary>Whether there is a page to open from it.</summary>
    public bool HasPage => PageId is not null;

    /// <summary>The words on the button that opens its page, such as Open Alerts; empty when there is none.</summary>
    public string OpenPageText => PageId switch
    {
        "incidents" => AppTexts.RunsOpenPage.Format(new TextValue("page", AppTexts.IncidentsName.Format())),
        "alerts" => AppTexts.RunsOpenPage.Format(new TextValue("page", AppTexts.AlertsName.Format())),
        "devices" => AppTexts.RunsOpenPage.Format(new TextValue("page", AppTexts.DevicesName.Format())),
        "expiry" => AppTexts.RunsOpenPage.Format(new TextValue("page", AppTexts.ExpiryName.Format())),
        "approvals" => AppTexts.RunsOpenPage.Format(new TextValue("page", AppTexts.ApprovalsName.Format())),
        "pim" => AppTexts.RunsOpenPage.Format(new TextValue("page", AppTexts.PimName.Format())),
        "detections" => AppTexts.RunsOpenPage.Format(new TextValue("page", AppTexts.DetectionsName.Format())),
        "conditional-access" => AppTexts.RunsOpenPage.Format(new TextValue("page", AppTexts.CaName.Format())),
        _ => string.Empty,
    };

    /// <summary>The step's id.</summary>
    public string Id { get; }

    /// <summary>The step's name.</summary>
    public string Name { get; }

    /// <summary>What sort of work the step does.</summary>
    public StepKind Kind { get; }

    /// <summary>
    /// The kind of check it is, as the settings file names it (alerts, expiry, hunt), so the diagram
    /// draws each check's own icon, as the builder does; empty for a step of another sort.
    /// </summary>
    public string Block { get; }

    /// <summary>The sort of work, in a word.</summary>
    public string KindText { get; }

    /// <summary>What the step is for.</summary>
    public string Purpose { get; }

    /// <summary>The ids of the steps this one needs: the diagram draws a line from each.</summary>
    public IReadOnlyList<string> DependsOn { get; }

    /// <summary>Which column of the diagram the step is in, counted from zero.</summary>
    public int Stage { get; }

    /// <summary>Which place in its column the step has, counted from zero.</summary>
    public int Lane { get; }

    /// <summary>How many steps share its column.</summary>
    public int LanesInStage { get; }

    /// <summary>What the step will send.</summary>
    public IReadOnlyList<StepFactViewModel> PlanFacts { get; }

    /// <summary>Where the step has got to.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsFailed))]
    [NotifyPropertyChangedFor(nameof(IsLeftOver))]
    public partial StepState State { get; set; }

    /// <summary>Where the step has got to, in a word.</summary>
    [ObservableProperty]
    public partial string StateText { get; set; }

    /// <summary>The line under the step's name in the diagram: its state, and how long it took.</summary>
    [ObservableProperty]
    public partial string StatusLine { get; set; }

    /// <summary>One sentence saying what happened, or why nothing has.</summary>
    [ObservableProperty]
    public partial string Summary { get; set; }

    /// <summary>What to do about a failure, or nothing.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasHint))]
    public partial string Hint { get; set; }

    /// <summary>What came back, piece by piece.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<StepFactViewModel> ResultFacts { get; set; }

    /// <summary>The most rows the step's panel shows: enough to see what came back, few enough to draw at once.</summary>
    public const int MostRowsShown = 50;

    /// <summary>The table that came back, when there was one: every row, as the step gave it.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasTable), nameof(HasMoreRows))]
    public partial StepTable? Table { get; set; }

    /// <summary>
    /// The table as the panel draws it: its first <see cref="MostRowsShown"/> rows, found and sorted
    /// among every row, each leading to the page the step built for it, and each time in the zone
    /// chosen for times when the table came back; null when no table came back.
    /// </summary>
    [ObservableProperty]
    public partial ResultGridViewModel? Grid { get; private set; }

    partial void OnTableChanged(StepTable? value) =>
        Grid = value is null
            ? null
            : new ResultGridViewModel(value.Columns, value.Rows, clock?.LocalTimeZone, value.Links, MostRowsShown) { LinksTo = value.LinksTo?.ToString() };

    /// <summary>The first <see cref="MostRowsShown"/> rows as the step gave them, times in UTC: what a report holds.</summary>
    internal IReadOnlyList<IReadOnlyList<string>> FirstRows => Table is { } table ? [.. table.Rows.Take(MostRowsShown)] : [];

    /// <summary>Whether the table has more rows than the panel shows.</summary>
    public bool HasMoreRows => Table is { } table && table.Rows.Count > MostRowsShown;

    /// <summary>Whether the person turned the step off on this computer: a run passes over it, and the steps after it run as if it had done its part.</summary>
    [ObservableProperty]
    public partial bool IsOff { get; private set; }

    /// <summary>Turns the step off or on; it shows as turned off until the next run says otherwise.</summary>
    /// <param name="off">Whether it is off.</param>
    public void TurnOff(bool off)
    {
        IsOff = off;
        if (State is StepState.Waiting or StepState.TurnedOff)
        {
            Reset();
        }
    }

    /// <summary>Whether the step succeeded with something someone should look at.</summary>
    [ObservableProperty]
    public partial bool NeedsAttention { get; private set; }

    /// <summary>Whether the step failed.</summary>
    public bool IsFailed => State == StepState.Failed;

    /// <summary>Whether the step failed or was stopped in a run: a run again runs it. Never so in a preview, which offers no run again.</summary>
    public bool IsLeftOver => !InPreview && State is StepState.Failed or StepState.Stopped;

    /// <summary>Whether the steps on show are a preview's: nothing a step would change was sent, and nothing is left over to run again.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsLeftOver))]
    public partial bool InPreview { get; set; }

    /// <summary>Whether a preview only planned the step's change: it sent nothing, and its summary says what a run would do.</summary>
    [ObservableProperty]
    public partial bool IsPlanned { get; private set; }

    /// <summary>What a preview planned to send, word for word, such as the comment it would add; empty when there is none.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasDraft))]
    public partial string DraftText { get; private set; } = string.Empty;

    /// <summary>The heading over what a preview planned to send: what it is, and that it wasn't sent.</summary>
    [ObservableProperty]
    public partial string DraftHeading { get; private set; } = string.Empty;

    /// <summary>Whether a preview planned something to send.</summary>
    public bool HasDraft => DraftText.Length > 0;

    /// <summary>Whether there is something to do about a failure.</summary>
    public bool HasHint => Hint.Length > 0;

    /// <summary>Whether a table came back.</summary>
    public bool HasTable => Table is not null;

    /// <summary>Puts the step back to not yet run.</summary>
    public void Reset() => Apply(new StepReport(Id, StepState.Waiting, null, null, TimeSpan.Zero));

    /// <summary>The words on the button that turns the step off or on.</summary>
    public string TurnText => IsOff ? AppTexts.RunsTurnOn.Format() : AppTexts.RunsTurnOff.Format();

    partial void OnIsOffChanged(bool value) => OnPropertyChanged(nameof(TurnText));

    /// <summary>What the profile's sign-in is known not to reach of the step, said before a run; null when nothing is known. It changes nothing about a run.</summary>
    public StepReach? Reach { get; internal set; }

    /// <summary>Whether its panel says what the sign-in can't reach.</summary>
    public bool HasReach => Reach is not null;

    /// <summary>Whether the sign-in can't run it at all, rather than reading less: its box in the diagram is marked.</summary>
    public bool CantRun => Reach?.CantRun == true;

    /// <summary>What its panel and its box say the sign-in can't reach; empty when nothing is known.</summary>
    public string ReachText => Reach?.RunLine ?? string.Empty;

    /// <summary>Why: what the step's reader says when this sign-in is refused; empty when nothing is known.</summary>
    public string ReachWhy => Reach?.Why ?? string.Empty;

    /// <summary>Puts what to do about a role activated earlier in the run before the step's own hint: a refusal straight after an activation may be the role not having taken effect yet.</summary>
    /// <param name="said">The words.</param>
    internal void AfterActivation(string said) => Hint = Hint.Length > 0 ? $"{said} {Hint}" : said;

    /// <summary>Shows where the step now stands.</summary>
    /// <param name="report">The runner's report.</param>
    public void Apply(StepReport report)
    {
        // A manual check asks only while it runs: a stop, or its answer, ends the asking.
        if (report.State != StepState.Running)
        {
            asked = null;
            IsAsking = false;
        }

        TextValue seconds = new("seconds", Math.Round(report.Took.TotalSeconds, 1));
        State = report.State;
        NeedsAttention = report.State == StepState.Succeeded && report.Outcome?.NeedsAttention == true;
        IsPlanned = report.State == StepState.Succeeded && report.Outcome?.Planned == true;

        // A change a preview planned is a preview; a manual check the person skipped is skipped, not a condition not met.
        StateText = report switch
        {
            _ when IsPlanned => AppTexts.RunsStatePlanned.Format(),
            { State: StepState.NotNeeded, Outcome: not null } => AppTexts.RunsStateSkipped.Format(),
            _ => StateName(report.State),
        };
        StatusLine = report.State switch
        {
            StepState.Succeeded when IsPlanned && IsManual => AppTexts.RunsLinePlannedAsk.Format(),
            StepState.Succeeded when IsPlanned => NeedsAttention ? AppTexts.RunsLinePlannedAttention.Format() : AppTexts.RunsLinePlanned.Format(),
            StepState.Succeeded when IsManual => NeedsAttention ? AppTexts.RunsLineFound.Format() : AppTexts.RunsLineDone.Format(),
            StepState.Succeeded when NeedsAttention => AppTexts.RunsLineAttention.Format(seconds),
            StepState.Succeeded => AppTexts.RunsLineSucceeded.Format(seconds),
            StepState.Failed => AppTexts.RunsLineFailed.Format(seconds),
            StepState.Waiting when IsOff => AppTexts.RunsStateTurnedOff.Format(),
            StepState.Waiting or StepState.Running or StepState.Skipped or StepState.Stopped or StepState.TurnedOff or StepState.NotNeeded => StateText,
            _ => StateText,
        };
        Summary = report.State == StepState.Waiting && IsOff ? AppTexts.RunsWhyTurnedOff.Format() : Say(report);
        Hint = Advice(report.Error);
        ResultFacts = [.. (report.Outcome?.Facts ?? []).Select(fact => new StepFactViewModel(fact))];
        SentQuery = report.Outcome?.Facts.FirstOrDefault(fact => fact.Label.Code == CloudTexts.HuntingSent.Id)?.Value;
        Table = report.Outcome?.Table;
        StepDraft? draft = IsPlanned ? report.Outcome?.Draft : null;
        DraftHeading = draft is null ? string.Empty : AppTexts.RunsDetailDraft.Format(new TextValue("label", draft.Label.ToString()));
        DraftText = draft?.Text ?? string.Empty;
    }

    private string Say(StepReport report) => report.State switch
    {
        StepState.NotNeeded when report.Outcome is { } skipped => skipped.Summary.ToString(),
        StepState.NotNeeded => AppTexts.RunsWhyNotNeeded.Format(new TextValue("condition", OnlyIfText)),
        StepState.Waiting => AppTexts.RunsWhyWaiting.Format(),
        StepState.Running => AppTexts.RunsWhyRunning.Format(),
        StepState.Skipped => AppTexts.RunsWhySkipped.Format(),
        StepState.Stopped => InPreview ? AppTexts.RunsWhyStoppedPreview.Format() : AppTexts.RunsWhyStopped.Format(),
        StepState.TurnedOff => AppTexts.RunsWhyTurnedOff.Format(),
        StepState.Succeeded => report.Outcome?.Summary.ToString() ?? string.Empty,
        StepState.Failed => report.Error is LdoException known
            ? known.What.ToString()
            : AppTexts.RunsCrashed.Format(new TextValue("error", report.Error?.GetType().Name ?? string.Empty)),
        _ => string.Empty,
    };

    // A preview offers no Re-run failed steps: a hint that says to select it says to preview again instead.
    private string Advice(Exception? error) => error switch
    {
        null => string.Empty,
        LdoException { Hint: { } hint } when InPreview && PreviewHints.TryGetValue(hint.Code, out TextEntry? instead) => instead.Format(),
        LdoException known => known.Hint?.ToString() ?? string.Empty,
        _ => InPreview ? AppTexts.RunsCrashedHintPreview.Format() : AppTexts.RunsCrashedHint.Format(),
    };

    // The engine's hints that name Re-run failed steps for a step a preview runs too, and what a preview says in their place.
    private static readonly Dictionary<string, TextEntry> PreviewHints = new(StringComparer.Ordinal)
    {
        [CloudTexts.StepSignInNotReadyHint.Id] = AppTexts.RunsPreviewSignInHint,
        [AtlassianTexts.StepTokenHint.Id] = AppTexts.RunsPreviewTokenHint,
    };

    private static string StateName(StepState state) => state switch
    {
        StepState.Waiting => AppTexts.RunsStateWaiting.Format(),
        StepState.Running => AppTexts.RunsStateRunning.Format(),
        StepState.Succeeded => AppTexts.RunsStateSucceeded.Format(),
        StepState.Failed => AppTexts.RunsStateFailed.Format(),
        StepState.Skipped => AppTexts.RunsStateSkipped.Format(),
        StepState.Stopped => AppTexts.RunsStateStopped.Format(),
        StepState.TurnedOff => AppTexts.RunsStateTurnedOff.Format(),
        StepState.NotNeeded => AppTexts.RunsStateNotNeeded.Format(),
        _ => state.ToString(),
    };

    // A check's kind, as the builder's blocks name it; the step's sort of work picks the icon of the rest.
    private static string BlockOf(RunbookStep step) => step switch
    {
        HuntStep => "hunt",
        IncidentsStep => "incidents",
        AlertsStep => "alerts",
        DevicesStep => "devices",
        ExpiryStep => "expiry",
        ApprovalsStep => "approvals",
        IngestionStep => "ingestion",
        CasesStep => "cases",
        PivotStep => "pivot",
        DeviceChecksStep => "device-checks",
        IncidentReadStep => "incident",
        DetectionsStep => "detections",
        ConditionalAccessStep => "conditional-access",
        HttpStep or ApiCheckStep or NoApiStep => "http",
        _ => string.Empty,
    };

    private static string KindName(StepKind kind) => kind switch
    {
        StepKind.SignIn => AppTexts.RunsKindSignIn.Format(),
        StepKind.Elevate => AppTexts.RunsKindElevate.Format(),
        StepKind.Query => AppTexts.RunsKindQuery.Format(),
        StepKind.Record => AppTexts.RunsKindRecord.Format(),
        StepKind.Network => AppTexts.RunsKindNetwork.Format(),
        StepKind.Posture => AppTexts.RunsKindPosture.Format(),
        StepKind.Manual => AppTexts.RunsKindManual.Format(),
        _ => kind.ToString(),
    };
}
