using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;

namespace LibreDevOps.Ldo.MicrosoftCloud.SignIn;

/// <summary>
/// A profile's sign-in: looking at it without a person, signing in when the person asks, and
/// signing out. It never starts a sign-in by itself.
/// </summary>
public sealed class ProfileSignIn
{
    private readonly TokenCache tokens;
    private readonly Lazy<IProfileCredential> credential;
    private SignInStatus status = SignInStatus.NotChecked;

    internal ProfileSignIn(TenantProfile profile, TokenCache tokens, Lazy<IProfileCredential> credential)
    {
        ArgumentNullException.ThrowIfNull(profile);
        this.tokens = tokens;
        this.credential = credential;
        Scopes = profile.Auth == SignInMethod.AzureCli ? [profile.Cloud.ResourceManagerScope] : [profile.Cloud.GraphScope, profile.Cloud.ResourceManagerScope];
    }

    /// <summary>Raised when <see cref="Status" /> changes, on whichever thread changed it.</summary>
    public event EventHandler? StatusChanged;

    /// <summary>The sign-in as last seen.</summary>
    public SignInStatus Status => Volatile.Read(ref status);

    /// <summary>The scopes a check asks for, in order. The Azure CLI is asked for one only: each ask runs az, which takes a second or more.</summary>
    public IReadOnlyList<string> Scopes { get; }

    /// <summary>Asks for a token for each scope, without a person, and says where the sign-in stands.</summary>
    /// <param name="cancellationToken">Stops the check; the status goes back to what it was.</param>
    /// <returns>The status.</returns>
    public Task<SignInStatus> CheckAsync(CancellationToken cancellationToken) => CheckAsync([], cancellationToken);

    /// <summary>
    /// Checks the sign-in as <see cref="CheckAsync(CancellationToken)" /> does, then asks for a token
    /// for each of the scopes given too, still without a person: what a runbook's Sign in step does
    /// for the services its steps use, so one that needs the person is found as a run starts rather
    /// than halfway through it. A scope that needs the person is listed in
    /// <see cref="SignInStatus.NeedsPerson" /> with the rest, so Sign in signs in for it. One that
    /// gives no token for a reason a sign-in can't change, such as a service the tenant doesn't
    /// have, leaves the status as it is: the step that uses it says why when it runs.
    /// </summary>
    /// <param name="also">The scopes to ask for after the profile's own.</param>
    /// <param name="cancellationToken">Stops the check; the status goes back to what it was.</param>
    /// <returns>The status.</returns>
    public async Task<SignInStatus> CheckAsync(IEnumerable<string> also, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(also);
        IReadOnlyList<string> scopes = [.. Scopes.Concat(also).Distinct(StringComparer.Ordinal)];
        SignInStatus before = Status;
        Set(new SignInStatus(SignInState.Checking, before.Who, null));
        tokens.ForgetNeedsPerson();
        try
        {
            return Set(await LookAsync(scopes, cancellationToken).ConfigureAwait(false));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            Set(before);
            throw;
        }
    }

    /// <summary>
    /// Forgets which scopes needed a person, so the next ask of each tries the credential again,
    /// still without a person: as a run starts, since the person may have signed in elsewhere
    /// since, such as with az login in a terminal. The tokens kept are kept, and the status is
    /// left as last seen.
    /// </summary>
    public void ForgetNeedsPerson() => tokens.ForgetNeedsPerson();

    /// <summary>
    /// Has the person sign in, then checks again: the profile's own scopes and every scope that
    /// needed the person before, so Sign in stays offered until each is signed in to. Only when the
    /// person asked to.
    /// </summary>
    /// <param name="scope">The scope that needed it, or null for the first that does.</param>
    /// <param name="cancellationToken">Stops the sign-in: the person gave up. The status goes back to what it was.</param>
    /// <returns>The status afterwards.</returns>
    public async Task<SignInStatus> SignInAsync(string? scope, CancellationToken cancellationToken)
    {
        SignInStatus before = Status;
        string asked = scope ?? (before.NeedsPerson.Count > 0 ? before.NeedsPerson[0] : Scopes[0]);
        Set(new SignInStatus(SignInState.SigningIn, before.Who, null) { NeedsPerson = before.NeedsPerson });
        try
        {
            await credential.Value.SignInAsync(asked, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            Set(before);
            throw;
        }
        catch (LdoException error)
        {
            return Set(new SignInStatus(SignInState.Failed, null, Problem.From(error)) { NeedsPerson = before.NeedsPerson });
        }

        tokens.Clear();
        return await CheckAsync(before.NeedsPerson, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Forgets the sign-in: every token kept, and what the credential keeps.</summary>
    /// <param name="cancellationToken">Stops the wait.</param>
    /// <returns>A task that ends when it is forgotten.</returns>
    public async Task SignOutAsync(CancellationToken cancellationToken)
    {
        try
        {
            await credential.Value.SignOutAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            tokens.Clear();
            Set(new SignInStatus(SignInState.SignedOut, null, null));
        }
    }

    // Every scope is asked for, so the status lists all that need the person, unless the sign-in
    // cannot work at all: then one failure says so, and az is not run again for nothing.
    private async Task<SignInStatus> LookAsync(IReadOnlyList<string> scopes, CancellationToken cancellationToken)
    {
        SignInState state = SignInState.SignedIn;
        SignedInPrincipal? who = null;
        Problem? problem = null;
        List<string> needsPerson = [];
        foreach (string scope in scopes)
        {
            try
            {
                AccessToken token = await tokens.GetAsync(scope, cancellationToken).ConfigureAwait(false);
                who ??= SignedInPrincipal.From(token);
            }
            catch (SignInNeededException error)
            {
                needsPerson.Add(scope);
                problem ??= Problem.From(error);
                state = Worse(state, error.EntraCode is null ? SignInState.SignedOut : SignInState.Lapsed);
            }
            catch (LdoException) when (!Scopes.Contains(scope, StringComparer.Ordinal))
            {
                // A service beyond the profile's own that a sign-in can't help, such as one the
                // tenant doesn't have: the profile is still signed in, and the step that uses the
                // service fails with this when it asks.
            }
            catch (LdoException error)
            {
                return new SignInStatus(SignInState.Failed, null, Problem.From(error)) { NeedsPerson = needsPerson };
            }
        }

        return new SignInStatus(state, state == SignInState.SignedIn ? who : null, problem) { NeedsPerson = needsPerson };
    }

    private static SignInState Worse(SignInState now, SignInState seen) =>
        now == SignInState.Lapsed || seen == SignInState.Lapsed ? SignInState.Lapsed : seen;

    private SignInStatus Set(SignInStatus next)
    {
        Volatile.Write(ref status, next);
        StatusChanged?.Invoke(this, EventArgs.Empty);
        return next;
    }
}
