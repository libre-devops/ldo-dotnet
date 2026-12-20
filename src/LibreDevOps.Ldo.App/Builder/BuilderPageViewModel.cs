using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Hunt;
using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Settings;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;

namespace LibreDevOps.Ldo.App.Builder;

/// <summary>
/// The builder: a person makes runbooks of their own from the app's steps, dragged into a flow and
/// set up one by one, and saves them to their own file, from where they join the rail. The JSON
/// behind the runbook is shown as it is built, the same a team writes in its settings file, and
/// can be typed instead: read by the same rules, it becomes the blocks. A runbook can be exported
/// to a file, and one exported opened again, not saved until the person has looked it over.
/// </summary>
public sealed partial class BuilderPageViewModel : PageViewModel, IPaletteActions, IEditsRunbooks, IAsksBeforeClosing
{
    // As many as the settings file takes.
    private const int MostInputs = 5;

    /// <inheritdoc />
    public override RailPlace Place => RailPlace.OwnRunbooks;

    private readonly IOwnRunbooks own;
    private readonly IReadOnlyList<RunbookSettings> team;
    private readonly IRunbookShelf shelf;
    private readonly Func<string, bool> copy;
    private readonly IFileSaver? saver;
    private readonly IFilePicker? picker;

    // The notes said on the person's own runbooks copied from a team runbook, shared with their run pages.
    private readonly CopiedRunbooks? copies;

    // The team runbook the runbook open was copied from, kept with it once it is saved as a new one:
    // one saved already keeps the link its own file has, which a note dismissed may have changed.
    private CopiedFrom? copiedFrom;

    // What to do once the person says their changes can go.
    private Action? pending;

    // Set once the person has said the window may close with their changes not saved, so the
    // window closing after it is not asked about again.
    private bool letGo;

    // What steps of the runbook as it came in (opened, copied, imported or typed as JSON) waited
    // for, by id, where that is not what their order gives: Save writes the order's, and says so.
    private Dictionary<string, IReadOnlyList<string>> cameWith = [];

    // Set while a runbook is put in the builder, so its steps going in are not changes.
    private bool loading;

    private readonly KqlChecks checks;

    // What steps pick from: the profile's roles, workspaces and Jira. Without them, nothing is listed.
    private readonly BuilderLists? lists;

    // The team's hunts, which a hunt step can be filled from and a starting runbook's hunts are.
    private readonly HuntLibrary library;

    // The step removed last and where it was, while it can be put back: one level.
    private (BuilderStepViewModel Step, int Index)? removed;

    // Undo on the note said for that step: it is off once another step is removed or the runbook goes.
    private RelayCommand? removedUndo;

    // Set while the JSON is written from the blocks, so it is not read back as if typed.
    private bool writingCode;

    // Set while JSON typed is put into the blocks, so the person's text is not written over.
    private bool typing;

    // Runs a step on its own from its card; null when there is no open profile to run it on.
    private readonly StepTrials? trials;

    // The panel under a card where its step runs on its own, while it is open: one at a time.
    private StepTrialViewModel? trial;

    // The panel whose step is running, which may be one closed and still stopping: until it has
    // stopped, no other starts.
    private StepTrialViewModel? running;

    /// <summary>Makes the page.</summary>
    /// <param name="own">Where the person's own runbooks are kept.</param>
    /// <param name="team">The team's runbooks, to start from.</param>
    /// <param name="shelf">The rail, where a runbook saved is put.</param>
    /// <param name="copy">Puts text on the clipboard, and says whether it could.</param>
    /// <param name="saver">Asks where to export a runbook; without one, none is exported.</param>
    /// <param name="picker">Asks which file to import; without one, none is imported.</param>
    /// <param name="checks">Which checks a hunt's query gets, as on the Hunting page; the app's own when not given.</param>
    /// <param name="lists">What steps pick their roles, workspaces and Jira issues from; none when not given.</param>
    /// <param name="library">The team's hunts, which a hunt step can be filled from; none when not given.</param>
    /// <param name="copies">The notes on the person's own runbooks copied from a team runbook that has changed since, shared with their run pages; none said when not given.</param>
    /// <param name="trials">Runs a step on its own from its card, over the open profile; no card offers to when not given.</param>
    public BuilderPageViewModel(IOwnRunbooks own, IReadOnlyList<RunbookSettings> team, IRunbookShelf shelf, Func<string, bool> copy, IFileSaver? saver = null, IFilePicker? picker = null, KqlChecks? checks = null, BuilderLists? lists = null, HuntLibrary? library = null, CopiedRunbooks? copies = null, StepTrials? trials = null)
        : base("builder", AppTexts.BuilderName.Format())
    {
        this.copies = copies;
        this.trials = trials;
        this.lists = lists;
        this.library = library ?? HuntLibrary.Empty;
        this.checks = checks ?? new KqlChecks();
        this.checks.PropertyChanged += (_, _) => CheckQueries();
        this.own = own;
        this.team = team ?? [];
        this.shelf = shelf;
        this.copy = copy;
        this.saver = saver;
        this.picker = picker;
        Team = [.. this.team.Select(runbook => new RunbookItem(runbook))];
        Steps.CollectionChanged += OnStepsChanged;
        InputKinds = new ChoiceRow(RunbookSettings.InputKinds.Select((word, kind) => new BuilderChoice(word, RunInputViewModel.KindName((RunInputKind)kind))), RunbookSettings.InputKinds[0], AppTexts.BuilderAskKind.Format());
        InputKinds.Changed += OnInputKindChanged;
        InputName = NameFor(InputKinds.Value);
        Inputs.CollectionChanged += OnInputsChanged;
        ReadMine();
        Recompute();
    }

    /// <inheritdoc />
    public IEnumerable<PaletteItem> PaletteActions => [new(AppTexts.PaletteBuilderNew.Format(), Name, this, NewCommand)];

    /// <summary>The steps that can be added.</summary>
    public IReadOnlyList<StepBlock> Blocks { get; } = StepBlock.All;

    /// <summary>The person's own runbooks.</summary>
    public ObservableCollection<RunbookItem> Mine { get; } = [];

    /// <summary>Whether they have any.</summary>
    public bool HasMine => Mine.Count > 0;

    /// <summary>The team's runbooks, to start from.</summary>
    public IReadOnlyList<RunbookItem> Team { get; }

    /// <summary>Whether the team has any.</summary>
    public bool HasTeam => Team.Count > 0;

    /// <summary>The runbook's steps, in order.</summary>
    public ObservableCollection<BuilderStepViewModel> Steps { get; } = [];

    /// <summary>Whether it has any.</summary>
    public bool HasSteps => Steps.Count > 0;

    /// <summary>The runbooks a new, empty runbook can start from, each a set of steps with nothing of a tenant's chosen.</summary>
    public IReadOnlyList<StartingShape> Starts { get; } = StartingShapes.All;

    /// <summary>Whether they are offered: only for a new runbook with no steps.</summary>
    public bool ShowsStarts => !HasSteps && !IsSaved;

    /// <summary>What the page says once a step is removed, beside Undo; empty when there is none to put back.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasRemoved), nameof(UndoName))]
    public partial string RemovedText { get; private set; } = string.Empty;

    /// <summary>Whether there is a step removed to put back.</summary>
    public bool HasRemoved => RemovedText.Length > 0;

