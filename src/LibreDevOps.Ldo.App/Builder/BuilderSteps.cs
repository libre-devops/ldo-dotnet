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
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Cases;
using LibreDevOps.Ldo.MicrosoftCloud.Defender;
using LibreDevOps.Ldo.MicrosoftCloud.Devices;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.Incidents;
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

/// <summary>
/// A step that activates one of the person's PIM roles. Once the role is picked its policy is read,
/// once for each role: Maximum says how long the role allows, a longer duration can't be chosen, a
/// role that requires a ticket number asks for one, and one that requires approval says what a run
/// does then. What PIM would refuse keeps the runbook from being saved.
/// </summary>
public sealed partial class PimStepViewModel : BuilderStepViewModel
{
    // The role's policy, read from the open profile: a list with one entry, its settings.
    private readonly PickField policyField;

    // The lists, once given: the role's policy is found in them.
    private BuilderLists? lists;

    // The name of the role whose policy is followed, as the roles list has it.
    private string policyRole = string.Empty;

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
        DurationChips = [.. Duration.Choices.Select(choice => new DurationChip(choice))];
        HadTicket = AskRules.Clean(role?.Ticket) is not null || AskRules.Clean(role?.TicketSystem) is not null;
        Role = role?.Role ?? string.Empty;
        Scope = role?.Scope ?? string.Empty;
        Reason = role?.Reason ?? AppTexts.BuilderDefaultReason.Format();
        Ticket = role?.Ticket ?? string.Empty;
        TicketSystem = role?.TicketSystem ?? string.Empty;
        PickWords words = new(AppTexts.BuilderPickRoleMissing, AppTexts.BuilderPickRolesNone, AppTexts.BuilderPickNoProfile, AppTexts.BuilderPickRolePrompt);
        RoleField = Picked(
            new PickField("BuilderPimRole", AppTexts.BuilderRole.Format(), [], IsRole, Held, Choose, words)
            {
                // With one eligible role there is nothing else a new step could activate.
                TakesTheOnlyOne = role is null,
            },
            ofProfile: true);
        RoleField.ListRead += (_, _) => Follow();

