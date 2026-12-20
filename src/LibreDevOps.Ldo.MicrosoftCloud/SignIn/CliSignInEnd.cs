namespace LibreDevOps.Ldo.MicrosoftCloud.SignIn;

/// <summary>How a run of the Azure CLI's own sign-in ended.</summary>
public enum CliSignInEnd
{
    /// <summary>az says the person is signed in.</summary>
    SignedIn,

    /// <summary>az ended saying it could not sign in.</summary>
    Failed,

    /// <summary>There is no az to run.</summary>
    NotInstalled,

    /// <summary>The person did not finish in time: az was ended.</summary>
    TimedOut,
}
