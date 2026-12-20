using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Atlassian.Words;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.App.Builder;

/// <summary>
/// A step of the runbook being built, run on its own in a panel under its card (Run step, or
/// Preview step for one that changes something): what the runbook asks for at Run that the step
/// uses, asked for first, then the step as the run page shows it: its state, its summary and facts,
/// the first rows of its table and how many there were, what a preview would send, or why it
/// failed with what to do. While its sign-in hasn't succeeded, the sign-in is shown, as what it
/// says is why the step hasn't run. Nothing is kept: closed, it goes.
/// </summary>
public sealed partial class StepTrialViewModel : ObservableObject
{
    /// <summary>The most rows of a step's table drawn.</summary>
    public const int MostRowsShown = 20;

    private readonly StepTrials trials;
    private readonly Func<(RunbookSettings Draft, StepSettings Step)?> current;
    private readonly Func<StepTrialViewModel, bool> mayStart;
    private readonly Action<StepTrialViewModel> moved;
    private readonly Action<StepTrialViewModel> closed;

    // The try shown: its sign-in and its step, and what each last said.
    private RunbookStepViewModel? signIn;
    private RunbookStepViewModel? tried;
    private StepReport? signInReport;
    private StepReport? triedReport;

    /// <summary>Makes the panel for a card.</summary>
    /// <param name="trials">What runs a step on its own.</param>
    /// <param name="step">The card.</param>
    /// <param name="current">Gives the runbook as the builder has it now and the step as its card has it, or null once the card is gone.</param>
    /// <param name="mayStart">Whether it may start now: one step at a time runs on its own.</param>
    /// <param name="moved">Told when it starts and when it ends.</param>
    /// <param name="closed">Told when the person closes it.</param>
    public StepTrialViewModel(StepTrials trials, BuilderStepViewModel step, Func<(RunbookSettings Draft, StepSettings Step)?> current, Func<StepTrialViewModel, bool> mayStart, Action<StepTrialViewModel> moved, Action<StepTrialViewModel> closed)
    {
        ArgumentNullException.ThrowIfNull(trials);
        ArgumentNullException.ThrowIfNull(step);
        this.trials = trials;
        this.current = current;
        this.mayStart = mayStart;
        this.moved = moved;
        this.closed = closed;
        Step = step;
        Way = step.TrialWay;
    }

    /// <summary>The card it is under.</summary>
    public BuilderStepViewModel Step { get; }

    /// <summary>How the step is tried: run, or previewed.</summary>
    public TrialWay Way { get; }

    /// <summary>Its button's words, which start it: Run step or Preview step.</summary>
    public string ActionText => (Way == TrialWay.Preview ? AppTexts.BuilderTryPreview : AppTexts.BuilderTryRun).Format();

    /// <summary>What the step uses of what the runbook asks for at Run, each checked as it is typed, as the run page checks them.</summary>
    public ObservableCollection<RunInputViewModel> Inputs { get; } = [];

    /// <summary>Whether the step uses anything the runbook asks for at Run.</summary>
    public bool HasInputs => Inputs.Count > 0;

    /// <summary>Whether each input holds what it may start with.</summary>
    public bool IsReady => Inputs.All(input => input.IsReady);

    /// <summary>What the step goes without, run on its own: the lists earlier steps give it, or the results of the checks it records. Empty when nothing.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNote))]
    public partial string Note { get; private set; } = string.Empty;

    /// <summary>Whether it says what the step goes without.</summary>
    public bool HasNote => Note.Length > 0;

    /// <summary>Whether the step is running.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(StartCommand), nameof(CancelCommand))]
    public partial bool IsRunning { get; private set; }

    /// <summary>The step of the try shown: the step, or its sign-in while that hasn't succeeded. Null before the first start.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasResult))]
    public partial RunbookStepViewModel? Shown { get; private set; }

    /// <summary>Whether it has started, so there is something to show.</summary>
    public bool HasResult => Shown is not null;

    /// <summary>The sign-in's name, when the sign-in is what is shown; empty otherwise.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowsSignIn))]
    public partial string SignInName { get; private set; } = string.Empty;

    /// <summary>Whether the sign-in is what is shown.</summary>
    public bool ShowsSignIn => SignInName.Length > 0;

