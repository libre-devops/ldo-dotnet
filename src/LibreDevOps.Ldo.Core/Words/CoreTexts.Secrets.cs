namespace LibreDevOps.Ldo.Core.Words;

/// <summary>The core's sentences. This part: the secret store.</summary>
public static partial class CoreTexts
{
    /// <summary>A credential store that could not be used.</summary>
    public static readonly TextEntry SecretsFailed = new("secrets.failed", "Couldn't access Windows Credential Manager: {problem}");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry SecretsFailedHint = new("secrets.failed.hint", "Check Credential Manager in Windows, then try again.");
}
