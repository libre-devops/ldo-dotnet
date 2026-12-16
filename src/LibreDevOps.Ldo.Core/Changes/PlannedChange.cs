using LibreDevOps.Ldo.Core.Errors;

namespace LibreDevOps.Ldo.Core.Changes;

/// <summary>One row of a plan. A feature's own record adds what it decided, such as a role and how long for.</summary>
public abstract record PlannedChange
{
    /// <summary>What tells the row from every other in its plan.</summary>
    public required string Key { get; init; }

    /// <summary>What a person calls the thing that would change.</summary>
    public required string Name { get; init; }

    /// <summary>What the row would do.</summary>
    public required PlannedState State { get; init; }

    /// <summary>Why it is left alone, or could not be planned.</summary>
    public Problem? Problem { get; init; }
}
