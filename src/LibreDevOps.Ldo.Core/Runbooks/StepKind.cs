namespace LibreDevOps.Ldo.Core.Runbooks;

/// <summary>What sort of work a step does. The window picks a step's icon by it.</summary>
public enum StepKind
{
    /// <summary>Checks that a sign-in is still good, or renews it.</summary>
    SignIn,

    /// <summary>Activates a role for a while.</summary>
    Elevate,

    /// <summary>Asks a service a question and reads the answer.</summary>
    Query,

    /// <summary>Writes what was found somewhere it will be kept.</summary>
    Record,

    /// <summary>Tries the way out to the services, without a sign-in.</summary>
    Network,

    /// <summary>Reads how resources stand against a security baseline, such as Defender for Cloud's recommendations.</summary>
    Posture,

    /// <summary>A check a person makes by hand: the step waits for their answer.</summary>
    Manual,
}
