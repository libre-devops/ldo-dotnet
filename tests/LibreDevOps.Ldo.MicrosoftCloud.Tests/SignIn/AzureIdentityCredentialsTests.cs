using Azure.Identity;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.MicrosoftCloud.Clouds;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;
using LibreDevOps.Ldo.MicrosoftCloud.SignIn;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.SignIn;

// Nothing here asks for a token: that would start az or open a browser. Only what is built is checked.
[TestClass]
public sealed class AzureIdentityCredentialsTests
{
    private const string Tenant = "11111111-2222-3333-4444-555555555555";
    private const string Client = "66666666-7777-8888-9999-000000000000";
    private readonly SignInRecords records = new(null);
    private readonly AzureIdentityCredentials factory;

    public AzureIdentityCredentialsTests() => factory = new AzureIdentityCredentials(records, SignInOptions.Default, new FakeTimeProvider());

    [TestMethod]
    public async Task An_azure_cli_profile_cannot_sign_in_from_the_app_and_signing_out_leaves_az_alone()
    {
        IProfileCredential credential = factory.Create(new TenantProfile("contoso", Tenant, SignInMethod.AzureCli, Cloud.Public));

        ConfigException error = await Assert.ThrowsExactlyAsync<ConfigException>(() => credential.SignInAsync("scope", CancellationToken.None));
        await credential.SignOutAsync(CancellationToken.None);

        Assert.AreEqual($"Profile contoso signs in with the Azure CLI: run az login --tenant {Tenant} yourself, then check again.", error.Message);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow(" ")]
    public void A_browser_profile_must_name_its_app(string? client)
    {
        TenantProfile profile = new("contoso", Tenant, SignInMethod.Interactive, Cloud.Public) { ClientId = client };

        ConfigException error = Assert.ThrowsExactly<ConfigException>(() => factory.Create(profile));

        Assert.AreEqual("Profile contoso signs in in a browser, but names no app to sign in through.", error.Message);
    }

    [TestMethod]
    public void A_browser_credential_signs_in_to_the_profiles_tenant_and_cloud_and_never_opens_a_browser_by_itself()
    {
        TenantProfile profile = new("contoso", Tenant, SignInMethod.Interactive, Cloud.UsGov) { ClientId = Client };

        InteractiveBrowserCredentialOptions options = Browser(profile).Options(null);

        Assert.AreEqual(Client, options.ClientId);
        Assert.AreEqual(Tenant, options.TenantId);
        Assert.AreEqual(new Uri("https://login.microsoftonline.us/"), options.AuthorityHost);
        Assert.AreEqual(new Uri("http://localhost"), options.RedirectUri);
        Assert.IsTrue(options.DisableAutomaticAuthentication);
        Assert.AreEqual(InteractiveProfileCredential.CacheName, options.TokenCachePersistenceOptions?.Name);
        Assert.IsFalse(options.TokenCachePersistenceOptions?.UnsafeAllowUnencryptedStorage ?? true);
    }

    [TestMethod]
    public void A_profile_that_does_not_keep_its_sign_in_has_no_lasting_cache()
    {
        TenantProfile profile = new("contoso", Tenant, SignInMethod.Interactive, Cloud.Public) { ClientId = Client, KeepSignIn = false };

        Assert.IsNull(Browser(profile).Options(null).TokenCachePersistenceOptions);
    }

    [TestMethod]
    public async Task Signing_out_of_a_browser_profile_forgets_its_record()
    {
        TenantProfile profile = new("contoso", Tenant, SignInMethod.Interactive, Cloud.Public) { ClientId = Client };
        using MemoryStream json = new("""{"username":"a","authority":"b","homeAccountId":"c","tenantId":"d","clientId":"e","version":"1.0"}"""u8.ToArray());
        await records.SaveAsync("contoso", await AuthenticationRecord.DeserializeAsync(json), CancellationToken.None);

        await factory.Create(profile).SignOutAsync(CancellationToken.None);

        Assert.IsNull(await records.LoadAsync("contoso", CancellationToken.None));
    }

    private InteractiveProfileCredential Browser(TenantProfile profile)
    {
        IProfileCredential made = factory.Create(profile);
        Assert.IsInstanceOfType<InteractiveProfileCredential>(made);
        return (InteractiveProfileCredential)made;
    }
}
