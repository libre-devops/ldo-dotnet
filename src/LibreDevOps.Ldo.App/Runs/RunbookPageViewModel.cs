using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Atlassian.Jira;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.App.Runs;

/// <summary>
/// The runbook page: one button that runs a named set of steps, a diagram of them that fills in
/// as they run, and a pane that shows what the chosen step sends and what came back.
/// </summary>
public sealed partial class RunbookPageViewModel : PageViewModel, IPaletteActions, IAsksPerson
{
    /// <inheritdoc />
    public IEnumerable<PaletteItem> PaletteActions => [new(AppTexts.PaletteRun.Format(new TextValue("name", Title)), Name, this, RunCommand)];

    private readonly Runbook runbook;
    private readonly RunbookRunner runner;
    private readonly TimeProvider clock;
    private readonly RunHistory history;
    private readonly Dictionary<string, string> stepNames;
    private readonly Func<IReadOnlyCollection<string>, bool> keepTurnedOff;
    private IReadOnlyList<StepReport> reports = [];

    // How the last run went, without what to do next: what a report written up for others says.
    private string said = string.Empty;

    // Set by Connect: where a step's table and a hunt step's query can go.
    private Func<string, bool>? copy;
    private Action<HuntStep, string>? openInHunting;
    private Action<string, RunbookStep>? openPage;
    private IFileSaver? saver;
    private ILinkOpener? opener;

    // When the run the steps show began: a run again of what was left over adds to it.
    private DateTimeOffset firstStarted;
    private TimeSpan took;

    // The roles a PIM step activated in the run the steps show, re-runs included.
    private readonly List<string> activated = [];

    // The thread the run started on, where the runner's news and a manual check's question are brought.
    private SynchronizationContext? home;

