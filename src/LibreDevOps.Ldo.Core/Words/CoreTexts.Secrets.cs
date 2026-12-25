namespace LibreDevOps.Ldo.Core.Words;

/// <summary>The core's sentences. This part: the secret store.</summary>
public static partial class CoreTexts
{
    /// <summary>A credential store that could not be used.</summary>
    public static readonly TextEntry SecretsFailed = new("secrets.failed", "Couldn't access Windows Credential Manager: {problem}");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry SecretsFailedHint = new("secrets.failed.hint", "Check Credential Manager in Windows, then try again.");

    /// <summary>A change the store still didn't show after every try.</summary>
    public static readonly TextEntry SecretsNotKept = new("secrets.not.kept", "Windows Credential Manager didn't keep the change to {name}, after {tries} tries.");

    /// <summary>What to do about a change that didn't stick.</summary>
    public static readonly TextEntry SecretsNotKeptHint = new("secrets.not.kept.hint", "Try again in a moment: another program may be changing its own credentials. If it keeps failing, check the entry in Credential Manager.");
}
