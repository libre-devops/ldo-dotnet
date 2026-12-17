namespace LibreDevOps.Ldo.Core.Runbooks;

/// <summary>What an Only if asks of the step it names.</summary>
public enum StepTest
{
    /// <summary>It found rows.</summary>
    FoundSome,

    /// <summary>It found no rows.</summary>
    FoundNone,

    /// <summary>It found something someone should look at.</summary>
    NeedsLook,

    /// <summary>It found nothing anyone needs to look at.</summary>
    LooksFine,
}