    /// <summary>What to do about a failure, naming this panel's button where the run page's would name its own; empty when there is nothing to do.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasHint))]
    public partial string Hint { get; private set; } = string.Empty;

    /// <summary>Whether there is something to do.</summary>
    public bool HasHint => Hint.Length > 0;

    /// <summary>Why it couldn't start, as its settings are; empty when it could.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasProblem))]
    public partial string ProblemText { get; private set; } = string.Empty;

    /// <summary>Whether it couldn't start.</summary>
    public bool HasProblem => ProblemText.Length > 0;

    /// <summary>The step's table, its first rows drawn as the run page draws them; null when it gave none.</summary>
    [ObservableProperty]
    public partial ResultGridViewModel? Grid { get; private set; }

    /// <summary>How many rows the table has, and how many are drawn when that is fewer; empty with no table.</summary>
    [ObservableProperty]
    public partial string RowsText { get; private set; } = string.Empty;

    /// <summary>
    /// Takes in what the runbook and the card hold now: the inputs the step uses, each keeping what
    /// was typed in it, and what it goes without.
    /// </summary>
    /// <param name="draft">The runbook, as the builder has it.</param>
    /// <param name="step">The step, as its card has it.</param>
    public void Ask(RunbookSettings draft, StepSettings step)
    {
        ArgumentNullException.ThrowIfNull(draft);
        ArgumentNullException.ThrowIfNull(step);
        IReadOnlyList<RunInput> used = StepTrials.Used(draft, step);
        if (!used.SequenceEqual(Inputs.Select(input => input.Input)))
        {
            Dictionary<string, string> typed = Inputs.ToDictionary(input => input.Name, input => input.Text, StringComparer.Ordinal);
            Inputs.Clear();
            foreach (RunInput input in used)
            {
                Inputs.Add(new RunInputViewModel(input, Typed) { Text = typed.GetValueOrDefault(input.Name) ?? string.Empty });
            }

            OnPropertyChanged(nameof(HasInputs));
            Typed();
        }

        TextValue action = new("action", ActionText);
        List<string> lists = [.. StepTrials.Lists(step).Select(list => list.Name)];
        Note = lists.Count > 0 ? AppTexts.BuilderTryLists.FormatCount(lists.Count, new TextValue("lists", Listed(lists)), action)
            : trials.Built(draft, step)?.Records == true ? AppTexts.BuilderTryChecks.Format(action)
            : string.Empty;
    }

    /// <summary>Stops the step if it is running, as its card leaves the runbook or another card's panel opens.</summary>
    public void Stop()
    {
        if (IsRunning)
        {
            StartCommand.Cancel();
        }
    }

    /// <summary>Tells it whether it may start has changed.</summary>
    public void Recheck() => StartCommand.NotifyCanExecuteChanged();

    // The step as its card has it now, with what is typed: a run, or a preview of a change. Nothing
    // is kept once it ends.
    [RelayCommand(CanExecute = nameof(CanStart))]
    private async Task StartAsync(CancellationToken cancellationToken)
    {
        if (current() is not { } now)
        {
            return;
        }

        Runbook runbook;
        try
        {
            runbook = trials.Build(now.Draft, now.Step);
            runbook.Inputs.Give(Inputs.ToDictionary(input => input.Name, input => input.Text, StringComparer.Ordinal));
        }
        catch (Exception unbuilt) when (StepTrials.IsUnbuilt(unbuilt))
        {
            ProblemText = unbuilt is LdoException known
                ? AppTexts.BuilderTryUnbuilt.Format(new TextValue("problem", known.What.ToString()))
                : AppTexts.BuilderTryUnbuiltSettings.Format();
            return;
        }

        ProblemText = string.Empty;

        // A preview's words for a stop or a crash, which name no button of the run page's.
        RunbookStepViewModel itsSignIn = new(runbook.Steps[0], 0, 0, 1, clock: trials.Clock) { InPreview = true };
        RunbookStepViewModel itsStep = new(runbook.Steps[^1], 1, 0, 1, clock: trials.Clock) { InPreview = true };
        signIn = itsSignIn;
        tried = itsStep;
        signInReport = null;
        triedReport = null;
        Grid = null;
        RowsText = string.Empty;

        // The sign-in starts as the runner is called: it is shown running from the first.
        itsSignIn.Apply(new StepReport(StepTrials.SignInId, StepState.Running, null, null, TimeSpan.Zero));
        Refresh();
        IsRunning = true;
        moved(this);

        // The runner tells of each change on whichever thread it happens: bring it back here.
        SynchronizationContext? home = SynchronizationContext.Current;
        try
        {
            _ = await trials.RunAsync(runbook, report => Tell(home, report, itsSignIn, itsStep), cancellationToken);
        }
        finally
        {
            IsRunning = false;
            moved(this);
        }
    }