        // Never shown: a field, so that the policy's list is let go of with the step, and is not
        // followed while the runbook runs on another profile.
        policyField = Picked(new PickField("BuilderPimPolicy", AppTexts.BuilderRole.Format(), [], _ => false, () => null, _ => { }, words), ofProfile: true, warns: false);
        policyField.ListRead += (_, _) => Policied();
        policyField.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(PickField.StatusText))
            {
                Policied();
            }
        };
    }

    /// <summary>The role, picked from those the person is eligible for.</summary>
    public PickField RoleField { get; }

    /// <summary>Where the role is held.</summary>
    public ChoiceRow Area { get; }

    /// <summary>How long to ask for.</summary>
    public ChoiceRow Duration { get; }

    /// <summary>The durations as their chips show them, once the role's policy is read: one it doesn't allow can't be chosen.</summary>
    public IReadOnlyList<DurationChip> DurationChips { get; }

    /// <summary>The role's name, as picked.</summary>
    [ObservableProperty]
    public partial string Role { get; set; }

    /// <summary>The scope the role is named by, as picked, or empty when its name is enough.</summary>
    [ObservableProperty]
    public partial string Scope { get; set; }

    /// <summary>The reason PIM is given.</summary>
    [ObservableProperty]
    public partial string Reason { get; set; }

    /// <summary>The ticket number PIM records with the activation; empty for none.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowsTicket))]
    public partial string Ticket { get; set; }

    /// <summary>The system the ticket is in; empty for none.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowsTicket))]
    public partial string TicketSystem { get; set; }

    /// <summary>What the role's policy asks of an activation, once read; null until then, when it couldn't be, or while the runbook runs on another profile.</summary>
    public PimSettings? Policy { get; private set; }

    /// <summary>Whether the ticket boxes show: the role's policy requires a ticket number, or the step has ticket information.</summary>
    public bool ShowsTicket => HadTicket || Policy?.RequiresTicket == true || Ticket.Length > 0 || TicketSystem.Length > 0;

    /// <summary>What to say under the role: what a run does at a role that requires approval, what else PIM checks, or that its policy couldn't be read.</summary>
    public IReadOnlyList<string> Notes { get; private set; } = [];

    /// <summary>Whether there is anything to say under the role.</summary>
    public bool HasNotes => Notes.Count > 0;

    // Whether the step was read with ticket information: its boxes show whatever the policy says.
    private bool HadTicket { get; }

    /// <inheritdoc />
    public override string Summary => Held() is { } role
        ? AppTexts.BuilderPimSummary.Format(new TextValue("role", role), new TextValue("area", Area.Choices.First(choice => choice.IsChosen).Text))
        : AppTexts.BuilderPimNoRole.Format();

    /// <inheritdoc />
    /// <remarks>
    /// Checked as PIM's own form checks what is asked, then against the role's policy once it is
    /// read. A policy that couldn't be read stops nothing: the step checks it again when it runs.
    /// </remarks>
    public override string? Problem()
    {
        if (Role.Trim().Length == 0)
        {
            return Numbered(AppTexts.BuilderProblemRole);
        }

        if (Reason.Trim().Length == 0)
        {
            return Numbered(AppTexts.BuilderProblemReason);
        }

        TextValue number = new("number", Number);
        if (AskRules.Check(Ask(), PimOptions.Default) is [{ } first, ..])
        {
            return AppTexts.BuilderProblemPimAsk.Format(number, new TextValue("problem", first.Problem.Text));
        }

        if (Policy is not { } policy)
        {
            return null;
        }

        TextValue role = new("role", RoleName());
        TimeSpan? longest = policy.Longest;
        TimeSpan? asked = Asked(Duration.Value);
        return (asked, longest) switch
        {
            (_, { } zero) when zero <= TimeSpan.Zero => AppTexts.BuilderProblemPimZero.Format(number, role),
            (null, null) => AppTexts.BuilderProblemPimNoLongest.Format(number, role),
            ({ } wanted, { } most) when wanted > most => AppTexts.BuilderProblemPimTooLong.Format(number, role, new TextValue("longest", Words(most))),
            _ when policy.RequiresTicket && AskRules.Clean(Ticket) is null => AppTexts.BuilderProblemPimTicket.Format(number, role),
            _ => null,
        };
    }

    /// <inheritdoc />
    protected override StepSettings Settings(StepBasics basics)
    {
        string? scope = Scope.Trim().Length > 0 ? Scope.Trim() : null;
        string? duration = Duration.Value.Length > 0 ? Duration.Value : null;
        return new PimStepSettings(basics, new PimStepRole(AreaOf(Area.Value), Role.Trim(), scope, Reason.Trim(), duration, AskRules.Clean(Ticket), AskRules.Clean(TicketSystem)));
    }

    /// <inheritdoc />
    protected override void Take(BuilderLists lists)
    {
        ArgumentNullException.ThrowIfNull(lists);
        this.lists = lists;
        RoleField.List = lists.Roles;
        Follow();
    }

    /// <inheritdoc />
    protected override void Moved() => Policied();

    private static PimArea AreaOf(string value) => value switch
    {
        "groups" => PimArea.Groups,
        "azure" => PimArea.Azure,
        _ => PimArea.Entra,
    };

    // What PIM's own form checks: the role is not part of it.
    private PimAsk Ask() => new(PimAction.Activate, [], Reason, Duration.Value.Length > 0 ? Duration.Value : null, Ticket, TicketSystem);

    // The role as held, with its scope when it is named by one; null for none.
    private string? Held() => Role.Trim() is not { Length: > 0 } role ? null
        : Scope.Trim() is { Length: > 0 } scope ? AppTexts.BuilderPimHeld.Format(new TextValue("role", role), new TextValue("scope", scope))
        : role;

    // The role as its policy's words name it: as the roles list has it, a group's as "member of" the group.
    private string RoleName() => policyRole.Length > 0 ? policyRole : Role.Trim();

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

    // The role picked, as the roles list read it: its policy is read once, and followed.
    private void Follow()
    {
        if (lists is null || policyField is null)
        {
            return;
        }

        Standing? standing = RoleField.Chosen?.Item is PimPick pick ? pick.Standing : null;
        policyRole = standing?.Name ?? string.Empty;
        policyField.List = standing is null ? null : lists.RolePolicy(standing);
        Policied();
    }

    // The policy was read, or the role or the profile the runbook runs on changed: the chips, the
    // notes and the ticket boxes follow, and the runbook looks again at what keeps it from being saved.
    private void Policied()
    {
        if (policyField is null)
        {
            return;
        }

        // A policy read from the open profile is not the one a runbook set to another runs against.
        PickList? list = IsElsewhere ? null : policyField.List;
        PimSettings? read = list is { IsRead: true, Options.Count: 1 } ? list.Options[0].Item as PimSettings : null;
        Policy = read;
        string unread = read is null && list is { IsLoading: false } ? list.ProblemText : string.Empty;
        List<string> notes = unread.Length > 0 ? [unread] : [];
        if (read is { } policy)
        {
            TextValue role = new("role", RoleName());
            if (policy.RequiresApproval)
            {
                notes.Add(policy.Approvers.Count > 0
                    ? AppTexts.BuilderPimApprovalBy.Format(role, new TextValue("approvers", string.Join(", ", policy.Approvers)))
                    : AppTexts.BuilderPimApproval.Format(role));
            }

            // What else PIM checks, as the PIM page says it.
            notes.AddRange((policy with { RequiresApproval = false }).NotesFor(RoleName()));
        }

        Notes = notes;
        OnPropertyChanged(nameof(Policy));
        OnPropertyChanged(nameof(Notes));
        OnPropertyChanged(nameof(HasNotes));
        OnPropertyChanged(nameof(ShowsTicket));
        Chips();
        Recheck();
    }

    // Maximum says how long the role allows, and a duration it doesn't allow can't be chosen.
    private void Chips()
    {
        TimeSpan? longest = Policy?.Longest;
        TextValue role = new("role", RoleName());
        foreach (DurationChip chip in DurationChips)
        {
            string text = chip.Value.Length == 0 && longest is { } maximum && maximum > TimeSpan.Zero
                ? AppTexts.BuilderDurationLongestIs.Format(new TextValue("longest", Words(maximum)))
                : chip.Plain;
            string spoken = AppTexts.SpokenFact.Format(new TextValue("label", AppTexts.BuilderDuration.Format()), new TextValue("value", text));
            string refusal = Policy is null ? string.Empty : (Asked(chip.Value), longest) switch
            {
                (_, { } zero) when zero <= TimeSpan.Zero => AppTexts.BuilderPimZeroTip.Format(role),
                (null, null) when chip.Value.Length == 0 => AppTexts.BuilderPimNoLongestTip.Format(role),
                ({ } wanted, { } most) when wanted > most => AppTexts.BuilderPimTooLongTip.Format(role, new TextValue("longest", Words(most))),
                _ => string.Empty,
            };
            chip.Show(text, spoken, refusal);
        }
    }

    // A duration as a chip keeps it; null for the maximum, or one PIM's form would refuse, which the problem names.
    private static TimeSpan? Asked(string value)
    {
        if (value.Length == 0)
        {
            return null;
        }

        try
        {
            return Durations.Parse(value);
        }
        catch (InputException)
        {
            return null;
        }
    }

    // A duration as the chips say it: 4 hours, 90 minutes.
    private static string Words(TimeSpan span) =>
        span.Ticks % TimeSpan.TicksPerHour == 0 ? AppTexts.BuilderDurationHours.FormatCount((int)span.TotalHours)
        : span.Ticks % TimeSpan.TicksPerMinute == 0 ? AppTexts.BuilderDurationMinutes.FormatCount((int)span.TotalMinutes)
        : Durations.Compact(span);

    partial void OnRoleChanged(string value)
    {
        Touch();
        RoleField?.Refresh();
        Follow();
    }

    partial void OnScopeChanged(string value)
    {
        Touch();
        RoleField?.Refresh();
        Follow();
    }

    partial void OnReasonChanged(string value) => Touch();

    partial void OnTicketChanged(string value) => Touch();

    partial void OnTicketSystemChanged(string value) => Touch();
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

        // Nothing is kept from the library: the step holds what a hunt picked filled in. The hunt it
        // shows is the one whose query the step holds, or the one picked while the person is asked.
        LibraryField = new PickField(
            "BuilderHuntLibrary",
            AppTexts.BuilderHuntLibrary.Format(),
            [],
            option => option.Item is HuntEntry entry && (Asking is { } asked ? ReferenceEquals(entry, asked) : IsFilledFrom(entry)),
            () => null,
            option => Pick(option.Item as HuntEntry),
            new PickWords(AppTexts.BuilderHuntLibraryNone, AppTexts.BuilderHuntLibraryNone, AppTexts.BuilderHuntLibraryNone, AppTexts.BuilderHuntLibraryPrompt));
        Query = hunt?.Query ?? string.Empty;
        Workspace = hunt?.Workspace?.Value ?? string.Empty;
        WorkspaceField = Picked(WorkspacePick("BuilderHuntWorkspace", AppTexts.BuilderPickXdr.Format(), () => Workspace, workspace => Workspace = workspace), ofProfile: true);
        made = true;
        CheckQuery();
    }

    /// <summary>The workspace, picked from the profile's: Defender XDR first.</summary>
    public PickField WorkspaceField { get; }

    /// <summary>
    /// The library's hunts, by name with what each is for: picking one fills in the step's name,
    /// description, query, time range and workspace, to change as any other. A query typed in the
    /// step is asked about before it is replaced.
    /// </summary>
    public PickField LibraryField { get; }

    // The hunts it can be filled from: the team's own, then their runbooks'. The builder page gives
    // the app's library; the card shows only the pick made from it.
    internal HuntLibrary Library
    {
        get;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (ReferenceEquals(field, value))
            {
                return;
            }

            field = value;
            LibraryField.List = PickList.Known([.. value.Entries.Select(LibraryOption)]);
            OnPropertyChanged(nameof(HasLibrary));
        }
    } = HuntLibrary.Empty;

    /// <summary>Whether there are hunts to fill it from, so its card offers them.</summary>
    public bool HasLibrary => Library.Entries.Count > 0;

    /// <summary>The hunt picked from the library while the person is asked whether it may replace the query they typed; null when nothing is asked.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ReplaceText), nameof(IsAskingReplace))]
    public partial HuntEntry? Asking { get; private set; }

    /// <summary>What its card asks before a hunt from the library replaces the query typed; empty when nothing is asked.</summary>
    public string ReplaceText => Asking is { } entry ? AppTexts.BuilderHuntReplaceAsk.Format(new TextValue("name", entry.Name)) : string.Empty;

    /// <summary>Whether its card asks before a hunt from the library replaces the query typed.</summary>
    public bool IsAskingReplace => Asking is not null;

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
        LibraryField?.Refresh();
    }

    // A hunt from the library as its pick lists it: by name, with what it is for, or else where it is from.
    private static PickOption LibraryOption(HuntEntry entry) => new(
        entry.Runbook is { } runbook ? $"{runbook}/{entry.Id}" : entry.Id,
        entry.Name,
        entry.Purpose ?? (entry.Runbook is { } from ? AppTexts.HuntFromRunbook.Format(new TextValue("runbook", from)) : AppTexts.HuntFromTeam.Format()),
        entry);

    // Whether the step holds a hunt's query as the library has it.
    private bool IsFilledFrom(HuntEntry entry) =>
        Query.Trim().Length > 0 && string.Equals(entry.ForStep.Trim(), Query.Trim(), StringComparison.Ordinal);

    // A hunt picked from the library fills in the step, unless a query typed here would be lost:
    // that is asked about first. A query the library has, unchanged, is not the person's work.
    private void Pick(HuntEntry? entry)
    {
        if (entry is null)
        {
            return;
        }

        if (Query.Trim().Length > 0 && !Library.Entries.Any(IsFilledFrom))
        {
            Asking = entry;
            return;
        }

        Asking = null;
        Fill(entry);
    }

    private void Fill(HuntEntry entry)
    {
        Name = entry.Name;
        Purpose = entry.Purpose ?? string.Empty;
        Query = entry.ForStep;
        Workspace = entry.Workspace ?? string.Empty;
        Window.ChooseCommand.Execute(Window.Choices.FirstOrDefault(choice => choice.Value == HuntWindows.Name(entry.Window)));
        LibraryField.Refresh();
    }

    // The query typed gives way to the hunt picked.
    [RelayCommand]
    private void Replace()
    {
        if (Asking is { } entry)
        {
            Asking = null;
            Fill(entry);
        }
    }

    // The query typed stays, and the pick shows what it did before.
    [RelayCommand]
    private void KeepQuery()
    {
        Asking = null;
        LibraryField.Refresh();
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
public sealed partial class IncidentsStepViewModel : BuilderStepViewModel
{
    // The time range's chip for open incidents whenever they were created, as the file writes it.
    private const string AnyTime = "any";

    /// <summary>Makes the step: a new one reads the last day's open high incidents, anyone's, from any service, expecting none.</summary>
    /// <param name="id">Its id.</param>
    /// <param name="incidents">The step as written, or null for a new step.</param>
    /// <param name="purpose">What it is for, as written, or null.</param>
    public IncidentsStepViewModel(string id, IncidentsStepSettings? incidents = null, string? purpose = null)
        : base(StepBlock.Of("incidents"), id, incidents?.Basics.Name, purpose)
    {
        ChoiceRow status = new(
            [new("open", AppTexts.BuilderStatusOpen.Format()), new("any", AppTexts.BuilderStatusAny.Format())],
            incidents?.OpenOnly is false ? "any" : "open",
            AppTexts.BuilderStatus.Format());

        // Any time is for open incidents: a change of status offers it or takes it away, the widest
        // window in its place, before the step says it changed.
        status.Changed += (_, _) => Window = WindowRow(status.Value == "any" && Window.Value == AnyTime ? HuntWindows.Name(HuntWindow.LastMonth) : Window.Value);
        Status = Watched(status);
        Window = WindowRow(incidents?.AnyTime is true ? AnyTime : HuntWindows.Name(incidents?.Window ?? HuntWindow.LastDay));
        TimeOf = Watched(new ChoiceRow(
            [new("created", AppTexts.BuilderTimeCreated.Format()), new("updated", AppTexts.BuilderTimeUpdated.Format())],
            incidents?.ByUpdated is true ? "updated" : "created",
            AppTexts.BuilderTimeOf.Format()));
        Owner = Watched(new ChoiceRow(
            [new("anyone", AppTexts.BuilderOwnerAnyone.Format()), new("unassigned", AppTexts.BuilderOwnerUnassigned.Format()), new("me", AppTexts.BuilderOwnerMe.Format())],
            RunbookJson.OwnerName(incidents?.Owner ?? IncidentOwner.Anyone) ?? "anyone",
            AppTexts.BuilderOwner.Format()));
        Sources = new ToggleRow(
            new ToggleChoice(string.Empty, AppTexts.BuilderSourcesAny.Format()),
            [.. IncidentSources.FileWords.Select(word => new ToggleChoice(word, IncidentSources.Name(IncidentSources.FromWord(word) ?? word)))],
            incidents?.Sources ?? [],
            AppTexts.BuilderSources.Format());
        Sources.Changed += (_, _) => Touch();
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
        Expect = Watched(new ChoiceRow(Expects(), incidents is null ? "none" : RunbookJson.ExpectName(incidents.Expect) ?? "any", AppTexts.BuilderExpect.Format()));
    }

    /// <summary>The window it reads: Any time among them while it reads open incidents.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasTimeOf))]
    public partial ChoiceRow Window { get; private set; }

    /// <summary>Which time the window is on: when each incident was created, or last updated.</summary>
    public ChoiceRow TimeOf { get; }

    /// <summary>Whether the window is on a time, so that which time is asked: not at any time.</summary>
    public bool HasTimeOf => Window.Value != AnyTime;

    /// <summary>The least severity it reads.</summary>
    public ChoiceRow Severity { get; }

    /// <summary>Open incidents or all.</summary>
    public ChoiceRow Status { get; }

    /// <summary>Whose incidents it reads: anyone's, those with no owner, or the signed-in user's.</summary>
    public ChoiceRow Owner { get; }

    /// <summary>The services it reads from, after Any for every one.</summary>
    public ToggleRow Sources { get; }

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
            string? whose = Owner.Value switch
            {
                "unassigned" => AppTexts.BuilderOwnedUnassigned.Format(),
                "me" => AppTexts.BuilderOwnedMe.Format(),
                _ => null,
            };
            string when = (Window.Value, TimeOf.Value) switch
            {
                (AnyTime, _) => AppTexts.BuilderOverAny.Format(),
                (_, "updated") => AppTexts.BuilderOverUpdated.Format(new TextValue("window", Window.Choices.FirstOrDefault(choice => choice.IsChosen)?.Text ?? Window.Value)),
                _ => Over(Window),
            };
            return Joined(
                AppTexts.BuilderIncidentsSummary.Format(new TextValue("which", which), new TextValue("severity", severity)),
                whose,
                Sources.Texts.Count > 0 ? AppTexts.BuilderSourcesFrom.Format(new TextValue("sources", string.Join(", ", Sources.Texts))) : null,
                when,
                ExpectWords(Expect.Value));
        }
    }

    /// <inheritdoc />
    protected override StepSettings Settings(StepBasics basics) => new IncidentsStepSettings(
        basics,
        Window.Value == AnyTime ? HuntWindow.LastMonth : HuntWindows.FromName(Window.Value),
        Severity.Value.Length > 0 ? Severity.Value : null,
        Status.Value == "open",
        ExpectOf(Expect.Value))
    {
        AnyTime = Window.Value == AnyTime,
        ByUpdated = Window.Value != AnyTime && TimeOf.Value == "updated",
        Owner = Owner.Value switch
        {
            "unassigned" => IncidentOwner.Unassigned,
            "me" => IncidentOwner.Me,
            _ => IncidentOwner.Anyone,
        },
        Sources = Sources.Values,
    };

    // The window's chips: Any time after the rest while it reads open incidents. Choosing it hides
    // which time the window is on.
    private ChoiceRow WindowRow(string chosen)
    {
        IEnumerable<BuilderChoice> offered = Status.Value == "open" ? [.. Windows(), new BuilderChoice(AnyTime, AppTexts.BuilderAnyTime.Format())] : Windows();
        ChoiceRow row = Watched(new ChoiceRow(offered, chosen, AppTexts.BuilderWindow.Format()));
        row.Changed += (_, _) => OnPropertyChanged(nameof(HasTimeOf));
        return row;
    }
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
        Source = Watched(new ChoiceRow(
            [new("endpoint", AppTexts.BuilderAlertSourceEndpoint.Format()), new("all", AppTexts.BuilderAlertSourceAll.Format())],
            alerts?.Source == AlertSource.All ? "all" : "endpoint",
            AppTexts.BuilderAlertSource.Format()));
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

    /// <summary>Where it reads alerts from: Defender for Endpoint, or every service.</summary>
    public ChoiceRow Source { get; }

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
                Source.Value == "all" ? AppTexts.BuilderAlertsAllServices.Format() : null,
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
        ExpectOf(Expect.Value))
    {
        Source = Source.Value == "all" ? AlertSource.All : AlertSource.Endpoint,
    };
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

