using System.Net;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.MicrosoftCloud.Clouds;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.KeyVault;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;
using LibreDevOps.Ldo.MicrosoftCloud.Tests.SignIn;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests;

[TestClass]
public sealed class ProfileSessionsTests : IDisposable
{
    private static readonly TenantProfile Contoso = new("contoso", FakeCredential.TenantId, SignInMethod.AzureCli, Cloud.Public);
    private readonly FakeTimeProvider clock = new();
    private readonly FakeTransport network = new();
    private readonly FakeCredential credential;
    private readonly FakeCredentials credentials;
    private readonly ProfileSessions sessions;

    public ProfileSessionsTests()
    {
        credential = new FakeCredential(clock);
        credentials = new FakeCredentials(credential);
        sessions = new ProfileSessions(new EngineParts { Clock = clock, Transport = network, Credentials = credentials, UserAgent = "ldo-dotnet/test" });
    }

    public void Dispose()
    {
        sessions.Dispose();
        network.Dispose();
    }

    [TestMethod]
    public void A_profile_keeps_its_session_and_nothing_signs_in_until_a_token_is_needed()
    {
        ProfileSession first = sessions.For(Contoso);
        ProfileSession again = sessions.For(Contoso with { });

        Assert.AreSame(first, again);
        Assert.IsEmpty(credentials.Made);
        Assert.AreEqual(0, credential.Calls);
    }

    [TestMethod]
    public async Task A_changed_profile_gets_a_new_session_that_does_not_reuse_the_old_tokens()
    {
        ProfileSession old = sessions.For(Contoso);
        await old.SignIn.CheckAsync(CancellationToken.None);

        ProfileSession changed = sessions.For(Contoso with { Cloud = Cloud.UsGov });
        await changed.SignIn.CheckAsync(CancellationToken.None);

        Assert.AreNotSame(old, changed);
        Assert.AreEqual($"{Cloud.Public.ResourceManagerScope} {Cloud.UsGov.ResourceManagerScope}", string.Join(' ', credential.Scopes));
    }

    [TestMethod]
    public async Task A_forgotten_profile_starts_again()
    {
        ProfileSession old = sessions.For(Contoso);
        await old.SignIn.CheckAsync(CancellationToken.None);

        sessions.Forget(Contoso.Name);
        sessions.Forget("never-used");

        Assert.AreNotSame(old, sessions.For(Contoso));
        Assert.HasCount(1, credentials.Made);
    }

    [TestMethod]
    public async Task A_sessions_hunts_go_to_graph_in_the_profiles_cloud_with_its_token()
    {
        network.Answer(HttpStatusCode.OK, """{"schema":[{"name":"DeviceName","type":"String"}],"results":[{"DeviceName":"pc-01"}]}""");
        ProfileSession session = sessions.For(Contoso with { Cloud = Cloud.UsGov });

        HuntResult result = await session.Hunts.RunAsync("DeviceInfo | take 1", HuntWindow.LastMonth, CancellationToken.None);

        Assert.AreEqual("pc-01", result.Rows[0][0]);
        Assert.AreEqual(new Uri("https://graph.microsoft.us/v1.0/security/runHuntingQuery"), network.Sent[0].Url);
        Assert.StartsWith("Bearer eyJ", network.Sent[0].Authorization ?? string.Empty);
        Assert.AreEqual("ldo-dotnet/test", network.Sent[0].UserAgent);
        Assert.AreEqual(Cloud.UsGov.GraphScope, string.Join(' ', credential.Scopes));
    }

    // Hunting has a client of its own. Four queries Defender is slow on fill its four places,
    // not the four the profile's other reads from Graph (PIM, users, incidents) wait for.
    [TestMethod]
    public async Task A_sessions_slow_hunts_do_not_hold_back_its_other_reads_from_graph()
    {
        network.AnswerWhen(request => request.RequestUri!.AbsolutePath == "/v1.0/organization", HttpStatusCode.OK, """{"value": []}""");
        network.AnswerWhen(request => request.RequestUri!.AbsolutePath == "/v1.0/me", HttpStatusCode.OK, """{"id": "me"}""");
        network.Hang().Hang().Hang().Hang();
        ProfileSession session = sessions.For(Contoso);
        using CancellationTokenSource stop = new();

        // The first read fetches the token, so every request after it goes out as it is made.
        _ = await session.Graph.GetAsync(new ReadRequest("/v1.0/organization", "/v1.0/organization"), CancellationToken.None);
        Task<HuntResult>[] hunts = [.. Enumerable.Range(0, 4).Select(_ => session.Hunts.RunAsync("DeviceInfo | take 1", HuntWindow.LastMonth, stop.Token))];
        Assert.AreEqual(4, network.Sent.Count(sent => sent.Url.AbsolutePath == "/v1.0/security/runHuntingQuery"));

        Task<ApiResponse> me = session.Graph.GetAsync(new ReadRequest("/v1.0/me", "/v1.0/me"), CancellationToken.None);

        Assert.IsTrue(me.IsCompletedSuccessfully, "The read waited for a place the hunts hold.");
        Assert.AreEqual("me", (await me).Body.GetProperty("id").GetString());
        Assert.IsFalse(hunts.Any(hunt => hunt.IsCompleted));
        await stop.CancelAsync();
        foreach (Task<HuntResult> hunt in hunts)
        {
            _ = await Assert.ThrowsAsync<OperationCanceledException>(() => hunt);
        }
    }

    [TestMethod]
    public async Task A_sessions_vaults_are_read_with_a_key_vault_token_in_the_profiles_cloud()
    {
        network.Answer(HttpStatusCode.OK, """{"value": [{"id": "https://kv-app.vault.usgovcloudapi.net/secrets/db", "attributes": {}}]}""");
        ProfileSession session = sessions.For(Contoso with { Cloud = Cloud.UsGov });

        IReadOnlyList<VaultItem> items = await session.KeyVaults.ItemsAsync("kv-app", [VaultItemKind.Secret], CancellationToken.None);

        Assert.AreEqual("kv-app db", $"{items[0].Vault} {items[0].Name}");
        Assert.AreEqual(new Uri("https://kv-app.vault.usgovcloudapi.net/secrets?api-version=7.4"), network.Sent[0].Url);
        Assert.AreEqual(Cloud.UsGov.KeyVaultScope, string.Join(' ', credential.Scopes));
    }

    [TestMethod]
    public async Task A_sessions_app_credentials_are_read_from_graph()
    {
        network.Answer(HttpStatusCode.OK, """{"value": []}""");
        ProfileSession session = sessions.For(Contoso);

        Assert.IsEmpty(await session.AppCredentials.CredentialsAsync(servicePrincipals: false, CancellationToken.None));
        Assert.AreEqual("/v1.0/applications", network.Sent[0].Url.AbsolutePath);
    }
}
