using System.Text.Json;
using LibreDevOps.Ldo.Core.Fields;

namespace LibreDevOps.Ldo.MicrosoftCloud.KeyVault;

/// <summary>One secret, certificate or key, by what Key Vault lists of it: its dates and state, never its value.</summary>
/// <param name="Vault">The vault's name.</param>
/// <param name="Kind">Which of the three it is.</param>
/// <param name="Name">Its name in the vault.</param>
/// <param name="Id">Its identifier, the address Key Vault gives it.</param>
/// <param name="Enabled">Whether it may be used; null when Key Vault did not say.</param>
/// <param name="Expires">When it expires; null when it never does.</param>
/// <param name="NotBefore">When it may first be used; null when at once.</param>
/// <param name="Updated">When it last changed.</param>
/// <param name="ContentType">What a secret says it holds, such as application/x-pkcs12; empty when nothing.</param>
public sealed record VaultItem(
    string Vault,
    VaultItemKind Kind,
    string Name,
    string Id,
    bool? Enabled,
    DateTimeOffset? Expires,
    DateTimeOffset? NotBefore,
    DateTimeOffset? Updated,
    string ContentType)
{
    /// <summary>Gives the whole days until it expires, as the other ldo tools count them: below zero once it has, null when it never does.</summary>
    /// <param name="now">The time now.</param>
    /// <returns>The days.</returns>
    public int? DaysLeft(DateTimeOffset now) => Expires is { } expires ? (int)Math.Floor((expires - now).TotalDays) : null;

    // One item of a list, as Key Vault gives it: a key's identifier is its kid.
    internal static VaultItem Read(string vault, VaultItemKind kind, JsonElement item)
    {
        string id = JsonFields.Text(item, "kid") is { Length: > 0 } kid ? kid : JsonFields.Text(item, "id");
        JsonElement attributes = JsonFields.Mapping(item, "attributes");
        return new VaultItem(
            vault,
            kind,
            id.TrimEnd('/').Split('/')[^1],
            id,
            JsonFields.Flag(attributes, "enabled"),
            Epoch(attributes, "exp"),
            Epoch(attributes, "nbf"),
            Epoch(attributes, "updated"),
            JsonFields.Text(item, "contentType"));
    }

    // Key Vault gives its dates as seconds since 1970; one past the year 9999 is not a date.
    private static DateTimeOffset? Epoch(JsonElement attributes, string name) =>
        JsonFields.Number(attributes, name) is { } seconds && seconds is >= 0 and < 253_402_300_800
            ? DateTimeOffset.FromUnixTimeSeconds((long)seconds)
            : null;
}