/// <summary>A step that checks Defender XDR's cases: the open ones overdue or due within a day, those nobody owns, or every one.</summary>
public sealed class CasesStepViewModel : BuilderStepViewModel
{
    /// <summary>Makes the step: a new one lists open cases overdue or due within a day.</summary>
    /// <param name="id">Its id.</param>
    /// <param name="cases">The step as written, or null for a new step.</param>
    /// <param name="purpose">What it is for, as written, or null.</param>
    public CasesStepViewModel(string id, CasesStepSettings? cases = null, string? purpose = null)
        : base(StepBlock.Of("cases"), id, cases?.Basics.Name, purpose) =>
        Show = Watched(new ChoiceRow(
            [
                new("sla", AppTexts.BuilderCasesSla.Format()),
                new("unassigned", AppTexts.BuilderCasesUnassigned.Format()),
                new("open", AppTexts.BuilderCasesOpen.Format()),
            ],
            (cases?.Show ?? CaseFilter.Overdue) switch
            {
                CaseFilter.Unassigned => "unassigned",
                CaseFilter.AllOpen => "open",
                CaseFilter.Overdue or _ => "sla",
            },
            AppTexts.BuilderCasesShow.Format()));

    /// <summary>Which open cases it lists.</summary>
    public ChoiceRow Show { get; }

