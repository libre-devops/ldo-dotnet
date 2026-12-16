using System.Buffers.Text;
using System.Text;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;
using LibreDevOps.Ldo.MicrosoftCloud.SignIn;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.SignIn;

/// <summary>A credential that hands out made-up tokens shaped like JSON web tokens, counts what it is asked, and fails when told to.</summary>
internal sealed class FakeCredential(TimeProvider clock) : IProfileCredential
{
    public const string ObjectId = "0b0b0b0b-0000-0000-0000-000000000001";
    public const string TenantId = "11111111-2222-3333-4444-555555555555";
    private readonly Lock gate = new();
    private TaskCompletionSource? held;
    private TaskCompletionSource? signInHeld;
    private int running;

    public int Calls { get; private set; }

    public int MostAtOnce { get; private set; }

    public List<string> Scopes { get; } = [];

    public List<string> SignIns { get; } = [];

    public int SignOuts { get; private set; }

    /// <summary>What every ask throws, until a sign-in.</summary>
    public Exception? FailWith { get; set; }

    /// <summary>What an ask for one scope throws, until a sign-in. Asked after <see cref="FailWith" />.</summary>
    public Func<string, Exception?>? FailFor { get; set; }

    /// <summary>What a sign-in throws.</summary>
    public Exception? SignInFailsWith { get; set; }

    /// <summary>The token's payload in place of the person's, such as an app's.</summary>
    public string? Payload { get; set; }

    public void Hold() => held = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

    public void Release() => held?.SetResult();

    public void HoldSignIn() => signInHeld = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

    public async Task<AccessToken> GetTokenAsync(string scope, CancellationToken cancellationToken)
    {
        int call;
        lock (gate)
        {
            call = ++Calls;
            Scopes.Add(scope);
            running++;
            MostAtOnce = Math.Max(MostAtOnce, running);
        }

        try
        {
            if (held is not null)
            {
                await held.Task.ConfigureAwait(false);
            }

            Exception? failure = FailWith ?? FailFor?.Invoke(scope);
            return failure is null ? new AccessToken(Payload is null ? Jwt(call) : "eyJhbGciOiJub25lIn0." + Base64Url.EncodeToString(Encoding.UTF8.GetBytes(Payload)) + ".sig", clock.GetUtcNow().AddHours(1)) : throw failure;
        }
        finally
        {
            lock (gate)
            {
                running--;
            }
        }
    }

    public async Task SignInAsync(string scope, CancellationToken cancellationToken)
    {
        SignIns.Add(scope);
        if (signInHeld is not null)
        {
            await signInHeld.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
        }

        if (SignInFailsWith is not null)
        {
            throw SignInFailsWith;
        }

        FailWith = null;
        FailFor = null;
    }

    public Task SignOutAsync(CancellationToken cancellationToken)
    {
        SignOuts++;
        return Task.CompletedTask;
    }

    private static string Jwt(int call) =>
        "eyJhbGciOiJub25lIn0." + Base64Url.EncodeToString(Encoding.UTF8.GetBytes($$"""{"oid":"{{ObjectId}}","tid":"{{TenantId}}","name":"Alex Example","n":{{call}}}""")) + ".sig";
}

/// <summary>Hands out one fake credential for every profile, and remembers which profiles asked.</summary>
internal sealed class FakeCredentials(FakeCredential credential) : ICredentialFactory
{
    public List<string> Made { get; } = [];

    public Exception? FailWith { get; set; }

    public IProfileCredential Create(TenantProfile profile)
    {
        Made.Add(profile.Name);
        return FailWith is null ? credential : throw FailWith;
    }
}