    /// <summary>Makes the page for a runbook.</summary>
    /// <param name="runbook">The runbook.</param>
    /// <param name="runner">What runs it.</param>
    /// <param name="clock">Tells the time, for how long a run took and whether the last was today.</param>
    /// <param name="history">Where each run is kept.</param>
    /// <param name="turnedOff">The ids of the steps the person turned off; none when null.</param>
    /// <param name="keepTurnedOff">Keeps the steps turned off for next time, saying whether it could; kept for this session only when null.</param>
    /// <param name="place">Where it sits on the rail: with the team's runbooks unless it is the person's own or the app's.</param>
    public RunbookPageViewModel(Runbook runbook, RunbookRunner runner, TimeProvider clock, RunHistory history, IReadOnlySet<string>? turnedOff = null, Func<IReadOnlyCollection<string>, bool>? keepTurnedOff = null, RailPlace place = RailPlace.TeamRunbook)
        : base(IdOf(runbook), runbook.Name.ToString())
    {
        Place = place;
        this.runbook = runbook;
        this.runner = runner;
        this.clock = clock;
        this.history = history;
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
                steps.Add(new RunbookStepViewModel(lanes[lane], stage, lane, lanes.Count, OnlyIfWords(runbook, lanes[lane]), clock));
            }
        }

        Steps = steps;

        // A manual check asks this page for its answer, and the page says what waits for the person.
        foreach (ManualStep check in runbook.Steps.OfType<ManualStep>())
        {
            check.Asks = this;
        }

        foreach (RunbookStepViewModel step in steps)
        {
            step.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(RunbookStepViewModel.IsAsking))
                {
                    Asking();
                }
            };
        }

        Inputs = [.. runbook.Inputs.Asked.Select(input => new RunInputViewModel(input, InputChanged))];
        this.keepTurnedOff = keepTurnedOff ?? (_ => true);
        foreach (RunbookStepViewModel step in steps.Where(step => turnedOff?.Contains(step.Id) == true))
        {
            step.TurnOff(true);
        }

        stepNames = steps.ToDictionary(step => step.Id, step => step.Name, StringComparer.Ordinal);
        SelectedStep = steps[0];
        SummaryText = Idle();
    }

    /// <inheritdoc />
    public override string Kind => "runs";

    /// <inheritdoc />
    public override RailPlace Place { get; }

    /// <summary>The page id of a runbook's page: each runbook has a page of its own, so its id goes in the page's.</summary>
    /// <param name="runbookId">The runbook's id.</param>
    /// <returns>The page's id.</returns>
    public static string IdFor(string runbookId) => $"runs/{runbookId}";

    private static string IdOf(Runbook runbook)
    {
        ArgumentNullException.ThrowIfNull(runbook);
        return IdFor(runbook.Id);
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

    /// <summary>What the runbook asks for before it runs, in order; none for most.</summary>
    public IReadOnlyList<RunInputViewModel> Inputs { get; }

    /// <summary>Whether it asks for anything before it runs.</summary>
    public bool HasInputs => Inputs.Count > 0;

    /// <summary>
    /// Why it waits for a person to press Run when its schedule comes, or null when it may run by
    /// itself: it asks for something at Run, a step left on asks for their answer as it runs (a
    /// manual check), or a step left on changes something.
    /// </summary>
    public string? WaitsForPerson => HasInputs
        ? AppTexts.ScheduleWaitsForInputs.Format()
        : runbook.Steps.Any(step => step.AsksPerson && !Steps.Single(shown => shown.Id == step.Id).IsOff)
            ? AppTexts.ScheduleWaitsForManual.Format()
            : runbook.Steps.Any(step => step.Changes && !Steps.Single(shown => shown.Id == step.Id).IsOff)
                ? AppTexts.ScheduleWaitsForChanges.Format()
                : null;

    /// <summary>
    /// What the open profile's sign-in is known not to reach, by step id: each such step says so in
    /// its panel, and the page names those it can't run before a run. Nothing is stopped, and a run
    /// goes as it would without it. Given as the page is made.
    /// </summary>
    public IReadOnlyDictionary<string, StepReach> Reach
    {
        get;
        init
        {
            ArgumentNullException.ThrowIfNull(value);
            field = value;
            foreach (RunbookStepViewModel step in Steps)
            {
                step.Reach = value.GetValueOrDefault(step.Id);

                // A step turned off no longer needs saying.
                step.PropertyChanged += (_, e) =>
                {
                    if (e.PropertyName == nameof(RunbookStepViewModel.IsOff))
                    {
                        Reached();
                    }
                };
            }

            Reached();
        }
    } = new Dictionary<string, StepReach>();

    /// <summary>The line beside Run naming the steps left on that the open profile's sign-in can't run, with what to do; empty when there are none.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasReach))]
    public partial string ReachText { get; private set; } = string.Empty;

    /// <summary>Whether the page names steps the sign-in can't run.</summary>
    public bool HasReach => ReachText.Length > 0;

    /// <summary>
    /// For one of the person's own runbooks copied from a team runbook, the note saying the team's
    /// has changed since or been removed, shared with the builder; null for any other. Given as the
    /// page is made.
    /// </summary>
    public CopyNoteViewModel? CopyNote { get; init; }

    /// <summary>What waits for the person's answer, said above the diagram while it does, such as Action required: Check the SOC mailbox.; empty at any other time.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsAsking))]
    public partial string AskingText { get; private set; } = string.Empty;

    /// <summary>Whether a manual check waits for the person's answer.</summary>
    public bool IsAsking => AskingText.Length > 0;

    /// <summary>
    /// Asks the person for a manual check's answer on its panel, brought to the thread the run
    /// started on: the step shows the note and Done, Found something and Skip until one is chosen.
    /// The steps that don't wait for it run meanwhile, and a stop ends the wait.
    /// </summary>
    /// <param name="check">The manual check.</param>
    /// <param name="cancellationToken">Stops the wait: the run was stopped.</param>
    /// <returns>The person's answer.</returns>
    public async Task<ManualAnswer> AskAsync(ManualStep check, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(check);
        TaskCompletionSource<ManualAnswer> answer = new(TaskCreationOptions.RunContinuationsAsynchronously);
        using CancellationTokenRegistration stop = cancellationToken.Register(() => answer.TrySetCanceled(cancellationToken));
        Bring(() => Ask(check, answer));
        return await answer.Task.ConfigureAwait(false);
    }

    // The step asks, and its panel is shown; on another page, a note in the corner says so.
    private void Ask(ManualStep check, TaskCompletionSource<ManualAnswer> answer)
    {
        RunbookStepViewModel step = Steps.First(each => each.Id == check.Id);
        step.Ask(answer);
        if (step.IsAsking && !IsShown)
        {
            Toast(new ToastEventArgs(AppTexts.RunsAskToast.Format(new TextValue("name", Name), new TextValue("step", step.Name)), stays: true, opens: Id));
        }
    }

    // What waits for the person is said above the diagram, and its panel shown, unless the one on
    // show waits too; once that is answered, the next that waits is shown.
    private void Asking()
    {
        string[] asking = [.. Steps.Where(step => step.IsAsking).Select(step => step.Name)];
        AskingText = asking.Length > 0 ? AppTexts.RunsSummaryAsking.Format(new TextValue("steps", Listed(asking))) : string.Empty;
        if (!SelectedStep.IsAsking && Steps.FirstOrDefault(step => step.IsAsking) is { } next)
        {
            SelectedStep = next;
        }
    }

    /// <summary>The step whose detail is on show.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CopyTableCommand))]
    [NotifyCanExecuteChangedFor(nameof(SaveTableCommand))]
    [NotifyCanExecuteChangedFor(nameof(OpenInHuntingCommand))]
    [NotifyCanExecuteChangedFor(nameof(OpenPageCommand))]
    public partial RunbookStepViewModel SelectedStep { get; set; }

    /// <summary>
    /// Gives the page what it needs to pass on what a run found: the clipboard, the Hunting page, a
    /// way to save a file, the pages a check leads to, and the browser for the pages a step's
    /// results lead to.
    /// </summary>
    /// <param name="copy">Puts text on the clipboard, and says whether it could.</param>
    /// <param name="openInHunting">Shows the Hunting page with a hunt step and the query to open, ready to run; none where there is no Hunting page.</param>
    /// <param name="saver">Asks where to save a file and saves it; none where nothing is saved.</param>
    /// <param name="openPage">Shows the page of the id given, such as the Alerts page for an alerts check, set as the step given was; none where there are no other pages.</param>
    /// <param name="opener">Opens a page a step's results lead to, such as a Jira issue, in the browser; none where nothing is opened.</param>
    public void Connect(Func<string, bool> copy, Action<HuntStep, string>? openInHunting = null, IFileSaver? saver = null, Action<string, RunbookStep>? openPage = null, ILinkOpener? opener = null)
    {
        this.copy = copy ?? throw new ArgumentNullException(nameof(copy));
        this.openInHunting = openInHunting;
        this.saver = saver;
        this.openPage = openPage;
        this.opener = opener;
        OpenPageCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(CanSaveReports));
        OnPropertyChanged(nameof(CanSaveTables));
        CopyTableCommand.NotifyCanExecuteChanged();
        SaveTableCommand.NotifyCanExecuteChanged();
        CopyValueCommand.NotifyCanExecuteChanged();
        OpenRowCommand.NotifyCanExecuteChanged();
        CopyRowLinkCommand.NotifyCanExecuteChanged();
        OpenFactCommand.NotifyCanExecuteChanged();
        CopyFactLinkCommand.NotifyCanExecuteChanged();
        OpenInHuntingCommand.NotifyCanExecuteChanged();
        CopyReportCommand.NotifyCanExecuteChanged();
        SaveReportCommand.NotifyCanExecuteChanged();
    }

    /// <summary>Whether a run has finished here, so there is a report of it to copy or save.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CopyReportCommand))]
    [NotifyCanExecuteChangedFor(nameof(SaveReportCommand))]
    public partial bool HasRun { get; private set; }

    /// <summary>Whether a report can be saved as a file here.</summary>
    public bool CanSaveReports => saver is not null;

    /// <summary>Whether a run is under way, or a preview.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RunCommand))]
    [NotifyCanExecuteChangedFor(nameof(PreviewCommand))]
    [NotifyCanExecuteChangedFor(nameof(RunAgainCommand))]
    [NotifyCanExecuteChangedFor(nameof(StopCommand))]
    [NotifyCanExecuteChangedFor(nameof(CopyReportCommand))]
    [NotifyCanExecuteChangedFor(nameof(SaveReportCommand))]
    [NotifyPropertyChangedFor(nameof(CanEditInputs))]
    public partial bool IsRunning { get; set; }

    /// <summary>Whether what it asks for may be changed: not while it runs on what was given.</summary>
    public bool CanEditInputs => !IsRunning;

    /// <summary>
    /// Whether the steps on show are a preview's: every read ran, and each step that changes
    /// something only planned it and sent nothing. A preview is never kept with the runs, and has
    /// nothing to run again: Run starts from nothing.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RunAgainCommand))]
    [NotifyPropertyChangedFor(nameof(StopText))]
    public partial bool IsPreview { get; private set; }

    /// <summary>The words on the button that cancels what is under way: a run or a preview.</summary>
    public string StopText => IsPreview ? AppTexts.RunsStopPreview.Format() : AppTexts.RunsStop.Format();

    /// <summary>Where the run has got to, in a sentence.</summary>
    [ObservableProperty]
    public partial string SummaryText { get; set; }

    /// <summary>The kept runs, newest first.</summary>
    public ObservableCollection<RunHistoryRowViewModel> History { get; } = [];

    /// <summary>Whether any run is kept.</summary>
    [ObservableProperty]
    public partial bool HasHistory { get; set; }

    /// <summary>Why the last run could not be kept, or nothing.</summary>
    [ObservableProperty]
    public partial string HistoryProblem { get; set; } = string.Empty;

    /// <summary>Goes up by one each time a step changes: the diagram draws its lines again when it does.</summary>
    [ObservableProperty]
    public partial int Progress { get; set; }

    // Read when the app starts, never in the constructor: a page is made before anything is
    // asked of the disk.
    [RelayCommand]
    private async Task LoadHistoryAsync(CancellationToken cancellationToken) =>
        ShowHistory(await history.ReadAsync(runbook.Id, cancellationToken));

    private bool CanRun() => !IsRunning && Inputs.All(input => input.IsReady);

    // Run waits for what the runbook asks for: the summary says so while nothing has run, and
    // after a run, says when Re-run no longer fits the inputs.
    private void InputChanged()
    {
        RunCommand.NotifyCanExecuteChanged();
        PreviewCommand.NotifyCanExecuteChanged();
        RunAgainCommand.NotifyCanExecuteChanged();
        Summarise();
    }

    // Anything left over can run again: what failed, what was skipped behind it, what was
    // stopped, and what a stop kept from starting.
    private bool HasLeftOver() => reports.Count > 0 && Steps.Any(step => step.State is not (StepState.Succeeded or StepState.NotNeeded) && !(step.State == StepState.TurnedOff && step.IsOff));

    // A run again keeps what succeeded and gives the rest the inputs the run started with: not
    // when the boxes now hold others, which the person would take to be used, nor on a later day
    // than the run started, when a sign-in or a role it kept may no longer hold.
    private bool CanRunAgain() => !IsRunning && !IsPreview && HasLeftOver() && !InputsChanged() && !FromEarlierDay();

    // Whether the boxes hold other values than the run was given, each made plain as giving it does.
    private bool InputsChanged() => Inputs.Any(input => !string.Equals(
        input.Input.Check(input.Text) ?? string.Empty,
        runbook.Inputs.Values.GetValueOrDefault(input.Name, string.Empty),
        StringComparison.Ordinal));

    private bool FromEarlierDay() => reports.Count > 0 && RunHistoryRowViewModel.Day(firstStarted, clock) != RunHistoryRowViewModel.Day(clock.GetUtcNow(), clock);

    /// <inheritdoc />
    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnPropertyChanged(e);

        // The day may have turned while the page was out of sight: Re-run and the summary say so as it comes back.
        if (e.PropertyName == nameof(IsShown) && IsShown)
        {
            RunAgainCommand.NotifyCanExecuteChanged();
            Summarise();
        }
    }

    private bool CanTurn(RunbookStepViewModel? step) => !IsRunning && step is not null;

    // The person's own choice, kept on this computer: the team's runbook is never changed. A step
    // turned back on after a run is left over, so a run again runs it.
    [RelayCommand(CanExecute = nameof(CanTurn))]
    private void Turn(RunbookStepViewModel? step)
    {
        if (step is null || IsRunning)
        {
            return;
        }

        step.TurnOff(!step.IsOff);
        TextValue name = new("step", step.Name);
        bool kept = keepTurnedOff([.. Steps.Where(each => each.IsOff).Select(each => each.Id)]);
        string toast = !kept
            ? AppTexts.RunsOffNotKept.Format(name)
            : step.IsOff ? AppTexts.RunsTurnedOff.Format(name) : AppTexts.RunsTurnedOn.Format(name);
        Toast(new ToastEventArgs(toast, !kept));
        RunAgainCommand.NotifyCanExecuteChanged();
    }

    // What is running is told to stop; what finished is kept, and the run is kept as stopped.
    [RelayCommand(CanExecute = nameof(IsRunning))]
    private void Stop()
    {
        RunCommand.Cancel();
        RunAgainCommand.Cancel();
        PreviewCommand.Cancel();
    }

    // What it asks for is given at the start of a run, and kept for a run again of what was left
    // over, so the two read the same values.
    [RelayCommand(CanExecute = nameof(CanRun))]
    private Task RunAsync(CancellationToken cancellationToken)
    {
        runbook.Inputs.Give(Inputs.ToDictionary(input => input.Name, input => input.Text, StringComparer.Ordinal));
        return RunFromAsync([], preview: false, cancellationToken);
    }

    // A preview is given what it asks for as a run is, and runs every read; each step that changes
    // something only plans it, and shows what it would send.
    [RelayCommand(CanExecute = nameof(CanRun))]
    private Task PreviewAsync(CancellationToken cancellationToken)
    {
        runbook.Inputs.Give(Inputs.ToDictionary(input => input.Name, input => input.Text, StringComparer.Ordinal));
        return RunFromAsync([], preview: true, cancellationToken);
    }

    // What succeeded is kept: only what failed, and what was skipped behind it, runs.
    [RelayCommand(CanExecute = nameof(CanRunAgain))]
    private Task RunAgainAsync(CancellationToken cancellationToken)
    {
        // The button may still show after midnight passed: the summary then says why it does nothing.
        if (!CanRunAgain())
        {
            RunAgainCommand.NotifyCanExecuteChanged();
            Summarise();
            return Task.CompletedTask;
        }

        return RunFromAsync(reports, preview: false, cancellationToken);
    }

    private async Task RunFromAsync(IReadOnlyList<StepReport> kept, bool preview, CancellationToken cancellationToken)
    {
        // What a run again keeps, as the runner does: what succeeded, and a manual check the person skipped.
        HashSet<string> keep = [.. kept.Where(report => report.IsSettled).Select(report => report.StepId)];
        IsPreview = preview;
        foreach (RunbookStepViewModel step in Steps)
        {
            step.InPreview = preview;
        }

        foreach (RunbookStepViewModel step in Steps.Where(step => !keep.Contains(step.Id)))
        {
            step.Reset();
        }

        // A run of what was left over adds to the time the first run took, and to the roles it activated.
        if (keep.Count == 0)
        {
            took = TimeSpan.Zero;
            activated.Clear();
        }

        IsRunning = true;
        Summarise();

        // The runner tells of each change on whichever thread it happens: bring it back here.
        home = SynchronizationContext.Current;
        DateTimeOffset startedAt = clock.GetUtcNow();
        long started = clock.GetTimestamp();
        if (keep.Count == 0)
        {
            firstStarted = startedAt;
        }

        TimeSpan thisRun;
        try
        {
            HashSet<string> off = [.. Steps.Where(step => step.IsOff).Select(step => step.Id)];
            reports = preview
                ? await runner.PreviewAsync(runbook, report => Tell(home, report), off, cancellationToken)
                : await runner.RunAsync(runbook, kept, report => Tell(home, report), off, cancellationToken);
        }
        finally
        {
            thisRun = clock.GetElapsedTime(started);
            took += thisRun;
            HasRun = true;
            IsRunning = false;
        }

        Summarise();
        // Kept even when the run was stopped: that is what the stop was for, so it is not asked to stop the keeping too.
        // A preview sent nothing, and is never kept: the runs kept, and the rail's mark of today, are of runs alone.
        if (!preview)
        {
            await KeepAsync(RunRecord.Of(runbook.Id, startedAt, thisRun, keep.Count > 0, reports), CancellationToken.None);
        }

        // The first step that failed, or else that was stopped, is the one to look at; after a
        // preview, else the first change it planned, to read what it would send.
        if ((Steps.FirstOrDefault(step => step.IsFailed) ?? Steps.FirstOrDefault(step => step.IsLeftOver) ?? Steps.FirstOrDefault(step => step.IsPlanned)) is RunbookStepViewModel leftOver)
        {
            SelectedStep = leftOver;
        }

        // Someone who moved to another page while it ran is told how it went.
        if (!IsShown)
        {
            Toast(new ToastEventArgs(AppTexts.RunsToast.Format(new TextValue("name", Name), new TextValue("summary", SummaryText)), Steps.Any(step => step.IsFailed), opens: Id));
        }
    }

    // A run that cannot be kept is still a run: the page says so and carries on.
    private async Task KeepAsync(RunRecord run, CancellationToken cancellationToken)
    {
        try
        {
            ShowHistory(await history.AddAsync(run, cancellationToken));
            HistoryProblem = string.Empty;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            HistoryProblem = AppTexts.RunsHistoryNotKept.Format(new TextValue("problem", Problem.From(error).Text));
        }
    }

    private void ShowHistory(IReadOnlyList<RunRecord> runs)
    {
        History.Clear();
        foreach (RunRecord run in runs)
        {
            History.Add(new RunHistoryRowViewModel(run, stepNames, clock));
        }

        HasHistory = History.Count > 0;
        Summarise();
    }

    private void Tell(SynchronizationContext? context, StepReport report)
    {
        if (context is null)
        {
            Show(report);
        }
        else
        {
#pragma warning disable VSTHRD001 // Posting is the one way back to the thread a view model lives on from a project that has no UI library. It never waits, so it cannot deadlock.
            context.Post(_ => Show(report), null);
#pragma warning restore VSTHRD001
        }
    }

    // Brings work to the thread the run started on, behind the news already on its way there.
    private void Bring(Action work)
    {
        if (home is null)
        {
            work();
        }
        else
        {
#pragma warning disable VSTHRD001 // As in Tell: posting never waits, so it cannot deadlock.
            home.Post(_ => work(), null);
#pragma warning restore VSTHRD001
        }
    }

    private void Show(StepReport report)
    {
        Steps.First(step => step.Id == report.StepId).Apply(report);
        Fresh(report);
        Progress++;
        Summarise();
        RunAgainCommand.NotifyCanExecuteChanged();
    }

    // A role a PIM step sent for, not one already active, can take a while to reach a service: a
    // step refused after it is told so before its own hint, with no time promised. Jira's
    // refusals have nothing to do with it, nor has a step the sign-in can't run at all.
    private void Fresh(StepReport report)
    {
        if (report is { State: StepState.Succeeded, Outcome.Summary: { } summary } && summary.Code == CloudTexts.StepPimActivated.Id)
        {
            activated.Add(summary.Values.FirstOrDefault(value => value.Name == "role").Value?.ToString() ?? string.Empty);
        }
        else if (report is { State: StepState.Failed, Error: ApiException { Status: 403 } refused } && refused.Api != JiraApi.Name && activated.Count > 0
            && Steps.First(step => step.Id == report.StepId) is { CantRun: false } step)
        {
            string[] roles = [.. activated.Where(role => role.Length > 0).Distinct(StringComparer.Ordinal)];
            step.AfterActivation(AppTexts.ReachFresh.FormatCount(roles.Length, new TextValue("roles", Listed(roles))));
        }
    }

    private static string Listed(string[] names) => names.Length < 2
        ? string.Concat(names)
        : AppTexts.BuilderListAnd.Format(new TextValue("rest", string.Join(", ", names[..^1])), new TextValue("last", names[^1]));

    // The steps left on that the sign-in can't run: a step turned off is passed over by a run.
    private void Reached()
    {
        string[] cant = [.. Steps.Where(step => step.CantRun && !step.IsOff).Select(step => step.Name)];
        ReachText = cant.Length > 0 ? AppTexts.ReachRun.FormatCount(cant.Length, new TextValue("steps", Listed(cant))) : string.Empty;
    }

    // A step's table, tab-separated, which pastes as a table into a spreadsheet, a Jira comment or a
    // ticket: every row the find box leaves, in the order shown, however few the panel draws.
    private bool CanCopyTable() => copy is not null && SelectedStep.Table is { Rows.Count: > 0 };

    [RelayCommand(CanExecute = nameof(CanCopyTable))]
    private void CopyTable()
    {
        if (copy is null || SelectedStep.Grid is not { } table)
        {
            return;
        }

        bool copied = copy(TableText.Tsv(table.ColumnNames, table.ShownRows));
        Toast(new ToastEventArgs(copied ? AppTexts.RunsTableCopied.FormatCount(table.ShownRows.Count) : AppTexts.RunsTableCopyFailed.Format(), !copied));
    }

    /// <summary>Whether a step's table can be saved as a file here.</summary>
    public bool CanSaveTables => saver is not null;

    private bool CanSaveTable() => saver is not null && SelectedStep.Table is { Rows.Count: > 0 };

    // The same rows as a copy takes, as CSV, in a file named for the runbook, the step and when the
    // run began; a cancelled dialog says nothing.
    [RelayCommand(CanExecute = nameof(CanSaveTable))]
    private void SaveTable()
    {
        if (saver is null || SelectedStep.Grid is not { } table)
        {
            return;
        }

        string name = $"{runbook.Id}-{SelectedStep.Id}-{TimeZoneInfo.ConvertTime(firstStarted, clock.LocalTimeZone):yyyyMMdd-HHmm}.csv";
        SaveOutcome outcome = saver.Save(new FileOffer(name, "CSV", "csv", TableText.Csv(table.ColumnNames, table.ShownRows)));
        if (outcome != SaveOutcome.Cancelled)
        {
            bool saved = outcome == SaveOutcome.Saved;
            Toast(new ToastEventArgs(saved ? AppTexts.ResultsSaved.FormatCount(table.ShownRows.Count) : AppTexts.ResultsSaveFailed.Format(), !saved));
        }
    }

    // A cell's value as the service gave it, a time in UTC included.
    private bool CanCopyValue(ResultCell? cell) => copy is not null && cell is not null;

    [RelayCommand(CanExecute = nameof(CanCopyValue))]
    private void CopyValue(ResultCell? cell)
    {
        if (copy is not null && cell is not null)
        {
            bool copied = copy(cell.Text);
            Toast(new ToastEventArgs(copied ? AppTexts.ResultsValueCopied.Format() : AppTexts.ResultsCopyFailed.Format(), !copied));
        }
    }

    // A row's own page, such as an incident's in the Defender portal: the address the step built for
    // the row, never anything a cell holds.
    private bool CanOpenRow(ResultCell? cell) => opener is not null && cell?.Link is not null;

    [RelayCommand(CanExecute = nameof(CanOpenRow))]
    private void OpenRow(ResultCell? cell)
    {
        if (opener is not null && cell?.Link is { } page && !opener.Open(page))
        {
            Toast(new ToastEventArgs(AppTexts.ResultsRowNotOpened.Format(), isFailure: true));
        }
    }

    private bool CanCopyRowLink(ResultCell? cell) => copy is not null && cell?.Link is not null;

    // A row's page as an address, to paste into a ticket or a chat: the step's, as Open would open.
    [RelayCommand(CanExecute = nameof(CanCopyRowLink))]
    private void CopyRowLink(ResultCell? cell)
    {
        if (copy is not null && cell?.Link is { } page)
        {
            bool copied = copy(page.AbsoluteUri);
            Toast(new ToastEventArgs(copied ? AppTexts.ResultsLinkCopied.Format() : AppTexts.ResultsCopyFailed.Format(), !copied));
        }
    }

    // What a fact leads to, such as the Jira issue a step raised, at the address the step built.
    private bool CanOpenFact(StepFactViewModel? fact) => opener is not null && fact?.Link is not null;

    [RelayCommand(CanExecute = nameof(CanOpenFact))]
    private void OpenFact(StepFactViewModel? fact)
    {
        if (opener is not null && fact?.Link is { } page && !opener.Open(page))
        {
            Toast(new ToastEventArgs(AppTexts.ResultsNotOpened.Format(new TextValue("name", fact.LinkTarget)), isFailure: true));
        }
    }

    private bool CanCopyFactLink(StepFactViewModel? fact) => copy is not null && fact?.Link is not null;

    [RelayCommand(CanExecute = nameof(CanCopyFactLink))]
    private void CopyFactLink(StepFactViewModel? fact)
    {
        if (copy is not null && fact?.Link is { } page)
        {
            bool copied = copy(page.AbsoluteUri);
            Toast(new ToastEventArgs(copied ? AppTexts.ResultsLinkCopied.Format() : AppTexts.ResultsCopyFailed.Format(), !copied));
        }
    }

    // A hunt step's query on the Hunting page, as the step ran it, to see its rows and take it further.
    private bool CanOpenInHunting() => openInHunting is not null && SelectedStep.Step is HuntStep;

    [RelayCommand(CanExecute = nameof(CanOpenInHunting))]
    private void OpenInHunting()
    {
        // A hunt given lists opens as it last ran, lists and all, or with them empty before a run.
        if (SelectedStep.Step is HuntStep hunt)
        {
            openInHunting?.Invoke(hunt, SelectedStep.SentQuery ?? hunt.Standalone);
        }
    }

    // The page that shows what a check read and can act on it, such as the Alerts page.
    private bool CanOpenPage() => openPage is not null && SelectedStep.PageId is not null;

    [RelayCommand(CanExecute = nameof(CanOpenPage))]
    private void OpenPage()
    {
        if (SelectedStep.PageId is { } page)
        {
            openPage?.Invoke(page, SelectedStep.Step);
        }
    }

    // A run written up for whoever comes next, in Markdown: for a ticket, a chat or a handover note.
    private bool CanCopyReport() => copy is not null && HasRun && !IsRunning;

    [RelayCommand(CanExecute = nameof(CanCopyReport))]
    private void CopyReport()
    {
        bool copied = copy!(Report());
        Toast(new ToastEventArgs(copied ? AppTexts.RunsReportCopied.Format() : AppTexts.RunsTableCopyFailed.Format(), !copied));
    }

    private bool CanSaveReport() => saver is not null && HasRun && !IsRunning;

    // A file named for the runbook and when the run began, and a preview's named as one; a cancelled dialog says nothing.
    [RelayCommand(CanExecute = nameof(CanSaveReport))]
    private void SaveReport()
    {
        string name = $"{runbook.Id}{(IsPreview ? "-preview" : string.Empty)}-{TimeZoneInfo.ConvertTime(firstStarted, clock.LocalTimeZone):yyyyMMdd-HHmm}.md";
        SaveOutcome outcome = saver!.Save(new FileOffer(name, "Markdown", "md", Report()));
        if (outcome != SaveOutcome.Cancelled)
        {
            bool saved = outcome == SaveOutcome.Saved;
            Toast(new ToastEventArgs(saved ? AppTexts.RunsReportSaved.Format() : AppTexts.RunsReportSaveFailed.Format(), !saved));
        }
    }

    private string Report()
    {
        string when = TimeZoneInfo.ConvertTime(firstStarted, clock.LocalTimeZone).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
        TextValue seconds = new("seconds", Math.Round(took.TotalSeconds));

        // The notes the run was given go in its report, as the person wrote them.
        IEnumerable<KeyValuePair<string, string>> notes = runbook.Inputs.Asked
            .Where(input => input.Kind == RunInputKind.Note)
            .Select(input => KeyValuePair.Create(input.Name, runbook.Inputs.Values.GetValueOrDefault(input.Name) ?? string.Empty));
        return RunReport.Markdown(Title, AppTexts.RunsReportWhen.Format(new TextValue("when", when), seconds), said, Steps, IsPreview, notes);
    }

    private void Summarise()
    {
        CopyTableCommand.NotifyCanExecuteChanged();
        SaveTableCommand.NotifyCanExecuteChanged();
        if (IsRunning)
        {
            int off = Steps.Count(step => step.State == StepState.TurnedOff);
            int notNeeded = Steps.Count(step => step.State == StepState.NotNeeded);

            // A step turned off or not needed is not one to do: the counts are of the steps that run.
            TextEntry running = IsPreview ? AppTexts.RunsSummaryPreviewing : AppTexts.RunsSummaryRunning;
            SummaryText = running.FormatCount(Steps.Count - off - notNeeded, new TextValue("done", Steps.Count(step => step.State == StepState.Succeeded)));
        }
        else if (reports.Count == 0)
        {
            SummaryText = Idle();
        }
        else
        {
            // A preview says first that it sent nothing, and has nothing to run again.
            said = Said();
            SummaryText = IsPreview ? $"{AppTexts.RunsSummaryPreview.Format()} {said}" : Next() is { } next ? $"{said} {next}" : said;
        }

        MarkToday();
    }

    // How the last run went, from the runner's reports: the steps on show may have changed since,
    // such as one turned back on.
    private string Said()
    {
        int done = reports.Count(report => report.State == StepState.Succeeded);
        int off = reports.Count(report => report.State == StepState.TurnedOff);
        int notNeeded = reports.Count(report => report.State == StepState.NotNeeded);
        int skipped = reports.Count(report => report is { State: StepState.NotNeeded, Outcome: not null });
        if (done + off + notNeeded < reports.Count)
        {
            TextValue doneValue = new("done", done);
            int count = reports.Count - off - notNeeded;
            return reports.Any(report => report.State is StepState.Stopped or StepState.Waiting)
                ? AppTexts.RunsSummaryHalted.FormatCount(count, doneValue)
                : AppTexts.RunsSummaryStopped.FormatCount(count, doneValue);
        }

        int looks = reports.Count(report => report.State == StepState.Succeeded && report.Outcome?.NeedsAttention == true);
        TextValue seconds = new("seconds", Math.Round(took.TotalSeconds, 1));
        string summary = done == 0
            ? AppTexts.RunsSummaryNoneRan.Format()
            : looks > 0
                ? AppTexts.RunsSummaryDoneLook.FormatCount(done, seconds, new TextValue("looks", looks))
                : AppTexts.RunsSummaryDone.FormatCount(done, seconds);
        if (off > 0)
        {
            summary += " " + AppTexts.RunsSummaryOff.Format(new TextValue("off", off));
        }

        if (notNeeded > skipped)
        {
            summary += " " + AppTexts.RunsSummaryNotNeeded.Format(new TextValue("count", notNeeded - skipped));
        }

        if (skipped > 0)
        {
            summary += " " + AppTexts.RunsSummarySkippedChecks.FormatCount(skipped);
        }

        return summary;
    }

    // What to do about a run that did not finish, or why Re-run is not there for it; nothing for one that did.
    private string? Next()
    {
        bool halted = reports.Any(report => report.State is StepState.Stopped or StepState.Waiting);
        if (!halted && !reports.Any(report => report.State is StepState.Failed or StepState.Skipped))
        {
            return null;
        }

        if (InputsChanged())
        {
            return AppTexts.RunsSummaryInputsChanged.Format();
        }

        if (FromEarlierDay())
        {
            return AppTexts.RunsSummaryEarlierDay.Format(new TextValue("when", RunHistoryRowViewModel.When(firstStarted, clock)));
        }

        return halted ? AppTexts.RunsSummaryFinish.Format() : AppTexts.RunsSummaryFix.Format();
    }

    // The rail's dot speaks for today only: a run from yesterday says nothing about today's checks.
    // Nor does a preview once it has finished: the dot, and its words, are of today's last run.
    private void MarkToday()
    {
        RunHistoryRowViewModel? today = History.Count > 0 && History[0].IsToday ? History[0] : null;
        Mark = IsRunning ? PageMark.Busy : Of(today);
        MarkText = Mark == PageMark.None ? string.Empty : IsPreview && !IsRunning ? Idle() : SummaryText;
    }

    private static PageMark Of(RunHistoryRowViewModel? today)
    {
        if (today is null)
        {
            return PageMark.None;
        }

        if (today.HasFailure)
        {
            return PageMark.Problem;
        }

        return today.IsStopped || today.HasLook ? PageMark.Attention : PageMark.Good;
    }

    // Before a run this session, the summary says whether today's checks have run.
    private string Idle()
    {
        if (!Inputs.All(input => input.IsReady))
        {
            return AppTexts.RunsSummaryWaitsForInputs.Format();
        }

        if (History.Count == 0)
        {
            return AppTexts.RunsSummaryIdle.Format();
        }

        RunHistoryRowViewModel last = History[0];
        TextValue done = new("done", last.Run.Done);
        return last.IsToday
            ? AppTexts.RunsSummaryToday.FormatCount(last.Run.ToRun, new TextValue("time", last.TimeText), done)
            : AppTexts.RunsSummaryNotToday.FormatCount(last.Run.ToRun, new TextValue("when", last.WhenText), done);
    }

    // What a step runs only if, in words: naming the step it asks about as the runbook names it, or
    // counting the steps when it asks about several.
    private static string? OnlyIfWords(Runbook runbook, RunbookStep step)
    {
        if (runbook.OnlyIf(step.Id) is not { } condition)
        {
            return null;
        }

        RunbookStep[] asked = [.. runbook.Asked(step).Select(id => runbook.Steps.First(each => each.Id == id))];
        if (asked.Length == 1)
        {
            return ConditionWords(condition.Test, asked[0].Name.ToString());
        }

        TextEntry counted = asked.All(each => each.Kind is StepKind.Query or StepKind.Posture or StepKind.Manual) ? AppTexts.RunsOnlyIfChecks : AppTexts.RunsOnlyIfSteps;
        return SeveralWords(condition.Test, counted.Format(new TextValue("count", asked.Length)));
    }

    /// <summary>What a step runs only if, in words, such as Check alerts found some.</summary>
    /// <param name="test">What it asks.</param>
    /// <param name="step">The name of the step it asks about.</param>
    /// <returns>The words.</returns>
    public static string ConditionWords(StepTest test, string step)
    {
        TextValue asked = new("step", step);
        return test switch
        {
            StepTest.FoundSome => AppTexts.RunsOnlyIfFoundSome.Format(asked),
            StepTest.FoundNone => AppTexts.RunsOnlyIfFoundNone.Format(asked),
            StepTest.NeedsLook => AppTexts.RunsOnlyIfNeedsLook.Format(asked),
            StepTest.LooksFine or _ => AppTexts.RunsOnlyIfLooksFine.Format(asked),
        };
    }

    /// <summary>What a step runs only if when it asks about several steps, in words, such as any of 4 checks has a warning.</summary>
    /// <param name="test">What it asks.</param>
    /// <param name="steps">The steps it asks about, together: 4 checks, steps 2 and 4.</param>
    /// <returns>The words.</returns>
    public static string SeveralWords(StepTest test, string steps)
    {
        TextValue asked = new("steps", steps);
        return test switch
        {
            StepTest.FoundSome => AppTexts.RunsOnlyIfAnyFoundSome.Format(asked),
            StepTest.FoundNone => AppTexts.RunsOnlyIfAllFoundNone.Format(asked),
            StepTest.NeedsLook => AppTexts.RunsOnlyIfAnyNeedsLook.Format(asked),
            StepTest.LooksFine or _ => AppTexts.RunsOnlyIfAllLookFine.Format(asked),
        };
    }
}