    /// <inheritdoc />
    public override string Summary => (Show.Value switch
    {
        "unassigned" => AppTexts.BuilderCasesSummaryUnassigned,
        "open" => AppTexts.BuilderCasesSummaryOpen,
        _ => AppTexts.BuilderCasesSummarySla,
    }).Format();

    /// <inheritdoc />
    protected override StepSettings Settings(StepBasics basics) => new CasesStepSettings(basics, Show.Value switch
    {
        "unassigned" => CaseFilter.Unassigned,
        "open" => CaseFilter.AllOpen,
        _ => CaseFilter.Overdue,
    });
}

/// <summary>
/// A step that pivots on indicators: IP addresses, file hashes or users, from one of the runbook's
/// inputs of the type, picked from those it has, and from columns of earlier steps, chosen as a
/// hunt's are.
/// </summary>
public sealed partial class PivotStepViewModel : BuilderStepViewModel, IRunInputStep
{
    private IReadOnlyList<RunInput> inputs = [];

    // A new step takes the runbook's first input of its type, until the person chooses.
    private bool fresh;

    /// <summary>Makes the step: a new one searches IP addresses over the last 7 days, from the runbook's first IP address input.</summary>
    /// <param name="id">Its id.</param>
    /// <param name="pivot">The step as written, or null for a new step.</param>
    /// <param name="purpose">What it is for, as written, or null.</param>
    public PivotStepViewModel(string id, PivotStepSettings? pivot = null, string? purpose = null)
        : base(StepBlock.Of("pivot"), id, pivot?.Basics.Name, purpose)
    {
        fresh = pivot is null;
        Type = new ChoiceRow(
            [
                new("ip", AppTexts.PivotKindIp.Format()),
                new("hash", AppTexts.PivotKindHash.Format()),
                new("user", AppTexts.PivotKindUser.Format()),
            ],
            TypeName(pivot?.Type ?? PivotKind.Ip),
            AppTexts.PivotKindLabel.Format());

        // Another type offers its own inputs: the one chosen stays only while it is of the type.
        Type.Changed += (_, _) => Indicators = IndicatorsRow(Offers(Indicators.Value) ? Indicators.Value : FirstOfType() ?? string.Empty);
        Watched(Type);
        Indicators = IndicatorsRow(pivot?.Input ?? string.Empty);
        Window = Watched(new ChoiceRow(Windows(), HuntWindows.Name(pivot?.Window ?? HuntWindow.LastWeek), AppTexts.BuilderWindow.Format()));
        EarlierColumns = new StepUsesViewModel(pivot?.Uses, AppTexts.BuilderPivotUsesTip.Format());
        EarlierColumns.Changed += (_, _) => Touch();
    }

    /// <summary>What it searches: IP addresses, file hashes or users.</summary>
    public ChoiceRow Type { get; }

    /// <summary>The runbook's input it searches, picked from those of its type, after None.</summary>
    [ObservableProperty]
    public partial ChoiceRow Indicators { get; private set; }

    /// <summary>The columns of earlier steps whose values it searches.</summary>
    public StepUsesViewModel EarlierColumns { get; }

    /// <summary>How far back it searches.</summary>
    public ChoiceRow Window { get; }

    /// <inheritdoc />
    public IEnumerable<string> UseNames => EarlierColumns.Uses.Select(use => use.Use.Name);

    /// <inheritdoc />
    public override string Summary
    {
        get
        {
            string[] sources = [.. Indicators.Value.Length > 0 ? [RunText.Placeholder(Indicators.Value)] : Array.Empty<string>(), .. UseNames];
            return Joined(
                Type.Choices.FirstOrDefault(choice => choice.IsChosen)?.Text,
                sources.Length > 0 ? AppTexts.BuilderPivotFrom.Format(new TextValue("sources", string.Join(", ", sources))) : null,
                Over(Window));
        }
    }

    /// <inheritdoc />
    public void Offer(IReadOnlyList<RunInput> inputs)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        EarlierColumns.Ask([.. inputs.Select(input => input.Name)]);
        if (inputs.SequenceEqual(this.inputs))
        {
            return;
        }

        this.inputs = [.. inputs];
        string chosen = fresh && Indicators.Value.Length == 0 ? FirstOfType() ?? string.Empty : Indicators.Value;
        fresh = fresh && chosen.Length == 0;
        Indicators = IndicatorsRow(chosen);
    }

    /// <inheritdoc />
    public override string? Problem() =>
        EarlierColumns.Strays ? Numbered(AppTexts.BuilderProblemUse)
        : Indicators.Value.Length > 0 && !Offers(Indicators.Value)
            ? AppTexts.BuilderProblemPivotInput.Format(new TextValue("number", Number), new TextValue("placeholder", RunText.Placeholder(Indicators.Value)))
        : Indicators.Value.Length == 0 && EarlierColumns.Uses.Count == 0 ? Numbered(AppTexts.BuilderProblemPivotNothing)
        : null;

    /// <inheritdoc />
    protected override StepSettings Settings(StepBasics basics)
    {
        ArgumentNullException.ThrowIfNull(basics);

        // It waits for each step it is given a column of, as a hunt does.
        IReadOnlyList<HuntUse>? uses = EarlierColumns.Value;
        List<string> after = [.. basics.After];
        after.AddRange((uses ?? []).Select(use => use.Step).Where(step => !after.Contains(step, StringComparer.Ordinal)).Distinct(StringComparer.Ordinal));
        return new PivotStepSettings(basics with { After = after }, TypeOf(Type.Value), Indicators.Value.Length > 0 ? Indicators.Value : null, HuntWindows.FromName(Window.Value), uses);
    }

    /// <inheritdoc />
    protected override void Offered() => EarlierColumns.Offer(Earlier);

    private static string TypeName(PivotKind type) => type switch
    {
        PivotKind.Hash => "hash",
        PivotKind.User => "user",
        PivotKind.Ip or _ => "ip",
    };

    private static PivotKind TypeOf(string name) => name switch
    {
        "hash" => PivotKind.Hash,
        "user" => PivotKind.User,
        _ => PivotKind.Ip,
    };

    // Whether an input is the runbook's, of the type searched.
    private bool Offers(string name) => inputs.Any(input => input.Name == name && input.Kind == RunbookSettings.InputKindOf(TypeOf(Type.Value)));

    private string? FirstOfType() => inputs.FirstOrDefault(input => input.Kind == RunbookSettings.InputKindOf(TypeOf(Type.Value)))?.Name;

    // None, then the runbook's inputs of the type; one held that is not among them keeps a chip of its own, which Problem names.
    private ChoiceRow IndicatorsRow(string chosen)
    {
        RunInputKind kind = RunbookSettings.InputKindOf(TypeOf(Type.Value));
        ChoiceRow row = Watched(new ChoiceRow(
            [
                new(string.Empty, AppTexts.BuilderInputNone.Format()),
                .. inputs.Where(input => input.Kind == kind).Select(input => new BuilderChoice(input.Name, AppTexts.BuilderFromInput.Format(new TextValue("name", input.Name)))),
            ],
            chosen,
            AppTexts.PivotIndicatorsLabel.Format(),
            name => AppTexts.BuilderFromInput.Format(new TextValue("name", name))));
        row.Changed += (_, _) => fresh = false;
        return row;
    }
}

/// <summary>
/// A step that checks named devices as the Device checks page does: the runbook's device inputs,
/// picked, device names the runbook file gives, and columns of earlier steps, chosen as a hunt's
/// are; the checks are the page's, all of them unless some are chosen.
/// </summary>
public sealed partial class DeviceChecksStepViewModel : BuilderStepViewModel, IRunInputStep
{
    // The device names the runbook file gives: kept as chips, as there is no list of the tenant's devices to pick from.
    private readonly IReadOnlyList<string> named;
    private IReadOnlyList<RunInput> inputs = [];

    // A new step checks the runbook's first device input, until the person chooses.
    private bool fresh;

