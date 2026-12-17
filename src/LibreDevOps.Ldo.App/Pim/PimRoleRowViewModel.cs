using CommunityToolkit.Mvvm.ComponentModel;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Pim;

namespace LibreDevOps.Ldo.App.Pim;

/// <summary>Where a role stands, as the table shows it.</summary>
public enum PimRowState
{
    /// <summary>It can be activated.</summary>
    Eligible,

    /// <summary>It was activated, and can be deactivated.</summary>
    Active,

    /// <summary>It is held outright: there is nothing to activate or deactivate.</summary>
    Assigned,

    /// <summary>An activation of it waits for approval.</summary>
    Waiting,
}

/// <summary>One role in the PIM table, from how the reader found it.</summary>
public sealed partial class PimRoleRowViewModel : ObservableObject
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => Spoken;

    /// <summary>The role and where it applies, as a screen reader says them.</summary>
    public string Spoken => AppTexts.SpokenRole.Format(new TextValue("role", Role), new TextValue("scope", Scope));

    /// <summary>What a screen reader says for its tick, so that each line's sounds different.</summary>
    public string TickName => AppTexts.SpokenTick.Format(new TextValue("item", Spoken));

    /// <summary>What a screen reader says for its button: what it does, to which role.</summary>
    public string ActName => AppTexts.SpokenAct.Format(new TextValue("action", ActionText), new TextValue("item", Spoken));

    /// <summary>Makes the row.</summary>
    /// <param name="role">The role as read.</param>
    /// <param name="now">The moment to count an active role's time left from.</param>
    public PimRoleRowViewModel(Standing role, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(role);
        Standing = role;
        State = StateOf(role);
        Role = RoleName(role.Key.Area, role.Role);
        Scope = ScopeName(role.Key.Area, role.Scope);
        AreaText = AreaName(role.Key.Area);
        StateText = State switch
        {
            PimRowState.Active => AppTexts.PimActive.Format(),
            PimRowState.Assigned => AppTexts.PimAssigned.Format(),
            PimRowState.Waiting => AppTexts.PimWaiting.Format(),
            PimRowState.Eligible => AppTexts.PimEligible.Format(),
            _ => State.ToString(),
        };
        EndsText = role.Active is { } active ? Ends(active.Ends, now) : AppTexts.PimEndsNever.Format();
        ActionText = State switch
        {
            PimRowState.Eligible => AppTexts.PimActivate.Format(),
            PimRowState.Active => AppTexts.PimDeactivate.Format(),
            PimRowState.Assigned or PimRowState.Waiting => string.Empty,
            _ => string.Empty,
        };
    }

    /// <summary>Whether the row is ticked, to go in one request with the others ticked.</summary>
    [ObservableProperty]
    public partial bool IsTicked { get; set; }

    /// <summary>Whether the row's area is folded away under its heading.</summary>
    [ObservableProperty]
    public partial bool IsFolded { get; set; }

    /// <summary>Whether a word typed in the filter is in the row: its role, scope, where it applies, area, state, or a waiting request's status or reason, case ignored.</summary>
    /// <param name="word">The word.</param>
    /// <returns>Whether it is.</returns>
    public bool Holds(string word) =>
        new[] { Role, Scope, Place, AreaText, StateText, Standing.Waiting?.Status, Standing.Waiting?.Reason }
            .Any(text => text?.Contains(word, StringComparison.OrdinalIgnoreCase) == true);

    /// <summary>The role as read.</summary>
    public Standing Standing { get; }

    /// <summary>The role's key, which a plan asks for.</summary>
    public RoleKey Key => Standing.Key;

    /// <summary>Where the role is held.</summary>
    public PimArea Area => Standing.Key.Area;

    /// <summary>The area's name.</summary>
    public string AreaText { get; }

    /// <summary>The role's name; a group's access for a group.</summary>
    public string Role { get; }

    /// <summary>What the role covers, by name: the whole directory is called so.</summary>
    public string Scope { get; }

    /// <summary>The exact place the request names: a directory scope, an Azure scope or a group's id.</summary>
    public string Place => Standing.Place;

    /// <summary>Where it stands.</summary>
    public PimRowState State { get; }

    /// <summary>Whether it is active now.</summary>
    public bool IsActive => State is PimRowState.Active or PimRowState.Assigned;

    /// <summary>Where it stands, in words.</summary>
    public string StateText { get; }

    /// <summary>When an active role ends, in words.</summary>
    public string EndsText { get; }

    /// <summary>The action the row offers, or nothing.</summary>
    public string ActionText { get; }

    /// <summary>Whether the row offers an action.</summary>
    public bool CanAct => State is PimRowState.Eligible or PimRowState.Active;

    /// <summary>What the row's action asks for.</summary>
    public PimAction Action => State == PimRowState.Active ? PimAction.Deactivate : PimAction.Activate;

    /// <summary>An area's name.</summary>
    /// <param name="area">The area.</param>
    /// <returns>Its name.</returns>
    public static string AreaName(PimArea area) => area switch
    {
        PimArea.Entra => AppTexts.PimAreaEntra.Format(),
        PimArea.Azure => AppTexts.PimAreaAzure.Format(),
        PimArea.Groups => AppTexts.PimAreaGroups.Format(),
        _ => area.ToString(),
    };

    private static PimRowState StateOf(Standing role) => role switch
    {
        { Active.Activated: true } => PimRowState.Active,
        { Active: not null } => PimRowState.Assigned,
        { Waiting: not null } => PimRowState.Waiting,
        _ => PimRowState.Eligible,
    };

    /// <summary>A role's name as shown: a group's access is Member or Owner.</summary>
    /// <param name="area">The area.</param>
    /// <param name="role">The role as read.</param>
    /// <returns>Its name.</returns>
    public static string RoleName(PimArea area, string role) => area != PimArea.Groups ? role : role switch
    {
        "member" => AppTexts.PimAccessMember.Format(),
        "owner" => AppTexts.PimAccessOwner.Format(),
        _ => role,
    };

    /// <summary>Where a role applies, as shown: Entra's whole directory is Directory.</summary>
    /// <param name="area">The area.</param>
    /// <param name="scope">The scope as read.</param>
    /// <returns>Its name.</returns>
    public static string ScopeName(PimArea area, string scope) =>
        area == PimArea.Entra && scope == "/" ? AppTexts.PimScopeDirectory.Format() : scope;

    private static string Ends(DateTimeOffset? ends, DateTimeOffset now)
    {
        if (ends is not DateTimeOffset until)
        {
            return AppTexts.PimEndsNoEnd.Format();
        }

        if (until <= now)
        {
            return AppTexts.PimEndsNever.Format();
        }

        // A part minute counts as a whole one: "in 0 min" would read as already over.
        int minutes = (int)Math.Ceiling((until - now).TotalMinutes);
        return minutes >= 60
            ? AppTexts.PimEndsInHours.Format(new TextValue("hours", minutes / 60), new TextValue("minutes", minutes % 60))
            : AppTexts.PimEndsInMinutes.Format(new TextValue("minutes", minutes));
    }
}
