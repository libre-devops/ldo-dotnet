namespace LibreDevOps.Ldo.MicrosoftCloud.Entra;

/// <summary>What holds a credential.</summary>
public enum CredentialOwner
{
    /// <summary>An app registration.</summary>
    Application,

    /// <summary>A service principal (an enterprise app), such as one holding a SAML signing certificate.</summary>
    ServicePrincipal,
}