    /// <summary>Makes the step: a new one makes every check on the runbook's first device input.</summary>
    /// <param name="id">Its id.</param>
    /// <param name="check">The step as written, or null for a new step.</param>
    /// <param name="purpose">What it is for, as written, or null.</param>
    public DeviceChecksStepViewModel(string id, DeviceChecksStepSettings? check = null, string? purpose = null)
        : base(StepBlock.Of("device-checks"), id, check?.Basics.Name, purpose)
    {
        fresh = check is null;
        named = [.. (check?.Devices ?? []).Where(device => RunbookSettings.InputOf(device) is null)];
        Devices = DevicesRow(check?.Devices ?? []);
        Checks = new ToggleRow(
            new ToggleChoice(string.Empty, AppTexts.BuilderDeviceChecksAll.Format()),
            [.. DeviceChecksStep.CheckKeys.Select(key => new ToggleChoice(key, DeviceChecksStep.Labels([key])[0]))],
            check?.Checks ?? [],
            AppTexts.BuilderDeviceChecksChecks.Format());
        Checks.Changed += (_, _) => Touch();
        EarlierColumns = new StepUsesViewModel(check?.Uses, AppTexts.BuilderDeviceChecksUsesTip.Format());
        EarlierColumns.Changed += (_, _) => Touch();
    }

    /// <summary>The devices it checks, after None: the runbook's device inputs, and the names its file gives.</summary>
    [ObservableProperty]
    public partial ToggleRow Devices { get; private set; }

    /// <summary>The checks it makes, after All.</summary>
    public ToggleRow Checks { get; }

    /// <summary>The columns of earlier steps whose values are devices it checks.</summary>
    public StepUsesViewModel EarlierColumns { get; }

    /// <inheritdoc />
    public IEnumerable<string> UseNames => EarlierColumns.Uses.Select(use => use.Use.Name);

    /// <inheritdoc />
    public override string Summary
    {
        get
        {
            string[] sources = [.. Devices.Values, .. UseNames];
            return Joined(
                Checks.Texts.Count > 0 ? string.Join(", ", Checks.Texts) : AppTexts.BuilderDeviceChecksAllChecks.Format(),
                sources.Length > 0 ? AppTexts.BuilderDeviceChecksOf.Format(new TextValue("sources", string.Join(", ", sources))) : null);
        }
    }

    /// <inheritdoc />
    public void Offer(IReadOnlyList<RunInput> inputs)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        EarlierColumns.Ask([.. inputs.Select(input => input.Name)]);
        if (inputs.SequenceEqual(this.inputs))
        {
            return;
        }

        this.inputs = [.. inputs];
        IReadOnlyList<string> on = Devices.Values;
        if (fresh && on.Count == 0 && inputs.FirstOrDefault(input => input.Kind == RunInputKind.Device) is { } first)
        {
            on = [RunText.Placeholder(first.Name)];
            fresh = false;
        }

        Devices = DevicesRow(on);
    }

    /// <inheritdoc />
    public override string? Problem() =>
        EarlierColumns.Strays ? Numbered(AppTexts.BuilderProblemUse)
        : Devices.Values.FirstOrDefault(value => RunbookSettings.InputOf(value) is { } name && !inputs.Any(input => input.Name == name && input.Kind == RunInputKind.Device)) is { } missing
            ? AppTexts.BuilderProblemDeviceInput.Format(new TextValue("number", Number), new TextValue("placeholder", missing))
        : Devices.Values.Count == 0 && EarlierColumns.Uses.Count == 0 ? Numbered(AppTexts.BuilderProblemDevicesNothing)
        : null;

    /// <inheritdoc />
    protected override StepSettings Settings(StepBasics basics)
    {
        ArgumentNullException.ThrowIfNull(basics);

        // It waits for each step it is given a column of, as a hunt does.
        IReadOnlyList<HuntUse>? uses = EarlierColumns.Value;
        List<string> after = [.. basics.After];
        after.AddRange((uses ?? []).Select(use => use.Step).Where(step => !after.Contains(step, StringComparer.Ordinal)).Distinct(StringComparer.Ordinal));
        return new DeviceChecksStepSettings(basics with { After = after }, Devices.Values.Count > 0 ? Devices.Values : null, Checks.Values.Count > 0 ? Checks.Values : null, uses);
    }

    /// <inheritdoc />
    protected override void Offered() => EarlierColumns.Offer(Earlier);

    // None; then what is on, in its order; then the runbook's other device inputs and the names the
    // file gave, off. An input the runbook no longer has keeps its chip while it is on, which Problem names.
    private ToggleRow DevicesRow(IReadOnlyList<string> on)
    {
        string[] placeholders = [.. inputs.Where(input => input.Kind == RunInputKind.Device).Select(input => RunText.Placeholder(input.Name))];
        ToggleRow row = new(
            new ToggleChoice(string.Empty, AppTexts.BuilderInputNone.Format()),
            [.. on.Concat(placeholders).Concat(named).Distinct(StringComparer.Ordinal).Select(value => new ToggleChoice(value, Shown(value)))],
            on,
            AppTexts.BuilderDeviceChecksDevices.Format());
        row.Changed += (_, _) =>
        {
            fresh = false;
            Touch();
        };
        return row;
    }

    // A device as its chip says it: an input by its name, entered at Run; a name as it is.
    private static string Shown(string value) =>
        RunbookSettings.InputOf(value) is { } name ? AppTexts.BuilderFromInput.Format(new TextValue("name", name)) : value;
}

/// <summary>A step that reads one incident, its ID given at Run by one of the runbook's Incident inputs, picked and never typed.</summary>
public sealed partial class IncidentReadStepViewModel : BuilderStepViewModel
{
    private string[] offeredInputs = [];

    /// <summary>Makes the step: a new one takes the runbook's first Incident input, once it is told them.</summary>
    /// <param name="id">Its id.</param>
    /// <param name="read">The step as written, or null for a new step.</param>
    /// <param name="purpose">What it is for, as written, or null.</param>
    public IncidentReadStepViewModel(string id, IncidentReadStepSettings? read = null, string? purpose = null)
        : base(StepBlock.Of("incident"), id, read?.Basics.Name, purpose) =>
        IncidentInput = InputRow(read?.Input ?? string.Empty);

    /// <summary>The chips for the runbook's Incident inputs, the one it takes the ID from chosen.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Input), nameof(HasInputs), nameof(NeedsInput))]
    public partial ChoiceRow IncidentInput { get; private set; }

    /// <summary>The name of the Incident input it takes the incident's ID from; empty while it has none.</summary>
    public string Input => IncidentInput.Value;

    /// <summary>Whether the runbook asks for an Incident input to take the ID from.</summary>
    public bool HasInputs => offeredInputs.Length > 0;

    /// <summary>Whether the runbook asks for no Incident input: the card says so, and offers to add one.</summary>
    public bool NeedsInput => !HasInputs;

    /// <summary>
    /// Tells it what its runbook asks for at Run: it offers the Incident inputs, and takes the first
    /// when it had none, or the one it had is gone. The builder page tells it as the runbook changes.
    /// </summary>
    /// <param name="inputs">What the runbook asks for, in order.</param>
    public void Ask(IReadOnlyList<RunInput> inputs)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        string[] names = [.. inputs.Where(input => input.Kind == RunInputKind.Incident).Select(input => input.Name)];
        if (names.SequenceEqual(offeredInputs, StringComparer.Ordinal))
        {
            return;
        }

        offeredInputs = names;
        IncidentInput = InputRow(names.Contains(Input, StringComparer.Ordinal) ? Input : names.FirstOrDefault() ?? string.Empty);
        OnPropertyChanged(nameof(Summary));
        OnPropertyChanged(nameof(HeaderName));
    }

    /// <inheritdoc />
    public override string Summary => Input.Length > 0
        ? AppTexts.BuilderIncidentSummary.Format(new TextValue("input", RunText.Placeholder(Input)))
        : AppTexts.BuilderIncidentNoInput.Format();

    /// <inheritdoc />
    public override string? Problem() => Input.Length > 0 ? null : Numbered(AppTexts.BuilderProblemIncident);

    /// <inheritdoc />
    protected override StepSettings Settings(StepBasics basics) => new IncidentReadStepSettings(basics, Input);

    // Each Incident input as the file writes it, {incident}. A name the runbook doesn't ask for is
    // offered only until the step is told the runbook's inputs.
    private ChoiceRow InputRow(string chosen) =>
        Watched(new ChoiceRow([.. offeredInputs.Select(name => new BuilderChoice(name, RunText.Placeholder(name)))], chosen, AppTexts.BuilderIncidentInput.Format(), RunText.Placeholder));
}

