using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Words;

/// <summary>The words of Key Vault and app credentials.</summary>
public static partial class CloudTexts
{
    /// <summary>Text that is not a vault's name.</summary>
    public static readonly TextEntry VaultBadName = new("vault.bad.name", "{vault} isn't a valid Key Vault name.");

    /// <summary>What a vault's name looks like.</summary>
    public static readonly TextEntry VaultNameHint = new("vault.hint.name", "A vault name is 3 to 24 letters, digits and hyphens and starts with a letter, such as kv-app-prd. You can also use the vault URI.");

    /// <summary>An address that is not a vault's in the profile's cloud.</summary>
    public static readonly TextEntry VaultNotInCloud = new("vault.not.in.cloud", "{vault} isn't a Key Vault URI in {cloud}.");

    /// <summary>What a vault's address looks like.</summary>
    public static readonly TextEntry VaultAddressHint = new("vault.hint.address", "A vault URI has the form https://NAME.{domain}. Tokens are only sent to that domain.");

    /// <summary>What reading a vault needs.</summary>
    public static readonly TextEntry VaultHintAccess = new("vault.hint.access", "Listing a vault's contents requires a data plane role such as Key Vault Reader, or List permissions in its access policies. The vault's firewall may also be blocking this device.");

    /// <summary>What reading apps' credentials needs.</summary>
    public static readonly TextEntry AppCredentialsHintScope = new("app.credentials.hint.scope", "Reading app registrations and their credentials requires Application.Read.All or a directory role such as Application Administrator.");
}
