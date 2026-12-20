using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.LogAnalytics;

namespace LibreDevOps.Ldo.App.Builder;

/// <summary>One step of the runbook being built: a card in the flow, opened to set it up.</summary>
public abstract partial class BuilderStepViewModel : ObservableObject
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => Title;

    /// <summary>What a screen reader says for its Remove button, naming the step.</summary>
    public string RemoveName => AppTexts.SpokenAct.Format(new TextValue("action", AppTexts.BuilderRemove.Format()), new TextValue("item", Title));

    /// <summary>What a screen reader says for its Duplicate button, naming the step.</summary>
    public string DuplicateName => AppTexts.SpokenAct.Format(new TextValue("action", AppTexts.BuilderDuplicate.Format()), new TextValue("item", Title));

    /// <summary>What a screen reader says for its Move up button, naming the step.</summary>
    public string UpName => AppTexts.SpokenAct.Format(new TextValue("action", AppTexts.BuilderUp.Format()), new TextValue("item", Title));

    /// <summary>What a screen reader says for its Move down button, naming the step.</summary>
    public string DownName => AppTexts.SpokenAct.Format(new TextValue("action", AppTexts.BuilderDown.Format()), new TextValue("item", Title));

    /// <summary>What a screen reader says for its card's heading, which opens and closes it: its number, its name and what it is set up to do.</summary>
    public string HeaderName => AppTexts.BuilderStepSpoken.Format(new TextValue("number", Number), new TextValue("title", Title), new TextValue("summary", Summary));

    // The run condition's chip for every check before it, a value no step's id can be.
    private const string ChecksBefore = "*";

    // What it may ask of the step it runs only if: all four of a step that lists rows, and only
    // whether to look of one that does not, so a chip never offers what the file would refuse.
    private readonly ChoiceRow foundTests;
    private readonly ChoiceRow lookTests;

    // The steps before it it may run only if: id, number, name and kind.
    private List<(string Id, int Number, string Title, string Kind)> offered = [];

    // Whether its run condition was read and the steps before it have not been offered since.
    private bool fresh;

    // Its settings picked from a list, let go of with the step. Those read from the open profile
    // (roles, workspaces) are told when the runbook runs on another; those that warn say so on the card.
    private readonly List<(PickField Field, bool OfProfile, bool Warns)> picks = [];

    // The profile the builder is open on, once the lists are given, and the one the runbook's
    // sign-in names, or null for whichever is open.
    private string? openProfile;
    private string? runsOn;

    // The lists given, which know how each profile signs in.
    private BuilderLists? given;

    /// <summary>Makes the step.</summary>
    /// <param name="block">Its kind.</param>
    /// <param name="id">Its id, kept for as long as it is in the runbook: its past runs are found by it.</param>
    /// <param name="name">Its own name, or null for its kind's.</param>
    /// <param name="purpose">What it is for, as written, or null.</param>
    protected BuilderStepViewModel(StepBlock block, string id, string? name, string? purpose)
    {
        ArgumentNullException.ThrowIfNull(block);
        Block = block;
        Id = id;
        Purpose = purpose ?? string.Empty;
        Name = name ?? string.Empty;
        foundTests = Watched(new ChoiceRow(
        [
            new("some", AppTexts.BuilderOnlyIfFoundSome.Format()),
            new("none", AppTexts.BuilderOnlyIfFoundNone.Format()),
            new("look", AppTexts.BuilderOnlyIfNeedsLook.Format()),
            new("fine", AppTexts.BuilderOnlyIfLooksFine.Format()),
        ], "some", AppTexts.BuilderOnlyIf.Format()));
        lookTests = Watched(new ChoiceRow(
        [
            new("look", AppTexts.BuilderOnlyIfNeedsLook.Format()),
            new("fine", AppTexts.BuilderOnlyIfLooksFine.Format()),
        ], "look", AppTexts.BuilderOnlyIf.Format()));
        OnlyIfSteps = StepsRow();
    }

    /// <summary>Raised when anything about it changes.</summary>
    public event EventHandler? Changed;

    /// <summary>
    /// Raised when what keeps it from being saved may have changed though the step has not: a list
    /// it is checked against was read. The runbook looks again, and is not marked as changed.
    /// </summary>
    public event EventHandler? Rechecked;

    /// <summary>Its kind.</summary>
    public StepBlock Block { get; }

    /// <summary>Its kind, as the settings file names it.</summary>
    public string Kind => Block.Kind;

    /// <summary>Its id.</summary>
    public string Id { get; }

    /// <summary>Its own name, or empty for its kind's.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Title), nameof(HeaderName), nameof(RemoveName), nameof(DuplicateName), nameof(UpName), nameof(DownName), nameof(TrialName))]
    public partial string Name { get; set; }

    /// <summary>What its card says it is.</summary>
    public string Title => Name.Trim() is { Length: > 0 } own ? own : Block.Name;

    /// <summary>
    /// What it is for, in the person's own words: its purpose in the file, which the run page shows
    /// for it. Empty for its kind's own description.
    /// </summary>
    [ObservableProperty]
    public partial string Purpose { get; set; }

    /// <summary>
    /// What its card says, in the warning colour, when it came in waiting for other steps than its
    /// place in the order gives, such as "Waits for step 2 once saved, not step 1."; empty when Save
    /// writes what it waited for. The builder page says it.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasWaitsNote))]
    public partial string WaitsNote { get; private set; } = string.Empty;

    /// <summary>Whether its card says what it will wait for.</summary>
    public bool HasWaitsNote => WaitsNote.Length > 0;

    /// <summary>What it is set up to do, in a line.</summary>
    public abstract string Summary { get; }

    /// <summary>Its place in the runbook, from 1.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HeaderName))]
    public partial int Number { get; set; }

    /// <summary>
    /// What its card says in the warning colour, open or closed: the first of its settings that the
    /// open profile doesn't have, such as a role the person isn't eligible for. Empty when it has
    /// them all, or nobody has looked.
    /// </summary>
    public virtual string Warning => picks.FirstOrDefault(pick => pick.Warns && pick.Field.IsMissing).Field is { } lacking
        ? AppTexts.SpokenFact.Format(new TextValue("label", lacking.Label), new TextValue("value", lacking.MissingText))
        : string.Empty;

    /// <summary>Whether its card has a warning to show.</summary>
    public bool HasWarning => Warning.Length > 0;

    /// <summary>
    /// What its card says, in the warning colour, when the sign-in of the profile its runbook runs
    /// on is known not to reach it, with what to do; empty when nothing is known. It never stops a
    /// save: the service decides when the step runs.
    /// </summary>
    public string ReachNote => Reach()?.Line ?? string.Empty;

    /// <summary>Why, as the step's reader says when that sign-in is refused: the note's tooltip.</summary>
    public string ReachWhy => Reach()?.Why ?? string.Empty;

    /// <summary>Whether its card says what the sign-in can't reach.</summary>
    public bool HasReachNote => ReachNote.Length > 0;

    /// <summary>Whether that sign-in can't run it at all, rather than reading less: its box in the workflow is marked.</summary>
    public bool CantRun => Reach()?.CantRun == true;

    /// <summary>Whether it is the step chosen, opened to set it up.</summary>
    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    /// <summary>Whether a step dragged over the runbook would go in before it.</summary>
    [ObservableProperty]
    public partial bool IsDropBefore { get; set; }

    /// <summary>Whether others wait for it: a sign-in or a role.</summary>
    public bool IsGate => Kind is "sign-in" or "pim";

    /// <summary>Whether a Jira record waits for it and records what it found: every step that lists rows, a hunt or a check, and a manual check.</summary>
    public bool IsCheck => IsCheckOf(Kind);

    /// <summary>Whether it records what the checks before it found in Jira: a comment on an issue, or a new issue.</summary>
    public bool IsRecord => Kind is "jira" or "jira-issue";

    /// <summary>Whether it lists rows, so that a step after it may run only if it found some or none, or be given a column of them.</summary>
    public bool FindsRows => FindsRowsOf(Kind);

    /// <summary>
    /// How its card tries it on its own: Run step for a step that only reads, Preview step for one
    /// that changes something, neither for a manual check or the sign-in. Neither until the builder
    /// has built it once, as a manual check with no instructions can't be.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanBeTried), nameof(TrialText), nameof(TrialName))]
    public partial TrialWay TrialWay { get; private set; }

    /// <summary>Whether its card offers Run step or Preview step.</summary>
    public bool CanBeTried => TrialWay != TrialWay.None;

    /// <summary>Its card's Run step or Preview step.</summary>
    public string TrialText => (TrialWay == TrialWay.Preview ? AppTexts.BuilderTryPreview : AppTexts.BuilderTryRun).Format();

    /// <summary>What a screen reader says for its Run step or Preview step button, naming the step.</summary>
    public string TrialName => AppTexts.SpokenAct.Format(new TextValue("action", TrialText), new TextValue("item", Title));

    /// <summary>What its Run step or Preview step button says when pointed at: what it does, or, while it is off, why: the card's error first.</summary>
    [ObservableProperty]
    public partial string TrialTip { get; internal set; } = string.Empty;

    /// <summary>It run on its own, in the panel under its card, while that is open; null when it isn't.</summary>
    [ObservableProperty]
    public partial StepTrialViewModel? Trial { get; internal set; }

    // Whether the builder has worked out how it is tried: once, as building it first succeeds, since
    // what a step does doesn't change while it is in the runbook.
    internal bool TrialKnown { get; private set; }

    /// <summary>Says how its card tries it.</summary>
    /// <param name="way">How.</param>
    internal void Tried(TrialWay way)
    {
        TrialWay = way;
        TrialKnown = true;
    }

    /// <summary>The chips for the steps it runs only if: Always, Checks before it once there are two, then each step before it.</summary>
    [ObservableProperty]
    public partial ChoiceRow OnlyIfSteps { get; private set; }

    /// <summary>
    /// The chip chosen for the steps it runs only if: the id of one; * for every check before it;
    /// the ids of several, joined by commas, as a team's file can name them; empty when it always runs.
    /// </summary>
    public string OnlyIfStep { get; private set; } = string.Empty;

    /// <summary>The ids of the steps its run condition asks about: every check before it, as last offered, for Checks before it; none when it always runs.</summary>
    public IReadOnlyList<string> OnlyIfAsked => OnlyIfStep == ChecksBefore ? Checks() : Named(OnlyIfStep);

    /// <summary>Whether it runs only if a step before it ended a certain way.</summary>
    public bool HasOnlyIf => OnlyIfStep.Length > 0;

    /// <summary>Whether its Only if row shows: on every step but a sign-in, once there is a step before it to ask about.</summary>
    public bool ShowsOnlyIf => Kind != "sign-in" && (offered.Count > 0 || HasOnlyIf);

    /// <summary>The chips for what it asks of that step: found some or none only when that step lists rows.</summary>
    public ChoiceRow OnlyIfTests => AsksRows ? foundTests : lookTests;

    /// <summary>What it runs only if, in a line for its card, such as Runs only if a check before it has a warning; empty when it always runs.</summary>
    public string OnlyIfSummary => HasOnlyIf
        ? AppTexts.BuilderOnlyIfSummary.Format(new TextValue("condition", Said(shortly: false)))
        : string.Empty;

    /// <summary>What it runs only if, in a few words for its box in the workflow, such as If step 2 has results; empty when it always runs.</summary>
    public string OnlyIfShort => HasOnlyIf
        ? AppTexts.BuilderOnlyIfShort.Format(new TextValue("condition", Said(shortly: true)))
        : string.Empty;

    // What it asks of the steps it runs only if, as its chip says.
    private StepTest Test => OnlyIfTests.Value switch
    {
        "some" => StepTest.FoundSome,
        "none" => StepTest.FoundNone,
        "look" => StepTest.NeedsLook,
        _ => StepTest.LooksFine,
    };

    // What it runs only if, in words: of every check before it; of one step, by its number and name
    // (its number alone where there's little room); of several, by their numbers.
    private string Said(bool shortly)
    {
        if (OnlyIfStep == ChecksBefore)
        {
            return (Test switch
            {
                StepTest.FoundSome => shortly ? AppTexts.BuilderOnlyIfChecksShortFoundSome : AppTexts.BuilderOnlyIfChecksFoundSome,
                StepTest.FoundNone => shortly ? AppTexts.BuilderOnlyIfChecksShortFoundNone : AppTexts.BuilderOnlyIfChecksFoundNone,
                StepTest.NeedsLook => shortly ? AppTexts.BuilderOnlyIfChecksShortNeedsLook : AppTexts.BuilderOnlyIfChecksNeedsLook,
                StepTest.LooksFine or _ => shortly ? AppTexts.BuilderOnlyIfChecksShortLooksFine : AppTexts.BuilderOnlyIfChecksLooksFine,
            }).Format();
        }

        string[] named = Named(OnlyIfStep);
        return named.Length == 1
            ? RunbookPageViewModel.ConditionWords(Test, shortly ? AskedShort(named[0]) : Asked(named[0]))
            : RunbookPageViewModel.SeveralWords(Test, AppTexts.BuilderOnlyIfStepsAsked.Format(new TextValue("numbers", Numbers(named))));
    }

    // The step a condition asks about, by its number and name as its chip has them, so two steps
    // of one kind are told apart; by its id when it is no longer before this one.
    private string Asked(string id) => offered.FirstOrDefault(each => each.Id == id) is { Id: not null } step
        ? AppTexts.BuilderOnlyIfAsked.Format(new TextValue("number", step.Number), new TextValue("step", step.Title))
        : id;

    // The same by its number alone, for the box, which is narrow; by its id when it is no longer before this one.
    private string AskedShort(string id) => offered.FirstOrDefault(each => each.Id == id) is { Id: not null } step
        ? AppTexts.BuilderOnlyIfStepNumber.Format(new TextValue("number", step.Number))
        : id;

    // Whether the step it asks about lists rows; until the steps before it are known, as read.
    private bool AsksRows { get; set; } = true;

    /// <summary>A step for one read from a runbook.</summary>
    /// <param name="step">The step as written.</param>
    /// <returns>The step to build with.</returns>
    public static BuilderStepViewModel From(StepSettings step)
    {
        ArgumentNullException.ThrowIfNull(step);
        StepBasics basics = step.Basics;
        BuilderStepViewModel made = step switch
        {
            SignInStepSettings signIn => new SignInStepViewModel(basics.Id, signIn, basics.Purpose),
            PimStepSettings pim => new PimStepViewModel(basics.Id, pim.Role, basics.Name, basics.Purpose),
            HuntStepSettings hunt => new HuntStepViewModel(basics.Id, hunt, basics.Purpose),
            IncidentsStepSettings incidents => new IncidentsStepViewModel(basics.Id, incidents, basics.Purpose),
            AlertsStepSettings alerts => new AlertsStepViewModel(basics.Id, alerts, basics.Purpose),
            DevicesStepSettings devices => new DevicesStepViewModel(basics.Id, devices, basics.Purpose),
            ExpiryStepSettings expiry => new ExpiryStepViewModel(basics.Id, expiry, basics.Purpose),
            IngestionStepSettings ingestion => new IngestionStepViewModel(basics.Id, ingestion, basics.Purpose),
            DefenderForCloudStepSettings cloud => new DefenderForCloudStepViewModel(basics.Id, cloud, basics.Purpose),
            CasesStepSettings cases => new CasesStepViewModel(basics.Id, cases, basics.Purpose),
            PivotStepSettings pivot => new PivotStepViewModel(basics.Id, pivot, basics.Purpose),
            DeviceChecksStepSettings check => new DeviceChecksStepViewModel(basics.Id, check, basics.Purpose),
            IncidentReadStepSettings read => new IncidentReadStepViewModel(basics.Id, read, basics.Purpose),
            DetectionsStepSettings detections => new DetectionsStepViewModel(basics.Id, detections, basics.Purpose),
            ConditionalAccessStepSettings access => new ConditionalAccessStepViewModel(basics.Id, access, basics.Purpose),
            HttpStepSettings http => new HttpStepViewModel(basics.Id, http, basics.Purpose),
            ManualStepSettings manual => new ManualStepViewModel(basics.Id, manual, basics.Purpose),
            JiraStepSettings jira => new JiraRecordStepViewModel(basics.Id, jira.Issue, basics.Name, basics.Purpose, jira.Comment, jira.Results),
            JiraIssueStepSettings raise => new JiraIssueStepViewModel(basics.Id, raise, basics.Purpose),
            _ => new PlainStepViewModel(StepBlock.Of(RunbookJson.KindOf(step)), basics.Id, basics.Name, basics.Purpose),
        };
        made.Load(basics.OnlyIf, basics.After);
        return made;
    }

    /// <summary>A new step of a kind, set up as a daily check would want it.</summary>
    /// <param name="block">Its kind.</param>
    /// <param name="id">Its id.</param>
    /// <returns>The step.</returns>
    public static BuilderStepViewModel New(StepBlock block, string id)
    {
        ArgumentNullException.ThrowIfNull(block);
        BuilderStepViewModel made = block.Kind switch
        {
            "sign-in" => new SignInStepViewModel(id),
            "pim" => new PimStepViewModel(id),
            "hunt" => new HuntStepViewModel(id),
            "incidents" => new IncidentsStepViewModel(id),
            "alerts" => new AlertsStepViewModel(id),
            "devices" => new DevicesStepViewModel(id),
            "expiry" => new ExpiryStepViewModel(id),
            "ingestion" => new IngestionStepViewModel(id),
            "defender-for-cloud" => new DefenderForCloudStepViewModel(id),
            "cases" => new CasesStepViewModel(id),
            "pivot" => new PivotStepViewModel(id),
            "device-checks" => new DeviceChecksStepViewModel(id),
            "incident" => new IncidentReadStepViewModel(id),
            "detections" => new DetectionsStepViewModel(id),
            "conditional-access" => new ConditionalAccessStepViewModel(id),
            "http" => new HttpStepViewModel(id),
            "manual" => new ManualStepViewModel(id),
            "jira" => new JiraRecordStepViewModel(id),
            "jira-issue" => new JiraIssueStepViewModel(id),
            _ => new PlainStepViewModel(block, id),
        };

        // A new issue is created only when a check before it has a warning; a comment is always added.
        if (made.Kind == "jira-issue")
        {
            made.Load(new StepCondition([], StepTest.NeedsLook));
        }

        return made;
    }

    /// <summary>The step as the settings file writes it.</summary>
    /// <param name="after">The steps it waits for.</param>
    /// <param name="place">Where it is in the file, for a message.</param>
    /// <returns>The step's settings.</returns>
    public StepSettings ToSettings(IReadOnlyList<string> after, string place)
    {
        ArgumentNullException.ThrowIfNull(after);

        // A step waits for the steps it runs only if, as the file would have it.
        StepCondition? onlyIf = Condition();
        IReadOnlyList<string> waits = onlyIf is null ? after : [.. after, .. onlyIf.StepIds.Where(id => !after.Contains(id, StringComparer.Ordinal))];
        return Settings(new StepBasics(Id, Name.Trim() is { Length: > 0 } own ? own : null, Purpose.Trim() is { Length: > 0 } meant ? meant : null, waits, place, onlyIf));
    }

    /// <summary>
    /// What it runs only if, or null when it always runs. Of every check before it, a record names
    /// none, as it asks about all it waits for, which are those checks; any other step names each.
    /// </summary>
    /// <returns>The condition.</returns>
    public StepCondition? Condition() => HasOnlyIf
        ? new StepCondition(OnlyIfStep == ChecksBefore && IsRecord ? [] : OnlyIfAsked, Test)
        : null;

    /// <summary>Tells it the steps before it, which it may run only if; its chips change only when they do.</summary>
    /// <param name="earlier">The steps before it, in order.</param>
    public void Offer(IReadOnlyList<BuilderStepViewModel> earlier)
    {
        ArgumentNullException.ThrowIfNull(earlier);
        List<(string Id, int Number, string Title, string Kind)> now = [.. earlier.Where(step => step.Kind != "sign-in").Select(step => (step.Id, step.Number, step.Title, step.Kind))];

        // Made again only when what it offers changed, so a chip being clicked keeps its focus.
        if (now.SequenceEqual(offered) && !fresh)
        {
            return;
        }

        offered = now;

        // Steps a team's file names that are every check before it, in order, are Checks before it,
        // which writes the same list back; a record's is written naming none, so it stays as it came.
        if (fresh && !IsRecord && OnlyIfStep.Contains(',', StringComparison.Ordinal) && OnlyIfStep == string.Join(',', Checks()))
        {
            OnlyIfStep = ChecksBefore;
        }

        fresh = false;
        OnlyIfSteps = StepsRow();
        Asked();
        Offered();
    }

    /// <summary>Whether a step of a kind lists rows: a hunt, or a check that reads a table.</summary>
    /// <param name="kind">The kind, as the settings file names it.</param>
    /// <returns>Whether it does.</returns>
    public static bool FindsRowsOf(string kind) => kind is "hunt" or "incidents" or "alerts" or "devices" or "expiry" or "approvals" or "ingestion" or "defender-for-cloud"
        or "cases" or "pivot" or "device-checks" or "incident" or "detections" or "conditional-access" or "http";

    /// <summary>Whether a step of a kind is a check a Jira record waits for and records: one that lists rows, or a manual check.</summary>
    /// <param name="kind">The kind, as the settings file names it.</param>
    /// <returns>Whether it is.</returns>
    public static bool IsCheckOf(string kind) => FindsRowsOf(kind) || kind == "manual";

    /// <summary>Reads what a step runs only if, as a team's file has it.</summary>
    /// <param name="condition">The condition, or null when it always runs.</param>
    /// <param name="after">The steps it waits for, as the file has them, which a condition that names none asks about.</param>
    internal void Load(StepCondition? condition, IReadOnlyList<string>? after = null)
    {
        if (condition is null)
        {
            return;
        }

        string test = condition.Test switch
        {
            StepTest.FoundSome => "some",
            StepTest.FoundNone => "none",
            StepTest.NeedsLook => "look",
            StepTest.LooksFine or _ => "fine",
        };
        Pick(foundTests, test);
        Pick(lookTests, test);

        // Naming none, a record asks about every check before it, as Checks before it does; any other
        // step about the steps it waits for, which it then names.
        OnlyIfStep = condition.AsksWaits
            ? IsRecord || after is not { Count: > 0 } ? ChecksBefore : string.Join(',', after)
            : string.Join(',', condition.StepIds);
        fresh = true;
        OnlyIfSteps = StepsRow();
        Asked();
    }

    /// <summary>Says on its card what it will wait for once saved, when that is not what it waited for as it came in.</summary>
    /// <param name="note">The words, or empty.</param>
    internal void Rewaited(string note) => WaitsNote = note;

    /// <summary>What is missing before it can be saved, or null.</summary>
    /// <returns>The problem, or null.</returns>
    public virtual string? Problem() => null;

    /// <summary>Gives the step the profile's lists, for those of its settings picked from one.</summary>
    /// <param name="lists">The lists.</param>
    public void Use(BuilderLists lists)
    {
        ArgumentNullException.ThrowIfNull(lists);
        openProfile = lists.OpenProfile;
        given = lists;

        // Said before the lists are given, so a step just added never takes from another profile's list.
        Placed();
        Take(lists);
    }

    /// <summary>
    /// Tells it the profile its runbook's sign-in names, or null for whichever is open. The lists
    /// are the open profile's: of a runbook set to another, nothing is said to be missing, and
    /// each list says whose it is.
    /// </summary>
    /// <param name="profile">The profile's name, or null.</param>
    public void RunsOn(string? profile)
    {
        if (!string.Equals(runsOn, profile, StringComparison.Ordinal))
        {
            runsOn = profile;
            Placed();
        }
    }

    /// <summary>Lets go of the profile's lists, when the step leaves the runbook: a list outlives the steps that pick from it, and would keep telling each one it was read.</summary>
    public void Release()
    {
        foreach ((PickField field, _, _) in picks)
        {
            field.List = null;
        }
    }

    /// <summary>Takes the lists its settings are picked from.</summary>
    /// <param name="lists">The lists.</param>
    protected virtual void Take(BuilderLists lists)
    {
    }

    /// <summary>Whether its runbook runs on another profile than the one the builder is open on, whose lists it picks from.</summary>
    protected bool IsElsewhere => runsOn is { Length: > 0 } named && openProfile is { Length: > 0 } here && !string.Equals(named, here, StringComparison.Ordinal);

    /// <summary>A setting of its picked from a list, to be let go of with the step.</summary>
    /// <param name="field">The field.</param>
    /// <param name="ofProfile">Whether its list is read from the open profile, as roles and workspaces are, and Jira's are not.</param>
    /// <param name="warns">Whether a value the list doesn't have is a warning on the card: not for a list that only holds the latest, as the open issues.</param>
    /// <returns>The field.</returns>
    protected PickField Picked(PickField field, bool ofProfile = false, bool warns = true)
    {
        ArgumentNullException.ThrowIfNull(field);
        picks.Add((field, ofProfile, warns));
        field.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(PickField.IsMissing))
            {
                Warned();
            }
        };
        return field;
    }

    /// <summary>Says its card's warning may have changed.</summary>
    protected void Warned()
    {
        OnPropertyChanged(nameof(Warning));
        OnPropertyChanged(nameof(HasWarning));
    }

    /// <summary>Says what keeps it from being saved may have changed, though the step has not.</summary>
    protected void Recheck() => Rechecked?.Invoke(this, EventArgs.Empty);

    /// <summary>The step as the settings file writes it.</summary>
    /// <param name="basics">What every step has.</param>
    /// <returns>The step's settings.</returns>
    protected abstract StepSettings Settings(StepBasics basics);

    /// <summary>The steps before it but the sign-in, as last offered: id, number, name and kind.</summary>
    protected IReadOnlyList<(string Id, int Number, string Title, string Kind)> Earlier => offered;

    /// <summary>A chip's words for a step before it, by its number and name.</summary>
    /// <param name="number">Its number.</param>
    /// <param name="title">Its name.</param>
    /// <returns>The words.</returns>
    protected static string StepChip(int number, string title) => AppTexts.BuilderOnlyIfStep.Format(new TextValue("number", number), new TextValue("step", title));

    /// <summary>Told when the steps before it changed, for a step that offers them in its own chips.</summary>
    protected virtual void Offered()
    {
    }

    /// <summary>Told when the profile its runbook runs on, or the one the builder is open on, changed, for a step that offers something of the profile's own.</summary>
    protected virtual void Moved()
    {
    }

    /// <summary>Says it changed: its summary, and to the runbook.</summary>
    protected void Touch()
    {
        OnPropertyChanged(nameof(Summary));
        OnPropertyChanged(nameof(HeaderName));
        OnPropertyChanged(nameof(OnlyIfSummary));
        OnPropertyChanged(nameof(OnlyIfShort));
        Reached();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>A row of chips whose choice changes the step.</summary>
    /// <param name="row">The row.</param>
    /// <returns>The row.</returns>
    protected ChoiceRow Watched(ChoiceRow row)
    {
        ArgumentNullException.ThrowIfNull(row);
        row.Changed += (_, _) => Touch();
        return row;
    }

    /// <summary>A problem for this step, by its number.</summary>
    /// <param name="words">The problem.</param>
    /// <returns>The text.</returns>
    protected string Numbered(TextEntry words) => words.Format(new TextValue("number", Number));

    /// <summary>The chips for a window, in hours and days as the builder's other chips are.</summary>
    /// <returns>The chips.</returns>
    protected static IEnumerable<BuilderChoice> Windows() =>
    [
        new(HuntWindows.Name(HuntWindow.LastHour), AppTexts.BuilderHoursChip.FormatCount(1)),
        new(HuntWindows.Name(HuntWindow.LastDay), AppTexts.BuilderHoursChip.FormatCount(24)),
        new(HuntWindows.Name(HuntWindow.LastWeek), AppTexts.BuilderDaysChip.FormatCount(7)),
        new(HuntWindows.Name(HuntWindow.LastMonth), AppTexts.BuilderDaysChip.FormatCount(30)),
    ];

    /// <summary>A summary's words for the window chosen, as its chip says it: "last 24 hours".</summary>
    /// <param name="window">The window's chips.</param>
    /// <returns>The words.</returns>
    protected static string Over(ChoiceRow window)
    {
        ArgumentNullException.ThrowIfNull(window);
        return AppTexts.BuilderOver.Format(new TextValue("window", window.Choices.FirstOrDefault(choice => choice.IsChosen)?.Text ?? window.Value));
    }

    /// <summary>A chip's words for a number of days: "30 days", and a number written by hand the same way.</summary>
    /// <param name="days">The number, as the chip keeps it.</param>
    /// <returns>The words.</returns>
    protected static string DaysWords(string days) =>
        int.TryParse(days, NumberStyles.None, CultureInfo.InvariantCulture, out int count) ? AppTexts.BuilderDaysChip.FormatCount(count) : days;

    /// <summary>A chip's words for a number of hours: "24 hours", and a number written by hand the same way.</summary>
    /// <param name="hours">The number, as the chip keeps it.</param>
    /// <returns>The words.</returns>
    protected static string HoursWords(string hours) =>
        int.TryParse(hours, NumberStyles.None, CultureInfo.InvariantCulture, out int count) ? AppTexts.BuilderHoursChip.FormatCount(count) : hours;

    /// <summary>The chips for what a check expects.</summary>
    /// <returns>The chips.</returns>
    protected static IEnumerable<BuilderChoice> Expects() =>
    [
        new("any", AppTexts.BuilderExpectAnything.Format()),
        new("none", AppTexts.BuilderExpectNone.Format()),
        new("some", AppTexts.BuilderExpectSome.Format()),
    ];

    /// <summary>What a check expects, from its chip.</summary>
    /// <param name="value">The chip's value.</param>
    /// <returns>What it expects.</returns>
    protected static HuntExpect ExpectOf(string value) => value == "any" ? HuntExpect.Anything : HuntExpects.FromName(value);

    /// <summary>The summary's words for what a check expects, or null for anything.</summary>
    /// <param name="value">The chip's value.</param>
    /// <returns>The words, or null.</returns>
    protected static string? ExpectWords(string value) => value switch
    {
        "none" => AppTexts.BuilderExpectsNone.Format(),
        "some" => AppTexts.BuilderExpectsSome.Format(),
        _ => null,
    };

    /// <summary>A workspace field: the app's own choice first, then the profile's workspaces.</summary>
    /// <param name="automationId">What UI Automation finds it by.</param>
    /// <param name="first">The choice for no workspace.</param>
    /// <param name="held">The workspace the step holds.</param>
    /// <param name="choose">Takes a workspace into the step.</param>
    /// <returns>The field.</returns>
    protected static PickField WorkspacePick(string automationId, string first, Func<string> held, Action<string> choose) => new(
        automationId,
        AppTexts.BuilderWorkspace.Format(),
        [new PickOption(string.Empty, first, string.Empty)],
        option => IsWorkspace(option, held().Trim()),
        () => held().Trim(),
        option => choose(option.Value),
        new PickWords(AppTexts.BuilderPickWorkspaceMissing, AppTexts.BuilderPickWorkspacesNone, AppTexts.BuilderPickNoProfile, AppTexts.BuilderPickWorkspacePrompt));

    /// <summary>A workspace as typed, or null when none is or it names none: the step's problem says which.</summary>
    /// <param name="text">What was typed.</param>
    /// <returns>The workspace, or null.</returns>
    protected static WorkspaceRef? WorkspaceFrom(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        try
        {
            return WorkspaceRef.Parse(text);
        }
        catch (InputException)
        {
            return null;
        }
    }

    /// <summary>A summary's parts, the empty left out, with a dot between.</summary>
    /// <param name="parts">The parts.</param>
    /// <returns>The summary.</returns>
    protected static string Joined(params string?[] parts) => string.Join(" · ", parts.Where(part => !string.IsNullOrEmpty(part)));

    partial void OnNameChanged(string value) => Touch();

    partial void OnPurposeChanged(string value) => Touch();

    // Where the runbook runs, or the open profile, changed: each list read from the open profile says whose it is.
    private void Placed()
    {
        string note = IsElsewhere
            ? AppTexts.BuilderPickElsewhere.Format(new TextValue("open", openProfile!), new TextValue("profile", runsOn!))
            : string.Empty;
        foreach ((PickField field, bool ofProfile, _) in picks)
        {
            if (ofProfile)
            {
                field.Elsewhere = note;
            }
        }

        Moved();
        Reached();
    }

    // What its runbook's sign-in is known not to reach of it, as it is set up now: judged by the
    // profile the runbook's Sign in step names, as the run would be.
    private StepReach? Reach() => StepReach.Of(ToSettings([], string.Empty), given?.MethodOf(runsOn));

    private void Reached()
    {
        OnPropertyChanged(nameof(ReachNote));
        OnPropertyChanged(nameof(ReachWhy));
        OnPropertyChanged(nameof(HasReachNote));
        OnPropertyChanged(nameof(CantRun));
    }

    private static void Pick(ChoiceRow row, string value)
    {
        if (row.Choices.FirstOrDefault(choice => choice.Value == value) is { } choice)
        {
            row.ChooseCommand.Execute(choice);
        }
    }

    // Always, Checks before it once there are two (or when chosen), then each step before it; a
    // step it asks about that is no longer before it keeps its chip, by its id, until another is
    // chosen, and the runbook's problem says so. Steps a team's file names together have a chip
    // of their own, by their numbers: Steps 2 and 4.
    private ChoiceRow StepsRow()
    {
        bool every = OnlyIfStep == ChecksBefore || Checks().Count > 1;
        ChoiceRow row = new(
            [
                new(string.Empty, AppTexts.BuilderOnlyIfAlways.Format()),
                .. every ? new[] { new BuilderChoice(ChecksBefore, AppTexts.BuilderOnlyIfChecks.Format()) } : [],
                .. offered.Select(step => new BuilderChoice(step.Id, StepChip(step.Number, step.Title))),
            ],
            OnlyIfStep,
            AppTexts.BuilderOnlyIf.Format(),
            value => value.Contains(',', StringComparison.Ordinal) ? AppTexts.BuilderOnlyIfSteps.Format(new TextValue("numbers", Numbers(Named(value)))) : value);
        row.Changed += (_, _) =>
        {
            OnlyIfStep = row.Value;
            Asked();
            Touch();
        };
        return row;
    }

    // The ids of the checks before it, as last offered, in order.
    private List<string> Checks() => [.. offered.Where(step => IsCheckOf(step.Kind)).Select(step => step.Id)];

    // The ids a chip's value names: one, or several joined by commas; none for Always or Checks before it.
    private static string[] Named(string value) => value.Length == 0 || value == ChecksBefore ? [] : value.Split(',');

    // Steps by their numbers, as a sentence lists them: 2 and 4, or 2, 3 and 5; a step no longer
    // before this one by its id.
    private string Numbers(string[] ids)
    {
        string[] said = [.. ids.Select(id => offered.FirstOrDefault(each => each.Id == id) is { Id: not null } step ? step.Number.ToString(CultureInfo.InvariantCulture) : id)];
        return said.Length == 1
            ? said[0]
            : AppTexts.BuilderListAnd.Format(new TextValue("rest", string.Join(", ", said[..^1])), new TextValue("last", said[^1]));
    }

    // What it asks of the steps changed: which chips show, and its card's line. Checks before it list
    // rows unless a manual check is among them, which lists none; steps it names, as their kinds say,
    // once each is known.
    private void Asked()
    {
        string[] named = Named(OnlyIfStep);
        if (OnlyIfStep == ChecksBefore)
        {
            AsksRows = offered.Where(step => IsCheckOf(step.Kind)).All(step => FindsRowsOf(step.Kind));
        }
        else if (named.Length > 0 && named.All(id => offered.Any(step => step.Id == id)))
        {
            AsksRows = named.All(id => FindsRowsOf(offered.First(step => step.Id == id).Kind));
        }

        OnPropertyChanged(nameof(HasOnlyIf));
        OnPropertyChanged(nameof(ShowsOnlyIf));
        OnPropertyChanged(nameof(OnlyIfTests));
        OnPropertyChanged(nameof(OnlyIfSummary));
        OnPropertyChanged(nameof(OnlyIfShort));
    }

    // Whether a choice is the workspace held, which may be kept by its name, resource ID or Workspace ID.
    /// <summary>The name of a workspace the profile's settings give by any of its names, once the list is read and holds it; as given until then.</summary>
    /// <param name="field">The field whose list is looked in.</param>
    /// <param name="held">The workspace, by its name, resource ID or workspace ID.</param>
    /// <returns>The name.</returns>
    protected static string WorkspaceName(PickField field, string held)
    {
        ArgumentNullException.ThrowIfNull(field);
        return field.List?.Options.FirstOrDefault(option => IsWorkspace(option, held))?.Text ?? held;
    }

    private static bool IsWorkspace(PickOption option, string held) =>
        held.Length == 0
            ? option.Value.Length == 0
            : option.Item is Workspace workspace
                && (string.Equals(workspace.Name, held, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(workspace.ResourceId, held, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(workspace.WorkspaceId, held, StringComparison.OrdinalIgnoreCase));
}
