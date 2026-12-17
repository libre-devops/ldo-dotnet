using System.Net;
using System.Text.Json;
using LibreDevOps.Ldo.Demo.Network;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.Demo.Tests.Network;

[TestClass]
public sealed class DemoExpiryTests : IDisposable
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
    private readonly DemoNetwork network;

    public DemoExpiryTests() => network = new DemoNetwork(clock, strict: true);

    public void Dispose() => network.Dispose();

    [TestMethod]
    [DataRow("/v1.0/applications", 5)]
    [DataRow("/v1.0/servicePrincipals", 3)]
    public async Task Apps_with_their_credentials_are_answered_when_their_credentials_are_asked_for(string path, int count)
    {
        using HttpResponseMessage answer = await SendAsync($"https://graph.microsoft.com{path}?$select=id,appId,displayName,passwordCredentials,keyCredentials&$top=999");

        JsonElement apps = JsonDocument.Parse(await answer.Content.ReadAsStringAsync()).RootElement.GetProperty("value");
        Assert.AreEqual(count, apps.GetArrayLength());
        Assert.IsTrue(apps.EnumerateArray().All(app => app.TryGetProperty("passwordCredentials", out _) && app.TryGetProperty("keyCredentials", out _)));
    }

    [TestMethod]
    public async Task A_credential_is_dated_from_now_so_something_is_always_ending()
    {
        using HttpResponseMessage answer = await SendAsync("https://graph.microsoft.com/v1.0/applications?$select=id,appId,displayName,passwordCredentials,keyCredentials");

        JsonElement first = JsonDocument.Parse(await answer.Content.ReadAsStringAsync()).RootElement.GetProperty("value")[0].GetProperty("passwordCredentials")[0];
        Assert.AreEqual(("Production", "2026-12-25T09:30:00Z", "e0000000-0000-0000-0000-000000000001"), (first.GetProperty("displayName").GetString(), first.GetProperty("endDateTime").GetString(), first.GetProperty("keyId").GetString()));
    }

    [TestMethod]
    public async Task A_vault_lists_each_kind_with_its_dates_in_seconds_and_a_certificates_own_secret_marked_managed()
    {
        using HttpResponseMessage secrets = await SendAsync("https://kv-contoso-app.vault.azure.net/secrets?api-version=7.4");
        using HttpResponseMessage keys = await SendAsync("https://kv-contoso-app.vault.azure.net/keys?api-version=7.4");

        JsonElement listed = JsonDocument.Parse(await secrets.Content.ReadAsStringAsync()).RootElement.GetProperty("value");
        Assert.AreEqual(
            "sql-admin-password|storage-connection|legacy-api-key|old-ftp-password|app-contoso-com managed",
            string.Join('|', listed.EnumerateArray().Select(item => item.GetProperty("id").GetString()!.Split('/')[^1] + (item.TryGetProperty("managed", out _) ? " managed" : string.Empty))));
        Assert.AreEqual(clock.GetUtcNow().AddDays(12).ToUnixTimeSeconds(), listed[0].GetProperty("attributes").GetProperty("exp").GetInt64());
        Assert.IsTrue(JsonDocument.Parse(await keys.Content.ReadAsStringAsync()).RootElement.GetProperty("value").EnumerateArray().All(key => key.TryGetProperty("kid", out _)));
    }

    [TestMethod]
    public async Task The_finance_vault_refuses_as_a_vault_with_no_role_on_it_does()
    {
        using HttpResponseMessage answer = await SendAsync("https://kv-contoso-finance.vault.azure.net/secrets?api-version=7.4");

        Assert.AreEqual(HttpStatusCode.Forbidden, answer.StatusCode);
        Assert.Contains("ForbiddenByRbac", await answer.Content.ReadAsStringAsync());
    }

    [TestMethod]
    [DataRow("https://kv-contoso-app.vault.azure.net/storage?api-version=7.4")]
    [DataRow("https://kv-nobody.vault.azure.net/secrets?api-version=7.4")]
    [DataRow("https://graph.microsoft.com/v1.0/applications/x?$select=passwordCredentials")]
    public async Task Anything_else_has_no_answer_here_which_a_strict_demo_says(string address) =>
        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => SendAsync(address));

    [TestMethod]
    public void The_demo_profile_names_the_vaults_the_refusing_one_last() =>
        Assert.AreEqual("kv-contoso-app kv-contoso-soc kv-contoso-finance", string.Join(' ', DemoTenant.Profile.Vaults));

    private async Task<HttpResponseMessage> SendAsync(string address)
    {
        using HttpRequestMessage request = new(HttpMethod.Get, address);
        return await network.GetInvoker().SendAsync(request, CancellationToken.None);
    }
}
