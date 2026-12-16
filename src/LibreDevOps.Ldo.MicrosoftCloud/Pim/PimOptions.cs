namespace LibreDevOps.Ldo.MicrosoftCloud.Pim;

/// <summary>Every timing and limit of PIM's pages and changes, in one place.</summary>
public sealed record PimOptions
{
    /// <summary>The defaults.</summary>
    public static PimOptions Default { get; } = new();

    /// <summary>How soon after a change the role's list is read again, to see it take effect.</summary>
    public TimeSpan FirstReRead { get; init; } = TimeSpan.FromSeconds(5);

    /// <summary>How soon after that it is read again, when the change had not shown yet.</summary>
    public TimeSpan SecondReRead { get; init; } = TimeSpan.FromSeconds(20);

    /// <summary>How often a request waiting for approval is looked at.</summary>
    public TimeSpan PollWhileWaiting { get; init; } = TimeSpan.FromSeconds(60);

    /// <summary>How old the lists may be before a plan reads them again.</summary>
    public TimeSpan ListsStaleAfter { get; init; } = TimeSpan.FromMinutes(2);

    /// <summary>How many roles' settings are read at once.</summary>
    public int SettingsAtOnce { get; init; } = 4;

    /// <summary>How long after its activation a role can be deactivated: Microsoft refuses sooner.</summary>
    public TimeSpan DeactivateNotBefore { get; init; } = TimeSpan.FromMinutes(5);

    /// <summary>The longest reason, in characters.</summary>
    public int ReasonMaxLength { get; init; } = 500;
}
