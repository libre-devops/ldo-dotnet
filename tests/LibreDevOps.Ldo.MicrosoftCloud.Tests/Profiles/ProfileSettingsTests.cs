using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Settings;
using LibreDevOps.Ldo.MicrosoftCloud.Clouds;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Profiles;

[TestClass]
public sealed class ProfileSettingsTests
{
    private const string Tenant = "AAAAAAAA-0000-0000-0000-000000000001";

    [TestMethod]
    public void Profiles_are_read_with_the_clis_keys_in_the_files_order()
    {
        ProfileSettings settings = Read("""
            {
              "default_profile": "prod",
              "profiles": {
                "dev": { "tenant_id": "TENANT" },
                "prod": {
                  "tenant_id": "TENANT",
                  "auth": "interactive",
                  "client_id": "bbbbbbbb-0000-0000-0000-000000000002",
                  "subscription_id": "cccccccc-0000-0000-0000-000000000003",
                  "cloud": "usgov",
                  "description": "Production",
                  "keep_sign_in": false
                }
              }
            }
            """);

        Assert.AreEqual("dev prod", string.Join(' ', settings.Profiles.Select(profile => profile.Name)));
        TenantProfile prod = settings.Default!;
        Assert.AreEqual("prod", prod.Name);
        Assert.AreEqual(("aaaaaaaa-0000-0000-0000-000000000001", SignInMethod.Interactive, Cloud.UsGov), (prod.TenantId, prod.Auth, prod.Cloud));
        Assert.AreEqual(("bbbbbbbb-0000-0000-0000-000000000002", "cccccccc-0000-0000-0000-000000000003", "Production", false), (prod.ClientId, prod.SubscriptionId, prod.Description, prod.KeepSignIn));
    }

    [TestMethod]
    public void A_profile_signs_in_with_the_azure_cli_in_the_public_cloud_and_keeps_its_sign_in_unless_told()
    {
        TenantProfile dev = Read("""{"profiles":{"dev":{"tenant_id":"TENANT"}}}""").Default!;

        Assert.AreEqual((SignInMethod.AzureCli, Cloud.Public, true, null), (dev.Auth, dev.Cloud, dev.KeepSignIn, dev.ClientId));
    }

    [TestMethod]
    public void Without_a_default_the_first_profile_opens() =>
        Assert.AreEqual("b", Read("""{"profiles":{"b":{"tenant_id":"TENANT"},"a":{"tenant_id":"TENANT"}}}""").Default?.Name);

    [TestMethod]
    [DataRow("{}")]
    [DataRow("""{"profiles":{}}""")]
    public void A_section_without_profiles_opens_nothing(string json) => Assert.IsNull(Read(json).Default);

    [TestMethod]
    public void A_file_without_the_section_opens_nothing() =>
        Assert.AreSame(ProfileSettings.Empty, ProfileSettings.From(SettingsFile.Parse("{}", "s")));

    [TestMethod]
    public void Keys_only_the_cli_uses_are_let_be() =>
        Assert.HasCount(1, Read("""{"profiles":{"p":{"tenant_id":"TENANT","workspace":"law-soc","workspace_id":"x","mde_url":"https://api-eu.securitycenter.microsoft.com","token_cache":"file"}}}""").Profiles);

    [TestMethod]
    [DataRow("""{"profile":{}}""", "settings.unknown.key")]
    [DataRow("""{"profiles":[]}""", "settings.not.table")]
    [DataRow("""{"profiles":{"p":{"tenant_id":"TENANT","tennant":"x"}}}""", "settings.unknown.key")]
    [DataRow("""{"profiles":{"-p":{"tenant_id":"TENANT"}}}""", "settings.microsoft.bad.name")]
    [DataRow("""{"profiles":{"p\n":{"tenant_id":"TENANT"}}}""", "settings.microsoft.bad.name")]
    [DataRow("""{"profiles":{"p":{}}}""", "settings.missing")]
    [DataRow("""{"profiles":{"p":{"tenant_id":"contoso.example"}}}""", "settings.bad.field")]
    [DataRow("""{"profiles":{"p":{"tenant_id":"TENANT","auth":"device-code"}}}""", "settings.microsoft.auth.not.here")]
    [DataRow("""{"profiles":{"p":{"tenant_id":"TENANT","auth":"browser"}}}""", "settings.bad.field")]
    [DataRow("""{"profiles":{"p":{"tenant_id":"TENANT","auth":"interactive"}}}""", "settings.microsoft.client.needed")]
    [DataRow("""{"profiles":{"p":{"tenant_id":"TENANT","cloud":"mars"}}}""", "settings.bad.field")]
    [DataRow("""{"profiles":{"p":{"tenant_id":"TENANT","keep_sign_in":"yes"}}}""", "settings.bad.field")]
    [DataRow("""{"profiles":{"p":{"tenant_id":"TENANT"},"p":{"tenant_id":"TENANT"}}}""", "settings.twice")]
    [DataRow("""{"default_profile":"q","profiles":{"p":{"tenant_id":"TENANT"}}}""", "settings.microsoft.no.default")]
    [DataRow("""{"default_profile":1}""", "settings.bad.field")]
    public void What_cannot_be_used_is_refused_and_says_why(string json, string code)
    {
        ConfigException refused = Assert.ThrowsExactly<ConfigException>(() => Read(json));

        Assert.AreEqual(code, refused.Code);
        Assert.IsNotNull(refused.Hint);
    }

