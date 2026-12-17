using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Fields;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.MicrosoftCloud.Clouds;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.KeyVault;

/// <summary>
/// Reads what vaults hold: the dates and state of their secrets, certificates and keys, never a value. Only the
/// vaults a person names are read: there is no search of every vault, since a request to one they cannot read
/// is refused and logged, which Defender for Key Vault can take for someone looking around.
/// </summary>
/// <param name="clientFor">Makes the client for a vault's address; each vault has its own.</param>
/// <param name="cloud">The profile's cloud, which a vault's address must be in.</param>
public sealed class KeyVaultReader(Func<Uri, ApiClient> clientFor, Cloud cloud)
{
    private const string NextLink = "nextLink";

    private readonly Dictionary<Uri, ApiClient> clients = [];
    private readonly Lock gate = new();

    /// <summary>The kinds read when none are chosen: all three.</summary>
    public static IReadOnlyList<VaultItemKind> AllKinds { get; } = [VaultItemKind.Secret, VaultItemKind.Certificate, VaultItemKind.Key];

    /// <summary>Reads what each vault named holds, the vaults at once; a vault that cannot be read is said, and the rest are read.</summary>
    /// <param name="vaults">The vaults, by name or address. The same vault named twice is read once.</param>
    /// <param name="kinds">What to read of each.</param>
    /// <param name="cancellationToken">Ends the reads.</param>
    /// <returns>What was read, and the vaults that could not be.</returns>
    public async Task<VaultItems> ReadAsync(IReadOnlyList<string> vaults, IReadOnlyList<VaultItemKind> kinds, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(vaults);
        ArgumentNullException.ThrowIfNull(kinds);
        List<(string Named, Uri? Address, InputException? Wrong)> named = [];
        foreach (string vault in vaults)
        {
            try
            {
                Uri address = KeyVaultApi.Address(vault, cloud);
                if (named.All(earlier => earlier.Address != address))
                {
                    named.Add((vault, address, null));
                }
            }
            catch (InputException error)
            {
                named.Add((vault, null, error));
            }
        }

        (IReadOnlyList<VaultItem> Items, LdoException? Error)[] reads = await Task.WhenAll(named.Select(vault => vault.Address is null
            ? Task.FromResult<(IReadOnlyList<VaultItem>, LdoException?)>(([], vault.Wrong))
            : OneAsync(vault.Address, kinds, cancellationToken))).ConfigureAwait(false);
        VaultFailure[] failed = [.. named.Zip(reads).Select(pair => pair.Second.Error is { } error ? new VaultFailure(pair.First.Named, error) : null).OfType<VaultFailure>()];
        VaultItem[] items = [.. reads.SelectMany(read => read.Items)
            .OrderBy(item => item.Vault, StringComparer.Ordinal)
            .ThenBy(item => item.Kind)
            .ThenBy(item => item.Name, StringComparer.OrdinalIgnoreCase)];
        return new VaultItems(items, named.Count - failed.Length, failed);
    }

    /// <summary>Reads one vault's items of the kinds asked, by kind then name; a certificate's own secret and key are left out, so each certificate is there once.</summary>
    /// <param name="vault">The vault, by name or address.</param>
    /// <param name="kinds">What to read.</param>
    /// <param name="cancellationToken">Ends the read.</param>
    /// <returns>The items.</returns>
    /// <exception cref="InputException">It is not a vault in the profile's cloud.</exception>
    /// <exception cref="ApiException">Key Vault would not give them; a refusal says what reading a vault needs.</exception>
    public async Task<IReadOnlyList<VaultItem>> ItemsAsync(string vault, IReadOnlyList<VaultItemKind> kinds, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(kinds);
        Uri address = KeyVaultApi.Address(vault, cloud);
        ApiClient client = ClientFor(address);
        string name = KeyVaultApi.NameOf(address);
        List<VaultItem> items = [];
        foreach (VaultItemKind kind in kinds.Distinct().Order())
        {
            string path = Path(kind);
            try
            {
                PagedItems read = await client.ListAsync(new ReadRequest(path, path, [new("api-version", KeyVaultApi.Version)]), NextLink, cancellationToken).ConfigureAwait(false);
                items.AddRange(read.Items
                    .Where(item => JsonFields.Flag(item, "managed") is not true)
                    .Select(item => VaultItem.Read(name, kind, item))
                    .OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase));
            }
            catch (ApiException error) when (Refusals.NeedsScopeHint(error))
            {
                throw Refusals.Explained(error, CloudTexts.VaultHintAccess.With());
            }
        }

        return items;
    }

    private static string Path(VaultItemKind kind) => kind switch
    {
        VaultItemKind.Secret => "/secrets",
        VaultItemKind.Certificate => "/certificates",
        VaultItemKind.Key => "/keys",
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };

    private ApiClient ClientFor(Uri address)
    {
        lock (gate)
        {
            if (!clients.TryGetValue(address, out ApiClient? client))
            {
                client = clientFor(address);
                clients[address] = client;
            }

            return client;
        }
    }

    // One vault of several: a refusal is said with the others' items, not thrown.
    private async Task<(IReadOnlyList<VaultItem> Items, LdoException? Error)> OneAsync(Uri address, IReadOnlyList<VaultItemKind> kinds, CancellationToken cancellationToken)
    {
        try
        {
            return (await ItemsAsync(address.AbsoluteUri, kinds, cancellationToken).ConfigureAwait(false), null);
        }
        catch (ApiException error)
        {
            return ([], error);
        }
    }
}