/// <summary>A step that lists the custom detection rules that are off: a detection rules check.</summary>
public sealed class DetectionsStepViewModel : BuilderStepViewModel
{
    /// <summary>Makes the step: a new one lists the rules Defender turned off itself.</summary>
    /// <param name="id">Its id.</param>
    /// <param name="detections">The step as written, or null for a new step.</param>
    /// <param name="purpose">What it is for, as written, or null.</param>
    public DetectionsStepViewModel(string id, DetectionsStepSettings? detections = null, string? purpose = null)
        : base(StepBlock.Of("detections"), id, detections?.Basics.Name, purpose) =>
        Status = Watched(new ChoiceRow(
            [
                new("auto-disabled", AppTexts.DetectionsStatusAuto.Format()),
                new("disabled", AppTexts.DetectionsStatusDisabled.Format()),
                new("any", AppTexts.BuilderDetectionsBoth.Format()),
            ],
            detections?.Status ?? "auto-disabled",
            AppTexts.BuilderStatus.Format()));

    /// <summary>Which rules it lists: auto-disabled, disabled, or both.</summary>
    public ChoiceRow Status { get; }

    /// <inheritdoc />
    public override string Summary => (Status.Value switch
    {
        "disabled" => AppTexts.BuilderDetectionsDisabledSummary,
        "any" => AppTexts.BuilderDetectionsBothSummary,
        _ => AppTexts.BuilderDetectionsAutoSummary,
    }).Format();

    /// <inheritdoc />
    protected override StepSettings Settings(StepBasics basics) => new DetectionsStepSettings(basics, Status.Value);
}

/// <summary>A step that lists the Conditional Access policies created or modified over a window: a Conditional Access check.</summary>
public sealed class ConditionalAccessStepViewModel : BuilderStepViewModel
{
    /// <summary>Makes the step: a new one lists the policies in any state changed over the last 7 days.</summary>
    /// <param name="id">Its id.</param>
    /// <param name="access">The step as written, or null for a new step.</param>
    /// <param name="purpose">What it is for, as written, or null.</param>
    public ConditionalAccessStepViewModel(string id, ConditionalAccessStepSettings? access = null, string? purpose = null)
        : base(StepBlock.Of("conditional-access"), id, access?.Basics.Name, purpose)
    {
        Window = Watched(new ChoiceRow(Windows(), HuntWindows.Name(access?.Window ?? HuntWindow.LastWeek), AppTexts.BuilderWindow.Format()));
        State = Watched(new ChoiceRow(
            [
                new("any", AppTexts.CaStateAll.Format()),
                new("enabled", AppTexts.CaStateOn.Format()),
                new("report-only", AppTexts.CaStateReport.Format()),
                new("disabled", AppTexts.CaStateOff.Format()),
            ],
            access?.State ?? "any",
            AppTexts.BuilderCaState.Format()));
    }

    /// <summary>How far back a change is listed.</summary>
    public ChoiceRow Window { get; }

    /// <summary>Which policies it lists: on, report-only, off, or all.</summary>
    public ChoiceRow State { get; }

    /// <inheritdoc />
    public override string Summary => Joined(
        (State.Value switch
        {
            "enabled" => AppTexts.BuilderCaSummaryOn,
            "report-only" => AppTexts.BuilderCaSummaryReport,
            "disabled" => AppTexts.BuilderCaSummaryOff,
            _ => AppTexts.BuilderCaSummary,
        }).Format(),
        Over(Window));

    /// <inheritdoc />
    protected override StepSettings Settings(StepBasics basics) => new ConditionalAccessStepSettings(basics, HuntWindows.FromName(Window.Value), State.Value);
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

/// <summary>A check a person makes by hand: the team's instructions, and a page that helps with it, when there is one.</summary>
public sealed partial class ManualStepViewModel : BuilderStepViewModel
{
    /// <summary>Makes the step: a new one has no instructions yet, and no link.</summary>
    /// <param name="id">Its id.</param>
    /// <param name="manual">The step as written, or null for a new step.</param>
    /// <param name="purpose">What it is for, as written, or null.</param>
    public ManualStepViewModel(string id, ManualStepSettings? manual = null, string? purpose = null)
        : base(StepBlock.Of("manual"), id, manual?.Basics.Name, purpose)
    {
        Instructions = manual?.Instructions ?? string.Empty;
        Link = manual?.Link?.AbsoluteUri ?? string.Empty;
    }

    /// <summary>What the person is to do, in the team's own words: lines of text, shown on the step's panel when it runs.</summary>
    [ObservableProperty]
    public partial string Instructions { get; set; }

    /// <summary>A page that helps with the check, an https address, opened from the step's panel; empty for none.</summary>
    [ObservableProperty]
    public partial string Link { get; set; }

    /// <inheritdoc />
    public override string Summary => FirstLine(Instructions) is { Length: > 0 } first ? first : AppTexts.BuilderManualNoInstructions.Format();

    /// <inheritdoc />
    public override string? Problem() =>
        string.IsNullOrWhiteSpace(Instructions) ? Numbered(AppTexts.BuilderProblemInstructions)
        : !ManualStep.IsInstructions(Instructions) ? Numbered(AppTexts.BuilderProblemInstructionsText)
        : Link.Trim().Length > 0 && ManualStep.LinkFrom(Link) is null ? Numbered(AppTexts.BuilderProblemLink)
        : null;

    /// <inheritdoc />
    protected override StepSettings Settings(StepBasics basics) =>
        new ManualStepSettings(basics, Instructions.ReplaceLineEndings("\n"), ManualStep.LinkFrom(Link));

    // The first line of the instructions with something in it, for the card's line.
    private static string FirstLine(string text) => text.ReplaceLineEndings("\n").Split('\n').Select(line => line.Trim()).FirstOrDefault(line => line.Length > 0) ?? string.Empty;

    partial void OnInstructionsChanged(string value) => Touch();

    partial void OnLinkChanged(string value) => Touch();
}

/// <summary>A step that comments on a Jira issue: the person's own text, then what the checks before it found.</summary>
public sealed partial class JiraRecordStepViewModel : BuilderStepViewModel, IRunTextStep
{
    // What the runbook asks for at Run, which the comment may name: the builder page says.
    private IReadOnlyList<string> asked = [];

    /// <summary>Makes the step.</summary>
    /// <param name="id">Its id.</param>
    /// <param name="issue">The issue key as written, or null for a new step.</param>
    /// <param name="name">Its own name, or null.</param>
    /// <param name="purpose">What it is for, as written, or null.</param>
    /// <param name="comment">The person's comment as written, or null for none.</param>
    /// <param name="results">Whether the check results go in the comment.</param>
    public JiraRecordStepViewModel(string id, string? issue = null, string? name = null, string? purpose = null, string? comment = null, bool results = true)
        : base(StepBlock.Of("jira"), id, name, purpose)
    {
        Issue = issue ?? string.Empty;
        Comment = comment ?? string.Empty;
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
        Results = Watched(Included(results));
    }

    /// <summary>The issue, picked from the open issues.</summary>
    public PickField IssueField { get; }

    /// <summary>The issue's key.</summary>
    [ObservableProperty]
    public partial string Issue { get; set; }

    /// <summary>The person's own text, above the results; may name the runbook's inputs, {date} and {runbook}.</summary>
    [ObservableProperty]
    public partial string Comment { get; set; }

    /// <summary>Whether the check results go in the comment: include, or omit.</summary>
    public ChoiceRow Results { get; }

    /// <summary>The placeholders the comment can use, said under it while the runbook has inputs.</summary>
    public string PlaceholdersText => JiraStepText.Placeholders(asked);

    /// <summary>Whether the runbook has inputs, so the placeholders are said.</summary>
    public bool HasPlaceholders => asked.Count > 0;

