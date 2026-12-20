using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;

namespace LibreDevOps.Ldo.MicrosoftCloud.SignIn;

/// <summary>
/// The tokens of one profile, in memory only, shared by every client made for it. A token is reused
/// until it is about to expire. One fetch is in flight for a scope, and every caller that arrives
/// meanwhile gets its outcome, a failure included; two fetches never run at once, so the Azure CLI is
/// never started twice together. A refusal that needs a person is remembered for its scope until
/// <see cref="ForgetNeedsPerson" /> or <see cref="Clear" />, so a lapsed sign-in is not tried again
/// by every caller: a check of the sign-in, and the start of each run of a runbook, forget it.
/// </summary>
/// <param name="credential">The profile's credential, made the first time a token is fetched.</param>
/// <param name="clock">Tells the time.</param>
/// <param name="options">How long before expiry a token is replaced.</param>
public sealed class TokenCache(Lazy<IProfileCredential> credential, TimeProvider clock, SignInOptions options) : IDisposable
{
    private readonly Lock gate = new();
    private readonly SemaphoreSlim fetching = new(1, 1);
    private readonly Dictionary<string, AccessToken> tokens = new(StringComparer.Ordinal);
    private readonly Dictionary<string, SignInNeededException> needsPerson = new(StringComparer.Ordinal);
    private readonly Dictionary<string, TaskCompletionSource<AccessToken>> inFlight = new(StringComparer.Ordinal);

    /// <summary>The scopes that cannot be had without a person, as last seen.</summary>
    public IReadOnlyList<string> NeedsPerson
    {
        get
        {
            lock (gate)
            {
                return [.. needsPerson.Keys];
            }
        }
    }

    /// <summary>Gives a token for a scope: the one kept, or a new one.</summary>
    /// <param name="scope">The scope.</param>
    /// <param name="cancellationToken">Stops this caller's wait. The fetch goes on for the others.</param>
    /// <returns>The token.</returns>
    /// <exception cref="SignInNeededException">A person has to sign in.</exception>
    public Task<AccessToken> GetAsync(string scope, CancellationToken cancellationToken)
    {
        TaskCompletionSource<AccessToken>? started = null;
        TaskCompletionSource<AccessToken>? waiting;
        lock (gate)
        {
            if (tokens.TryGetValue(scope, out AccessToken? kept) && kept.ExpiresOn - clock.GetUtcNow() > options.RenewBefore)
            {
                return Task.FromResult(kept);
            }

            if (needsPerson.TryGetValue(scope, out SignInNeededException? refusal))
            {
                return Task.FromException<AccessToken>(refusal);
            }

            if (!inFlight.TryGetValue(scope, out waiting))
            {
                started = waiting = new TaskCompletionSource<AccessToken>();
                inFlight[scope] = started;
            }
        }

        if (started is not null)
        {
            _ = FetchAsync(scope, started);
        }

        return waiting.Task.WaitAsync(cancellationToken);
    }

    /// <summary>Gives the token source for one scope, for a client to ask before every send.</summary>
    /// <param name="scope">The scope.</param>
    /// <returns>The source.</returns>
    public ITokenSource For(string scope) => new ScopeSource(this, scope);

    /// <summary>Forgets a token a service would not take, unless a newer one is kept already.</summary>
    /// <param name="scope">The scope.</param>
    /// <param name="used">The token that was refused.</param>
    public void Drop(string scope, AccessToken used)
    {
        lock (gate)
        {
            if (tokens.TryGetValue(scope, out AccessToken? kept) && ReferenceEquals(kept, used))
            {
                tokens.Remove(scope);
            }
        }
    }

    /// <summary>Lets go of the cache.</summary>
    public void Dispose() => fetching.Dispose();

    /// <summary>Forgets which scopes needed a person, so the next ask tries again: before a check.</summary>
    public void ForgetNeedsPerson()
    {
        lock (gate)
        {
            needsPerson.Clear();
        }
    }

    /// <summary>Forgets every token, and every remembered need for a person: after a sign-in or a sign-out.</summary>
    public void Clear()
    {
        lock (gate)
        {
            tokens.Clear();
            needsPerson.Clear();
        }
    }

    // One caller's cancellation must not fail the others' shared fetch, so it is not passed down:
    // the credential has time limits of its own.
    private async Task FetchAsync(string scope, TaskCompletionSource<AccessToken> result)
    {
        AccessToken? token = null;
        Exception? failure = null;
        await fetching.WaitAsync().ConfigureAwait(false);
        try
        {
            token = await credential.Value.GetTokenAsync(scope, CancellationToken.None).ConfigureAwait(false);
        }
#pragma warning disable CA1031 // Whatever the credential throws is handed to every caller waiting on this fetch.
        catch (Exception error) when (error is not OutOfMemoryException)
#pragma warning restore CA1031
        {
            failure = error;
        }
        finally
        {
            fetching.Release();
        }

        lock (gate)
        {
            inFlight.Remove(scope);
            if (token is not null)
            {
                tokens[scope] = token;
            }
            else if (failure is SignInNeededException refusal)
            {
                needsPerson[scope] = refusal;
            }
        }

        if (token is not null)
        {
            result.SetResult(token);
        }
        else
        {
            result.SetException(failure!);
        }
    }

    private sealed class ScopeSource(TokenCache cache, string scope) : ITokenSource
    {
        public Task<AccessToken> GetAsync(CancellationToken cancellationToken) => cache.GetAsync(scope, cancellationToken);

        public void Drop(AccessToken used) => cache.Drop(scope, used);
    }
}
