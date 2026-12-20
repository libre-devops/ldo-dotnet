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

        Assert.AreEqual($"Profile contoso uses Azure CLI sign-in. Run az login --tenant {Tenant}, then try again.", error.Message);
    }

    [TestMethod]
    public async Task Given_the_means_an_azure_cli_profile_signs_in_by_running_az_login_for_its_tenant()
    {
        TenantProfile profile = new("contoso", Tenant, SignInMethod.AzureCli, Cloud.Public);
        ScriptedCliSignIn cli = new(new CliSignInResult(CliSignInEnd.SignedIn, 0, string.Empty));
        IProfileCredential credential = new AzureIdentityCredentials(records, SignInOptions.Default, new FakeTimeProvider(), cli).Create(profile);

        // az's own sign-in is for Resource Manager, so that scope is not named; another one is.
        await credential.SignInAsync(Cloud.Public.ResourceManagerScope, CancellationToken.None);
        await credential.SignInAsync(Cloud.Public.GraphScope, CancellationToken.None);

        List<(string Tenant, string? Scope, TimeSpan Limit)> asked =
        [
            (Tenant, null, SignInOptions.Default.InteractiveLimit),
            (Tenant, Cloud.Public.GraphScope, SignInOptions.Default.InteractiveLimit),
        ];
        CollectionAssert.AreEqual(asked, cli.Runs);
    }

    [TestMethod]
    [DataRow(CliSignInEnd.NotInstalled, 0, "", "sign.in.cli.missing", "sign.in.cli.missing.hint")]
    [DataRow(CliSignInEnd.TimedOut, 0, "", "sign.in.timeout", "sign.in.timeout.hint")]
    [DataRow(CliSignInEnd.Failed, 1, "ERROR: something az said", "sign.in.cli.login.failed", "sign.in.cli.login.failed.hint")]
    public async Task An_az_login_that_does_not_sign_in_is_an_error_that_says_what_to_do(CliSignInEnd end, int exit, string said, string code, string hint)
    {
        TenantProfile profile = new("contoso", Tenant, SignInMethod.AzureCli, Cloud.Public);
        ScriptedCliSignIn cli = new(new CliSignInResult(end, exit, said));
        IProfileCredential credential = new AzureIdentityCredentials(records, SignInOptions.Default, new FakeTimeProvider(), cli).Create(profile);

        LdoException error = await Assert.ThrowsAsync<LdoException>(() => credential.SignInAsync(Cloud.Public.ResourceManagerScope, CancellationToken.None));

        Assert.AreEqual((code, hint), (error.Code, error.Hint?.Code));
        Assert.DoesNotContain("something az said", error.Message + error.Hint, StringComparison.Ordinal);
    }

    [TestMethod]
    public async Task A_person_who_gives_up_on_az_login_is_a_cancel_and_not_an_error()
    {
        TenantProfile profile = new("contoso", Tenant, SignInMethod.AzureCli, Cloud.Public);
        using CancellationTokenSource stop = new();
        await stop.CancelAsync();
        ScriptedCliSignIn cli = new(new CliSignInResult(CliSignInEnd.SignedIn, 0, string.Empty));
        IProfileCredential credential = new AzureIdentityCredentials(records, SignInOptions.Default, new FakeTimeProvider(), cli).Create(profile);

        _ = await Assert.ThrowsAsync<OperationCanceledException>(() => credential.SignInAsync(Cloud.Public.ResourceManagerScope, stop.Token));
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow(" ")]
    public void A_browser_profile_must_name_its_app(string? client)
    {
        TenantProfile profile = new("contoso", Tenant, SignInMethod.Interactive, Cloud.Public) { ClientId = client };

        ConfigException error = Assert.ThrowsExactly<ConfigException>(() => factory.Create(profile));

        Assert.AreEqual("Profile contoso uses browser sign-in but has no client ID.", error.Message);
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

    // Stands in for az login: it gives the end it was told to, and keeps what it was asked.
    private sealed class ScriptedCliSignIn(CliSignInResult result) : ICliSignIn
    {
        public List<(string Tenant, string? Scope, TimeSpan Limit)> Runs { get; } = [];

        public Task<CliSignInResult> RunAsync(string tenantId, string? scope, TimeSpan limit, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Runs.Add((tenantId, scope, limit));
            return Task.FromResult(result);
        }
    }

    private InteractiveProfileCredential Browser(TenantProfile profile)
    {
        IProfileCredential made = factory.Create(profile);
        Assert.IsInstanceOfType<InteractiveProfileCredential>(made);
        return (InteractiveProfileCredential)made;
    }
}
