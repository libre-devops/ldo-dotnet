using System.Text.RegularExpressions;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Clouds;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.KeyVault;

/// <summary>Key Vault's data plane: where a vault is, and how it is called.</summary>
public static partial class KeyVaultApi
{
    /// <summary>The API's name, as errors and traces give it.</summary>
    public const string Name = "Key Vault";

    /// <summary>The data plane's api-version, the one the other ldo tools send.</summary>
    public const string Version = "7.4";

    private static readonly Dictionary<string, TextEntry> NoHints = [];

    /// <summary>Gives the options of a client for one vault.</summary>
    /// <param name="address">The vault's address, from <see cref="Address"/>.</param>
    /// <param name="userAgent">The user agent the app sends.</param>
    /// <param name="limits">How long a request may take, and how often it is tried.</param>
    /// <returns>The options.</returns>
    public static ApiClientOptions Options(Uri address, string userAgent, HttpLimits limits) => new(Name, address, userAgent, NoHints, limits);

    /// <summary>
    /// Gives a vault's address from its name or its address, checked against the cloud: an address must be a
    /// vault's own on the cloud's Key Vault domain, so a token is never sent anywhere else.
    /// </summary>
    /// <param name="vault">A vault's name (kv-app) or address (https://kv-app.vault.azure.net/).</param>
    /// <param name="cloud">The profile's cloud.</param>
    /// <returns>The vault's address, https and its host alone.</returns>
    /// <exception cref="InputException">It is neither a vault's name nor a vault's address in the cloud.</exception>
    public static Uri Address(string vault, Cloud cloud)
    {
        ArgumentNullException.ThrowIfNull(vault);
        ArgumentNullException.ThrowIfNull(cloud);
        string value = vault.Trim();
        if (!value.Contains("://", StringComparison.Ordinal))
        {
            return NameShape().IsMatch(value)
                ? new Uri("https://" + value + "." + cloud.KeyVaultSuffix)
                : throw new InputException(CloudTexts.VaultBadName.With(new TextValue("vault", vault)), CloudTexts.VaultNameHint.With());
        }

        string domain = "." + cloud.KeyVaultSuffix;
        return Uri.TryCreate(value, UriKind.Absolute, out Uri? address)
            && address.Scheme == Uri.UriSchemeHttps
            && address.UserInfo.Length == 0
            && address.IsDefaultPort
            && address.Host.EndsWith(domain, StringComparison.OrdinalIgnoreCase)
            && NameShape().IsMatch(address.Host[..^domain.Length])
            ? new Uri("https://" + address.Host)
            : throw new InputException(
                CloudTexts.VaultNotInCloud.With(new TextValue("vault", vault), new TextValue("cloud", cloud.Description)),
                CloudTexts.VaultAddressHint.With(new TextValue("domain", cloud.KeyVaultSuffix)));
    }

    /// <summary>Gives a vault's name from its address.</summary>
    /// <param name="address">The vault's address.</param>
    /// <returns>Its name: the first part of its host.</returns>
    public static string NameOf(Uri address)
    {
        ArgumentNullException.ThrowIfNull(address);
        return address.Host.Split('.')[0];
    }

    // Key Vault's own rule: 3 to 24 letters, digits and hyphens, a letter first and no hyphen last.
    [GeneratedRegex("^[a-zA-Z][a-zA-Z0-9-]{1,22}[a-zA-Z0-9]$", RegexOptions.CultureInvariant)]
    private static partial Regex NameShape();
}
