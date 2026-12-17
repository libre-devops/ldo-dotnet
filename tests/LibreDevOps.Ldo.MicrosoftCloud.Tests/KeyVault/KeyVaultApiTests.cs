using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.MicrosoftCloud.Clouds;
using LibreDevOps.Ldo.MicrosoftCloud.KeyVault;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.KeyVault;

[TestClass]
public sealed class KeyVaultApiTests
{
    [TestMethod]
    [DataRow("kv-app-prd", "public", "https://kv-app-prd.vault.azure.net/")]
    [DataRow(" KV-App ", "public", "https://kv-app.vault.azure.net/")]
    [DataRow("kv-app", "usgov", "https://kv-app.vault.usgovcloudapi.net/")]
    [DataRow("https://kv-app.vault.azure.net/", "public", "https://kv-app.vault.azure.net/")]
    [DataRow("https://KV-App.vault.azure.net/secrets/x?api-version=1", "public", "https://kv-app.vault.azure.net/")]
    [DataRow("https://kv-app.vault.azure.cn", "china", "https://kv-app.vault.azure.cn/")]
    public void A_vault_is_found_by_its_name_or_its_address_in_the_profiles_cloud(string vault, string cloud, string address) =>
        Assert.AreEqual(address, KeyVaultApi.Address(vault, Cloud.Parse(cloud)).AbsoluteUri);

    [TestMethod]
    [DataRow("kv")]
    [DataRow("1kv-app")]
    [DataRow("kv-app-")]
    [DataRow("kv_app")]
    [DataRow("kv-app-that-is-far-too-long")]
    [DataRow("")]
    public void Text_that_is_not_a_vaults_name_is_refused_with_what_a_name_looks_like(string vault)
    {
        InputException error = Assert.ThrowsExactly<InputException>(() => KeyVaultApi.Address(vault, Cloud.Public));

        Assert.AreEqual(("vault.bad.name", "vault.hint.name"), (error.Code, error.Hint?.Code));
    }

    [TestMethod]
    [DataRow("http://kv-app.vault.azure.net")]
    [DataRow("https://kv-app.vault.azure.net.example.com")]
    [DataRow("https://example.com/?kv-app.vault.azure.net")]
    [DataRow("https://someone@kv-app.vault.azure.net")]
    [DataRow("https://kv-app.vault.azure.net:8443")]
    [DataRow("https://a.kv-app.vault.azure.net")]
    [DataRow("https://kv-app.vault.usgovcloudapi.net")]
    [DataRow("https://")]
    public void An_address_that_is_not_a_vaults_own_in_the_cloud_is_refused_so_no_token_goes_there(string vault)
    {
        InputException error = Assert.ThrowsExactly<InputException>(() => KeyVaultApi.Address(vault, Cloud.Public));

        Assert.AreEqual(("vault.not.in.cloud", "vault.hint.address"), (error.Code, error.Hint?.Code));
        Assert.Contains("vault.azure.net", error.Hint?.ToString() ?? string.Empty);
    }

    [TestMethod]
    public void A_vaults_name_is_the_first_part_of_its_address() =>
        Assert.AreEqual("kv-app", KeyVaultApi.NameOf(new Uri("https://kv-app.vault.azure.net/")));

    [TestMethod]
    public void A_vault_client_is_named_for_errors_and_traces_with_the_limits_given()
    {
        Core.Http.ApiClientOptions options = KeyVaultApi.Options(new Uri("https://kv-app.vault.azure.net/"), "ldo-dotnet/test", Core.Http.HttpLimits.Default);

        Assert.AreEqual(("Key Vault", "https://kv-app.vault.azure.net/", "ldo-dotnet/test"), (options.Name, options.BaseAddress.AbsoluteUri, options.UserAgent));
    }
}
