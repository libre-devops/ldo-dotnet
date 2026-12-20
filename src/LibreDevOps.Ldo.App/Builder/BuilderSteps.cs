using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Hunt;
using LibreDevOps.Ldo.App.Incidents;
using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Atlassian.Jira;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.Pim;

namespace LibreDevOps.Ldo.App.Builder;

/// <summary>A step with nothing to set up but its name: a read of the roles, an approvals check, a Jira check.</summary>
/// <param name="block">Its kind.</param>
/// <param name="id">Its id.</param>
/// <param name="name">Its own name, or null.</param>
/// <param name="purpose">What it is for, as written, or null.</param>
public sealed class PlainStepViewModel(StepBlock block, string id, string? name = null, string? purpose = null)
    : BuilderStepViewModel(block, id, name, purpose)
{
    /// <inheritdoc />
    public override string Summary => Block.Purpose;

    /// <inheritdoc />
    protected override StepSettings Settings(StepBasics basics) => Kind switch
    {
        "pim-read" => new PimReadStepSettings(basics),
        "approvals" => new ApprovalsStepSettings(basics),
        _ => new JiraCheckStepSettings(basics),
    };
}

/// <summary>
/// The step that checks the sign-in before the rest run. Its one setting is the profile the
/// runbook runs on, picked from the app's own profiles and never typed: a new step is set to the
/// profile that is open, and Any profile lets the runbook run on whichever is.
/// </summary>
public sealed partial class SignInStepViewModel : BuilderStepViewModel
{
    // Whether it was added in the builder and has not yet been told the open profile: only then
    // does it take it. One read from a runbook keeps what was written, a profile or none.
    private bool isNew;

    // The profile the builder is open on, once the lists are given.
    private string? open;

    /// <summary>Makes the step.</summary>
    /// <param name="id">Its id.</param>
    /// <param name="signIn">The step as written, or null for a new step.</param>
    /// <param name="purpose">What it is for, as written, or null.</param>
    public SignInStepViewModel(string id, SignInStepSettings? signIn = null, string? purpose = null)
        : base(StepBlock.Of("sign-in"), id, signIn?.Basics.Name, purpose)
    {
        isNew = signIn is null;
        Profile = signIn?.Profile ?? string.Empty;
        ProfileField = Picked(new PickField(
            "BuilderSignInProfile",
            AppTexts.BuilderProfile.Format(),
            [new PickOption(string.Empty, AppTexts.BuilderPickAnyProfile.Format(), AppTexts.BuilderPickAnyProfileDetail.Format())],
            option => string.Equals(option.Value, Profile, StringComparison.Ordinal),
            () => Profile,
            option => Profile = option.Value,
            new PickWords(AppTexts.BuilderPickProfileMissing, AppTexts.BuilderPickProfilesNone, AppTexts.BuilderPickNoProfile, AppTexts.BuilderPickProfilePrompt)));
    }

    /// <summary>The profile, picked from the app's own: Any profile first.</summary>
    public PickField ProfileField { get; }

    /// <summary>The name of the one profile the runbook runs on; empty for whichever is open.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ProfileNote), nameof(HasProfileNote))]
    public partial string Profile { get; set; }

    /// <summary>What to say under the profile when the runbook is set to another than the one open: it won't run here.</summary>
    public string ProfileNote => Profile.Length > 0 && open is { Length: > 0 } here && !string.Equals(Profile, here, StringComparison.Ordinal)
        ? AppTexts.BuilderSignInOtherProfile.Format(new TextValue("profile", Profile), new TextValue("open", here))
        : string.Empty;

    /// <summary>Whether there is anything to say under the profile.</summary>
    public bool HasProfileNote => ProfileNote.Length > 0;

    /// <summary>What its card says in the warning colour: a profile the settings file doesn't have, or that it runs on another profile than the one open.</summary>
    public override string Warning => base.Warning is { Length: > 0 } missing ? missing : ProfileNote;

    /// <inheritdoc />
    public override string Summary => Profile.Length > 0
        ? AppTexts.BuilderSignInSummary.Format(new TextValue("profile", Profile))
        : Block.Purpose;

    /// <inheritdoc />
    protected override StepSettings Settings(StepBasics basics) => new SignInStepSettings(basics, Profile.Length > 0 ? Profile : null);

    /// <inheritdoc />
    protected override void Take(BuilderLists lists)
    {
        ArgumentNullException.ThrowIfNull(lists);
        open = lists.OpenProfile;

        // A step just added starts on the profile that is open, as a person would pick it.
        if (isNew && Profile.Length == 0 && open is { Length: > 0 } here)
        {
            Profile = here;
        }

        isNew = false;
        ProfileField.List = lists.Profiles;
        OnPropertyChanged(nameof(ProfileNote));
        OnPropertyChanged(nameof(HasProfileNote));
        Warned();
    }

    partial void OnProfileChanged(string value)
    {
        Touch();
        ProfileField?.Refresh();
        Warned();
    }
}

/// <summary>A step that activates one of the person's PIM roles.</summary>
public sealed partial class PimStepViewModel : BuilderStepViewModel
{
    /// <summary>Makes the step.</summary>
    /// <param name="id">Its id.</param>
    /// <param name="role">The role as written, or null for a new step.</param>
    /// <param name="name">Its own name, or null.</param>
    /// <param name="purpose">What it is for, as written, or null.</param>
    public PimStepViewModel(string id, PimStepRole? role = null, string? name = null, string? purpose = null)
        : base(StepBlock.Of("pim"), id, name, purpose)
    {
        Area = Watched(new ChoiceRow(
            [
                new(RunbookJson.AreaName(PimArea.Entra), AppTexts.BuilderAreaEntra.Format()),
                new(RunbookJson.AreaName(PimArea.Groups), AppTexts.BuilderAreaGroups.Format()),
                new(RunbookJson.AreaName(PimArea.Azure), AppTexts.BuilderAreaAzure.Format()),
            ],
            RunbookJson.AreaName(role?.Area ?? PimArea.Entra)));
        Duration = Watched(new ChoiceRow(
            [
                new(string.Empty, AppTexts.BuilderDurationLongest.Format()),
                new("1h", AppTexts.BuilderDurationHours.FormatCount(1)),
                new("4h", AppTexts.BuilderDurationHours.FormatCount(4)),
                new("8h", AppTexts.BuilderDurationHours.FormatCount(8)),
            ],
            role?.Duration ?? string.Empty,
            AppTexts.BuilderDuration.Format()));
        Role = role?.Role ?? string.Empty;
        Scope = role?.Scope ?? string.Empty;
        Reason = role?.Reason ?? AppTexts.BuilderDefaultReason.Format();
        RoleField = Picked(
            new PickField(
                "BuilderPimRole",
                AppTexts.BuilderRole.Format(),
                [],
                IsRole,
                Held,
                Choose,
                new PickWords(AppTexts.BuilderPickRoleMissing, AppTexts.BuilderPickRolesNone, AppTexts.BuilderPickNoProfile, AppTexts.BuilderPickRolePrompt))
            {
                // With one eligible role there is nothing else a new step could activate.
                TakesTheOnlyOne = role is null,
            },
            ofProfile: true);
    }

