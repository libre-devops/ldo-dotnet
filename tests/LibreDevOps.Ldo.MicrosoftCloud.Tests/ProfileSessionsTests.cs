using System.Net;
using LibreDevOps.Ldo.MicrosoftCloud.Clouds;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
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
}