    /// <inheritdoc />
    public override string Summary => Issue.Trim() is { Length: > 0 } issue
        ? AppTexts.BuilderJiraSummary.Format(new TextValue("issue", issue))
        : AppTexts.BuilderJiraNoIssue.Format();

    /// <summary>The chips for whether the check results go in, the one chosen as given.</summary>
    /// <param name="results">Whether they do.</param>
    /// <returns>The row.</returns>
    internal static ChoiceRow Included(bool results) => new(
        [new("include", AppTexts.BuilderResultsInclude.Format()), new("omit", AppTexts.BuilderResultsOmit.Format())],
        results ? "include" : "omit",
        AppTexts.BuilderResults.Format());

    /// <inheritdoc />
    public void Ask(string runbook, IReadOnlyList<RunInput> inputs)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        IEnumerable<string> names = inputs.Select(input => input.Name);
        if (!names.SequenceEqual(asked, StringComparer.Ordinal))
        {
            asked = [.. names];
            OnPropertyChanged(nameof(PlaceholdersText));
            OnPropertyChanged(nameof(HasPlaceholders));
        }
    }

    /// <inheritdoc />
    public override string? Problem()
    {
        try
        {
            _ = IssueKeys.Require(Issue);
        }
        catch (InputException)
        {
            return Numbered(AppTexts.BuilderProblemIssue);
        }

        if (string.IsNullOrWhiteSpace(Comment) && Results.Value == "omit")
        {
            return Numbered(AppTexts.BuilderProblemComment);
        }

        return JiraStepText.Shape(Number, AppTexts.BuilderComment, Comment) ?? JiraStepText.Unknown(Number, AppTexts.BuilderComment, Comment, asked);
    }

    /// <inheritdoc />
    protected override StepSettings Settings(StepBasics basics) => new JiraStepSettings(basics, Issue.Trim().ToUpperInvariant())
    {
        Comment = JiraStepText.Kept(Comment),
        Results = Results.Value == "include",
    };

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

    partial void OnCommentChanged(string value) => Touch();
}

/// <summary>A step that raises a Jira issue: the person's own summary and description, then what the checks before it found.</summary>
public sealed partial class JiraIssueStepViewModel : BuilderStepViewModel, IRunTextStep
{
    private const int MostLabels = 10;
    private const int LongestType = 60;

    // The profile's lists, once the builder gives them: a project picked asks them for its issue
    // types, its people who can be assigned, and each type's priorities.
    private BuilderLists? lists;

    // Whether the issue type follows the project: for a step just added, whose Task nobody chose,
    // and once the person picks a project here. A step read from a runbook keeps the type it was
    // written with, and says so when its project has no such type.
    private bool follows;

    // The runbook's name and what it asks for at Run: the builder page says. The summary, one line,
    // may name all of it but a note.
    private string runbook = string.Empty;
    private IReadOnlyList<string> asked = [];
    private IReadOnlyList<string> oneLine = [];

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
        IssueSummary = raise?.Summary ?? string.Empty;
        IssueDescription = raise?.Description ?? string.Empty;
        Priority = raise?.Priority ?? string.Empty;
        Assignee = raise?.Assignee ?? string.Empty;
        AssigneeName = raise?.AssigneeName;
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
        Results = Watched(JiraRecordStepViewModel.Included(raise?.Results ?? true));
        Once = Watched(new ChoiceRow(
            [new("day", AppTexts.BuilderOncePerDay.Format()), new("open", AppTexts.BuilderOnceWhileOpen.Format())],
            raise?.Once == JiraOnce.WhileOpen ? "open" : "day",
            AppTexts.BuilderCreate.Format()));
        Once.Changed += (_, _) => OnPropertyChanged(nameof(SummaryPreview));

        // Project default first, which sends no priority; its detail is the project's, once read.
        PriorityField = Picked(new PickField(
            "BuilderJiraPriority",
            AppTexts.BuilderPriority.Format(),
            [ProjectDefault(null)],
            option => string.Equals(option.Value, Priority.Trim(), StringComparison.OrdinalIgnoreCase),
            () => Priority.Trim(),
            option => Priority = option.Value,
            new PickWords(AppTexts.BuilderPickPriorityMissing, AppTexts.BuilderPickPrioritiesNone, AppTexts.BuilderPickPrioritiesNoType, AppTexts.BuilderPickPriorityPrompt)));
        PriorityField.ListRead += (_, _) => PrioritiesRead();