    /// <summary>The role, picked from those the person is eligible for.</summary>
    public PickField RoleField { get; }

    /// <summary>Where the role is held.</summary>
    public ChoiceRow Area { get; }

    /// <summary>How long to ask for.</summary>
    public ChoiceRow Duration { get; }

    /// <summary>The role's name, as picked.</summary>
    [ObservableProperty]
    public partial string Role { get; set; }

    /// <summary>The scope the role is named by, as picked, or empty when its name is enough.</summary>
    [ObservableProperty]
    public partial string Scope { get; set; }

    /// <summary>The reason PIM is given.</summary>
    [ObservableProperty]
    public partial string Reason { get; set; }

    /// <inheritdoc />
    public override string Summary => Held() is { } role
        ? AppTexts.BuilderPimSummary.Format(new TextValue("role", role), new TextValue("area", Area.Choices.First(choice => choice.IsChosen).Text))
        : AppTexts.BuilderPimNoRole.Format();

    /// <inheritdoc />
    public override string? Problem() =>
        Role.Trim().Length == 0 ? Numbered(AppTexts.BuilderProblemRole)
        : Reason.Trim().Length == 0 ? Numbered(AppTexts.BuilderProblemReason)
        : null;

    /// <inheritdoc />
    protected override StepSettings Settings(StepBasics basics)
    {
        PimArea area = Area.Value switch
        {
            "groups" => PimArea.Groups,
            "azure" => PimArea.Azure,
            _ => PimArea.Entra,
        };
        string? scope = Scope.Trim().Length > 0 ? Scope.Trim() : null;
        string? duration = Duration.Value.Length > 0 ? Duration.Value : null;
        return new PimStepSettings(basics, new PimStepRole(area, Role.Trim(), scope, Reason.Trim(), duration));
    }

    /// <inheritdoc />
    protected override void Take(BuilderLists lists)
    {
        ArgumentNullException.ThrowIfNull(lists);
        RoleField.List = lists.Roles;
    }

    // The role as held, with its scope when it is named by one; null for none.
    private string? Held() => Role.Trim() is not { Length: > 0 } role ? null
        : Scope.Trim() is { Length: > 0 } scope ? AppTexts.BuilderPimHeld.Format(new TextValue("role", role), new TextValue("scope", scope))
        : role;

    // Whether a role in the list is the one held: the same area and name, and the scope too when one is held.
    private bool IsRole(PickOption option) =>
        option.Item is PimPick pick
        && RunbookJson.AreaName(pick.Standing.Key.Area) == Area.Value
        && string.Equals(pick.Standing.Role, Role.Trim(), StringComparison.OrdinalIgnoreCase)
        && (Scope.Trim().Length == 0
            || string.Equals(pick.Standing.Scope, Scope.Trim(), StringComparison.OrdinalIgnoreCase)
            || string.Equals(pick.Standing.Place, Scope.Trim(), StringComparison.OrdinalIgnoreCase));

    private void Choose(PickOption option)
    {
        if (option.Item is not PimPick pick)
        {
            return;
        }

        string area = RunbookJson.AreaName(pick.Standing.Key.Area);
        Area.ChooseCommand.Execute(Area.Choices.First(choice => choice.Value == area));
        Role = pick.Standing.Role;
        Scope = pick.Scope ?? string.Empty;
    }

    partial void OnRoleChanged(string value)
    {
        Touch();
        RoleField?.Refresh();
    }

    partial void OnScopeChanged(string value)
    {
        Touch();
        RoleField?.Refresh();
    }

    partial void OnReasonChanged(string value) => Touch();
}

/// <summary>A step that runs a KQL query in advanced hunting.</summary>
public sealed partial class HuntStepViewModel : BuilderStepViewModel
{
    // The most columns a hunt is given, as the settings file allows.
    private const int MostUses = 5;

    // The longest a column's name may be, as the settings file allows.
    private const int LongestColumn = 128;

    // Set once the query and the workspace are both in place, so the first check sees them together.
    private readonly bool made;

    /// <summary>Makes the step: a new one hunts over the last day in Defender XDR, expecting no results.</summary>
    /// <param name="id">Its id.</param>
    /// <param name="hunt">The hunt as written, or null for a new step.</param>
    /// <param name="purpose">What it is for, as written, or null.</param>
    public HuntStepViewModel(string id, HuntStepSettings? hunt = null, string? purpose = null)
        : base(StepBlock.Of("hunt"), id, hunt?.Basics.Name, purpose)
    {
        Window = Watched(new ChoiceRow(Windows(), HuntWindows.Name(hunt?.Window ?? HuntWindow.LastDay), AppTexts.BuilderWindow.Format()));
        // A new hunt expects no results, as every other check does, so what it finds is a warning;
        // one read from a runbook keeps what it was written with.
        Expect = Watched(new ChoiceRow(Expects(), hunt is null ? "none" : RunbookJson.ExpectName(hunt.Expect) ?? "any", AppTexts.BuilderExpect.Format()));
        Findings = [];
        Uses = [.. (hunt?.Uses ?? []).Select(use => new HuntUseViewModel(use))];
        UseColumnTyped = string.Empty;
        UseName = string.Empty;
        UseSteps = UseStepsRow();
        StepChosen();
        Query = hunt?.Query ?? string.Empty;
        Workspace = hunt?.Workspace?.Value ?? string.Empty;
        WorkspaceField = Picked(WorkspacePick("BuilderHuntWorkspace", AppTexts.BuilderPickXdr.Format(), () => Workspace, workspace => Workspace = workspace), ofProfile: true);
        made = true;
        CheckQuery();
    }

    /// <summary>The workspace, picked from the profile's: Defender XDR first.</summary>
    public PickField WorkspaceField { get; }

