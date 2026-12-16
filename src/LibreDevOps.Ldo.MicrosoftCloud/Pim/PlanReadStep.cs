namespace LibreDevOps.Ldo.MicrosoftCloud.Pim;

/// <summary>What a plan reads before anything is decided.</summary>
public enum PlanReadKind
{
    /// <summary>Who is signed in, from the area's token.</summary>
    Principal,

    /// <summary>The roles, eligible and active, and the requests.</summary>
    Roles,

    /// <summary>One role's settings.</summary>
    Settings,
}

/// <summary>Where one read stands.</summary>
public enum ReadStepState
{
    /// <summary>Begun.</summary>
    Started,

    /// <summary>Done.</summary>
    Done,

    /// <summary>It failed: the roles it was for cannot be planned.</summary>
    Failed,
}

/// <summary>A line of the plan's reading list, as it goes.</summary>
/// <param name="Kind">What is read.</param>
/// <param name="Area">The area.</param>
/// <param name="Role">The role, for settings.</param>
/// <param name="State">Where it stands.</param>
/// <param name="Took">How long it took, once done or failed.</param>
public sealed record PlanReadStep(PlanReadKind Kind, PimArea Area, RoleKey? Role, ReadStepState State, TimeSpan? Took);

/// <summary>A request as it will go, shown on demand so a click can be traced to what is sent.</summary>
/// <param name="Method">The method.</param>
/// <param name="Url">The whole address.</param>
/// <param name="Json">The body, with the start time marked as set when sent.</param>
public sealed record RequestPreview(string Method, Uri Url, string Json);
