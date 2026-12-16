using LibreDevOps.Ldo.Core.Errors;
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
        ProfileSettings settings = ProfileSettings.Parse($$"""
            {
              // A comment, and a trailing comma, as a person writes them.
              "default_profile": "prod",
              "profiles": {
                "dev": { "tenant_id": "{{Tenant}}" },
                "prod": {
                  "tenant_id": "{{Tenant}}",
                  "auth": "interactive",
                  "client_id": "bbbbbbbb-0000-0000-0000-000000000002",
                  "subscription_id": "cccccccc-0000-0000-0000-000000000003",
                  "cloud": "usgov",
                  "description": "Production",
                  "keep_sign_in": false,
                },
              },
            }
            """, "settings.json");

        Assert.AreEqual("dev prod", string.Join(' ', settings.Profiles.Select(profile => profile.Name)));
        TenantProfile prod = settings.Default!;
        Assert.AreEqual("prod", prod.Name);
        Assert.AreEqual(("aaaaaaaa-0000-0000-0000-000000000001", SignInMethod.Interactive, Cloud.UsGov), (prod.TenantId, prod.Auth, prod.Cloud));
        Assert.AreEqual(("bbbbbbbb-0000-0000-0000-000000000002", "cccccccc-0000-0000-0000-000000000003", "Production", false), (prod.ClientId, prod.SubscriptionId, prod.Description, prod.KeepSignIn));
    }

    [TestMethod]
    public void A_profile_signs_in_with_the_azure_cli_in_the_public_cloud_and_keeps_its_sign_in_unless_told()
    {
        TenantProfile dev = ProfileSettings.Parse(Filled("""{"profiles":{"dev":{"tenant_id":"TENANT"}}}"""), "s").Default!;

        Assert.AreEqual((SignInMethod.AzureCli, Cloud.Public, true, null), (dev.Auth, dev.Cloud, dev.KeepSignIn, dev.ClientId));
    }

    [TestMethod]
    [DataRow("{}")]
    [DataRow("""{"profiles":{}}""")]
    public void Settings_without_profiles_open_nothing(string json) => Assert.IsNull(ProfileSettings.Parse(json, "s").Default);

    [TestMethod]
    public void Keys_only_the_cli_uses_are_let_be()
    {
        ProfileSettings settings = ProfileSettings.Parse(Filled("""{"profiles":{"p":{"tenant_id":"TENANT","workspace":"law-soc","workspace_id":"x","mde_url":"https://api-eu.securitycenter.microsoft.com","token_cache":"file"}}}"""), "s");

        Assert.HasCount(1, settings.Profiles);
    }

    [TestMethod]
    [DataRow("""[1]""", "settings.not.object")]
    [DataRow("""{"profile":{}}""", "settings.unknown.key")]
    [DataRow("""{"profiles":[]}""", "settings.not.object")]
    [DataRow("""{"profiles":{"p":{"tenant_id":"TENANT","tennant":"x"}}}""", "settings.unknown.key")]
    [DataRow("""{"profiles":{"-p":{"tenant_id":"TENANT"}}}""", "settings.bad.name")]
    [DataRow("""{"profiles":{"p":{}}}""", "settings.missing")]
    [DataRow("""{"profiles":{"p":{"tenant_id":"contoso.example"}}}""", "settings.bad.field")]
    [DataRow("""{"profiles":{"p":{"tenant_id":42}}}""", "settings.bad.field")]
    [DataRow("""{"profiles":{"p":{"tenant_id":"TENANT","auth":"device-code"}}}""", "settings.auth.not.here")]
    [DataRow("""{"profiles":{"p":{"tenant_id":"TENANT","auth":"browser"}}}""", "settings.bad.field")]
    [DataRow("""{"profiles":{"p":{"tenant_id":"TENANT","auth":"interactive"}}}""", "settings.client.needed")]
    [DataRow("""{"profiles":{"p":{"tenant_id":"TENANT","cloud":"mars"}}}""", "settings.bad.field")]
    [DataRow("""{"profiles":{"p":{"tenant_id":"TENANT","keep_sign_in":"yes"}}}""", "settings.bad.field")]
    [DataRow("""{"profiles":{"p":{"tenant_id":"TENANT"},"p":{"tenant_id":"TENANT"}}}""", "settings.twice")]
    [DataRow("""{"default_profile":"q","profiles":{"p":{"tenant_id":"TENANT"}}}""", "settings.no.default")]
    [DataRow("""{"default_profile":1}""", "settings.bad.field")]
    [DataRow("""{"profiles":""", "settings.unreadable")]
    public void What_cannot_be_used_is_refused_and_says_why(string json, string code)
    {
        ConfigException refused = Assert.ThrowsExactly<ConfigException>(() => ProfileSettings.Parse(Filled(json), "settings.json"));

        Assert.AreEqual(code, refused.Code);
        Assert.IsNotNull(refused.Hint);
    }

    [TestMethod]
    public void A_file_that_is_not_there_holds_no_profiles_and_one_that_is_is_read()
    {
        string folder = Path.Join(Path.GetTempPath(), $"ldo-settings-{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        try
        {
            string file = Path.Join(folder, "settings.json");
            Assert.AreSame(ProfileSettings.Empty, ProfileSettings.Load(file));
            Assert.AreSame(ProfileSettings.Empty, ProfileSettings.Load(Path.Join(folder, "no-such-folder", "settings.json")));

            File.WriteAllText(file, Filled("""{"profiles":{"p":{"tenant_id":"TENANT"}}}"""));
            Assert.AreEqual("p", ProfileSettings.Load(file).Default?.Name);

            // A folder where the file should be cannot be read, and says so.
            ConfigException unreadable = Assert.ThrowsExactly<ConfigException>(() => ProfileSettings.Load(folder));
            Assert.AreEqual("settings.unreadable", unreadable.Code);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    private static string Filled(string json) => json.Replace("TENANT", Tenant, StringComparison.Ordinal);
}
