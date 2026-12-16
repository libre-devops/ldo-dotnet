namespace LibreDevOps.Ldo.Core.Words;

/// <summary>The core's sentences. This part: the secret store.</summary>
public static partial class CoreTexts
{
    /// <summary>A credential store that could not be used.</summary>
    public static readonly TextEntry SecretsFailed = new("secrets.failed", "Your credential store could not be used: {problem}");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry SecretsFailedHint = new("secrets.failed.hint", "Open Credential Manager in Windows to check it, then try again.");
}