    /// <summary>
    /// Which checks the query gets, as the Hunting page's: the app's own, or Microsoft's parser once
    /// it is turned on. The builder gives the app's choice; the app's own checks until then.
    /// </summary>
    public KqlChecks Checks
    {
        get;
        set
        {
            field = value ?? throw new ArgumentNullException(nameof(value));
            CheckQuery();
        }
    } = new();

    /// <summary>What the checks found in the query as it stands; nothing while there is no query.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasFindings))]
    public partial IReadOnlyList<HuntFindingViewModel> Findings { get; private set; }

    /// <summary>Whether the checks found anything.</summary>
    public bool HasFindings => Findings.Count > 0;

    /// <summary>Checks the query again, as when the choice of checks changes.</summary>
    public void CheckQuery()
    {
        if (!made)
        {
            return;
        }

        // What the runbook asks for at Run and the lists it is given are checked as declared before
        // it, empty, as they are sent; what is found is placed in the query as typed.
        string lists = string.Concat(Asked.Select(name => HuntInput.LetText(name, string.Empty)))
            + string.Concat(Uses.Select(use => HuntInput.Let(use.Use.Name, [])));
        int lines = Asked.Count + Uses.Count;
        Findings = Query.Trim().Length == 0
            ? []
            : [.. Checks.Check(lists + Query, inWorkspace: Workspace.Trim().Length > 0)
                .Where(finding => finding.Line > lines)
                .Select(finding => new HuntFindingViewModel(finding with { Line = finding.Line - lines, Start = finding.Start - lists.Length }))];
    }

    /// <summary>The columns of earlier steps' tables it is given, each a list its query calls by name.</summary>
    public ObservableCollection<HuntUseViewModel> Uses { get; }

    /// <summary>The names of what its runbook asks for at Run, which its query may call: the builder page sets them.</summary>
    public IReadOnlyList<string> Asked { get; private set; } = [];

    /// <summary>Tells it what its runbook asks for at Run, so its query is checked with each declared.</summary>
    /// <param name="names">Their names, in order.</param>
    public void Ask(IReadOnlyList<string> names)
    {
        ArgumentNullException.ThrowIfNull(names);
        if (!names.SequenceEqual(Asked, StringComparer.Ordinal))
        {
            Asked = [.. names];
            CheckQuery();
            CanAddChanged();
        }
    }

    /// <summary>Whether its Uses row shows: once a step before it lists rows, or it is given a column already.</summary>
    public bool ShowsUses => Uses.Count > 0 || CanChooseUse;

    /// <summary>Whether there is a step before it to give it a column of: one that lists rows.</summary>
    public bool CanChooseUse => Earlier.Any(step => FindsRowsOf(step.Kind));

    /// <summary>The chips for the step to give it a column of: each step before it that lists rows.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(UseColumns), nameof(TypesColumn))]
    public partial ChoiceRow UseSteps { get; private set; }

    /// <summary>The chips for the column, when the step chosen is a check, whose columns are known; null for a hunt.</summary>
    public ChoiceRow? UseColumns { get; private set; }

    /// <summary>Whether the column is typed: the step chosen is a hunt, whose columns are its query's.</summary>
    public bool TypesColumn => UseSteps.Value.Length > 0 && UseColumns is null;

    /// <summary>The column typed, for a hunt.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddUseCommand))]
    [NotifyPropertyChangedFor(nameof(UseProblem), nameof(HasUseProblem))]
    public partial string UseColumnTyped { get; set; }

    /// <summary>What the query will call the list.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddUseCommand))]
    [NotifyPropertyChangedFor(nameof(UseProblem), nameof(HasUseProblem))]
    public partial string UseName { get; set; }

    // The column chosen or typed.
    private string UseColumn => UseColumns?.Value ?? UseColumnTyped.Trim();

    /// <summary>Why the column can't be added as it stands, said under Add while it is disabled; empty when it can, or nothing is typed yet.</summary>
    public string UseProblem =>
        Uses.Count >= MostUses ? AppTexts.BuilderUseFull.Format(new TextValue("count", MostUses))
        : UseSteps.Value.Length == 0 || UseColumn.Length == 0 || UseName.Trim().Length == 0 ? string.Empty
        : UseColumn.Length > LongestColumn ? AppTexts.BuilderUseColumnLong.Format(new TextValue("count", LongestColumn))
        : !HuntInput.IsName(UseName.Trim()) ? AppTexts.BuilderNameShape.Format()
        : Uses.Any(use => use.Use.Name == UseName.Trim()) || Asked.Contains(UseName.Trim(), StringComparer.Ordinal) ? AppTexts.BuilderNameTaken.Format(new TextValue("name", UseName.Trim()))
        : string.Empty;

    /// <summary>Whether there is a reason to show under Add.</summary>
    public bool HasUseProblem => UseProblem.Length > 0;

    /// <summary>The Log Analytics (or Sentinel) workspace it runs in, by any of its names; empty for Defender XDR.</summary>
    [ObservableProperty]
    public partial string Workspace { get; set; }

    /// <summary>The window it hunts over.</summary>
    public ChoiceRow Window { get; }

    /// <summary>What it expects.</summary>
    public ChoiceRow Expect { get; }

    /// <summary>The query.</summary>
    [ObservableProperty]
    public partial string Query { get; set; }

    /// <inheritdoc />
    public override string Summary
    {
        get
        {
            string? first = Query.ReplaceLineEndings("\n").Split('\n').Select(line => line.Trim()).FirstOrDefault(line => line.Length > 0);
            return Joined(
                first ?? AppTexts.BuilderHuntNoQuery.Format(),
                Workspace.Trim().Length > 0 ? AppTexts.BuilderInWorkspace.Format(new TextValue("workspace", Workspace.Trim())) : null,
                Over(Window),
                ExpectWords(Expect.Value));
        }
    }

    /// <inheritdoc />
    public override string? Problem() =>
        Uses.Any(use => Earlier.All(step => step.Id != use.Use.Step)) ? Numbered(AppTexts.BuilderProblemUse)
        : Name.Trim().Length == 0 ? Numbered(AppTexts.BuilderProblemHuntName)
        : Query.Trim().Length == 0 ? Numbered(AppTexts.BuilderProblemQuery)
        : Findings.FirstOrDefault(finding => finding.IsError) is { } mistake
            ? AppTexts.BuilderProblemQueryMistake.Format(new TextValue("number", Number), new TextValue("position", mistake.Position), new TextValue("problem", mistake.Message))
        : Workspace.Trim().Length > 0 && WorkspaceFrom(Workspace) is null ? Numbered(AppTexts.BuilderProblemWorkspace)
        : null;

