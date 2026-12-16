using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using Azure.Identity;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.SignIn;

/// <summary>
/// Remembers which account each browser profile signed in as, so the next start can sign in
/// without a browser. A record holds the account's name and ids, and no token.
/// </summary>
/// <param name="folder">Where the records are kept, or null to keep them in memory only (the demo, tests).</param>
public sealed partial class SignInRecords(string? folder)
{
    private readonly ConcurrentDictionary<string, AuthenticationRecord> memory = new(StringComparer.Ordinal);

    /// <summary>Reads a profile's record. A record that cannot be read counts as none.</summary>
    /// <param name="profileName">The profile's name.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    /// <returns>The record, or null.</returns>
    public async Task<AuthenticationRecord?> LoadAsync(string profileName, CancellationToken cancellationToken)
    {
        string? path = PathOf(profileName);
        if (path is null)
        {
            return memory.TryGetValue(profileName, out AuthenticationRecord? kept) ? kept : null;
        }

        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            FileStream stream = File.OpenRead(path);
            await using (stream.ConfigureAwait(false))
            {
                return await AuthenticationRecord.DeserializeAsync(stream, cancellationToken).ConfigureAwait(false);
            }
        }
        catch (Exception error) when (error is System.Text.Json.JsonException or InvalidOperationException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>Keeps a profile's record, replacing any before it.</summary>
    /// <param name="profileName">The profile's name.</param>
    /// <param name="record">The record.</param>
    /// <param name="cancellationToken">Stops the writing.</param>
    /// <returns>A task that ends when it is kept.</returns>
    public async Task SaveAsync(string profileName, AuthenticationRecord record, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(record);
        string? path = PathOf(profileName);
        if (path is null)
        {
            memory[profileName] = record;
            return;
        }

        Directory.CreateDirectory(folder!);

        // Written beside it, then moved into place, so a reader never sees half a record.
        string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        FileStream stream = File.Create(temporary);
        await using (stream.ConfigureAwait(false))
        {
            await record.SerializeAsync(stream, cancellationToken).ConfigureAwait(false);
        }

        File.Move(temporary, path, overwrite: true);
    }

    /// <summary>Forgets a profile's record.</summary>
    /// <param name="profileName">The profile's name.</param>
    public void Delete(string profileName)
    {
        string? path = PathOf(profileName);
        if (path is null)
        {
            memory.TryRemove(profileName, out _);
        }
        else
        {
            File.Delete(path);
        }
    }

    // A profile's name becomes a file's: only a plain name is let through.
    private string? PathOf(string profileName)
    {
        if (!Name().IsMatch(profileName))
        {
            throw new InputException(CloudTexts.SignInBadName.With(new TextValue("name", profileName)));
        }

        return folder is null ? null : Path.Join(folder, profileName + ".json");
    }

    [GeneratedRegex(@"\A[A-Za-z0-9][A-Za-z0-9._-]{0,63}\z")]
    private static partial Regex Name();
}
