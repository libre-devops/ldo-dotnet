namespace LibreDevOps.Ldo.Core.Errors;

/// <summary>A service's demand for a stronger sign-in. It is kept, so that it can be answered one day, and never shown.</summary>
public sealed class ClaimsChallenge
{
    internal ClaimsChallenge(int status, string claims)
    {
        Status = status;
        Claims = claims;
    }

    /// <summary>The HTTP status that carried the demand.</summary>
    public int Status { get; }

    internal string Claims { get; }

    /// <summary>Gives a fixed marker, so that the demand's own text cannot reach a log or a screen by accident.</summary>
    /// <returns>The marker.</returns>
    public override string ToString() => "[claims challenge]";
}
