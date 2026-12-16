using LibreDevOps.Ldo.Core.Errors;

namespace LibreDevOps.Ldo.MicrosoftCloud.SignIn;

/// <summary>A profile's sign-in, as last seen.</summary>
/// <param name="State">Where it stands.</param>
/// <param name="Who">Who is signed in, when known.</param>
/// <param name="Problem">What is wrong, when something is.</param>
public sealed record SignInStatus(SignInState State, SignedInPrincipal? Who, Problem? Problem)
{
    /// <summary>A profile that has not been looked at.</summary>
    public static SignInStatus NotChecked { get; } = new(SignInState.NotChecked, null, null);

    /// <summary>The scopes that cannot be had without the person. Empty when none.</summary>
    public IReadOnlyList<string> NeedsPerson { get; init; } = [];
}