        // Automatic first, which sends no assignee; a person is kept by their account ID, and
        // shown by the name kept with it until the list is read.
        AssigneeField = Picked(new PickField(
            "BuilderJiraAssignee",
            AppTexts.BuilderAssignee.Format(),
            [
                new PickOption(string.Empty, AppTexts.BuilderPickAutomatic.Format(), AppTexts.BuilderPickAutomaticDetail.Format()),
                new PickOption(JiraNewIssue.Nobody, AppTexts.BuilderPickUnassigned.Format(), string.Empty),
                new PickOption(JiraNewIssue.Myself, AppTexts.BuilderPickMe.Format(), AppTexts.BuilderPickMeDetail.Format()),
            ],
            option => string.Equals(option.Value, Assignee, StringComparison.Ordinal),
            () => AssigneeName is { Length: > 0 } known ? known : Assignee,
            option =>
            {
                AssigneeName = option.Item is JiraPerson ? option.Text : null;
                Assignee = option.Value;
            },
            new PickWords(AppTexts.BuilderPickAssigneeMissing, AppTexts.BuilderPickAssigneesNone, AppTexts.BuilderPickTypesNoProject, AppTexts.BuilderPickAssigneePrompt)));
        AssigneeField.ListRead += (_, _) => Recheck();
    }

    /// <summary>The project, picked from those the account can see.</summary>
    public PickField ProjectField { get; }

    /// <summary>The issue type, picked from those the project offers.</summary>
    public PickField TypeField { get; }

    /// <summary>The priority, picked from those the issue type takes, after Project default.</summary>
    public PickField PriorityField { get; }

    /// <summary>The assignee, picked from those who can be assigned the project's issues, after Automatic, Unassigned and Me.</summary>
    public PickField AssigneeField { get; }

    /// <summary>The project's key.</summary>
    [ObservableProperty]
    public partial string Project { get; set; }

    /// <summary>The kind of issue, as the project names it.</summary>
    [ObservableProperty]
    public partial string Type { get; set; }

    /// <summary>Labels it gets besides the app's own, apart by spaces.</summary>
    [ObservableProperty]
    public partial string Labels { get; set; }

    /// <summary>The summary as written, which may name the runbook's inputs, {date} and {runbook}; empty for the runbook's name.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SummaryPreview), nameof(HasSummaryPreview))]
    public partial string IssueSummary { get; set; }

    /// <summary>The person's own description, above the results; it may name the same as the summary.</summary>
    [ObservableProperty]
    public partial string IssueDescription { get; set; }

    /// <summary>The priority's name; empty for the project's default.</summary>
    [ObservableProperty]
    public partial string Priority { get; set; }

    /// <summary>me, unassigned, or a person's account ID; empty for the project's default.</summary>
    [ObservableProperty]
    public partial string Assignee { get; set; }

    /// <summary>The name of the person the account ID is, when known; kept in the file for the builder to show.</summary>
    public string? AssigneeName { get; private set; }

    /// <summary>Whether the check results go in the description: include, or omit.</summary>
    public ChoiceRow Results { get; }

    /// <summary>When the issue is created: once a day, or only if none is open.</summary>
    public ChoiceRow Once { get; }

    /// <summary>What the summary box says while it is empty: the runbook's name, which an empty summary sends, while it has one.</summary>
    public string SummaryHint => runbook.Length > 0 ? runbook : AppTexts.BuilderJiraTextHint.Format();

    /// <summary>The summary as it will be created, dated today, each input as its placeholder.</summary>
    public string SummaryPreview
    {
        get
        {
            // Without the lists there is no clock to date it by: the day is shown as its placeholder.
            string day = lists is null ? RunText.Placeholder(RunText.DateName) : lists.Clock.GetUtcNow().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            Dictionary<string, string> values = new(StringComparer.Ordinal) { [RunText.DateName] = day, [RunText.RunbookName] = runbook };
            foreach (string input in oneLine)
            {
                values[input] = RunText.Placeholder(input);
            }

            JiraOnce once = Once.Value == "open" ? JiraOnce.WhileOpen : JiraOnce.PerDay;
            return AppTexts.BuilderJiraPreview.Format(new TextValue("summary", JiraIssueStep.SummaryOf(runbook, IssueSummary, oneLine, values, day, once)));
        }
    }

    /// <summary>Whether there is a summary to preview: one written, or the runbook's name.</summary>
    public bool HasSummaryPreview => runbook.Length > 0 || !string.IsNullOrWhiteSpace(IssueSummary);

    /// <summary>The placeholders the summary and description can use, said under the description while the runbook has inputs.</summary>
    public string PlaceholdersText => JiraStepText.Placeholders(asked);

    /// <summary>Whether the runbook has inputs, so the placeholders are said.</summary>
    public bool HasPlaceholders => asked.Count > 0;

    /// <inheritdoc />
    public override string Summary => Project.Trim() is { Length: > 0 } project
        ? AppTexts.BuilderJiraIssueSummary.Format(new TextValue("type", TypeOrDefault()), new TextValue("project", project.ToUpperInvariant()))
        : AppTexts.BuilderJiraNoProject.Format();

    /// <inheritdoc />
    public void Ask(string runbook, IReadOnlyList<RunInput> inputs)
    {
        ArgumentNullException.ThrowIfNull(runbook);
        ArgumentNullException.ThrowIfNull(inputs);
        IEnumerable<string> names = inputs.Select(input => input.Name);
        IEnumerable<string> lines = inputs.Where(input => input.Kind != RunInputKind.Note).Select(input => input.Name);
        if (!string.Equals(runbook, this.runbook, StringComparison.Ordinal) || !names.SequenceEqual(asked, StringComparer.Ordinal) || !lines.SequenceEqual(oneLine, StringComparer.Ordinal))
        {
            this.runbook = runbook;
            asked = [.. names];
            oneLine = [.. lines];
            OnPropertyChanged(nameof(SummaryHint));
            OnPropertyChanged(nameof(SummaryPreview));
            OnPropertyChanged(nameof(HasSummaryPreview));
            OnPropertyChanged(nameof(PlaceholdersText));
            OnPropertyChanged(nameof(HasPlaceholders));
        }
    }

    /// <inheritdoc />
    public override string? Problem()
    {
        string project;
        try
        {
            project = JiraQueries.RequireProject(Project);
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
            return AppTexts.BuilderProblemTypeMissing.Format(new TextValue("number", Number), new TextValue("project", project), new TextValue("type", Type.Trim()));
        }

        if (IssueSummary.Trim().Length > 0 && !JiraWriting.IsSummary(IssueSummary.Trim()))
        {
            return Numbered(AppTexts.BuilderProblemSummary);
        }

        // A note is several lines: it goes in the description, never the summary.
        if (RunText.Names(IssueSummary).FirstOrDefault(name => asked.Contains(name, StringComparer.Ordinal) && !oneLine.Contains(name, StringComparer.Ordinal)) is { } note)
        {
            return AppTexts.BuilderProblemNoteSummary.Format(new TextValue("number", Number), new TextValue("placeholder", RunText.Placeholder(note)));
        }

        if (JiraStepText.Unknown(Number, AppTexts.BuilderIssueSummary, IssueSummary, oneLine) is { } summary)
        {
            return summary;
        }

        if ((JiraStepText.Shape(Number, AppTexts.BuilderIssueDescription, IssueDescription) ?? JiraStepText.Unknown(Number, AppTexts.BuilderIssueDescription, IssueDescription, asked)) is { } description)
        {
            return description;
        }

        // What the type's create screen can't take stops every run, as the run would say it.
        bool describes = !string.IsNullOrWhiteSpace(IssueDescription) || Results.Value == "include";
        if (lists?.CreateScreen(project, Type) is { } screen && screen.Refuses(project, Type.Trim(), Priority.Trim() is { Length: > 0 } priority ? priority : null, Assignee.Length > 0, describes) is { } refused)
        {
            Problem said = Core.Errors.Problem.From(refused);
            return AppTexts.BuilderProblemJira.Format(new TextValue("number", Number), new TextValue("problem", string.Join(' ', new[] { said.Text, said.Hint }.OfType<string>())));
        }

        if (AssigneeField.IsMissing)
        {
            return AppTexts.BuilderProblemAssigneeMissing.Format(new TextValue("number", Number), new TextValue("project", project));
        }

        string[] labels = LabelList();
        return labels.Length > MostLabels || !labels.All(JiraNewIssues.IsLabel) ? Numbered(AppTexts.BuilderProblemLabels) : null;
    }

    /// <inheritdoc />
    protected override StepSettings Settings(StepBasics basics)
    {
        string[] labels = LabelList();
        bool person = Assignee.Length > 0 && Assignee is not (JiraNewIssue.Myself or JiraNewIssue.Nobody);
        return new JiraIssueStepSettings(basics, Project.Trim().ToUpperInvariant(), TypeOrDefault(), labels.Length == 0 ? null : labels)
        {
            Summary = IssueSummary.Trim() is { Length: > 0 } summary ? summary : null,
            Description = JiraStepText.Kept(IssueDescription),
            Results = Results.Value == "include",
            Once = Once.Value == "open" ? JiraOnce.WhileOpen : JiraOnce.PerDay,
            Priority = Priority.Trim() is { Length: > 0 } priority ? priority : null,
            Assignee = Assignee.Length > 0 ? Assignee : null,
            AssigneeName = person && AssigneeName is { Length: > 0 } name ? name : null,
        };
    }

    private string TypeOrDefault() => Type.Trim() is { Length: > 0 } type ? type : JiraIssueStepSettings.DefaultType;

    private string[] LabelList() => Labels.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

    /// <inheritdoc />
    protected override void Take(BuilderLists lists)
    {
        this.lists = lists ?? throw new ArgumentNullException(nameof(lists));

        // Without a Jira site there is no project to pick first: the type says what the project does.
        TypeField.Words = TypeField.Words with { NoList = lists.HasJira ? AppTexts.BuilderPickTypesNoProject : AppTexts.BuilderPickNoJira };
        PriorityField.Words = PriorityField.Words with { NoList = lists.HasJira ? AppTexts.BuilderPickPrioritiesNoType : AppTexts.BuilderPickNoJira };
        AssigneeField.Words = AssigneeField.Words with { NoList = lists.HasJira ? AppTexts.BuilderPickTypesNoProject : AppTexts.BuilderPickNoJira };
        ProjectField.List = lists.Projects;
        TypeField.List = lists.IssueTypes(Project);
        PriorityField.List = lists.Priorities(Project, TypeOrDefault());
        AssigneeField.List = lists.Assignees(Project);
        OnPropertyChanged(nameof(SummaryPreview));
    }

    // Project default, with the project's own priority as its detail once it is known.
    private static PickOption ProjectDefault(JiraFieldValue? priority) =>
        new(string.Empty, AppTexts.BuilderPickProjectDefault.Format(), priority?.Name ?? string.Empty);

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

    // The type's priorities are read, with its create screen: Project default says the project's
    // own, and what stops the save is looked at again.
    private void PrioritiesRead()
    {
        PriorityField.Offer([ProjectDefault(lists?.CreateScreen(Project, TypeOrDefault())?.DefaultPriority)]);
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

        if (PriorityField is not null)
        {
            PriorityField.List = lists?.Priorities(value, TypeOrDefault());
            AssigneeField.List = lists?.Assignees(value);
        }
    }

    partial void OnTypeChanged(string value)
    {
        Touch();
        TypeField?.Refresh();
        if (PriorityField is not null)
        {
            PriorityField.List = lists?.Priorities(Project, TypeOrDefault());
        }
    }

    partial void OnLabelsChanged(string value) => Touch();

    partial void OnIssueSummaryChanged(string value) => Touch();

    partial void OnIssueDescriptionChanged(string value) => Touch();

    partial void OnPriorityChanged(string value)
    {
        Touch();
        PriorityField?.Refresh();
    }

    partial void OnAssigneeChanged(string value)
    {
        Touch();
        AssigneeField?.Refresh();
    }
}