    /// <inheritdoc />
    protected override StepSettings Settings(StepBasics basics)
    {
        ArgumentNullException.ThrowIfNull(basics);

        // It waits for each step it is given a column of, as the file would have it.
        List<string> after = [.. basics.After];
        after.AddRange(Uses.Select(use => use.Use.Step).Where(step => !after.Contains(step, StringComparer.Ordinal)).Distinct(StringComparer.Ordinal));
        return new HuntStepSettings(basics with { After = after }, Query.Trim(), HuntWindows.FromName(Window.Value), ExpectOf(Expect.Value), WorkspaceFrom(Workspace), Uses.Count > 0 ? [.. Uses.Select(use => use.Use)] : null);
    }

    /// <inheritdoc />
    protected override void Offered()
    {
        string before = UseSteps.Value;
        UseSteps = UseStepsRow();
        if (UseSteps.Value != before)
        {
            StepChosen();
        }

        foreach (HuntUseViewModel use in Uses)
        {
            use.ShowStep(Earlier.FirstOrDefault(step => step.Id == use.Use.Step) is { Id: not null } from ? StepChip(from.Number, from.Title) : use.Use.Step);
        }

        OnPropertyChanged(nameof(ShowsUses));
        OnPropertyChanged(nameof(CanChooseUse));
    }

    partial void OnQueryChanged(string value)
    {
        CheckQuery();
        Touch();
    }

    // The steps before it that list rows, the latest chosen: the one most likely wanted.
    private ChoiceRow UseStepsRow()
    {
        List<BuilderChoice> steps = [.. Earlier.Where(step => FindsRowsOf(step.Kind)).Select(step => new BuilderChoice(step.Id, StepChip(step.Number, step.Title)))];
        string chosen = UseSteps is { } row && steps.Any(step => step.Value == row.Value) ? row.Value : steps.LastOrDefault()?.Value ?? string.Empty;
        ChoiceRow chips = new(steps, chosen, AppTexts.BuilderUses.Format());
        chips.Changed += (_, _) => StepChosen();
        return chips;
    }

    private void StepChosen()
    {
        UseColumns = Columns(UseSteps.Value);
        OnPropertyChanged(nameof(UseColumns));
        OnPropertyChanged(nameof(TypesColumn));
        Default();
    }

    // The chips of a check's columns, the first chosen; null for a hunt, or no step.
    private ChoiceRow? Columns(string step)
    {
        if (Earlier.FirstOrDefault(each => each.Id == step) is not { Id: not null } chosen || RunbookSettings.ColumnsOf(chosen.Kind) is not { } columns)
        {
            return null;
        }

        ChoiceRow row = new(columns.Select(column => new BuilderChoice(column, column)), columns[0], AppTexts.BuilderUseColumn.Format());
        row.Changed += (_, _) => Default();
        return row;
    }

    // The list's name as the step and column chosen make it, such as alerts_Device, to change if wanted.
    private void Default()
    {
        string joined = new([.. $"{UseSteps.Value}_{UseColumn}".Select(letter => char.IsAsciiLetterOrDigit(letter) ? letter : '_')]);
        UseName = joined.Length > 0 && char.IsAsciiDigit(joined[0]) ? "_" + joined : joined;
        CanAddChanged();
    }

    private bool CanAddUse() =>
        UseSteps.Value.Length > 0 && UseColumn.Length > 0 && UseColumn.Length <= LongestColumn && Uses.Count < MostUses
        && HuntInput.IsName(UseName.Trim()) && Uses.All(use => use.Use.Name != UseName.Trim())
        && !Asked.Contains(UseName.Trim(), StringComparer.Ordinal);

    // Whether Add can be pressed changed, and so may the reason it can't.
    private void CanAddChanged()
    {
        AddUseCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(UseProblem));
        OnPropertyChanged(nameof(HasUseProblem));
    }

    [RelayCommand(CanExecute = nameof(CanAddUse))]
    private void AddUse()
    {
        HuntUseViewModel use = new(new HuntUse(UseSteps.Value, UseColumn, UseName.Trim()));
        use.ShowStep(UseSteps.Choices.Single(choice => choice.IsChosen).Text);
        Uses.Add(use);
        Used();
    }

    [RelayCommand]
    private void RemoveUse(HuntUseViewModel? use)
    {
        if (use is not null && Uses.Remove(use))
        {
            Used();
        }
    }

    // What it is given changed: the query is checked again with its lists, and the runbook told.
    private void Used()
    {
        OnPropertyChanged(nameof(ShowsUses));
        CanAddChanged();
        CheckQuery();
        Touch();
    }

    // Typed before the chips are made, as the step is first set up, there is nothing to name yet.
    partial void OnUseColumnTypedChanged(string value)
    {
        if (UseSteps is not null)
        {
            Default();
        }
    }

    // A workspace's tables are not Defender's: moving between them checks the query again.
    partial void OnWorkspaceChanged(string value)
    {
        CheckQuery();
        Touch();
        WorkspaceField?.Refresh();
    }

    /// <inheritdoc />
    protected override void Take(BuilderLists lists)
    {
        ArgumentNullException.ThrowIfNull(lists);
        WorkspaceField.List = lists.Workspaces;
    }
}

/// <summary>A step that reads Defender XDR's incident queue.</summary>
public sealed class IncidentsStepViewModel : BuilderStepViewModel
{
    /// <summary>Makes the step: a new one reads the last day's open high incidents, expecting none.</summary>
    /// <param name="id">Its id.</param>
    /// <param name="incidents">The step as written, or null for a new step.</param>
    /// <param name="purpose">What it is for, as written, or null.</param>
    public IncidentsStepViewModel(string id, IncidentsStepSettings? incidents = null, string? purpose = null)
        : base(StepBlock.Of("incidents"), id, incidents?.Basics.Name, purpose)
    {
        Window = Watched(new ChoiceRow(Windows(), HuntWindows.Name(incidents?.Window ?? HuntWindow.LastDay), AppTexts.BuilderWindow.Format()));
        Severity = Watched(new ChoiceRow(
            [
                new("high", IncidentWords.Severity("high")),
                new("medium", IncidentWords.Severity("medium")),
                new("low", IncidentWords.Severity("low")),
                new(string.Empty, AppTexts.BuilderSeverityAny.Format()),
            ],
            incidents is null ? "high" : incidents.Severity ?? string.Empty,
            AppTexts.BuilderSeverity.Format(),
            IncidentWords.Severity));
        Status = Watched(new ChoiceRow(
            [new("open", AppTexts.BuilderStatusOpen.Format()), new("any", AppTexts.BuilderStatusAny.Format())],
            incidents?.OpenOnly is false ? "any" : "open",
            AppTexts.BuilderStatus.Format()));
        Expect = Watched(new ChoiceRow(Expects(), incidents is null ? "none" : RunbookJson.ExpectName(incidents.Expect) ?? "any", AppTexts.BuilderExpect.Format()));
    }

