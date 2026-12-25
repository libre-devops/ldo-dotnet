using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Core.Secrets;

/// <summary>
/// A store whose every change is looked at again once the store has settled, and made again when
/// it is not there, up to <see cref="Tries" /> times, while holding a turn other programs take too.
/// </summary>
/// <remarks>
/// Windows Credential Manager mixes up credentials that several programs change at the same
/// moment, whichever credentials they are: one that was saved can be gone a moment later, and one
/// that was removed back, while a read made at once says all is well. Measured by the ldo tools on
/// Windows 11 and Windows Server 2022 and 2025, six programs saving at once lost about 3 in 100
/// and six removing at once got about 14 in 100 back; entries at rest were never wrong, and every
/// read was right from 75 ms after the change. Waiting, reading back and changing again cured it.
/// Reads are passed straight through.
/// </remarks>
/// <param name="store">The store itself.</param>
/// <param name="settle">Waits until a read shows what the store keeps.</param>
/// <param name="turn">Takes the turn the programs sharing the store change it in, given back when disposed of; null when it couldn't be had.</param>
public sealed class CheckedSecretStore(ISecretStore store, Action settle, Func<IDisposable?> turn) : ISecretStore
{
    /// <summary>How often a change is made, until it is there to see.</summary>
    public const int Tries = 5;

    /// <inheritdoc />
    public string? Read(string name) => store.Read(name);

    /// <inheritdoc />
    /// <exception cref="ConfigException">The store couldn't be used, or didn't keep the secret after <see cref="Tries" /> tries.</exception>
    public void Write(string name, string account, string secret)
    {
        using IDisposable? held = turn();
        for (int i = 0; i < Tries; i++)
        {
            store.Write(name, account, secret);
            settle();
            if (string.Equals(store.Read(name), secret, StringComparison.Ordinal))
            {
                return;
            }
        }

        throw NotKept(name);
    }

    /// <inheritdoc />
    /// <exception cref="ConfigException">The store couldn't be used, or still had the secret after <see cref="Tries" /> tries.</exception>
    public void Delete(string name)
    {
        using IDisposable? held = turn();
        for (int i = 0; i < Tries; i++)
        {
            store.Delete(name);
            settle();
            if (store.Read(name) is null)
            {
                return;
            }
        }

        throw NotKept(name);
    }

    private static ConfigException NotKept(string name) => new(
        CoreTexts.SecretsNotKept.With(new TextValue("name", name), new TextValue("tries", Tries.ToString(System.Globalization.CultureInfo.InvariantCulture))),
        CoreTexts.SecretsNotKeptHint.With());
}
