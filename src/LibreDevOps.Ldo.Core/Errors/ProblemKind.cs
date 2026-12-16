namespace LibreDevOps.Ldo.Core.Errors;

/// <summary>What sort of thing went wrong, for a view to branch on: never on a sentence.</summary>
public enum ProblemKind
{
    /// <summary>A service answered, and refused.</summary>
    Refused,

    /// <summary>No answer came, or it took too long.</summary>
    NoAnswer,

    /// <summary>A person has to sign in again.</summary>
    SignInNeeded,

    /// <summary>Something given, or a setting, cannot be used.</summary>
    Input,

    /// <summary>Anything else.</summary>
    Other,
}