    /// <summary>The window it reads.</summary>
    public ChoiceRow Window { get; }

    /// <summary>The least severity it reads.</summary>
    public ChoiceRow Severity { get; }

    /// <summary>Open incidents or all.</summary>
    public ChoiceRow Status { get; }

    /// <summary>What it expects.</summary>
    public ChoiceRow Expect { get; }

    /// <inheritdoc />
    public override string Summary
    {
        get
        {
            string severity = Severity.Value switch
            {
                "high" => AppTexts.BuilderSeverityHigh.Format(),
                "" or "informational" => AppTexts.BuilderSeverityEvery.Format(),
                _ => AppTexts.BuilderSeverityUp.Format(new TextValue("severity", Severity.Value)),
            };
            string which = (Status.Value == "open" ? AppTexts.BuilderWhichOpen : AppTexts.BuilderWhichAll).Format();
            return Joined(
                AppTexts.BuilderIncidentsSummary.Format(new TextValue("which", which), new TextValue("severity", severity)),
                Over(Window),
                ExpectWords(Expect.Value));
        }
    }

    /// <inheritdoc />
    protected override StepSettings Settings(StepBasics basics) => new IncidentsStepSettings(
        basics,
        HuntWindows.FromName(Window.Value),
        Severity.Value.Length > 0 ? Severity.Value : null,
        Status.Value == "open",
        ExpectOf(Expect.Value));
}

/// <summary>A step that reads Defender for Endpoint's alerts: an alerts check.</summary>
public sealed class AlertsStepViewModel : BuilderStepViewModel
{
    /// <summary>Makes the step: a new one reads the last day's high alerts not resolved, expecting none.</summary>
    /// <param name="id">Its id.</param>
    /// <param name="alerts">The step as written, or null for a new step.</param>
    /// <param name="purpose">What it is for, as written, or null.</param>
    public AlertsStepViewModel(string id, AlertsStepSettings? alerts = null, string? purpose = null)
        : base(StepBlock.Of("alerts"), id, alerts?.Basics.Name, purpose)
    {
        Window = Watched(new ChoiceRow(Windows(), HuntWindows.Name(alerts?.Window ?? HuntWindow.LastDay), AppTexts.BuilderWindow.Format()));
        Severity = Watched(new ChoiceRow(
            [
                new("high", IncidentWords.Severity("high")),
                new("medium", IncidentWords.Severity("medium")),
                new("low", IncidentWords.Severity("low")),
                new(string.Empty, AppTexts.BuilderSeverityAny.Format()),
            ],
            alerts is null ? "high" : alerts.Severity ?? string.Empty,
            AppTexts.BuilderSeverity.Format(),
            IncidentWords.Severity));
        Status = Watched(new ChoiceRow(
            [new("open", AppTexts.BuilderStatusUnresolved.Format()), new("any", AppTexts.BuilderStatusAny.Format())],
            alerts?.OpenOnly is false ? "any" : "open",
            AppTexts.BuilderStatus.Format()));
        Expect = Watched(new ChoiceRow(Expects(), alerts is null ? "none" : RunbookJson.ExpectName(alerts.Expect) ?? "any", AppTexts.BuilderExpect.Format()));
    }

    /// <summary>The window it reads.</summary>
    public ChoiceRow Window { get; }

    /// <summary>The least severity it reads.</summary>
    public ChoiceRow Severity { get; }

    /// <summary>Alerts not resolved, or all.</summary>
    public ChoiceRow Status { get; }

    /// <summary>What it expects.</summary>
    public ChoiceRow Expect { get; }

    /// <inheritdoc />
    public override string Summary
    {
        get
        {
            string severity = Severity.Value switch
            {
                "high" => AppTexts.BuilderSeverityHigh.Format(),
                "" or "informational" => AppTexts.BuilderSeverityEvery.Format(),
                _ => AppTexts.BuilderSeverityUp.Format(new TextValue("severity", Severity.Value)),
            };
            string which = (Status.Value == "open" ? AppTexts.BuilderWhichUnresolved : AppTexts.BuilderWhichAll).Format();
            return Joined(
                AppTexts.BuilderAlertsSummary.Format(new TextValue("which", which), new TextValue("severity", severity)),
                Over(Window),
                ExpectWords(Expect.Value));
        }
    }

    /// <inheritdoc />
    protected override StepSettings Settings(StepBasics basics) => new AlertsStepSettings(
        basics,
        HuntWindows.FromName(Window.Value),
        Severity.Value.Length > 0 ? Severity.Value : null,
        Status.Value == "open",
        ExpectOf(Expect.Value));
}

/// <summary>A step that lists the devices Defender for Endpoint has not seen lately.</summary>
public sealed class DevicesStepViewModel : BuilderStepViewModel
{
    /// <summary>Makes the step: a new one lists devices not seen for 30 days, expecting none.</summary>
    /// <param name="id">Its id.</param>
    /// <param name="devices">The step as written, or null for a new step.</param>
    /// <param name="purpose">What it is for, as written, or null.</param>
    public DevicesStepViewModel(string id, DevicesStepSettings? devices = null, string? purpose = null)
        : base(StepBlock.Of("devices"), id, devices?.Basics.Name, purpose)
    {
        Days = Watched(new ChoiceRow(
            [Chip(7), Chip(30), Chip(90)],
            (devices?.Days ?? 30).ToString(CultureInfo.InvariantCulture),
            AppTexts.BuilderDays.Format(),
            DaysWords));
        Expect = Watched(new ChoiceRow(Expects(), devices is null ? "none" : RunbookJson.ExpectName(devices.Expect) ?? "any", AppTexts.BuilderExpect.Format()));
    }

    /// <summary>How many days without a report makes a device stale.</summary>
    public ChoiceRow Days { get; }

