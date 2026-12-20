namespace LibreDevOps.Ldo.MicrosoftCloud.Profiles;

/// <summary>How a profile signs in.</summary>
public enum SignInMethod
{
    /// <summary>With the Azure CLI's own sign-in: az login, run by the person, or for them when they select Sign in.</summary>
    AzureCli,

    /// <summary>In a browser, through an app registered in the tenant.</summary>
    Interactive,
}
