using System.Net;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.MicrosoftCloud.Entra;
using LibreDevOps.Ldo.MicrosoftCloud.Graph;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Entra;

[TestClass]
public sealed class AppCredentialReaderTests : IDisposable
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
    private readonly FakeTransport network = new();
    private readonly AppCredentialReader reader;

    public AppCredentialReaderTests() =>
        reader = new AppCredentialReader(new ApiClient(GraphApi.Options(GraphApi.PublicCloud, "ldo-dotnet/0.1.0"), network, new FakeTokens(clock), clock));

    public void Dispose() => network.Dispose();

    [TestMethod]
    public async Task App_registrations_are_read_across_pages_by_app_name_with_only_the_fields_needed()
    {
        network
            .Answer(HttpStatusCode.OK, """{"value": [{"id": "2", "displayName": "zeta", "passwordCredentials": [{"keyId": "z"}]}], "@odata.nextLink": "https://graph.microsoft.com/v1.0/applications?$skiptoken=2"}""")
            .Answer(HttpStatusCode.OK, """{"value": [{"id": "1", "displayName": "Alpha", "keyCredentials": [{"keyId": "a"}]}]}""");

        IReadOnlyList<AppCredential> credentials = await reader.CredentialsAsync(servicePrincipals: false, CancellationToken.None);

        Assert.AreEqual("Alpha a|zeta z", string.Join('|', credentials.Select(credential => $"{credential.OwnerName} {credential.KeyId}")));
        Assert.AreEqual(
            "https://graph.microsoft.com/v1.0/applications?$select=id,appId,displayName,passwordCredentials,keyCredentials&$top=999",
            Uri.UnescapeDataString(network.Sent[0].Url.AbsoluteUri));
        Assert.HasCount(2, network.Sent);
    }

    [TestMethod]
    public async Task Service_principals_are_read_after_the_app_registrations_only_when_asked()
    {
        network
            .Answer(HttpStatusCode.OK, """{"value": [{"id": "1", "displayName": "Wiki", "passwordCredentials": [{"keyId": "s"}]}]}""")
            .Answer(HttpStatusCode.OK, """{"value": [{"id": "2", "displayName": "Wiki", "keyCredentials": [{"keyId": "saml"}]}]}""");

        IReadOnlyList<AppCredential> credentials = await reader.CredentialsAsync(servicePrincipals: true, CancellationToken.None);

        Assert.AreEqual("Application s|ServicePrincipal saml", string.Join('|', credentials.Select(credential => $"{credential.Owner} {credential.KeyId}")));
        Assert.AreEqual("/v1.0/servicePrincipals", network.Sent[1].Url.AbsolutePath);
    }

    [TestMethod]
    public async Task A_refusal_says_what_reading_app_credentials_needs()
    {
        network.Answer(HttpStatusCode.Forbidden, """{"error": {"code": "Authorization_RequestDenied", "message": "Insufficient privileges to complete the operation."}}""");

        ApiException error = await Assert.ThrowsExactlyAsync<ApiException>(() => reader.CredentialsAsync(servicePrincipals: false, CancellationToken.None));

        Assert.AreEqual("app.credentials.hint.scope", error.Hint?.Code);
    }
}