    /// <summary>What it expects.</summary>
    public ChoiceRow Expect { get; }

    /// <inheritdoc />
    public override string Summary => Joined(AppTexts.BuilderDevicesSummary.Format(new TextValue("days", Days.Value)), ExpectWords(Expect.Value));

    /// <inheritdoc />
    protected override StepSettings Settings(StepBasics basics) =>
        new DevicesStepSettings(basics, int.Parse(Days.Value, CultureInfo.InvariantCulture), ExpectOf(Expect.Value));

    private static BuilderChoice Chip(int days) => new(days.ToString(CultureInfo.InvariantCulture), DaysWords(days.ToString(CultureInfo.InvariantCulture)));
}

/// <summary>A step that finds the app secrets and certificates, and the profile's vault items, that have ended or end soon.</summary>
public sealed class ExpiryStepViewModel : BuilderStepViewModel
{
    /// <summary>Makes the step: a new one looks 30 days ahead at the app registrations and the profile's vaults.</summary>
    /// <param name="id">Its id.</param>
    /// <param name="expiry">The step as written, or null for a new step.</param>
    /// <param name="purpose">What it is for, as written, or null.</param>
    public ExpiryStepViewModel(string id, ExpiryStepSettings? expiry = null, string? purpose = null)
        : base(StepBlock.Of("expiry"), id, expiry?.Basics.Name, purpose)
    {
        Days = Watched(new ChoiceRow(
            [Chip(7), Chip(30), Chip(90)],
            (expiry?.Days ?? 30).ToString(CultureInfo.InvariantCulture),
            AppTexts.BuilderWithin.Format(),
            DaysWords));
        Apps = Watched(new ChoiceRow(
            [
                new("registrations", AppTexts.BuilderAppsRegistrations.Format()),
                new("enterprise", AppTexts.BuilderAppsEnterprise.Format()),
            ],
            expiry?.ServicePrincipals == true ? "enterprise" : "registrations",
            AppTexts.BuilderApps.Format()));
    }

    /// <summary>How many days ahead counts as ending soon.</summary>
    public ChoiceRow Days { get; }

    /// <summary>Whether the enterprise apps are read too.</summary>
    public ChoiceRow Apps { get; }

    /// <inheritdoc />
    public override string Summary => Joined(
        AppTexts.BuilderExpirySummary.Format(new TextValue("days", Days.Value)),
        Apps.Value == "enterprise" ? AppTexts.BuilderExpiryEnterprise.Format() : null);

    /// <inheritdoc />
    protected override StepSettings Settings(StepBasics basics) =>
        new ExpiryStepSettings(basics, int.Parse(Days.Value, CultureInfo.InvariantCulture), Apps.Value == "enterprise");

    private static BuilderChoice Chip(int days) => new(days.ToString(CultureInfo.InvariantCulture), DaysWords(days.ToString(CultureInfo.InvariantCulture)));
}

/// <summary>A step that reads how each subscription stands in Defender for Cloud.</summary>
public sealed class DefenderForCloudStepViewModel : BuilderStepViewModel
{
    /// <summary>Makes the step: a new one counts High recommendations alone.</summary>
    /// <param name="id">Its id.</param>
    /// <param name="cloud">The step as written, or null for a new step.</param>
    /// <param name="purpose">What it is for, as written, or null.</param>
    public DefenderForCloudStepViewModel(string id, DefenderForCloudStepSettings? cloud = null, string? purpose = null)
        : base(StepBlock.Of("defender-for-cloud"), id, cloud?.Basics.Name, purpose) =>
        Severity = Watched(new ChoiceRow(
            [
                new("high", AppTexts.BuilderCloudHigh.Format()),
                new("medium", AppTexts.BuilderCloudMedium.Format()),
                new("low", AppTexts.BuilderCloudAny.Format()),
            ],
            cloud?.Severity ?? "high",
            AppTexts.BuilderSeverity.Format()));

    /// <summary>The least severe counted.</summary>
    public ChoiceRow Severity { get; }

    /// <inheritdoc />
    public override string Summary => AppTexts.BuilderCloudSummary.Format(new TextValue("severity", Severity.Value switch
    {
        "high" => AppTexts.BuilderSeverityHigh.Format(),
        "medium" => AppTexts.BuilderSeverityUp.Format(new TextValue("severity", "medium")),
        _ => AppTexts.BuilderSeverityEvery.Format(),
    }));

    /// <inheritdoc />
    protected override StepSettings Settings(StepBasics basics) => new DefenderForCloudStepSettings(basics, Severity.Value);
}

/// <summary>A step that finds Log Analytics tables that have received nothing lately.</summary>
public sealed partial class IngestionStepViewModel : BuilderStepViewModel
{
    /// <summary>Makes the step: a new one looks back 30 days for tables quiet for 24 hours, in the profile's workspace.</summary>
    /// <param name="id">Its id.</param>
    /// <param name="ingestion">The step as written, or null for a new step.</param>
    /// <param name="purpose">What it is for, as written, or null.</param>
    public IngestionStepViewModel(string id, IngestionStepSettings? ingestion = null, string? purpose = null)
        : base(StepBlock.Of("ingestion"), id, ingestion?.Basics.Name, purpose)
    {
        Days = Watched(new ChoiceRow(
            [DaysChip(7), DaysChip(30), DaysChip(90)],
            (ingestion?.Days ?? 30).ToString(CultureInfo.InvariantCulture),
            AppTexts.BuilderLooksBack.Format(),
            DaysWords));
        QuietAfter = Watched(new ChoiceRow(
            [HoursChip(6), HoursChip(24), HoursChip(48)],
            (ingestion?.QuietHours ?? 24).ToString(CultureInfo.InvariantCulture),
            AppTexts.BuilderQuietAfter.Format(),
            HoursWords));
        Days.Changed += (_, _) => Fit();
        QuietAfter.Changed += (_, _) => Fit();
        Workspace = ingestion?.Workspace?.Value ?? string.Empty;
        WorkspaceField = Picked(WorkspacePick("BuilderIngestionWorkspace", AppTexts.BuilderPickProfileWorkspace.Format(), () => Workspace, workspace => Workspace = workspace), ofProfile: true);

        // With no workspace of the profile's own and one to pick, a new step takes it.
        WorkspaceField.TakesTheOnlyOne = ingestion is null;

        // The profile's own workspace is said by its name once the list that has it is read.
        WorkspaceField.ListRead += (_, _) => Moved();
    }

