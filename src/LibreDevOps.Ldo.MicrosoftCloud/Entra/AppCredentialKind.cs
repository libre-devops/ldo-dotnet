namespace LibreDevOps.Ldo.MicrosoftCloud.Entra;

/// <summary>The two kinds of credential an app signs in with.</summary>
public enum AppCredentialKind
{
    /// <summary>A client secret (a password credential).</summary>
    Secret,

    /// <summary>A certificate (a key credential).</summary>
    Certificate,
}
