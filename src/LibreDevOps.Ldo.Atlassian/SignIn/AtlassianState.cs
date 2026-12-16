namespace LibreDevOps.Ldo.Atlassian.SignIn;

/// <summary>Where an Atlassian profile's sign-in stands.</summary>
public enum AtlassianState
{
    /// <summary>Not looked at yet.</summary>
    NotChecked,

    /// <summary>Asking the site who the token reads as.</summary>
    Checking,

    /// <summary>The site took the token.</summary>
    SignedIn,

    /// <summary>No API token is kept for the profile.</summary>
    NoToken,

    /// <summary>The site did not take the email and token together.</summary>
    Refused,

    /// <summary>The site could not be asked, or answered something else.</summary>
    Failed,
}
