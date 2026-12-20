namespace LibreDevOps.Ldo.Core.Runbooks;

/// <summary>Where a step has got to in a run.</summary>
public enum StepState
{
    /// <summary>Not started.</summary>
    Waiting,

    /// <summary>Started and not yet finished.</summary>
    Running,

    /// <summary>Finished, and it did what it was for.</summary>
    Succeeded,

    /// <summary>Finished with an error. Nothing else is lost: the step can be run again alone.</summary>
    Failed,

    /// <summary>Not run, because a step it needs did not finish. Nothing was sent.</summary>
    Skipped,

    /// <summary>Stopped by the person part way: it may have sent something, so a run again sends it again only if it is safe to.</summary>
    Stopped,

    /// <summary>Not run, because the person turned it off on this computer: the steps after it run as if it had done its part.</summary>
    TurnedOff,

    /// <summary>
    /// Not run, because what it runs only if was not so, or not done because the step found itself
    /// not needed, as a manual check the person skipped (which says so in its outcome): the steps
    /// after it run as if it had done its part.
    /// </summary>
    NotNeeded,
}
