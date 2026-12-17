using System.Text.Json;
using LibreDevOps.Ldo.MicrosoftCloud.Entra;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Entra;

[TestClass]
public sealed class AppCredentialTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 9, 30, 0, TimeSpan.Zero);

    [TestMethod]
    public void Every_secret_and_certificate_on_an_app_is_read_secrets_first_with_the_app_it_is_on()
    {
        List<AppCredential> credentials = Read("""
            {"id": "c0000000-0000-0000-0000-000000000001", "appId": "a1a1a1a1-0000-0000-0000-000000000001", "displayName": "Expenses",
             "keyCredentials": [{"displayName": "CN=expenses", "keyId": "k1", "startDateTime": "2026-01-01T00:00:00Z", "endDateTime": "2027-01-01T00:00:00Z"}],
             "passwordCredentials": [
               {"displayName": "Production", "hint": "Kx9", "keyId": "p1", "endDateTime": "2026-12-25T00:00:00Z"},
               {"displayName": null, "hint": "zT2", "keyId": "p2"},
               "not an object"
             ]}
            """);

        Assert.AreEqual(
            "Secret Production Kx9 p1|Secret  zT2 p2|Certificate CN=expenses  k1",
            string.Join('|', credentials.Select(credential => $"{credential.Kind} {credential.Name} {credential.Hint} {credential.KeyId}")));
        Assert.IsTrue(credentials.All(credential => credential is { Owner: CredentialOwner.Application, OwnerName: "Expenses", OwnerId: "c0000000-0000-0000-0000-000000000001", AppId: "a1a1a1a1-0000-0000-0000-000000000001" }));
        Assert.AreEqual((8, null, 15), (credentials[0].DaysLeft(Now), credentials[1].DaysLeft(Now), credentials[2].DaysLeft(Now)));
        Assert.AreEqual(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero), credentials[2].Starts);
    }

    [TestMethod]
    public void An_app_with_no_credentials_gives_none() =>
        Assert.IsEmpty(Read("""{"id": "x", "displayName": "Trial", "passwordCredentials": [], "keyCredentials": null}"""));

    [TestMethod]
    public void An_ended_credential_has_days_below_zero() =>
        Assert.AreEqual(-16, Read("""{"id": "x", "passwordCredentials": [{"keyId": "p", "endDateTime": "2026-12-01T00:00:00Z"}]}""")[0].DaysLeft(Now));

    private static List<AppCredential> Read(string json)
    {
        using JsonDocument document = JsonDocument.Parse(json);
        return [.. AppCredential.Read(CredentialOwner.Application, document.RootElement.Clone())];
    }
}
