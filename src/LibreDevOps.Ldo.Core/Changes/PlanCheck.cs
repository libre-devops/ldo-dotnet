namespace LibreDevOps.Ldo.Core.Changes;

/// <summary>Whether a plan can be confirmed, and if not, why not.</summary>
public enum PlanCheck
{
    /// <summary>It can be confirmed.</summary>
    Ready,

    /// <summary>Nothing in it would change.</summary>
    NothingToChange,

    /// <summary>A row that could not be planned has not been left out.</summary>
    HasProblems,

    /// <summary>It would change more than one go allows.</summary>
    TooMany,

    /// <summary>It was made too long ago to trust.</summary>
    Stale,

    /// <summary>It, or a copy of it, was confirmed already.</summary>
    AlreadyConfirmed,
}