    /// <summary>What a screen reader says for Undo, naming the step it puts back; empty when there is none.</summary>
    public string UndoName => removed is { } gone ? AppTexts.BuilderUndoSpoken.Format(new TextValue("name", gone.Step.Title)) : string.Empty;

    /// <summary>
    /// The steps as the runbook's diagram draws them, column by column: placed from what each
    /// waits for as the runbook would be saved, the order it would run in. Drawn again as the
    /// runbook changes; a runbook that can't be saved yet is drawn as far as it can be.
    /// </summary>
    [ObservableProperty]
    public partial IReadOnlyList<BuilderDiagramStep> Diagram { get; private set; } = [];

    /// <summary>What it asks for at Run, in order, which its hunts call by name.</summary>
    public ObservableCollection<BuilderInputViewModel> Inputs { get; } = [];

    /// <summary>Whether it asks for anything at Run.</summary>
    public bool HasInputs => Inputs.Count > 0;

    /// <summary>The chips for the kind of thing to ask for next: a device, a user, an IP address, an incident, a file hash or text.</summary>
    public ChoiceRow InputKinds { get; }

    /// <summary>The name hunts will call the next thing asked for: the kind's own until it is typed over.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddInputCommand))]
    [NotifyPropertyChangedFor(nameof(InputProblem), nameof(HasInputProblem))]
    public partial string InputName { get; set; }

    /// <summary>Why the input can't be added as it stands, said under Add while it is disabled; empty when it can, or no name is typed yet.</summary>
    public string InputProblem =>
        Inputs.Count >= MostInputs ? AppTexts.BuilderAskFull.Format(new TextValue("count", MostInputs))
        : InputName.Trim().Length == 0 ? string.Empty
        : !HuntInput.IsName(InputName.Trim()) ? AppTexts.BuilderNameShape.Format()
        : NameTaken(InputName.Trim()) ? AppTexts.BuilderNameTaken.Format(new TextValue("name", InputName.Trim()))
        : string.Empty;

    /// <summary>Whether there is a reason to show under Add.</summary>
    public bool HasInputProblem => InputProblem.Length > 0;

    /// <summary>Whether a run may start with the next thing asked for left empty.</summary>
    [ObservableProperty]
    public partial bool InputOptional { get; set; }

    /// <summary>Whether the form for something more to ask for at Run is open: it takes room above the steps, so it shows only when wanted.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanOpenAsk))]
    public partial bool IsAsking { get; private set; }

    /// <summary>Whether Ask for something shows: the form is closed and the runbook can ask for more.</summary>
    public bool CanOpenAsk => !IsAsking && Inputs.Count < MostInputs;

    /// <summary>The runbook's name.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DraftTitle))]
    public partial string DraftName { get; set; } = string.Empty;

    /// <summary>What it is for.</summary>
    [ObservableProperty]
    public partial string DraftPurpose { get; set; } = string.Empty;

    /// <summary>Its name, or "New runbook".</summary>
    public string DraftTitle => DraftName.Trim() is { Length: > 0 } name ? name : AppTexts.BuilderUntitled.Format();

    /// <summary>The id of the person's runbook being changed, or null for one not saved yet.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsSaved), nameof(StateText), nameof(ShowsStarts))]
    [NotifyCanExecuteChangedFor(nameof(DeleteCommand), nameof(StartFromCommand))]
    public partial string? EditingId { get; private set; }

    /// <summary>Whether it has been saved, so can be deleted.</summary>
    public bool IsSaved => EditingId is not null;

    /// <summary>Whether it has changes not saved.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StateText))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand), nameof(SaveAndGoOnCommand))]
    public partial bool IsDirty { get; private set; }

    /// <summary>"Saved" or "Not saved", or empty for a runbook not started.</summary>
    public string StateText => IsDirty ? AppTexts.BuilderChanged.Format() : IsSaved ? AppTexts.BuilderUpToDate.Format() : string.Empty;

    /// <summary>The step opened to set it up.</summary>
    [ObservableProperty]
    public partial BuilderStepViewModel? Selected { get; set; }

    /// <summary>
    /// The JSON behind the runbook, as it would be saved; set by the person typing, it is read
    /// and, when it holds one runbook that reads well, becomes the blocks.
    /// </summary>
    [ObservableProperty]
    public partial string CodeText { get; set; } = string.Empty;

    /// <summary>Why the JSON typed cannot be read as a runbook, or empty.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasCodeProblem))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand), nameof(SaveAndGoOnCommand), nameof(ExportCommand))]
    public partial string CodeProblem { get; private set; } = string.Empty;

    /// <summary>Whether the JSON typed cannot be read.</summary>
    public bool HasCodeProblem => CodeProblem.Length > 0;

    /// <summary>Whether runbooks can be exported and imported here.</summary>
    public bool HasFiles => saver is not null && picker is not null;

    /// <summary>What keeps it from being saved, or empty.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasProblem))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand), nameof(SaveAndGoOnCommand), nameof(ExportCommand))]
    public partial string ProblemText { get; private set; } = string.Empty;

    /// <summary>Whether something keeps it from being saved.</summary>
    public bool HasProblem => ProblemText.Length > 0;

    /// <summary>Whether the code behind it is shown.</summary>
    [ObservableProperty]
    public partial bool ShowsCode { get; set; }

    /// <summary>Why the person's own file cannot be read, or empty.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasFileProblem))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand), nameof(SaveAndGoOnCommand))]
    public partial string FileProblem { get; private set; } = string.Empty;

    /// <summary>Whether the person's own file cannot be read.</summary>
    public bool HasFileProblem => FileProblem.Length > 0;

    /// <summary>
    /// For one of the person's own runbooks open and copied from a team runbook, the note saying
    /// the team's has changed since or been removed, shared with its run page; null for any other.
    /// </summary>
    [ObservableProperty]
    public partial CopyNoteViewModel? CopyNote { get; private set; }

    /// <summary>Whether it asks before deleting.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DeleteAskText))]
    public partial bool IsAskingDelete { get; private set; }

    /// <summary>What it asks before deleting.</summary>
    public string DeleteAskText => AppTexts.BuilderDeleteAsk.Format(new TextValue("name", DraftTitle));

    /// <summary>What it says when leaving changes not saved, or empty.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasUnsaved))]
    public partial string UnsavedText { get; private set; } = string.Empty;

    /// <summary>Whether it asks about changes not saved.</summary>
    public bool HasUnsaved => UnsavedText.Length > 0;

    /// <summary>
    /// Under Save, when steps of the runbook as it came in (opened, copied, imported or typed as
    /// JSON) waited for other steps than their order gives, naming them: Save writes what the order
    /// gives, as the workflow draws it. Empty otherwise; each such step's card says what changes.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasWaitsChanged))]
    public partial string WaitsChangedText { get; private set; } = string.Empty;

    /// <summary>Whether Save changes what steps wait for.</summary>
    public bool HasWaitsChanged => WaitsChangedText.Length > 0;

    /// <summary>
    /// Whether the JSON typed reads as a runbook but Save would write it otherwise, as the steps
    /// hold it: what the builder cannot keep, such as what a step waits for, is said under the JSON.
    /// </summary>
    [ObservableProperty]
    public partial bool CodeDiffers { get; private set; }

    /// <summary>Whether the profile has no Jira site, so the Jira steps to add say where to add one.</summary>
    public bool LacksJira => lists is { HasJira: false };

