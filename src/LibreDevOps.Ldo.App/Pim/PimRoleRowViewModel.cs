using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Pim;

namespace LibreDevOps.Ldo.App.Pim;

/// <summary>One role in the PIM table.</summary>
/// <param name="role">The role.</param>
/// <param name="now">The moment to count an active role's time left from.</param>
public sealed class PimRoleRowViewModel(PimRole role, DateTimeOffset now)
{
    /// <summary>Where the role is held.</summary>
    public PimArea Area { get; } = role.Area;

    /// <summary>The area's name.</summary>
    public string AreaText { get; } = role.Area switch
    {
        PimArea.Entra => AppTexts.PimAreaEntra.Format(),
        PimArea.Azure => AppTexts.PimAreaAzure.Format(),
        PimArea.Groups => AppTexts.PimAreaGroups.Format(),
        _ => role.Area.ToString(),
    };

    /// <summary>The role's name.</summary>
    public string Role { get; } = role.RoleName;

    /// <summary>What the role covers.</summary>
    public string Scope { get; } = role.ScopeName;

    /// <summary>Whether the role is active now. A role whose time has run out is not.</summary>
    public bool IsActive { get; } = role.ActiveUntil > now;

    /// <summary>Active or eligible, in words.</summary>
    public string StateText { get; } = role.ActiveUntil > now ? AppTexts.PimActive.Format() : AppTexts.PimEligible.Format();

    /// <summary>When an active role ends, in words.</summary>
    public string EndsText { get; } = Ends(role.ActiveUntil, now);

    /// <summary>The name of the action this row offers: deactivate an active role, activate an eligible one.</summary>
    public string ActionText { get; } = role.ActiveUntil > now ? AppTexts.PimDeactivate.Format() : AppTexts.PimActivate.Format();

    private static string Ends(DateTimeOffset? activeUntil, DateTimeOffset now)
    {
        if (activeUntil is not DateTimeOffset until || until <= now)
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
