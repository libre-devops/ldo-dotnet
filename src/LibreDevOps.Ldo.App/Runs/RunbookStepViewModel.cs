using CommunityToolkit.Mvvm.ComponentModel;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Runs;

/// <summary>One step of a runbook as the diagram and the detail pane show it.</summary>
public sealed partial class RunbookStepViewModel : ObservableObject
{
    /// <summary>Makes the step, not yet run.</summary>
    /// <param name="step">The step.</param>
    /// <param name="stage">Which column of the diagram the step is in, counted from zero.</param>
    /// <param name="lane">Which place in its column the step has, counted from zero.</param>
    /// <param name="lanesInStage">How many steps share its column.</param>
    public RunbookStepViewModel(RunbookStep step, int stage, int lane, int lanesInStage)
    {
        Id = step.Id;
        Name = step.Name.ToString();
        Kind = step.Kind;
        KindText = KindName(step.Kind);
        Purpose = step.Purpose.ToString();
        DependsOn = step.DependsOn;
        Stage = stage;
        Lane = lane;
        LanesInStage = lanesInStage;
        PlanFacts = [.. step.Plan.Select(fact => new StepFactViewModel(fact))];
        StateText = string.Empty;
        StatusLine = string.Empty;
        Summary = string.Empty;
        Hint = string.Empty;
        ResultFacts = [];
        Reset();
    }

    /// <summary>The step's id.</summary>
    public string Id { get; }

    /// <summary>The step's name.</summary>
    public string Name { get; }

    /// <summary>What sort of work the step does.</summary>
    public StepKind Kind { get; }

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

    /// <summary>The table that came back, when there was one.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasTable))]
    public partial StepTable? Table { get; set; }

    /// <summary>Whether the step succeeded with something someone should look at.</summary>
    [ObservableProperty]
    public partial bool NeedsAttention { get; private set; }

    /// <summary>Whether the step failed.</summary>
    public bool IsFailed => State == StepState.Failed;

    /// <summary>Whether the step failed or was stopped: a run again runs it.</summary>
    public bool IsLeftOver => State is StepState.Failed or StepState.Stopped;

    /// <summary>Whether there is something to do about a failure.</summary>
    public bool HasHint => Hint.Length > 0;

    /// <summary>Whether a table came back.</summary>
    public bool HasTable => Table is not null;

    /// <summary>Puts the step back to not yet run.</summary>
    public void Reset() => Apply(new StepReport(Id, StepState.Waiting, null, null, TimeSpan.Zero));

    /// <summary>Shows where the step now stands.</summary>
    /// <param name="report">The runner's report.</param>
    public void Apply(StepReport report)
    {
        TextValue seconds = new("seconds", Math.Round(report.Took.TotalSeconds, 1));
        State = report.State;
        NeedsAttention = report.State == StepState.Succeeded && report.Outcome?.NeedsAttention == true;
        StateText = StateName(report.State);
        StatusLine = report.State switch
        {
            StepState.Succeeded when NeedsAttention => AppTexts.RunsLineAttention.Format(seconds),
            StepState.Succeeded => AppTexts.RunsLineSucceeded.Format(seconds),
            StepState.Failed => AppTexts.RunsLineFailed.Format(seconds),
            StepState.Waiting or StepState.Running or StepState.Skipped or StepState.Stopped => StateText,
            _ => StateText,
        };
        Summary = Say(report);
        Hint = Advice(report.Error);
        ResultFacts = [.. (report.Outcome?.Facts ?? []).Select(fact => new StepFactViewModel(fact))];
        Table = report.Outcome?.Table;
    }

    private static string Say(StepReport report) => report.State switch
    {
        StepState.Waiting => AppTexts.RunsWhyWaiting.Format(),
        StepState.Running => AppTexts.RunsWhyRunning.Format(),
        StepState.Skipped => AppTexts.RunsWhySkipped.Format(),
        StepState.Stopped => AppTexts.RunsWhyStopped.Format(),
        StepState.Succeeded => report.Outcome?.Summary.ToString() ?? string.Empty,
        StepState.Failed => report.Error is LdoException known
            ? known.What.ToString()
            : AppTexts.RunsCrashed.Format(new TextValue("error", report.Error?.GetType().Name ?? string.Empty)),
        _ => string.Empty,
    };

    private static string Advice(Exception? error) => error switch
    {
        null => string.Empty,
        LdoException known => known.Hint?.ToString() ?? string.Empty,
        _ => AppTexts.RunsCrashedHint.Format(),
    };

    private static string StateName(StepState state) => state switch
    {
        StepState.Waiting => AppTexts.RunsStateWaiting.Format(),
        StepState.Running => AppTexts.RunsStateRunning.Format(),
        StepState.Succeeded => AppTexts.RunsStateSucceeded.Format(),
        StepState.Failed => AppTexts.RunsStateFailed.Format(),
        StepState.Skipped => AppTexts.RunsStateSkipped.Format(),
        StepState.Stopped => AppTexts.RunsStateStopped.Format(),
        _ => state.ToString(),
    };

    private static string KindName(StepKind kind) => kind switch
    {
        StepKind.SignIn => AppTexts.RunsKindSignIn.Format(),
        StepKind.Elevate => AppTexts.RunsKindElevate.Format(),
        StepKind.Query => AppTexts.RunsKindQuery.Format(),
        StepKind.Record => AppTexts.RunsKindRecord.Format(),
        _ => kind.ToString(),
    };
}