    /// <summary>Whether the profile the runbook runs on signs in with the Azure CLI, so the steps to add say what it can't reach.</summary>
    public bool SignsInWithAzureCli => lists?.MethodOf(RunsOn()) == SignInMethod.AzureCli;

    /// <summary>Whether a step of the runbook is running on its own: no other starts until it has stopped, and the profile isn't switched.</summary>
    public bool IsTrying => running is not null;

    /// <summary>Whether a step dragged over the runbook would go at its end.</summary>
    [ObservableProperty]
    public partial bool IsDropAtEnd { get; private set; }

    /// <summary>Adds a step of a kind at a place: a sign-in always first, and only once.</summary>
    /// <param name="block">The kind.</param>
    /// <param name="index">The place, before the step there.</param>
    public void Insert(StepBlock block, int index)
    {
        ArgumentNullException.ThrowIfNull(block);
        if (block.Kind == "sign-in")
        {
            if (Steps.FirstOrDefault(step => step.Kind == "sign-in") is { } there)
            {
                Selected = there;
                return;
            }

            index = 0;

            // A sign-in removed can't go back beside a new one, so Undo is not offered for it.
            if (removed?.Step.Kind == "sign-in")
            {
                Remember(null, null);
            }
        }

        BuilderStepViewModel added = Watch(BuilderStepViewModel.New(block, StepOrder.IdFor(block.Kind, Ids(), block.Kind)), RunsOn());
        Steps.Insert(Math.Clamp(index, First, Steps.Count), added);
        Selected = added;
    }

    /// <summary>
    /// Adds a hunt step at the end of the runbook being built, holding a query from the Hunting
    /// page with its window and workspace, and chooses it, so its name and what it expects can be
    /// set next. A hunt from the library comes with its name and description.
    /// </summary>
    /// <param name="query">The query.</param>
    /// <param name="window">How far back it looks.</param>
    /// <param name="workspace">The workspace it runs in, or null for Defender XDR.</param>
    /// <param name="name">The step's name, or null to leave it to the person.</param>
    /// <param name="purpose">What it is for, or null.</param>
    public void AddHunt(string query, HuntWindow window, string? workspace, string? name = null, string? purpose = null)
    {
        ArgumentNullException.ThrowIfNull(query);
        Insert(StepBlock.Of("hunt"), Steps.Count);
        HuntStepViewModel hunt = (HuntStepViewModel)Selected!;
        hunt.Name = name ?? string.Empty;
        hunt.Purpose = purpose ?? string.Empty;
        hunt.Query = query;
        hunt.Workspace = workspace ?? string.Empty;
        hunt.Window.ChooseCommand.Execute(hunt.Window.Choices.FirstOrDefault(choice => choice.Value == HuntWindows.Name(window)));
    }

    /// <summary>Moves a step to a place: nothing goes before a sign-in.</summary>
    /// <param name="step">The step.</param>
    /// <param name="index">The place, before the step there as the list is now.</param>
    public void Move(BuilderStepViewModel step, int index)
    {
        int from = Steps.IndexOf(step);
        if (from < 0 || step.Kind == "sign-in")
        {
            return;
        }

        int to = Math.Clamp(index > from ? index - 1 : index, First, Steps.Count - 1);
        if (to != from)
        {
            Steps.Move(from, to);
        }
    }

    /// <summary>Shows where a step dragged over the runbook would go, or nowhere.</summary>
    /// <param name="index">The place, or null.</param>
    public void ShowDrop(int? index)
    {
        for (int place = 0; place < Steps.Count; place++)
        {
            Steps[place].IsDropBefore = index == place;
        }

        IsDropAtEnd = index >= Steps.Count;
    }

    /// <summary>A step kind or a step dropped on the runbook: added there, or moved there.</summary>
    /// <param name="dragged">What was dropped.</param>
    /// <param name="index">The place.</param>
    public void Drop(object? dragged, int index)
    {
        ShowDrop(null);
        if (dragged is StepBlock block)
        {
            Insert(block, index);
        }
        else if (dragged is BuilderStepViewModel step)
        {
            Move(step, index);
        }
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);