    // The open profile's own workspace, once the lists are given: null when it has none.
    private string? profileWorkspace;

    // Whether the lists were given, so it is known whether the open profile has a workspace of its own.
    private bool given;

    /// <summary>The workspace, picked from the profile's: the profile's own first.</summary>
    public PickField WorkspaceField { get; }

    /// <summary>The workspace by any of its names; empty for the profile's.</summary>
    [ObservableProperty]
    public partial string Workspace { get; set; }

    /// <summary>How many days back it looks.</summary>
    public ChoiceRow Days { get; }

    /// <summary>How many hours without data makes a table quiet.</summary>
    public ChoiceRow QuietAfter { get; }

    /// <inheritdoc />
    public override string Summary => Joined(
        AppTexts.BuilderIngestionSummary.Format(new TextValue("hours", QuietAfter.Value), new TextValue("days", Days.Value)),
        Workspace.Trim().Length > 0 ? AppTexts.BuilderInWorkspace.Format(new TextValue("workspace", Workspace.Trim())) : null);

    /// <inheritdoc />
    public override string? Problem() =>
        Workspace.Trim().Length > 0 && WorkspaceFrom(Workspace) is null ? Numbered(AppTexts.BuilderProblemIngestionWorkspace)
        : Workspace.Trim().Length == 0 && NoDefault ? Numbered(AppTexts.BuilderProblemNoDefaultWorkspace)
        : null;

    // Whether it is left to the profile's own workspace on a profile known to have none: it would fail at every run.
    private bool NoDefault => given && profileWorkspace is null && !IsElsewhere;

    /// <inheritdoc />
    protected override StepSettings Settings(StepBasics basics)
    {
        // A quiet time as long as the window could never be met: keep it an hour under.
        int days = int.Parse(Days.Value, CultureInfo.InvariantCulture);
        int hours = Math.Min(int.Parse(QuietAfter.Value, CultureInfo.InvariantCulture), (days * 24) - 1);
        return new IngestionStepSettings(basics, WorkspaceFrom(Workspace), days, hours);
    }

    private static BuilderChoice DaysChip(int days) => new(days.ToString(CultureInfo.InvariantCulture), DaysWords(days.ToString(CultureInfo.InvariantCulture)));

    private static BuilderChoice HoursChip(int hours) => new(hours.ToString(CultureInfo.InvariantCulture), HoursWords(hours.ToString(CultureInfo.InvariantCulture)));

    // A quiet time as long as the window could never be met. When the window is made shorter than
    // the quiet time, or a quiet time longer than the window is picked, the longest chip that fits
    // is chosen, so the card, the chips and the file all say the same.
    private void Fit()
    {
        int limit = (int.Parse(Days.Value, CultureInfo.InvariantCulture) * 24) - 1;
        if (int.Parse(QuietAfter.Value, CultureInfo.InvariantCulture) > limit
            && QuietAfter.Choices.Where(choice => int.Parse(choice.Value, CultureInfo.InvariantCulture) <= limit).MaxBy(choice => int.Parse(choice.Value, CultureInfo.InvariantCulture)) is { } fits)
        {
            QuietAfter.ChooseCommand.Execute(fits);
        }
    }

    /// <inheritdoc />
    protected override void Take(BuilderLists lists)
    {
        ArgumentNullException.ThrowIfNull(lists);
        given = true;
        profileWorkspace = lists.DefaultWorkspace;
        Moved();
        WorkspaceField.List = lists.Workspaces;
    }

    /// <inheritdoc />
    protected override void Moved()
    {
        // "Profile default" names the open profile's own workspace when the runbook runs there. On
        // a profile with none it is not offered, as it would name nothing. Of a runbook set to
        // another profile it is offered bare: that profile's workspace is not this one's.
        if (WorkspaceField is not { } field)
        {
            return;
        }

        string first = AppTexts.BuilderPickProfileWorkspace.Format();
        field.Offer(
            !given || IsElsewhere ? [new PickOption(string.Empty, first, string.Empty)]
            : profileWorkspace is { } own ? [new PickOption(string.Empty, first, WorkspaceName(field, own))]
            : []);
    }

    partial void OnWorkspaceChanged(string value)
    {
        Touch();
        WorkspaceField?.Refresh();
    }
}

/// <summary>A step that comments what the checks before it found on a Jira issue.</summary>
public sealed partial class JiraRecordStepViewModel : BuilderStepViewModel
{
    /// <summary>Makes the step.</summary>
    /// <param name="id">Its id.</param>
    /// <param name="issue">The issue key as written, or null for a new step.</param>
    /// <param name="name">Its own name, or null.</param>
    /// <param name="purpose">What it is for, as written, or null.</param>
    public JiraRecordStepViewModel(string id, string? issue = null, string? name = null, string? purpose = null)
        : base(StepBlock.Of("jira"), id, name, purpose)
    {
        Issue = issue ?? string.Empty;
        // The list holds only the open issues updated most lately, so an issue it lacks is no warning.
        IssueField = Picked(
            new PickField(
                "BuilderJiraIssue",
                AppTexts.BuilderIssue.Format(),
                [],
                option => string.Equals(option.Value, Issue.Trim(), StringComparison.OrdinalIgnoreCase),
                () => Issue.Trim().ToUpperInvariant(),
                option => Issue = option.Value,
                new PickWords(AppTexts.BuilderPickIssueMissing, AppTexts.BuilderPickIssuesNone, AppTexts.BuilderPickNoJira, AppTexts.BuilderPickIssuePrompt)),
            warns: false);
    }

    /// <summary>The issue, picked from the open issues.</summary>
    public PickField IssueField { get; }

    /// <summary>The issue's key.</summary>
    [ObservableProperty]
    public partial string Issue { get; set; }

    /// <inheritdoc />
    public override string Summary => Issue.Trim() is { Length: > 0 } issue
        ? AppTexts.BuilderJiraSummary.Format(new TextValue("issue", issue))
        : AppTexts.BuilderJiraNoIssue.Format();

    /// <inheritdoc />
    public override string? Problem()
    {
        try
        {
            _ = IssueKeys.Require(Issue);
            return null;
        }
        catch (InputException)
        {
            return Numbered(AppTexts.BuilderProblemIssue);
        }
    }

    /// <inheritdoc />
    protected override StepSettings Settings(StepBasics basics) => new JiraStepSettings(basics, Issue.Trim().ToUpperInvariant());

