using System.Net;
using LibreDevOps.Ldo.Atlassian.SignIn;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Secrets;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.Testing.Http;

namespace LibreDevOps.Ldo.Atlassian.Tests.SignIn;

[TestClass]
public sealed class AtlassianSignInTests : IDisposable
{
    private const string Me = """{"accountId":"x","displayName":"Ada Fraser","emailAddress":"a.fraser@contoso.example"}""";
    private readonly FakeTransport network = new();

    public void Dispose() => network.Dispose();

    [TestMethod]
    public async Task Without_a_token_it_asks_for_one_and_sends_nothing()
    {
        AtlassianSignIn signIn = Sites.Session(network, new MemorySecretStore()).SignIn;

        AtlassianStatus status = await signIn.CheckAsync(CancellationToken.None);

        Assert.AreEqual(AtlassianState.NoToken, status.State);
        Assert.IsFalse(signIn.HasToken);
        Assert.IsEmpty(network.Sent);
    }

    [TestMethod]
    public async Task A_token_the_site_takes_signs_in_as_its_account_and_says_so_as_it_goes()
    {
        network.Answer(HttpStatusCode.OK, Me);
        AtlassianSignIn signIn = Sites.Session(network, Sites.WithToken()).SignIn;
        List<AtlassianState> seen = [];
        signIn.StatusChanged += (_, _) => seen.Add(signIn.Status.State);

        AtlassianStatus status = await signIn.CheckAsync(CancellationToken.None);

        Assert.AreEqual((AtlassianState.SignedIn, "Ada Fraser", true), (status.State, status.Who?.DisplayName, status.TokenKept));
        Assert.AreEqual("Checking SignedIn", string.Join(' ', seen));
    }

    [TestMethod]
    public async Task A_token_the_site_refuses_is_forgotten_so_it_is_never_sent_again()
    {
        // The client answers a first 401 by sending once more, as it does for every service.
        const string Refusal = """{"errorMessages":["Client must be authenticated to access this resource."]}""";
        network.Answer(HttpStatusCode.Unauthorized, Refusal).Answer(HttpStatusCode.Unauthorized, Refusal);
        MemorySecretStore secrets = Sites.WithToken();
        AtlassianSignIn signIn = Sites.Session(network, secrets).SignIn;

        AtlassianStatus status = await signIn.CheckAsync(CancellationToken.None);

        Assert.AreEqual((AtlassianState.Refused, false), (status.State, status.TokenKept));
        Assert.IsNotNull(status.Problem?.Hint);
        Assert.IsNull(secrets.Read(Sites.Work.SecretName));
        Assert.AreEqual(0, network.Left);
    }

    [TestMethod]
    public async Task A_site_that_cannot_be_reached_keeps_the_token()
    {
        // A failure that is not tried again, so no wait on the clock.
        network.Fail(HttpRequestError.SecureConnectionError);
        MemorySecretStore secrets = Sites.WithToken();

        AtlassianStatus status = await Sites.Session(network, secrets).SignIn.CheckAsync(CancellationToken.None);

        Assert.AreEqual((AtlassianState.Failed, true), (status.State, status.TokenKept));
        Assert.AreEqual(Sites.Token, secrets.Read(Sites.Work.SecretName));
    }

    [TestMethod]
    public async Task A_check_that_is_stopped_leaves_it_not_checked()
    {
        network.Hang();
        using CancellationTokenSource stop = new();
        AtlassianSignIn signIn = Sites.Session(network, Sites.WithToken()).SignIn;

        Task<AtlassianStatus> checking = signIn.CheckAsync(stop.Token);
        await stop.CancelAsync();

        AtlassianStatus stopped = await checking;
        Assert.AreEqual((AtlassianState.NotChecked, true), (stopped.State, stopped.TokenKept));
    }

    [TestMethod]
    public async Task A_new_token_is_kept_trimmed_and_checked_and_forgetting_it_asks_for_another()
    {
        network.Answer(HttpStatusCode.OK, Me);
        MemorySecretStore secrets = new();
        AtlassianSignIn signIn = Sites.Session(network, secrets).SignIn;

        AtlassianStatus status = await signIn.UseTokenAsync("  pasted-token \n", CancellationToken.None);

        Assert.AreEqual(AtlassianState.SignedIn, status.State);
        Assert.AreEqual("pasted-token", secrets.Read(Sites.Work.SecretName));
        signIn.Forget();
        Assert.AreEqual((AtlassianState.NoToken, false), (signIn.Status.State, signIn.HasToken));
        _ = await Assert.ThrowsExactlyAsync<ArgumentException>(() => signIn.UseTokenAsync(" ", CancellationToken.None));
    }

    [TestMethod]
    public async Task A_credential_store_that_cannot_be_used_leaves_the_sign_in_failed_and_never_throws()
    {
        AtlassianSignIn signIn = Sites.Session(network, new BrokenStore()).SignIn;

        Assert.IsFalse(signIn.HasToken);
        AtlassianStatus checkedStatus = await signIn.CheckAsync(CancellationToken.None);
        Assert.AreEqual((AtlassianState.Failed, false), (checkedStatus.State, checkedStatus.TokenKept));
        Assert.AreEqual("secrets.failed", (await signIn.UseTokenAsync("pasted", CancellationToken.None)).Problem?.Code);
        signIn.Forget();
        Assert.AreEqual((AtlassianState.Failed, true), (signIn.Status.State, signIn.Status.TokenKept));
        Assert.IsEmpty(network.Sent);
    }

    private sealed class BrokenStore : ISecretStore
    {
        public string? Read(string name) => throw Broken();

        public void Write(string name, string account, string secret) => throw Broken();

        public void Delete(string name) => throw Broken();

        private static ConfigException Broken() => new(CoreTexts.SecretsFailed.With(new TextValue("problem", "Element not found.")), CoreTexts.SecretsFailedHint.With());
    }
}