        // Another profile's frame may have saved one since this page was last shown.
        if (e?.PropertyName == nameof(IsShown) && IsShown)
        {
            ReadMine();
        }
    }

    // The place nothing can go before: after a sign-in, which is always first.
    private int First => Steps.Count > 0 && Steps[0].Kind == "sign-in" ? 1 : 0;

    [RelayCommand]
    private void New() => Leave(() => Load(null, null, dirty: false));

    [RelayCommand]
    private void Open(RunbookItem? item)
    {
        if (item is not null && item.Settings.Id != EditingId)
        {
            Leave(() => Load(item.Settings, item.Settings.Id, dirty: false));
        }
    }

    /// <inheritdoc />
    public bool Edit(string pageId, bool askDelete)
    {
        if (Mine.FirstOrDefault(item => RunbookPageViewModel.IdFor(item.Settings.Id) == pageId) is not { } item)
        {
            return false;
        }

        if (item.Settings.Id == EditingId)
        {
            IsAskingDelete = askDelete || IsAskingDelete;
            return true;
        }

        Leave(() =>
        {
            Load(item.Settings, item.Settings.Id, dirty: false);
            IsAskingDelete = askDelete;
        });
        return true;
    }

    [RelayCommand]
    private void CopyTeam(RunbookItem? item)
    {
        if (item is not null)
        {
            // The copy keeps which team runbook it came from, and a hash of it as read now.
            Leave(() => Load(item.Settings with { Name = AppTexts.BuilderCopyName.Format(new TextValue("name", item.Name)), CopiedFrom = CopiedFrom.Of(item.Settings) }, null, dirty: true));
        }
    }

    // One of the person's own runbooks, copied as a team runbook is: opened under a new name, not
    // saved, with a new id once it is. Changes not saved are dealt with first, so the copy is of
    // the runbook as kept then.
    [RelayCommand]
    private void CopyMine(RunbookItem? item)
    {
        if (item is not null)
        {
            string id = item.Settings.Id;
            Leave(() =>
            {
                if (Mine.FirstOrDefault(kept => kept.Settings.Id == id) is { } now)
                {
                    Load(now.Settings with { Name = AppTexts.BuilderCopyName.Format(new TextValue("name", now.Name)) }, null, dirty: true);
                }
            });
        }
    }

    /// <inheritdoc />
    public bool Copy(string pageId)
    {
        if (Mine.FirstOrDefault(item => RunbookPageViewModel.IdFor(item.Settings.Id) == pageId) is not { } item)
        {
            return false;
        }

        CopyMine(item);
        return true;
    }

    // A new runbook with no steps starts from one of the app's: what was typed (its name, what it
    // is for, what it asks for at Run) is kept, and the rest is the starting runbook's, not saved.
    [RelayCommand(CanExecute = nameof(CanStartFrom))]
    private void StartFrom(StartingShape? shape)
    {
        if (shape is null || !CanStartFrom(shape))
        {
            return;
        }

        RunbookSettings start = shape.For(library);
        List<RunInput> inputs = [.. Inputs.Select(input => input.Input)];
        // Read as the list grows, so the limit and the names already there count the inputs just added.
        foreach (RunInput input in (start.Inputs ?? []).Where(input => inputs.Count < MostInputs && inputs.TrueForAll(kept => kept.Name != input.Name)))
        {
            inputs.Add(input);
        }

        Load(
            start with
            {
                Name = DraftName.Trim() is { Length: > 0 } name ? name : start.Name,
                Purpose = DraftPurpose.Trim() is { Length: > 0 } purpose ? purpose : start.Purpose,
                Inputs = inputs.Count > 0 ? inputs : null,
            },
            null,
            dirty: true);
    }

    private bool CanStartFrom(StartingShape? shape) => shape is not null && ShowsStarts;

    [RelayCommand]
    private void Discard() => GoOn();

    // Save, from the question about changes not saved: once saved, what waited goes ahead. A
    // runbook that can't be saved stays, and the question with it.
    [RelayCommand(CanExecute = nameof(CanSave))]
    private void SaveAndGoOn()
    {
        Save();
        if (!IsDirty)
        {
            GoOn();
        }
    }

    // What waited for the person's answer goes ahead.
    private void GoOn()
    {
        Action? next = pending;
        pending = null;
        UnsavedText = string.Empty;
        next?.Invoke();
    }

    [RelayCommand]
    private void KeepEditing()
    {
        pending = null;
        UnsavedText = string.Empty;
    }

    [RelayCommand]
    private void Add(StepBlock? block)
    {
        if (block is not null)
        {
            Insert(block, Selected is { } chosen ? Steps.IndexOf(chosen) + 1 : Steps.Count);
        }
    }

    [RelayCommand(CanExecute = nameof(CanUp))]
    private void Up(BuilderStepViewModel? step)
    {
        if (step is not null)
        {
            Move(step, Steps.IndexOf(step) - 1);
        }
    }

    // Not a sign-in, which stays first, nor the step under one, nor the first.
    private bool CanUp(BuilderStepViewModel? step) => step is not null && step.Kind != "sign-in" && Steps.IndexOf(step) > First;

    [RelayCommand(CanExecute = nameof(CanDown))]
    private void Down(BuilderStepViewModel? step)
    {
        if (step is not null)
        {
            Move(step, Steps.IndexOf(step) + 2);
        }
    }

    // Not a sign-in, which stays first, nor the last.
    private bool CanDown(BuilderStepViewModel? step) => step is not null && step.Kind != "sign-in" && Steps.IndexOf(step) is var at && at >= 0 && at < Steps.Count - 1;

    // A step removed can be put back, where it was, until another is removed or the runbook goes:
    // the page says so with Undo, and so does a note.
    [RelayCommand]
    private void Remove(BuilderStepViewModel? step)
    {
        if (step is null || !Steps.Contains(step))
        {
            return;
        }

        int at = Steps.IndexOf(step);
        Unwatch(step);
        if (Selected == step)
        {
            Selected = null;
        }

        _ = Steps.Remove(step);
        RelayCommand undo = new(() => PutBack(step), () => removed?.Step == step && CanPutBack());
        Remember((step, at), undo);
        Toast(new ToastEventArgs(RemovedText, undo: undo));
    }

    [RelayCommand(CanExecute = nameof(CanUndoRemove))]
    private void UndoRemove()
    {
        if (removed is { } gone)
        {
            PutBack(gone.Step);
        }
    }

    private bool CanUndoRemove() => removed is not null && CanPutBack();

    // A sign-in goes back only while the runbook has none: there is one, and it is first.
    private bool CanPutBack() => removed is { } gone && (gone.Step.Kind != "sign-in" || Steps.All(step => step.Kind != "sign-in"));

    // The step goes back where it was, with its settings: the steps that ran only if it, or were
    // given its rows, still name it by its id, so they ask about it again.
    private void PutBack(BuilderStepViewModel step)
    {
        if (removed is not { } gone || gone.Step != step || !CanPutBack())
        {
            return;
        }

        Remember(null, null);
        Steps.Insert(step.Kind == "sign-in" ? 0 : Math.Clamp(gone.Index, First, Steps.Count), Watch(step, RunsOn()));
        Selected = step;
    }

    // What can be put back changed: the page's words and its Undo, and the last note's Undo.
    private void Remember((BuilderStepViewModel Step, int Index)? step, RelayCommand? undo)
    {
        removed = step;
        RelayCommand? was = removedUndo;
        removedUndo = undo;
        RemovedText = step is { } gone ? AppTexts.BuilderRemoved.Format(new TextValue("name", gone.Step.Title)) : string.Empty;
        OnPropertyChanged(nameof(UndoName));
        UndoRemoveCommand.NotifyCanExecuteChanged();
        was?.NotifyCanExecuteChanged();
    }

    // A copy straight after the step: a new id, the same settings, its name marked as a copy's, and
    // what it runs only if kept where every step it asks about is before it (a condition on every
    // check before it reads the same there). A hunt keeps the columns it is given by steps before it.
    [RelayCommand(CanExecute = nameof(CanDuplicate))]
    private void Duplicate(BuilderStepViewModel? step)
    {
        if (step is null || !CanDuplicate(step))
        {
            return;
        }

        int at = Steps.IndexOf(step);
        HashSet<string> before = [.. Steps.Take(at).Select(each => each.Id)];
        StepSettings settings = step.ToSettings(StepOrder.After(Steps)[at], string.Empty);
        StepBasics basics = settings.Basics with
        {
            Id = StepOrder.IdFor(step.Id, Ids(), step.Kind),
            Name = AppTexts.BuilderCopyName.Format(new TextValue("name", step.Title)),
            OnlyIf = settings.Basics.OnlyIf is { } onlyIf && onlyIf.StepIds.All(before.Contains) ? onlyIf : null,
        };
        if (settings is HuntStepSettings hunt)
        {
            List<HuntUse> uses = [.. (hunt.Uses ?? []).Where(use => before.Contains(use.Step))];
            settings = hunt with { Basics = basics, Uses = uses.Count > 0 ? uses : null };
        }
        else if (settings is PivotStepSettings pivot)
        {
            List<HuntUse> uses = [.. (pivot.Uses ?? []).Where(use => before.Contains(use.Step))];
            settings = pivot with { Basics = basics, Uses = uses.Count > 0 ? uses : null };
        }
        else if (settings is DeviceChecksStepSettings check)
        {
            List<HuntUse> uses = [.. (check.Uses ?? []).Where(use => before.Contains(use.Step))];
            settings = check with { Basics = basics, Uses = uses.Count > 0 ? uses : null };
        }
        else
        {
            settings = settings with { Basics = basics };
        }

        BuilderStepViewModel copied = Watch(BuilderStepViewModel.From(settings), RunsOn());
        Steps.Insert(at + 1, copied);
        Selected = copied;
    }

    // Any step but a sign-in, of which a runbook has one.
    private bool CanDuplicate(BuilderStepViewModel? step) => step is not null && step.Kind != "sign-in" && Steps.Contains(step);

    // Run step or Preview step on a card: the panel under it opens, closing another card's, and the
    // step starts at once, as the card has it, saved or not. One that uses what the runbook asks for
    // at Run asks for it first; pressed again, with the panel open, it starts with what is filled in.
    [RelayCommand(CanExecute = nameof(CanTryStep))]
    private void TryStep(BuilderStepViewModel? step)
    {
        if (step is null || trials is null || !CanTryStep(step))
        {
            return;
        }

        bool open = trial?.Step == step;
        if (trial is null || !open)
        {
            CloseTrial();
            trial = new StepTrialViewModel(trials, step, () => Trying(step), MayStart, OnTrialMoved, OnTrialClosed);
            step.Trial = trial;
            if (Trying(step) is { } now)
            {
                trial.Ask(now.Draft, now.Step);
            }
        }

        if ((!trial.HasInputs || open) && trial.StartCommand.CanExecute(null))
        {
            trial.StartCommand.Execute(null);
        }
    }

    // A step that can be built and tried, with nothing on its card in the way, while no other runs.
    private bool CanTryStep(BuilderStepViewModel? step) =>
        trials is not null && step is not null && step.CanBeTried && running is null && step.Problem() is null && Steps.Contains(step);

    // The runbook as the builder has it, its name as its heading shows it, and the step as its card
    // has it; null once the card is gone.
    private (RunbookSettings Draft, StepSettings Step)? Trying(BuilderStepViewModel step)
    {
        int place = Steps.IndexOf(step);
        if (place < 0)
        {
            return null;
        }

        RunbookSettings draft = Draft(DraftId);
        return (draft with { Name = DraftTitle }, draft.Steps[place]);
    }

    // The panel open, with no step running and nothing on its card in the way: its own Run step
    // follows the card's.
    private bool MayStart(StepTrialViewModel panel) => running is null && panel == trial && panel.Step.Problem() is null;

    // The panel goes, and a step running in it is stopped: the person closed it, another card's
    // opened, or its card left the runbook.
    private void CloseTrial()
    {
        if (trial is not { } open)
        {
            return;
        }

        trial = null;
        open.Step.Trial = null;
        open.Stop();
    }

    private void OnTrialClosed(StepTrialViewModel panel)
    {
        if (panel == trial)
        {
            CloseTrial();
        }
    }

    // A step started or stopped running on its own: the other cards' buttons follow.
    private void OnTrialMoved(StepTrialViewModel panel)
    {
        if (panel.IsRunning)
        {
            running = panel;
        }
        else if (running == panel)
        {
            running = null;
        }

        OnPropertyChanged(nameof(IsTrying));
        Tips();
    }

    // How each card's step is tried, worked out once it can be built.
    private void Ways(RunbookSettings draft)
    {
        for (int place = 0; place < Steps.Count && trials is not null; place++)
        {
            if (!Steps[place].TrialKnown && trials.WayOf(draft, draft.Steps[place]) is { } way)
            {
                Steps[place].Tried(way);
            }
        }
    }

    // What each card's Run step or Preview step says when pointed at, and whether it is on, the
    // open panel's own with it.
    private void Tips()
    {
        foreach (BuilderStepViewModel step in Steps)
        {
            step.TrialTip = step.Problem() ?? (running is not null
                ? AppTexts.BuilderTryBusy.Format()
                : (step.TrialWay == TrialWay.Preview ? AppTexts.BuilderTryPreviewTip : AppTexts.BuilderTryRunTip).Format());
        }

        TryStepCommand.NotifyCanExecuteChanged();
        trial?.Recheck();
    }

    // The ids taken: the steps', and the step removed last while it can be put back.
    private List<string> Ids()
    {
        List<string> ids = [.. Steps.Select(step => step.Id)];
        if (removed is { } gone)
        {
            ids.Add(gone.Step.Id);
        }

        return ids;
    }

    [RelayCommand]
    private void Choose(BuilderStepViewModel? step) => Selected = step == Selected ? null : step;

    // A step's box in the diagram opens its card, and leaves it open when pressed again.
    [RelayCommand]
    private void ShowStep(BuilderStepViewModel? step)
    {
        if (step is not null && Steps.Contains(step))
        {
            Selected = step;
        }
    }

    [RelayCommand]
    private void CopyCode() => Toast(copy(CodeText)
        ? new ToastEventArgs(AppTexts.BuilderCodeCopied.Format(new TextValue("name", DraftTitle)), false)
        : new ToastEventArgs(AppTexts.BuilderCodeNotCopied.Format(), true));

    [RelayCommand(CanExecute = nameof(CanSave))]
    private void Save()
    {
        // Read again: another profile's frame may have saved one since.
        OwnRunbooksRead read = own.Read();
        if (Broken(read))
        {
            return;
        }

        string id = EditingId ?? StepOrder.IdFor(DraftName, [.. Taken(), .. read.Runbooks.Select(runbook => runbook.Id)]);
        RunbookSettings draft = Draft(id);
        if (shelf.IsRunning(id))
        {
            Toast(new ToastEventArgs(AppTexts.BuilderRunning.Format(new TextValue("name", draft.Name)), true));
            return;
        }

        List<RunbookSettings> all = [.. read.Runbooks];
        int at = all.FindIndex(runbook => runbook.Id == id);
        if (at >= 0)
        {
            draft = draft with { CopiedFrom = all[at].CopiedFrom };
            all[at] = draft;
        }
        else
        {
            all.Add(draft);
        }

        if (!own.Keep(all))
        {
            Toast(new ToastEventArgs(AppTexts.BuilderNotSaved.Format(new TextValue("name", draft.Name)), true));
            return;
        }

        EditingId = id;
        IsDirty = false;
        cameWith = [];
        copiedFrom = draft.CopiedFrom;
        copies?.Saved(draft);
        CopyNote = copies?.For(draft);
        Rewait(draft);
        ReadMine();
        shelf.Put(draft);
        Toast(new ToastEventArgs(AppTexts.BuilderSaved.Format(new TextValue("name", draft.Name)), opens: RunbookPageViewModel.IdFor(id)));
    }

    private bool CanSave() => IsDirty && !HasProblem && !HasFileProblem && !HasCodeProblem;

    // The runbook as the blocks hold it, written as the person's own file is, so it imports as it is.
    [RelayCommand(CanExecute = nameof(CanExport))]
    private void Export()
    {
        if (saver is null)
        {
            return;
        }

        string id = EditingId ?? StepOrder.IdFor(DraftName, Taken());
        RunbookSettings draft = Draft(id);
        TextValue name = new("name", draft.Name);
        SaveOutcome outcome = saver.Save(new FileOffer($"{id}.json", AppTexts.BuilderFileKind.Format(), "json", RunbookJson.Write([draft], version: true)));
        if (outcome == SaveOutcome.Saved)
        {
            Toast(new ToastEventArgs(AppTexts.BuilderExported.Format(name), false));
        }
        else if (outcome == SaveOutcome.Failed)
        {
            Toast(new ToastEventArgs(AppTexts.BuilderNotExported.Format(name), true));
        }
    }

    private bool CanExport() => saver is not null && !HasProblem && !HasCodeProblem;

    // A runbook from a file opens as a new one, not saved: nothing from a file is kept, or put on
    // the rail to be run, until the person has looked it over and saved it.
    [RelayCommand(CanExecute = nameof(CanImport))]
    private void Import()
    {
        if (picker?.PickToOpen(new FilePick(AppTexts.BuilderImportTitle.Format(), AppTexts.BuilderFileKind.Format(), ["*.json"])) is not [string path, ..])
        {
            return;
        }

        TextValue file = new("file", Path.GetFileName(path));
        (string? text, string? unreadable) = ImportedFile.Read(path);
        if (text is null)
        {
            Toast(new ToastEventArgs(unreadable!, true));
            return;
        }

        (RunbookSettings? runbook, string? problem) = OneFrom(text, Path.GetFileName(path));
        if (runbook is null)
        {
            Toast(new ToastEventArgs(AppTexts.BuilderImportBroken.Format(file, new TextValue("problem", problem!)), true));
            return;
        }

        Leave(() =>
        {
            Load(runbook, null, dirty: true);
            Toast(new ToastEventArgs(AppTexts.BuilderImported.Format(new TextValue("name", runbook.Name), file), false));
        });
    }

    private bool CanImport() => picker is not null;

    // One runbook from JSON, by the settings file's rules, or why not.
    private static (RunbookSettings? Runbook, string? Problem) OneFrom(string json, string where)
    {
        IReadOnlyList<RunbookSettings> all;
        try
        {
            all = RunbookSettings.AllFrom(SettingsFile.Parse(json, where));
        }
        catch (ConfigException broken)
        {
            return (null, Problem.From(broken).Text);
        }

        return all.Count == 1 ? (all[0], null) : (null, AppTexts.BuilderCodeOne.Format(new TextValue("count", all.Count)));
    }

    // JSON the person typed becomes the blocks once it reads as one runbook; their text stays as
    // typed until the blocks change. The runbook keeps the id it has: the builder gives ids.
    partial void OnCodeTextChanged(string value)
    {
        if (writingCode)
        {
            return;
        }

        (RunbookSettings? runbook, string? problem) = OneFrom(value, AppTexts.BuilderCodeWhere.Format());
        CodeProblem = problem ?? string.Empty;
        if (runbook is null)
        {
            CodeDiffers = false;
            IsDirty = true;
            return;
        }

        typing = true;
        try
        {
            Load(runbook, EditingId, dirty: true);
        }
        finally
        {
            typing = false;
        }

        CodeDiffers = Written(runbook) != Written(Draft(DraftId));
    }

    // What Save would write in place of the JSON typed.
    [RelayCommand]
    private void ShowWritten()
    {
        writingCode = true;
        CodeText = RunbookJson.Write([Draft(DraftId)]);
        writingCode = false;
        CodeDiffers = false;
    }

    // A runbook as Save writes it, with what each step waits for in one order, so that two that
    // wait for the same steps read the same.
    private static string Written(RunbookSettings runbook) => RunbookJson.Write(
    [
        runbook with { Steps = [.. runbook.Steps.Select(step => step with { Basics = step.Basics with { After = [.. step.Basics.After.Order(StringComparer.Ordinal)] } })] },
    ]);

    [RelayCommand(CanExecute = nameof(IsSaved))]
    private void Delete() => IsAskingDelete = true;

    [RelayCommand]
    private void KeepIt() => IsAskingDelete = false;

    [RelayCommand]
    private void DeleteForGood()
    {
        IsAskingDelete = false;
        if (EditingId is not { } id)
        {
            return;
        }

        string name = DraftTitle;
        OwnRunbooksRead read = own.Read();
        if (Broken(read))
        {
            return;
        }

        if (shelf.IsRunning(id))
        {
            Toast(new ToastEventArgs(AppTexts.BuilderRunning.Format(new TextValue("name", name)), true));
            return;
        }

        if (!own.Keep([.. read.Runbooks.Where(runbook => runbook.Id != id)]))
        {
            Toast(new ToastEventArgs(AppTexts.BuilderNotSaved.Format(new TextValue("name", name)), true));
            return;
        }

        shelf.Take(id);
        ReadMine();
        Load(null, null, dirty: false);
        Toast(new ToastEventArgs(AppTexts.BuilderDeleted.Format(new TextValue("name", name)), false));
    }

    /// <inheritdoc />
    public bool AsksBeforeClosing(Action close)
    {
        ArgumentNullException.ThrowIfNull(close);
        if (!IsDirty || letGo)
        {
            return false;
        }

        IsAskingDelete = false;
        pending = () =>
        {
            letGo = true;
            close();
        };
        UnsavedText = AppTexts.BuilderUnsavedClosing.Format(new TextValue("name", DraftTitle));
        return true;
    }

    // Changes not saved are only let go once the person says so.
    private void Leave(Action next)
    {
        IsAskingDelete = false;
        if (IsDirty)
        {
            pending = next;
            UnsavedText = AppTexts.BuilderUnsaved.Format(new TextValue("name", DraftTitle));
            return;
        }

        next();
    }

    // Another thing it asks for at Run, with a name no hunt's list has, up to the most a file takes:
    // a hunt will not take a list of a name asked for either, so the two never meet.
    private bool CanAddInput() =>
        Inputs.Count < MostInputs && HuntInput.IsName(InputName.Trim()) && !NameTaken(InputName.Trim());

    [RelayCommand(CanExecute = nameof(CanAddInput))]
    private void AddInput()
    {
        if (!CanAddInput())
        {
            return;
        }

        Inputs.Add(new BuilderInputViewModel(new RunInput(InputName.Trim(), (RunInputKind)RunbookSettings.InputKinds.ToList().IndexOf(InputKinds.Value), InputOptional)));
        InputOptional = false;
        SuggestName();
        IsAsking = false;
    }

    [RelayCommand]
    private void OpenAsk() => IsAsking = true;

    // From a step's card that needs an input of a kind, as Read incident does: the form opens with
    // that kind chosen, and the name it suggests.
    [RelayCommand]
    private void AskFor(string? kind)
    {
        if (InputKinds.Choices.FirstOrDefault(choice => choice.Value == kind) is { } chosen)
        {
            InputKinds.ChooseCommand.Execute(chosen);
        }

        IsAsking = true;
    }

    [RelayCommand]
    private void CloseAsk() => IsAsking = false;

    // The kind's own name for the next, or nothing when the runbook has it already.
    private void SuggestName() => InputName = NameTaken(NameFor(InputKinds.Value)) ? string.Empty : NameFor(InputKinds.Value);

    [RelayCommand]
    private void RemoveInput(BuilderInputViewModel? input)
    {
        if (input is not null && Inputs.Remove(input) && InputName.Trim().Length == 0)
        {
            SuggestName();
        }
    }

    // The name a kind is asked for by, until the person types another: device, user, ip and so on.
    private static string NameFor(string kind) => kind switch
    {
        "hash" => "file_hash",
        "text" => "phrase",
        _ => kind,
    };

    private bool NameTaken(string name) =>
        Inputs.Any(input => input.Input.Name == name)
        || Steps.OfType<HuntStepViewModel>().Any(hunt => hunt.Uses.Any(use => use.Use.Name == name))
        || Steps.OfType<IRunInputStep>().Any(step => step.UseNames.Contains(name, StringComparer.Ordinal));

    // A name the person has not typed over follows the kind chosen.
    private void OnInputKindChanged(object? sender, EventArgs e)
    {
        if (InputName.Trim().Length == 0 || RunbookSettings.InputKinds.Any(kind => NameFor(kind) == InputName.Trim()))
        {
            SuggestName();
        }
    }

    private void OnInputsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        OnPropertyChanged(nameof(HasInputs));
        OnPropertyChanged(nameof(CanOpenAsk));
        AddInputCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(InputProblem));
        OnPropertyChanged(nameof(HasInputProblem));
        Changed();
    }

    private void Load(RunbookSettings? runbook, string? id, bool dirty)
    {
        loading = true;
        Selected = null;
        Remember(null, null);
        foreach (BuilderStepViewModel step in Steps)
        {
            Unwatch(step);
        }

        Steps.Clear();
        string? profile = runbook?.Steps.OfType<SignInStepSettings>().FirstOrDefault()?.Profile;
        foreach (StepSettings step in runbook?.Steps ?? [])
        {
            Steps.Add(Watch(BuilderStepViewModel.From(step), profile));
        }

        cameWith = CameWith(runbook);

        Inputs.Clear();
        foreach (RunInput input in runbook?.Inputs ?? [])
        {
            Inputs.Add(new BuilderInputViewModel(input));
        }

        SuggestName();
        IsAsking = false;

        DraftName = runbook?.Name ?? string.Empty;
        DraftPurpose = runbook?.Purpose ?? string.Empty;
        EditingId = id;

        // JSON typed has no link to a team runbook, as the code shows none: the runbook open keeps its own.
        if (!typing)
        {
            copiedFrom = runbook?.CopiedFrom;
            CopyNote = id is not null && runbook is not null ? copies?.For(runbook) : null;
        }

        loading = false;
        Recompute();
        IsDirty = dirty;
        MarkOpen();
    }

    // The person's own runbooks; one with a team runbook's id is left out, as it is from the rail.
    private void ReadMine()
    {
        OwnRunbooksRead read = own.Read();
        _ = Broken(read);
        Mine.Clear();
        foreach (RunbookSettings runbook in read.Runbooks.Where(runbook => team.All(theirs => theirs.Id != runbook.Id)))
        {
            Mine.Add(new RunbookItem(runbook));
        }

        OnPropertyChanged(nameof(HasMine));
        MarkOpen();
    }

    private bool Broken(OwnRunbooksRead read)
    {
        FileProblem = read.Problem is { } problem
            ? AppTexts.BuilderFileBroken.Format(new TextValue("problem", problem.Text))
            : string.Empty;
        return HasFileProblem;
    }

    private void MarkOpen()
    {
        foreach (RunbookItem item in Mine)
        {
            item.IsOpen = item.Settings.Id == EditingId;
        }
    }

    // A step joining the runbook: told the profile the runbook runs on before it is given the
    // lists, so one just added never takes a value from another profile's list.
    private BuilderStepViewModel Watch(BuilderStepViewModel step, string? profile)
    {
        if (step is HuntStepViewModel hunt)
        {
            hunt.Checks = checks;
            hunt.Library = library;
        }

        step.RunsOn(profile);
        if (lists is not null)
        {
            step.Use(lists);
        }

        step.Changed += OnStepChanged;
        step.Rechecked += OnStepRechecked;
        step.PropertyChanged += OnStepOpened;
        return step;
    }

    // A step leaving the runbook lets go of the lists, which outlive it, and of the panel where it
    // runs on its own: a step running there is stopped, as the runbook it was in has changed.
    private void Unwatch(BuilderStepViewModel step)
    {
        if (trial?.Step == step)
        {
            CloseTrial();
        }

        step.Changed -= OnStepChanged;
        step.Rechecked -= OnStepRechecked;
        step.PropertyChanged -= OnStepOpened;
        step.Release();
    }

    // A card's heading pressed opens its step, or closes it: the step chosen follows, and with it
    // the step that was open closes.
    private void OnStepOpened(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(BuilderStepViewModel.IsSelected) || sender is not BuilderStepViewModel step)
        {
            return;
        }

        if (step.IsSelected && Selected != step)
        {
            Selected = step;
        }
        else if (!step.IsSelected && Selected == step)
        {
            Selected = null;
        }
    }

    // The profile the runbook's sign-in names, or null for whichever is open.
    private string? RunsOn() => Steps.OfType<SignInStepViewModel>().FirstOrDefault()?.Profile is { Length: > 0 } named ? named : null;

    // A list a step is checked against was read: what stops the save may have changed, the
    // runbook has not, so it is not marked as changed and its JSON is left as it is.
    private void OnStepRechecked(object? sender, EventArgs e)
    {
        if (!loading)
        {
            ProblemText = ProblemOf(Draft(EditingId ?? StepOrder.IdFor(DraftName, Taken()))) ?? string.Empty;
            Tips();
        }
    }

    // The choice of checks changed: what they find changes, and so may what stops a save, but
    // the runbook itself has not.
    private void CheckQueries()
    {
        foreach (HuntStepViewModel hunt in Steps.OfType<HuntStepViewModel>())
        {
            hunt.CheckQuery();
        }

        Recompute();
        SaveCommand.NotifyCanExecuteChanged();
        SaveAndGoOnCommand.NotifyCanExecuteChanged();
    }

    private void OnStepChanged(object? sender, EventArgs e) => Changed();

    private void OnStepsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        OnPropertyChanged(nameof(HasSteps));
        OnPropertyChanged(nameof(ShowsStarts));
        UpCommand.NotifyCanExecuteChanged();
        DownCommand.NotifyCanExecuteChanged();
        DuplicateCommand.NotifyCanExecuteChanged();
        StartFromCommand.NotifyCanExecuteChanged();
        UndoRemoveCommand.NotifyCanExecuteChanged();
        removedUndo?.NotifyCanExecuteChanged();
        Changed();
    }

    partial void OnDraftNameChanged(string value) => Changed();

    partial void OnDraftPurposeChanged(string value) => Changed();

    partial void OnSelectedChanged(BuilderStepViewModel? oldValue, BuilderStepViewModel? newValue)
    {
        oldValue?.IsSelected = false;
        newValue?.IsSelected = true;
    }

    private void Changed()
    {
        if (loading)
        {
            return;
        }

        Recompute();
        IsDirty = true;
        IsAskingDelete = false;
    }

    private void Recompute()
    {
        for (int place = 0; place < Steps.Count; place++)
        {
            Steps[place].Number = place + 1;
        }

        for (int place = 0; place < Steps.Count; place++)
        {
            Steps[place].Offer([.. Steps.Take(place)]);
        }

        // The lists are the open profile's: each step is told when the sign-in names another.
        string? profile = RunsOn();
        foreach (BuilderStepViewModel step in Steps)
        {
            step.RunsOn(profile);
        }

        OnPropertyChanged(nameof(SignsInWithAzureCli));

        // Each hunt's query is checked with what the runbook asks for declared before it: all of it
        // but a note, which a hunt is never given.
        string[] asked = [.. Inputs.Where(input => input.Input.Kind != RunInputKind.Note).Select(input => input.Input.Name)];
        foreach (HuntStepViewModel hunt in Steps.OfType<HuntStepViewModel>())
        {
            hunt.Ask(asked);
        }

        // A Jira step's text may name them too, and its summary is the runbook's name when none is written.
        RunInput[] inputs = [.. Inputs.Select(input => input.Input)];
        foreach (IRunTextStep step in Steps.OfType<IRunTextStep>())
        {
            step.Ask(DraftName.Trim(), inputs);
        }

        // A pivot's indicators and a device check's devices are picked from them, by type.
        foreach (IRunInputStep step in Steps.OfType<IRunInputStep>())
        {
            step.Offer(inputs);
        }

        // A step that reads an incident takes its ID from one of the Incident inputs, picked on its card.
        foreach (IncidentReadStepViewModel read in Steps.OfType<IncidentReadStepViewModel>())
        {
            read.Ask(inputs);
        }

        AddInputCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(InputProblem));
        OnPropertyChanged(nameof(HasInputProblem));
        RunbookSettings draft = Draft(EditingId ?? StepOrder.IdFor(DraftName, Taken()));
        if (!typing)
        {
            writingCode = true;
            CodeText = RunbookJson.Write([draft]);
            writingCode = false;
            CodeProblem = string.Empty;
            CodeDiffers = false;
        }

        ProblemText = ProblemOf(draft) ?? string.Empty;
        Rewait(draft);

        // Each card's Run step or Preview step, and the panel open under one, follow its card.
        Ways(draft);
        Tips();
        if (trial is { } open && Steps.IndexOf(open.Step) is var at && at >= 0)
        {
            open.Ask(draft with { Name = DraftTitle }, draft.Steps[at]);
        }

        // Kept as it is while the shape is the same, as when a name is typed, so its boxes stay.
        IReadOnlyList<BuilderDiagramStep> diagram = BuilderDiagramStep.Of(Steps, draft.Steps);
        if (!BuilderDiagramStep.Same(Diagram, diagram))
        {
            Diagram = diagram;
        }
    }

    private RunbookSettings Draft(string id)
    {
        IReadOnlyList<IReadOnlyList<string>> after = StepOrder.After(Steps);
        List<StepSettings> steps = [];
        for (int place = 0; place < Steps.Count; place++)
        {
            steps.Add(Steps[place].ToSettings(after[place], $"{RunbookSettings.Section}.{id}.steps[{place}]"));
        }

        return new RunbookSettings(id, DraftName.Trim(), DraftPurpose.Trim() is { Length: > 0 } purpose ? purpose : null, steps, Inputs.Count > 0 ? [.. Inputs.Select(input => input.Input)] : null) { CopiedFrom = copiedFrom };
    }

    // The id the runbook is saved under: its own, or one made from its name.
    private string DraftId => EditingId ?? StepOrder.IdFor(DraftName, Taken());

    // What the steps of a runbook coming in wait for, where it is not what Save would write: their
    // order's, and the step each runs only if. Read before anything else changes them; a sign-in
    // waits for nothing, whatever a file says.
    private Dictionary<string, IReadOnlyList<string>> CameWith(RunbookSettings? runbook)
    {
        Dictionary<string, IReadOnlyList<string>> waited = [];
        IReadOnlyList<IReadOnlyList<string>> order = StepOrder.After(Steps);
        for (int place = 0; place < Steps.Count && runbook is not null; place++)
        {
            IReadOnlyList<string> was = runbook.Steps[place].Basics.After;
            IReadOnlyList<string> saved = Steps[place].ToSettings(order[place], runbook.Steps[place].Basics.Place).Basics.After;
            if (Steps[place].Kind != "sign-in" && !was.ToHashSet(StringComparer.Ordinal).SetEquals(saved))
            {
                _ = waited.TryAdd(Steps[place].Id, was);
            }
        }

        return waited;
    }

    // Each step that came in waiting for other steps than its order gives says on its card what
    // it will wait for, and the page names them. A step it waited for that the person has taken
    // out can't be waited for, so is not counted; nor is a step once its order gives what it had.
    private void Rewait(RunbookSettings draft)
    {
        Dictionary<string, int> numbers = [];
        for (int place = 0; place < Steps.Count; place++)
        {
            _ = numbers.TryAdd(Steps[place].Id, place + 1);
        }

        List<int> changed = [];
        for (int place = 0; place < Steps.Count; place++)
        {
            string note = string.Empty;
            if (cameWith.TryGetValue(Steps[place].Id, out IReadOnlyList<string>? was))
            {
                List<string> still = [.. was.Where(numbers.ContainsKey)];
                IReadOnlyList<string> now = draft.Steps[place].Basics.After;
                if ((still.Count > 0 || was.Count == 0) && !still.ToHashSet(StringComparer.Ordinal).SetEquals(now))
                {
                    note = still.Count == 0 ? AppTexts.BuilderWaitsAdded.Format(new TextValue("now", Numbered(now, numbers)))
                        : now.Count == 0 ? AppTexts.BuilderWaitsDropped.Format(new TextValue("was", Numbered(still, numbers)))
                        : AppTexts.BuilderWaitsStep.Format(new TextValue("now", Numbered(now, numbers)), new TextValue("was", Numbered(still, numbers)));
                    changed.Add(place + 1);
                }
            }

            Steps[place].Rewaited(note);
        }

        WaitsChangedText = changed.Count == 0 ? string.Empty : AppTexts.BuilderWaitsChanged.FormatCount(changed.Count, new TextValue("steps", Listed(changed)));
    }

    // Steps by their numbers: step 2, steps 1 and 3.
    private static string Numbered(IEnumerable<string> ids, Dictionary<string, int> numbers)
    {
        List<int> listed = [.. ids.Select(id => numbers[id]).Order()];
        return AppTexts.BuilderWaitsSteps.FormatCount(listed.Count, new TextValue("steps", Listed(listed)));
    }

    // Numbers as a sentence lists them: 3, 3 and 4, or 2, 3 and 5.
    private static string Listed(List<int> numbers) => numbers.Count == 1
        ? numbers[0].ToString(CultureInfo.InvariantCulture)
        : AppTexts.BuilderListAnd.Format(
            new TextValue("rest", string.Join(", ", numbers.Take(numbers.Count - 1).Select(number => number.ToString(CultureInfo.InvariantCulture)))),
            new TextValue("last", numbers[^1].ToString(CultureInfo.InvariantCulture)));

    private List<string> Taken() => [RunbookSettings.SetupCheckId, .. team.Select(runbook => runbook.Id), .. Mine.Select(item => item.Settings.Id).Where(id => id != EditingId)];

    // The builder's own words first, then the settings file's rules, read back as the file would be.
    private string? ProblemOf(RunbookSettings draft)
    {
        if (draft.Name.Length == 0)
        {
            return AppTexts.BuilderProblemName.Format();
        }

        if (Steps.Count == 0)
        {
            return AppTexts.BuilderProblemSteps.Format();
        }

        if (Steps.Select(step => step.Problem()).FirstOrDefault(problem => problem is not null) is { } stepProblem)
        {
            return stepProblem;
        }

        for (int place = 0; place < Steps.Count; place++)
        {
            // Each step a run condition names is before it. Checks before it asks about one at least,
            // but on a record, which with none has nothing to report on, as the next problem says.
            BuilderStepViewModel asking = Steps[place];
            bool gone = asking.OnlyIfAsked.Any(id => Steps.Take(place).All(step => step.Id != id));
            if (gone || (asking.HasOnlyIf && asking.OnlyIfAsked.Count == 0 && !asking.IsRecord))
            {
                return AppTexts.BuilderProblemOnlyIf.Format(new TextValue("number", place + 1));
            }
        }

        for (int place = 0; place < Steps.Count; place++)
        {
            if (Steps[place].IsRecord && draft.Steps[place].Basics.After.Count == 0)
            {
                return AppTexts.BuilderProblemRecord.Format(new TextValue("number", place + 1));
            }
        }

        try
        {
            _ = RunbookSettings.AllFrom(SettingsFile.Parse(CodeText, own.Where));
            return null;
        }
        catch (ConfigException broken)
        {
            return AppTexts.BuilderProblemRules.Format(new TextValue("problem", Problem.From(broken).Text));
        }
    }
}
