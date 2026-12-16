namespace LibreDevOps.Ldo.MicrosoftCloud.SignIn;

/// <summary>Where a profile's sign-in stands.</summary>
public enum SignInState
{
    /// <summary>Not looked at yet.</summary>
    NotChecked,

    /// <summary>Being looked at, without a person.</summary>
    Checking,

    /// <summary>Every service the profile needs gave a token.</summary>
    SignedIn,

    /// <summary>The person is signing in.</summary>
    SigningIn,

    /// <summary>Not signed in: the person has to.</summary>
    SignedOut,

    /// <summary>Signed in before, and Entra ID wants the person again.</summary>
    Lapsed,

    /// <summary>Signing in cannot work as things are: the profile, the Azure CLI or the app need fixing.</summary>
    Failed,
}
