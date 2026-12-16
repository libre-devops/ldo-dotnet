using System.Collections.Concurrent;

namespace LibreDevOps.Ldo.Core.Secrets;

/// <summary>Keeps secrets for as long as the app runs, and nowhere else: for the demo and the tests.</summary>
public sealed class MemorySecretStore : ISecretStore
{
    private readonly ConcurrentDictionary<string, string> secrets = new(StringComparer.Ordinal);

    /// <inheritdoc />
    public string? Read(string name) => secrets.TryGetValue(name, out string? secret) ? secret : null;

    /// <inheritdoc />
    public void Write(string name, string account, string secret) => secrets[name] = secret;

    /// <inheritdoc />
    public void Delete(string name) => secrets.TryRemove(name, out _);
}
