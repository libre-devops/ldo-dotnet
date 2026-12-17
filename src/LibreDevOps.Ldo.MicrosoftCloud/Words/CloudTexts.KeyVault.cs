using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Words;

/// <summary>The words of Key Vault and app credentials.</summary>
public static partial class CloudTexts
{
    /// <summary>Text that is not a vault's name.</summary>
    public static readonly TextEntry VaultBadName = new("vault.bad.name", "{vault} is not a Key Vault's name.");

    /// <summary>What a vault's name looks like.</summary>
    public static readonly TextEntry VaultNameHint = new("vault.hint.name", "A vault's name is 3 to 24 letters, digits and hyphens, starting with a letter, such as kv-app-prd; or give its address.");

    /// <summary>An address that is not a vault's in the profile's cloud.</summary>
    public static readonly TextEntry VaultNotInCloud = new("vault.not.in.cloud", "{vault} is not a Key Vault's address in {cloud}.");

    /// <summary>What a vault's address looks like.</summary>
    public static readonly TextEntry VaultAddressHint = new("vault.hint.address", "A vault's address is https://, its name, then .{domain}: a token is sent nowhere else.");

    /// <summary>What reading a vault needs.</summary>
    public static readonly TextEntry VaultHintAccess = new("vault.hint.access", "Listing what a vault holds needs a role on its data, such as Key Vault Reader, or list permissions in its access policies. A vault's firewall can refuse this computer too.");

    /// <summary>What reading apps' credentials needs.</summary>
    public static readonly TextEntry AppCredentialsHintScope = new("app.credentials.hint.scope", "Reading app registrations and their credentials needs Application.Read.All, or a directory role that can read them, such as Application Administrator.");
}
