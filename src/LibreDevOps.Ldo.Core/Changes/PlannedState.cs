namespace LibreDevOps.Ldo.Core.Changes;

/// <summary>What a row of a plan would do.</summary>
public enum PlannedState
{
    /// <summary>It would change.</summary>
    WillChange,

    /// <summary>It is as asked already, so nothing is sent.</summary>
    AsAskedAlready,

    /// <summary>It cannot or should not be changed, and the row's problem says why. Nothing is sent.</summary>
    LeftAlone,

    /// <summary>What it needs could not be read, so it could not be planned. Nothing can be sent until it is left out.</summary>
    CannotPlan,
}
