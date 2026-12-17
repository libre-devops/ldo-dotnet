namespace LibreDevOps.Ldo.MicrosoftCloud.KeyVault;

/// <summary>What the vaults named hold, and those that could not be read.</summary>
/// <param name="Items">Every item read, by vault, then kind, then name.</param>
/// <param name="Read">How many vaults were read.</param>
/// <param name="Failed">The vaults that could not be read, in the order they were named.</param>
public sealed record VaultItems(IReadOnlyList<VaultItem> Items, int Read, IReadOnlyList<VaultFailure> Failed);
