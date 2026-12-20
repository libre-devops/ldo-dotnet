namespace LibreDevOps.Ldo.Core.Apis;

/// <summary>How an API the settings file names is signed in to, as its <c>auth</c> says.</summary>
public enum ApiAuth
{
    /// <summary>Nothing is sent: an API open to the network it is on.</summary>
    None,

    /// <summary>A user, named in the settings file, and the password kept for the API, sent as HTTP Basic.</summary>
    Basic,

    /// <summary>The token kept for the API, sent as a bearer token.</summary>
    Bearer,
}