    /// <inheritdoc />
    protected override void Take(BuilderLists lists)
    {
        ArgumentNullException.ThrowIfNull(lists);
        IssueField.List = lists.Issues;
    }

    partial void OnIssueChanged(string value)
    {
        Touch();
        IssueField?.Refresh();
    }
}

/// <summary>A step that raises a Jira issue with what the checks before it found, once a day.</summary>
public sealed partial class JiraIssueStepViewModel : BuilderStepViewModel
{
    private const int MostLabels = 10;
    private const int LongestType = 60;

    // The profile's lists, once the builder gives them: a project picked asks them for its issue types.
    private BuilderLists? lists;

    // Whether the issue type follows the project: for a step just added, whose Task nobody chose,
    // and once the person picks a project here. A step read from a runbook keeps the type it was
    // written with, and says so when its project has no such type.
    private bool follows;

    /// <summary>Makes the step.</summary>
    /// <param name="id">Its id.</param>
    /// <param name="raise">The step as written, or null for a new step.</param>
    /// <param name="purpose">What it is for, as written, or null.</param>
    public JiraIssueStepViewModel(string id, JiraIssueStepSettings? raise = null, string? purpose = null)
        : base(StepBlock.Of("jira-issue"), id, raise?.Basics.Name, purpose)
    {
        follows = raise is null;
        Project = raise?.Project ?? string.Empty;
        Type = raise?.Type ?? JiraIssueStepSettings.DefaultType;
        Labels = string.Join(' ', raise?.Labels ?? []);
        ProjectField = Picked(new PickField(
            "BuilderJiraProject",
            AppTexts.BuilderProject.Format(),
            [],
            option => string.Equals(option.Value, Project.Trim(), StringComparison.OrdinalIgnoreCase),
            () => Project.Trim().ToUpperInvariant(),
            option =>
            {
                follows = true;
                Project = option.Value;
            },
            new PickWords(AppTexts.BuilderPickProjectMissing, AppTexts.BuilderPickProjectsNone, AppTexts.BuilderPickNoJira, AppTexts.BuilderPickProjectPrompt))
        {
            // With one project the account can see there is nowhere else a new step could create its issue.
            TakesTheOnlyOne = raise is null,
        });
        TypeField = Picked(new PickField(
            "BuilderJiraType",
            AppTexts.BuilderIssueType.Format(),
            [],
            option => string.Equals(option.Value, Type.Trim(), StringComparison.OrdinalIgnoreCase),
            () => Type.Trim(),
            option => Type = option.Value,
            new PickWords(AppTexts.BuilderPickTypeMissing, AppTexts.BuilderPickTypesNone, AppTexts.BuilderPickTypesNoProject, AppTexts.BuilderPickTypePrompt)));
        TypeField.ListRead += (_, _) => TypeRead();
    }

    /// <summary>The project, picked from those the account can see.</summary>
    public PickField ProjectField { get; }

    /// <summary>The issue type, picked from those the project offers.</summary>
    public PickField TypeField { get; }

    /// <summary>The project's key.</summary>
    [ObservableProperty]
    public partial string Project { get; set; }

    /// <summary>The kind of issue, as the project names it.</summary>
    [ObservableProperty]
    public partial string Type { get; set; }

    /// <summary>Labels it gets besides the app's own, apart by spaces.</summary>
    [ObservableProperty]
    public partial string Labels { get; set; }

    /// <inheritdoc />
    public override string Summary => Project.Trim() is { Length: > 0 } project
        ? AppTexts.BuilderJiraIssueSummary.Format(new TextValue("type", TypeOrDefault()), new TextValue("project", project.ToUpperInvariant()))
        : AppTexts.BuilderJiraNoProject.Format();

    /// <inheritdoc />
    public override string? Problem()
    {
        try
        {
            _ = JiraQueries.RequireProject(Project);
        }
        catch (InputException)
        {
            return Numbered(AppTexts.BuilderProblemProject);
        }

        if (Type.Trim().Length == 0 || Type.Trim().Length > LongestType || Type.Any(char.IsControl))
        {
            return Numbered(AppTexts.BuilderProblemIssueType);
        }

        // The project's issue types are read as the run reads them: a type it lacks fails every run.
        if (TypeField.IsMissing)
        {
            return AppTexts.BuilderProblemTypeMissing.Format(new TextValue("number", Number), new TextValue("project", Project.Trim().ToUpperInvariant()), new TextValue("type", Type.Trim()));
        }

        string[] labels = LabelList();
        return labels.Length > MostLabels || !labels.All(JiraNewIssues.IsLabel) ? Numbered(AppTexts.BuilderProblemLabels) : null;
    }

    /// <inheritdoc />
    protected override StepSettings Settings(StepBasics basics)
    {
        string[] labels = LabelList();
        return new JiraIssueStepSettings(basics, Project.Trim().ToUpperInvariant(), TypeOrDefault(), labels.Length == 0 ? null : labels);
    }

    private string TypeOrDefault() => Type.Trim() is { Length: > 0 } type ? type : JiraIssueStepSettings.DefaultType;

    private string[] LabelList() => Labels.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

    /// <inheritdoc />
    protected override void Take(BuilderLists lists)
    {
        this.lists = lists ?? throw new ArgumentNullException(nameof(lists));

        // Without a Jira site there is no project to pick first: the type says what the project does.
        TypeField.Words = TypeField.Words with { NoList = lists.HasJira ? AppTexts.BuilderPickTypesNoProject : AppTexts.BuilderPickNoJira };
        ProjectField.List = lists.Projects;
        TypeField.List = lists.IssueTypes(Project);
    }

    // The project's issue types are read. A type that follows the project and that the project
    // lacks becomes Task where it has one, else its first; one that was written stays, and what
    // stops the save is looked at again either way.
    private void TypeRead()
    {
        if (follows && TypeField.IsMissing && TypeField.List is { Options: [PickOption first, ..] types })
        {
            Type = (types.FirstOrDefault(type => string.Equals(type.Value, JiraIssueStepSettings.DefaultType, StringComparison.OrdinalIgnoreCase)) ?? first).Value;
        }

        Recheck();
    }

    partial void OnProjectChanged(string value)
    {
        Touch();
        ProjectField?.Refresh();
        if (TypeField is not null)
        {
            TypeField.List = lists?.IssueTypes(value);
        }
    }

    partial void OnTypeChanged(string value)
    {
        Touch();
        TypeField?.Refresh();
    }

    partial void OnLabelsChanged(string value) => Touch();
}
