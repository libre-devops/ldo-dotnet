namespace LibreDevOps.Ldo.MicrosoftCloud.KeyVault;

/// <summary>What a vault holds: each is listed apart.</summary>
public enum VaultItemKind
{
    /// <summary>A secret.</summary>
    Secret,

    /// <summary>A certificate.</summary>
    Certificate,

    /// <summary>A key.</summary>
    Key,
}
