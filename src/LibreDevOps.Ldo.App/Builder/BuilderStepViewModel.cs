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

    /// <summary>What a screen reader says for its Move up button, naming the step.</summary>
    public string UpName => AppTexts.SpokenAct.Format(new TextValue("action", AppTexts.BuilderUp.Format()), new TextValue("item", Title));

    /// <summary>What a screen reader says for its Move down button, naming the step.</summary>
    public string DownName => AppTexts.SpokenAct.Format(new TextValue("action", AppTexts.BuilderDown.Format()), new TextValue("item", Title));

    // Kept as it was written in a team's file, though the builder does not edit it.
    private readonly string? purpose;

    // What it may ask of the step it runs only if: all four of a step that lists rows, and only
    // whether to look of one that does not, so a chip never offers what the file would refuse.
    private readonly ChoiceRow foundTests;
    private readonly ChoiceRow lookTests;

    // The steps before it it may run only if: id, number, name and kind.
    private List<(string Id, int Number, string Title, string Kind)> offered = [];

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
        this.purpose = purpose;
        Name = name ?? string.Empty;
        foundTests = Watched(new ChoiceRow(
        [
            new("some", AppTexts.BuilderOnlyIfFoundSome.Format()),
            new("none", AppTexts.BuilderOnlyIfFoundNone.Format()),
            new("look", AppTexts.BuilderOnlyIfNeedsLook.Format()),
            new("fine", AppTexts.BuilderOnlyIfLooksFine.Format()),
        ], "some"));
        lookTests = Watched(new ChoiceRow(
        [
            new("look", AppTexts.BuilderOnlyIfNeedsLook.Format()),
            new("fine", AppTexts.BuilderOnlyIfLooksFine.Format()),
        ], "look"));
        OnlyIfSteps = StepsRow();
    }

    /// <summary>Raised when anything about it changes.</summary>
    public event EventHandler? Changed;

    /// <summary>Its kind.</summary>
    public StepBlock Block { get; }

    /// <summary>Its kind, as the settings file names it.</summary>
    public string Kind => Block.Kind;

    /// <summary>Its id.</summary>
    public string Id { get; }

    /// <summary>Its own name, or empty for its kind's.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Title))]
    public partial string Name { get; set; }

    /// <summary>What its card says it is.</summary>
    public string Title => Name.Trim() is { Length: > 0 } own ? own : Block.Name;

    /// <summary>What it is set up to do, in a line.</summary>
    public abstract string Summary { get; }

    /// <summary>Its place in the runbook, from 1.</summary>
    [ObservableProperty]
    public partial int Number { get; set; }

    /// <summary>Whether it is the step chosen, opened to set it up.</summary>
    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    /// <summary>Whether a step dragged over the runbook would go in before it.</summary>
    [ObservableProperty]
    public partial bool IsDropBefore { get; set; }

    /// <summary>Whether others wait for it: a sign-in or a role.</summary>
    public bool IsGate => Kind is "sign-in" or "pim";

    /// <summary>Whether a Jira record records what it found: a hunt, an incidents, alerts, devices, expiry or approvals check.</summary>
    public bool IsCheck => Kind is "hunt" or "incidents" or "alerts" or "devices" or "expiry" or "approvals";

    /// <summary>Whether it records what the checks before it found in Jira: a comment on an issue, or a new issue.</summary>
    public bool IsRecord => Kind is "jira" or "jira-issue";

    /// <summary>Whether it lists rows, so that a step after it may run only if it found some or none, or be given a column of them.</summary>
    public bool FindsRows => FindsRowsOf(Kind);

    /// <summary>The chips for the step it runs only if: Always, then each step before it.</summary>
    [ObservableProperty]
    public partial ChoiceRow OnlyIfSteps { get; private set; }

    /// <summary>The id of the step it runs only if, or empty when it always runs.</summary>
    public string OnlyIfStep { get; private set; } = string.Empty;

    /// <summary>Whether it runs only if a step before it ended a certain way.</summary>
    public bool HasOnlyIf => OnlyIfStep.Length > 0;

    /// <summary>Whether its Only if row shows: on every step but a sign-in, once there is a step before it to ask about.</summary>
    public bool ShowsOnlyIf => Kind != "sign-in" && (offered.Count > 0 || HasOnlyIf);

    /// <summary>The chips for what it asks of that step: found some or none only when that step lists rows.</summary>
    public ChoiceRow OnlyIfTests => AsksRows ? foundTests : lookTests;

    /// <summary>What it runs only if, in a line for its card, or empty when it always runs.</summary>
    public string OnlyIfSummary => Condition() is { } condition
        ? AppTexts.BuilderOnlyIfSummary.Format(new TextValue("condition", RunbookPageViewModel.ConditionWords(condition.Test, offered.FirstOrDefault(each => each.Id == condition.StepId).Title ?? condition.StepId)))
        : string.Empty;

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
            JiraStepSettings jira => new JiraRecordStepViewModel(basics.Id, jira.Issue, basics.Name, basics.Purpose),
            JiraIssueStepSettings raise => new JiraIssueStepViewModel(basics.Id, raise, basics.Purpose),
            _ => new PlainStepViewModel(StepBlock.Of(RunbookJson.KindOf(step)), basics.Id, basics.Name, basics.Purpose),
        };
        made.Load(basics.OnlyIf);
        return made;
    }

    /// <summary>A new step of a kind, set up as a daily check would want it.</summary>
    /// <param name="block">Its kind.</param>
    /// <param name="id">Its id.</param>
    /// <returns>The step.</returns>
    public static BuilderStepViewModel New(StepBlock block, string id)
    {
        ArgumentNullException.ThrowIfNull(block);
        return block.Kind switch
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
            "jira" => new JiraRecordStepViewModel(id),
            "jira-issue" => new JiraIssueStepViewModel(id),
            _ => new PlainStepViewModel(block, id),
        };
    }

    /// <summary>The step as the settings file writes it.</summary>
    /// <param name="after">The steps it waits for.</param>
    /// <param name="place">Where it is in the file, for a message.</param>
    /// <returns>The step's settings.</returns>
    public StepSettings ToSettings(IReadOnlyList<string> after, string place)
    {
        ArgumentNullException.ThrowIfNull(after);

        // A step waits for the step it runs only if, as the file would have it.
        StepCondition? onlyIf = Condition();
        IReadOnlyList<string> waits = onlyIf is null || after.Contains(onlyIf.StepId, StringComparer.Ordinal) ? after : [.. after, onlyIf.StepId];
        return Settings(new StepBasics(Id, Name.Trim() is { Length: > 0 } own ? own : null, purpose, waits, place, onlyIf));
    }

    /// <summary>What it runs only if, or null when it always runs.</summary>
    /// <returns>The condition.</returns>
    public StepCondition? Condition() => HasOnlyIf
        ? new StepCondition(OnlyIfStep, OnlyIfTests.Value switch
        {
            "some" => StepTest.FoundSome,
            "none" => StepTest.FoundNone,
            "look" => StepTest.NeedsLook,
            _ => StepTest.LooksFine,
        })
        : null;

    /// <summary>Tells it the steps before it, which it may run only if; its chips change only when they do.</summary>
    /// <param name="earlier">The steps before it, in order.</param>
    public void Offer(IReadOnlyList<BuilderStepViewModel> earlier)
    {
        ArgumentNullException.ThrowIfNull(earlier);
        List<(string Id, int Number, string Title, string Kind)> now = [.. earlier.Where(step => step.Kind != "sign-in").Select(step => (step.Id, step.Number, step.Title, step.Kind))];

        // Made again only when what it offers changed, so a chip being clicked keeps its focus.
        if (now.SequenceEqual(offered))
        {
            return;
        }

        offered = now;
        OnlyIfSteps = StepsRow();
        Asked();
        Offered();
    }

    /// <summary>Whether a step of a kind lists rows: a hunt, or a check that reads a table.</summary>
    /// <param name="kind">The kind, as the settings file names it.</param>
    /// <returns>Whether it does.</returns>
    public static bool FindsRowsOf(string kind) => kind is "hunt" or "incidents" or "alerts" or "devices" or "expiry" or "approvals" or "ingestion" or "defender-for-cloud";

    /// <summary>Reads what a step runs only if, as a team's file has it.</summary>
    /// <param name="condition">The condition, or null when it always runs.</param>
    internal void Load(StepCondition? condition)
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
        OnlyIfStep = condition.StepId;
        OnlyIfSteps = StepsRow();
        Asked();
    }

    /// <summary>What is missing before it can be saved, or null.</summary>
    /// <returns>The problem, or null.</returns>
    public virtual string? Problem() => null;

    /// <summary>Gives the step the profile's lists, for those of its settings picked from one.</summary>
    /// <param name="lists">The lists.</param>
    public virtual void Use(BuilderLists lists)
    {
    }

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

    /// <summary>Says it changed: its summary, and to the runbook.</summary>
    protected void Touch()
    {
        OnPropertyChanged(nameof(Summary));
        OnPropertyChanged(nameof(OnlyIfSummary));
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

    /// <summary>The chips for a window.</summary>
    /// <returns>The chips.</returns>
    protected static IEnumerable<BuilderChoice> Windows() =>
    [
        new(HuntWindows.Name(HuntWindow.LastHour), AppTexts.HuntWindowHour.Format()),
        new(HuntWindows.Name(HuntWindow.LastDay), AppTexts.HuntWindowDay.Format()),
        new(HuntWindows.Name(HuntWindow.LastWeek), AppTexts.HuntWindowWeek.Format()),
        new(HuntWindows.Name(HuntWindow.LastMonth), AppTexts.HuntWindowMonth.Format()),
    ];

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
        new PickWords(AppTexts.BuilderPickWorkspaceMissing, AppTexts.BuilderPickWorkspacesNone, AppTexts.BuilderPickNoProfile));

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

    private static void Pick(ChoiceRow row, string value)
    {
        if (row.Choices.FirstOrDefault(choice => choice.Value == value) is { } choice)
        {
            row.ChooseCommand.Execute(choice);
        }
    }

    // Always, then each step before it; a step it asks about that is no longer before it keeps
    // its chip, by its id, until another is chosen, and the runbook's problem says so.
    private ChoiceRow StepsRow()
    {
        ChoiceRow row = new([new(string.Empty, AppTexts.BuilderOnlyIfAlways.Format()), .. offered.Select(step => new BuilderChoice(step.Id, StepChip(step.Number, step.Title)))], OnlyIfStep);
        row.Changed += (_, _) =>
        {
            OnlyIfStep = row.Value;
            Asked();
            Touch();
        };
        return row;
    }

    // What it asks of the step changed: which chips show, and its card's line.
    private void Asked()
    {
        if (offered.FirstOrDefault(step => step.Id == OnlyIfStep) is { Id: not null } asked)
        {
            AsksRows = FindsRowsOf(asked.Kind);
        }

        OnPropertyChanged(nameof(HasOnlyIf));
        OnPropertyChanged(nameof(ShowsOnlyIf));
        OnPropertyChanged(nameof(OnlyIfTests));
        OnPropertyChanged(nameof(OnlyIfSummary));
    }

    // Whether a choice is the workspace held, which may be kept by its name, resource ID or Workspace ID.
    private static bool IsWorkspace(PickOption option, string held) =>
        held.Length == 0
            ? option.Value.Length == 0
            : option.Item is Workspace workspace
                && (string.Equals(workspace.Name, held, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(workspace.ResourceId, held, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(workspace.WorkspaceId, held, StringComparison.OrdinalIgnoreCase));
}