    [TestMethod]
    public void A_refusal_names_the_key_as_the_file_has_it() =>
        Assert.AreEqual(
            "Settings file: microsoft.profiles.p.cloud must be public, usgov or china.",
            Assert.ThrowsExactly<ConfigException>(() => Read("""{"profiles":{"p":{"tenant_id":"TENANT","cloud":"mars"}}}""")).Message);

    [TestMethod]
    public void A_profiles_workspace_is_read_from_the_clis_key_or_its_older_one()
    {
        ProfileSettings settings = Read("""
            {"profiles": {
              "named": {"tenant_id": "TENANT", "workspace": "law-soc"},
              "older": {"tenant_id": "TENANT", "workspace_id": "AAAAAAAA-0000-0000-0000-00000000A001"},
              "none": {"tenant_id": "TENANT"}}}
            """);

        Assert.AreEqual("Name law-soc|WorkspaceId aaaaaaaa-0000-0000-0000-00000000a001|-", string.Join('|', settings.Profiles.Select(profile => profile.Workspace is { } workspace ? $"{workspace.Kind} {workspace.Value}" : "-")));
    }

    [TestMethod]
    public void A_workspace_that_names_none_is_refused_with_the_profile_and_how_to_name_one()
    {
        ConfigException error = Assert.ThrowsExactly<ConfigException>(() => Read("""{"profiles": {"soc": {"tenant_id": "TENANT", "workspace": "law soc"}}}"""));

        Assert.AreEqual("Profile soc: workspace is set to law soc, which isn't a Log Analytics Workspace ID, resource ID or workspace name.", error.Message);
        Assert.StartsWith("Use the Workspace ID", error.Hint!.ToString());
    }

    [TestMethod]
    public void A_profile_names_the_vaults_it_looks_after_by_name_or_address()
    {
        ProfileSettings settings = Read("""{"profiles": {"soc": {"tenant_id": "TENANT", "vaults": [" kv-app ", "https://kv-soc.vault.azure.net/"]}, "dev": {"tenant_id": "TENANT"}}}""");

        Assert.AreEqual("soc: kv-app https://kv-soc.vault.azure.net/|dev:", string.Join('|', settings.Profiles.Select(profile => $"{profile.Name}:{string.Concat(profile.Vaults.Select(vault => " " + vault))}")));
    }

    [TestMethod]
    [DataRow("\"kv_app\"", "vault.hint.name")]
    [DataRow("\"https://kv-app.vault.azure.cn\"", "vault.hint.address")]
    public void A_vault_that_is_not_one_in_the_profiles_cloud_is_refused_with_the_profile(string vault, string hint)
    {
        ConfigException error = Assert.ThrowsExactly<ConfigException>(() => Read("""{"profiles": {"soc": {"tenant_id": "TENANT", "vaults": [VAULT]}}}""".Replace("VAULT", vault, StringComparison.Ordinal)));

        Assert.AreEqual(("settings.microsoft.bad.vault", hint), (error.Code, error.Hint?.Code));
        Assert.StartsWith("Profile soc: ", error.Message);
    }

    [TestMethod]
    [DataRow("soc", true)]
    [DataRow("Contoso.prod_2-eu", true)]
    [DataRow("0", true)]
    [DataRow("", false)]
    [DataRow("-soc", false)]
    [DataRow("two words", false)]
    [DataRow("soc\n", false)]
    [DataRow("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", false, DisplayName = "65 letters")]
    [DataRow(null, false)]
    public void A_text_could_be_a_profiles_name_only_in_the_shape_the_file_takes(string? name, bool could) =>
        Assert.AreEqual(could, ProfileSettings.IsName(name));

    [TestMethod]
    public void Vaults_that_are_not_a_list_of_text_are_refused() =>
        Assert.ThrowsExactly<ConfigException>(() => Read("""{"profiles": {"soc": {"tenant_id": "TENANT", "vaults": "kv-app"}}}"""));

    private static ProfileSettings Read(string section) =>
        ProfileSettings.From(SettingsFile.Parse($"{{\"microsoft\":{section.Replace("TENANT", Tenant, StringComparison.Ordinal)}}}", "settings.json"));
}
