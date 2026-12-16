using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Words;

/// <summary>The app's own sentences. This part: the PIM page.</summary>
public static partial class AppTexts
{
    /// <summary>The page's name in the list of pages.</summary>
    public static readonly TextEntry PimName = new("pim.name", "PIM");

    /// <summary>The prompt line above the page's title.</summary>
    public static readonly TextEntry PimPrompt = new("pim.prompt", "$ ldo pim list", kind: TextKind.Decoration);

    /// <summary>The page's title.</summary>
    public static readonly TextEntry PimTitle = new("pim.title", "Privileged Identity Management");

    /// <summary>What the page is for.</summary>
    public static readonly TextEntry PimIntro = new("pim.intro", "The roles you can activate, and the ones that are active now.");

    /// <summary>The hint inside the filter box.</summary>
    public static readonly TextEntry PimFilter = new("pim.filter", "Filter roles");

    /// <summary>The button that reads the roles again.</summary>
    public static readonly TextEntry PimRefresh = new("pim.refresh", "Refresh");

    /// <summary>Column heading: the role's name.</summary>
    public static readonly TextEntry PimColumnRole = new("pim.column.role", "role", kind: TextKind.Label);

    /// <summary>Column heading: where the role is held.</summary>
    public static readonly TextEntry PimColumnArea = new("pim.column.area", "area", kind: TextKind.Label);

    /// <summary>Column heading: what the role covers.</summary>
    public static readonly TextEntry PimColumnScope = new("pim.column.scope", "scope", kind: TextKind.Label);

    /// <summary>Column heading: active or eligible.</summary>
    public static readonly TextEntry PimColumnState = new("pim.column.state", "state", kind: TextKind.Label);

    /// <summary>Column heading: when an active role ends.</summary>
    public static readonly TextEntry PimColumnEnds = new("pim.column.ends", "ends", kind: TextKind.Label);

    /// <summary>A role that is active now.</summary>
    public static readonly TextEntry PimActive = new("pim.state.active", "Active");

    /// <summary>A role that can be activated.</summary>
    public static readonly TextEntry PimEligible = new("pim.state.eligible", "Eligible");

    /// <summary>The button that starts activating a role.</summary>
    public static readonly TextEntry PimActivate = new("pim.activate", "Activate");

    /// <summary>The button that starts deactivating a role.</summary>
    public static readonly TextEntry PimDeactivate = new("pim.deactivate", "Deactivate");

    /// <summary>The area's name: Entra ID directory roles.</summary>
    public static readonly TextEntry PimAreaEntra = new("pim.area.entra", "Entra");

    /// <summary>The area's name: Azure roles.</summary>
    public static readonly TextEntry PimAreaAzure = new("pim.area.azure", "Azure");

    /// <summary>The area's name: groups.</summary>
    public static readonly TextEntry PimAreaGroups = new("pim.area.groups", "Groups");

    /// <summary>How many roles can be activated.</summary>
    public static readonly TextEntry PimCountEligible = new("pim.count.eligible", "{count} eligible");

    /// <summary>How many roles are active.</summary>
    public static readonly TextEntry PimCountActive = new("pim.count.active", "{count} active");

    /// <summary>When an active role ends: a time left of an hour or more.</summary>
    public static readonly TextEntry PimEndsInHours = new("pim.ends.hours", "in {hours} h {minutes} min");

    /// <summary>When an active role ends: a time left of under an hour.</summary>
    public static readonly TextEntry PimEndsInMinutes = new("pim.ends.minutes", "in {minutes} min");

    /// <summary>What activating a role would do. Shown in place of doing it.</summary>
    public static readonly TextEntry PimPlanActivate = new("pim.plan.activate", "Dry run: this would activate {role} on {scope}. Nothing has been sent.");

    /// <summary>What deactivating a role would do. Shown in place of doing it.</summary>
    public static readonly TextEntry PimPlanDeactivate = new("pim.plan.deactivate", "Dry run: this would deactivate {role} on {scope}. Nothing has been sent.");

    /// <summary>The button that puts the dry run's note away.</summary>
    public static readonly TextEntry PimPlanDismiss = new("pim.plan.dismiss", "Dismiss");

    /// <summary>The ends column for a role that is not active.</summary>
    public static readonly TextEntry PimEndsNever = new("pim.ends.never", "not active");
}
