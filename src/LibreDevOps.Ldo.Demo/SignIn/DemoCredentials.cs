using System.Buffers.Text;
using System.Text;
using System.Text.Json.Nodes;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;
using LibreDevOps.Ldo.MicrosoftCloud.SignIn;

namespace LibreDevOps.Ldo.Demo.SignIn;

/// <summary>Signs in to the made-up tenant: a token shaped like Entra ID's, naming the made-up person, that only the demo network takes.</summary>
/// <param name="clock">Tells the time, for when a token expires.</param>
/// <param name="me">The made-up person's object id.</param>
public sealed class DemoCredentials(TimeProvider clock, string me) : ICredentialFactory
{
    /// <inheritdoc />
    public IProfileCredential Create(TenantProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        return new Credential(clock, me, profile.TenantId);
    }

    private sealed class Credential(TimeProvider clock, string me, string tenantId) : IProfileCredential
    {
        public Task<BearerToken> GetTokenAsync(string scope, CancellationToken cancellationToken)
        {
            JsonObject payload = new() { ["oid"] = me, ["tid"] = tenantId, ["name"] = "Avery Quinn", ["idtyp"] = "user", ["scp"] = "demo" };
            string token = "eyJhbGciOiJub25lIn0." + Base64Url.EncodeToString(Encoding.UTF8.GetBytes(payload.ToJsonString())) + ".demo";
            return Task.FromResult(new BearerToken(token, clock.GetUtcNow().AddHours(1)));
        }

        public Task SignInAsync(string scope, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task SignOutAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