    private bool CanStart() => !IsRunning && IsReady && mayStart(this);

    [RelayCommand(CanExecute = nameof(IsRunning))]
    private void Cancel() => StartCommand.Cancel();

    // Closed, it goes, with all it showed; a step still running is stopped first.
    [RelayCommand]
    private void Close()
    {
        Stop();
        closed(this);
    }

    private void Typed()
    {
        OnPropertyChanged(nameof(IsReady));
        StartCommand.NotifyCanExecuteChanged();
    }

    // The news of a try that has since started again is the old one's, and is not shown.
    private void Tell(SynchronizationContext? home, StepReport report, RunbookStepViewModel itsSignIn, RunbookStepViewModel itsStep)
    {
        if (home is null)
        {
            Show(report, itsSignIn, itsStep);
        }
        else
        {
#pragma warning disable VSTHRD001 // Posting is the one way back to the thread a view model lives on from a project that has no UI library. It never waits, so it cannot deadlock.
            home.Post(_ => Show(report, itsSignIn, itsStep), null);
#pragma warning restore VSTHRD001
        }
    }

    private void Show(StepReport report, RunbookStepViewModel itsSignIn, RunbookStepViewModel itsStep)
    {
        if (itsSignIn != signIn || itsStep != tried)
        {
            return;
        }

        if (report.StepId == StepTrials.SignInId)
        {
            itsSignIn.Apply(report);
            signInReport = report;
        }
        else
        {
            itsStep.Apply(report);
            triedReport = report;
            Tabled(itsStep.Table);
        }

        Refresh();
    }

    // The step, but while it waits for its sign-in, or was kept from running by it, the sign-in:
    // what it says is why the step hasn't run.
    private void Refresh()
    {
        if (signIn is null || tried is null)
        {
            return;
        }

        bool first = tried.State is StepState.Waiting or StepState.Skipped && signIn.State != StepState.Succeeded;
        Shown = first ? signIn : tried;
        SignInName = first ? signIn.Name : string.Empty;
        Hint = Advice(first ? signInReport : triedReport, Shown);
    }

    // The run page's hint, but for those that name its Re-run failed steps: this panel's button is
    // named in its place.
    private string Advice(StepReport? report, RunbookStepViewModel step)
    {
        TextValue action = new("action", ActionText);
        return report?.Error switch
        {
            LdoException { Hint: { } hint } when hint.Code == CloudTexts.StepSignInNotReadyHint.Id => AppTexts.BuilderTrySignInHint.Format(action),
            LdoException { Hint: { } hint } when hint.Code == AtlassianTexts.StepTokenHint.Id => AppTexts.BuilderTryTokenHint.Format(action),
            _ => step.Hint,
        };
    }

    // Its first rows, and how many there were: the table holds them all, for sorting.
    private void Tabled(StepTable? table)
    {
        Grid = table is null ? null : new ResultGridViewModel(table.Columns, table.Rows, trials.Clock.LocalTimeZone, mostDrawn: MostRowsShown);
        int count = table?.Rows.Count ?? 0;
        RowsText = table is null ? string.Empty
            : count > MostRowsShown ? AppTexts.BuilderTryRowsFirst.Format(new TextValue("shown", MostRowsShown), new TextValue("count", count))
            : AppTexts.HuntResultsCount.FormatCount(count, new TextValue("count", count));
    }

    // Names as a sentence lists them: devices, or devices and users.
    private static string Listed(List<string> names) => names.Count == 1
        ? names[0]
        : AppTexts.BuilderListAnd.Format(new TextValue("rest", string.Join(", ", names.Take(names.Count - 1))), new TextValue("last", names[^1]));
}
