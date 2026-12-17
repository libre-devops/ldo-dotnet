using LibreDevOps.Ldo.Core.Errors;

namespace LibreDevOps.Ldo.MicrosoftCloud.KeyVault;

/// <summary>A vault that could not be read, and why: one refused vault never hides the others.</summary>
/// <param name="Vault">The vault, as it was named.</param>
/// <param name="Error">Why.</param>
public sealed record VaultFailure(string Vault, LdoException Error);
