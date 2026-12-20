namespace LibreDevOps.Ldo.Core.Runbooks;

/// <summary>What a run condition asks of the steps it names.</summary>
public enum StepTest
{
    /// <summary>It found rows; of several steps, any of them did.</summary>
    FoundSome,

    /// <summary>It found no rows; of several steps, none did, and each gave an answer.</summary>
    FoundNone,

    /// <summary>It found something someone should look at; of several steps, any of them did.</summary>
    NeedsLook,

    /// <summary>It found nothing anyone needs to look at; of several steps, none did, and each gave an answer.</summary>
    LooksFine,
}
