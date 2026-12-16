using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Runs;

/// <summary>
/// The runbook page: one button that runs a named set of steps, a diagram of them that fills in
/// as they run, and a pane that shows what the chosen step sends and what came back.
/// </summary>
public sealed partial class RunbookPageViewModel : PageViewModel, IPaletteActions
{
    /// <inheritdoc />
    public IEnumerable<PaletteItem> PaletteActions => [new(AppTexts.PaletteRun.Format(new TextValue("name", Title)), Name, this, RunCommand)];

    private readonly Runbook runbook;
    private readonly RunbookRunner runner;
    private readonly TimeProvider clock;
    private IReadOnlyList<StepReport> reports = [];
    private TimeSpan took;

    /// <summary>Makes the page for a runbook.</summary>
    /// <param name="runbook">The runbook.</param>
    /// <param name="runner">What runs it.</param>
    /// <param name="clock">Tells the time, for how long a run took.</param>
    public RunbookPageViewModel(Runbook runbook, RunbookRunner runner, TimeProvider clock)
        : base(IdOf(runbook), runbook.Name.ToString())
    {
        this.runbook = runbook;
        this.runner = runner;
        this.clock = clock;
        Title = runbook.Name.ToString();
        Intro = runbook.Purpose.ToString();
        PromptText = AppTexts.RunsPrompt.Format(new TextValue("id", runbook.Id));
        RunText = AppTexts.RunsRun.Format(new TextValue("name", Title));

        List<RunbookStepViewModel> steps = [];
        for (int stage = 0; stage < runbook.Stages.Count; stage++)
        {
            IReadOnlyList<RunbookStep> lanes = runbook.Stages[stage];
            for (int lane = 0; lane < lanes.Count; lane++)
            {
                steps.Add(new RunbookStepViewModel(lanes[lane], stage, lane, lanes.Count));
            }
        }

        Steps = steps;
        SelectedStep = steps[0];
        SummaryText = AppTexts.RunsSummaryIdle.Format();
    }

    /// <inheritdoc />
    public override string Kind => "runs";

    // Each runbook has a page of its own, so its id goes in the page's.
    private static string IdOf(Runbook runbook)
    {
        ArgumentNullException.ThrowIfNull(runbook);
        return $"runs/{runbook.Id}";
    }

    /// <summary>The runbook's name.</summary>
    public string Title { get; }

    /// <summary>What the runbook is for.</summary>
    public string Intro { get; }

    /// <summary>The prompt line above the title.</summary>
    public string PromptText { get; }

    /// <summary>The words on the button that runs the runbook.</summary>
    public string RunText { get; }

    /// <summary>The steps, column by column.</summary>
    public IReadOnlyList<RunbookStepViewModel> Steps { get; }

    /// <summary>The step whose detail is on show.</summary>
    [ObservableProperty]
    public partial RunbookStepViewModel SelectedStep { get; set; }

    /// <summary>Whether a run is under way.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RunCommand))]
    [NotifyCanExecuteChangedFor(nameof(RunAgainCommand))]
    public partial bool IsRunning { get; set; }

    /// <summary>Where the run has got to, in a sentence.</summary>
    [ObservableProperty]
    public partial string SummaryText { get; set; }

    /// <summary>Goes up by one each time a step changes: the diagram draws its lines again when it does.</summary>
    [ObservableProperty]
    public partial int Progress { get; set; }

    private bool CanRun() => !IsRunning;

    private bool CanRunAgain() => !IsRunning && Steps.Any(step => step.State is StepState.Failed or StepState.Skipped);

    [RelayCommand(CanExecute = nameof(CanRun))]
    private Task RunAsync(CancellationToken cancellationToken) => RunFromAsync([], cancellationToken);

    // What succeeded is kept: only what failed, and what was skipped behind it, runs.
    [RelayCommand(CanExecute = nameof(CanRunAgain))]
    private Task RunAgainAsync(CancellationToken cancellationToken) => RunFromAsync(reports, cancellationToken);

    private async Task RunFromAsync(IReadOnlyList<StepReport> kept, CancellationToken cancellationToken)
    {
        HashSet<string> keep = [.. kept.Where(report => report.State == StepState.Succeeded).Select(report => report.StepId)];
        foreach (RunbookStepViewModel step in Steps.Where(step => !keep.Contains(step.Id)))
        {
            step.Reset();
        }

        // A run of what was left over adds to the time the first run took.
        if (keep.Count == 0)
        {
            took = TimeSpan.Zero;
        }

        IsRunning = true;
        Summarise();

        // The runner tells of each change on whichever thread it happens: bring it back here.
        SynchronizationContext? home = SynchronizationContext.Current;
        long started = clock.GetTimestamp();
        try
        {
            reports = await runner.RunAsync(runbook, kept, report => Tell(home, report), cancellationToken);
        }
        finally
        {
            took += clock.GetElapsedTime(started);
            IsRunning = false;
        }

        Summarise();
        if (Steps.FirstOrDefault(step => step.IsFailed) is RunbookStepViewModel failed)
        {
            SelectedStep = failed;
        }
    }

    private void Tell(SynchronizationContext? home, StepReport report)
    {
        if (home is null)
        {
            Show(report);
        }
        else
        {
#pragma warning disable VSTHRD001 // Posting is the one way back to the thread a view model lives on from a project that has no UI library. It never waits, so it cannot deadlock.
            home.Post(_ => Show(report), null);
#pragma warning restore VSTHRD001
        }
    }

    private void Show(StepReport report)
    {
        Steps.First(step => step.Id == report.StepId).Apply(report);
        Progress++;
        Summarise();
        RunAgainCommand.NotifyCanExecuteChanged();
    }

    private void Summarise()
    {
        int done = Steps.Count(step => step.State == StepState.Succeeded);
        TextValue doneValue = new("done", done);
        TextValue count = new("count", Steps.Count);
        if (IsRunning)
        {
            SummaryText = AppTexts.RunsSummaryRunning.Format(doneValue, count);
        }
        else if (reports.Count == 0)
        {
            SummaryText = AppTexts.RunsSummaryIdle.Format();
        }
        else if (done == Steps.Count)
        {
            SummaryText = AppTexts.RunsSummaryDone.Format(count, new TextValue("seconds", Math.Round(took.TotalSeconds, 1)));
        }
        else
        {
            SummaryText = AppTexts.RunsSummaryStopped.Format(doneValue, count);
        }
    }
}
