using System.Net;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Clouds;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;
using LibreDevOps.Ldo.MicrosoftCloud.SignIn;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.SignIn;

[TestClass]
public sealed class ProfileSignInTests : IDisposable
{
    private static readonly TextEntry Needed = new("test.sign.in.needed", "Sign in, please.");
    private static readonly TextEntry Broken = new("test.sign.in.broken", "The profile cannot work.");
    private static readonly Cloud Cloud = Cloud.Public;
    private static readonly TenantProfile Browser = new("contoso", FakeCredential.TenantId, SignInMethod.Interactive, Cloud) { ClientId = "c" };
    private static readonly TenantProfile Cli = new("contoso-cli", FakeCredential.TenantId, SignInMethod.AzureCli, Cloud);
    private readonly FakeTimeProvider clock = new();
    private readonly FakeTransport network = new();
    private readonly FakeCredential credential;
    private readonly FakeCredentials credentials;
    private readonly ProfileSessions sessions;

    public ProfileSignInTests()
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
    public async Task A_browser_profile_with_tokens_for_graph_and_resource_manager_is_signed_in_as_the_person_in_them()
    {
        SignInStatus status = await sessions.For(Browser).SignIn.CheckAsync(CancellationToken.None);

        Assert.AreEqual(SignInState.SignedIn, status.State);
        Assert.AreEqual(new SignedInPrincipal(FakeCredential.ObjectId, FakeCredential.TenantId, "Alex Example"), status.Who);
        Assert.IsNull(status.Problem);
        Assert.IsEmpty(status.NeedsPerson);
        Assert.AreEqual($"{Cloud.GraphScope} {Cloud.ResourceManagerScope}", string.Join(' ', credential.Scopes));
    }

    [TestMethod]
    public async Task An_azure_cli_profile_asks_once_as_each_ask_runs_az()
    {
        SignInStatus status = await sessions.For(Cli).SignIn.CheckAsync(CancellationToken.None);

        Assert.AreEqual(SignInState.SignedIn, status.State);
        Assert.AreEqual(Cloud.ResourceManagerScope, string.Join(' ', credential.Scopes));
    }

    [TestMethod]
    public async Task A_check_given_more_services_asks_for_each_once_after_the_profiles_own()
    {
        SignInStatus status = await sessions.For(Cli).SignIn.CheckAsync([Cloud.GraphScope, Cloud.ResourceManagerScope, Cloud.DefenderScope!], CancellationToken.None);

        Assert.AreEqual(SignInState.SignedIn, status.State);
        Assert.AreEqual($"{Cloud.ResourceManagerScope} {Cloud.GraphScope} {Cloud.DefenderScope}", string.Join(' ', credential.Scopes));
    }

    // az login --scope signs the Azure CLI in to one service: a service its sign-in has no token for
    // yet is listed, so the person's Sign in goes there, and nothing is signed in to by the check.
    [TestMethod]
    public async Task A_service_the_azure_cli_has_no_token_for_is_listed_for_the_person_and_its_sign_in_goes_there()
    {
        ProfileSignIn signIn = sessions.For(Cli).SignIn;
        credential.FailFor = scope => scope == Cloud.DefenderScope ? NeedsPerson(scope, null) : null;

        SignInStatus status = await signIn.CheckAsync([Cloud.GraphScope, Cloud.DefenderScope!], CancellationToken.None);
        Assert.IsEmpty(credential.SignIns);
        SignInStatus after = await signIn.SignInAsync(null, CancellationToken.None);

        Assert.AreEqual((SignInState.SignedOut, Cloud.DefenderScope), (status.State, string.Join(' ', status.NeedsPerson)));
        Assert.AreEqual(Cloud.DefenderScope, string.Join(' ', credential.SignIns));
        Assert.AreEqual(SignInState.SignedIn, after.State);
    }

    [TestMethod]
    public async Task A_profile_nobody_has_signed_in_to_is_signed_out_and_lists_what_needs_the_person()
    {
        credential.FailFor = scope => NeedsPerson(scope, entraCode: null);

        SignInStatus status = await sessions.For(Browser).SignIn.CheckAsync(CancellationToken.None);

        Assert.AreEqual(SignInState.SignedOut, status.State);
        Assert.AreEqual($"{Cloud.GraphScope} {Cloud.ResourceManagerScope}", string.Join(' ', status.NeedsPerson));
        Assert.AreEqual(ProblemKind.SignInNeeded, status.Problem?.Kind);
        Assert.IsNull(status.Who);
    }

    [TestMethod]
    public async Task A_lapse_on_any_scope_makes_the_whole_sign_in_lapsed()
    {
        credential.FailFor = scope => NeedsPerson(scope, scope == Cloud.ResourceManagerScope ? "AADSTS50173" : null);

        SignInStatus status = await sessions.For(Browser).SignIn.CheckAsync(CancellationToken.None);

        Assert.AreEqual(SignInState.Lapsed, status.State);
        Assert.HasCount(2, status.NeedsPerson);
    }

    [TestMethod]
    public async Task One_scope_needing_the_person_keeps_the_others_token_but_not_who_is_signed_in()
    {
        credential.FailFor = scope => scope == Cloud.ResourceManagerScope ? NeedsPerson(scope, null) : null;

        SignInStatus status = await sessions.For(Browser).SignIn.CheckAsync(CancellationToken.None);

        Assert.AreEqual(SignInState.SignedOut, status.State);
        Assert.AreEqual(Cloud.ResourceManagerScope, string.Join(' ', status.NeedsPerson));
        Assert.IsNull(status.Who);
    }

    [TestMethod]
    public async Task A_sign_in_that_cannot_work_fails_at_once_without_asking_again()
    {
        credential.FailWith = new ConfigException(Broken.With());

        SignInStatus status = await sessions.For(Browser).SignIn.CheckAsync(CancellationToken.None);

        Assert.AreEqual(SignInState.Failed, status.State);
        Assert.AreEqual("The profile cannot work.", status.Problem?.Text);
        Assert.AreEqual(1, credential.Calls);
    }

    [TestMethod]
    public async Task A_profile_the_credential_cannot_be_made_for_fails_its_check()
    {
        credentials.FailWith = new ConfigException(Broken.With());

        SignInStatus status = await sessions.For(Browser).SignIn.CheckAsync(CancellationToken.None);

        Assert.AreEqual(SignInState.Failed, status.State);
        Assert.AreEqual(ProblemKind.Input, status.Problem?.Kind);
    }

    [TestMethod]
    public async Task A_check_asks_again_where_the_last_one_needed_the_person()
    {
        ProfileSignIn signIn = sessions.For(Browser).SignIn;
        credential.FailFor = scope => NeedsPerson(scope, null);
        await signIn.CheckAsync(CancellationToken.None);

        credential.FailFor = null;
        SignInStatus status = await signIn.CheckAsync(CancellationToken.None);

        Assert.AreEqual(SignInState.SignedIn, status.State);
        Assert.AreEqual(4, credential.Calls);
    }

    // The Azure CLI's check asks Resource Manager only, so a hunt is what finds Graph needs az login.
    // Once the person has run it in a terminal, the next run forgets the refusal and asks again.
    [TestMethod]
    public async Task Forgetting_who_needed_the_person_asks_the_credential_again_and_keeps_the_tokens()
    {
        ProfileSession session = sessions.For(Cli);
        ReadRequest me = new("/me", "/me");
        _ = network.Answer(HttpStatusCode.OK, "{}");
        credential.FailFor = scope => scope == Cloud.GraphScope ? NeedsPerson(scope, null) : null;
        Assert.AreEqual(SignInState.SignedIn, (await session.SignIn.CheckAsync(CancellationToken.None)).State);
        _ = await Assert.ThrowsAsync<SignInNeededException>(() => session.Graph.GetAsync(me, CancellationToken.None));
        int asked = credential.Calls;

        credential.FailFor = null;
        _ = await Assert.ThrowsAsync<SignInNeededException>(() => session.Graph.GetAsync(me, CancellationToken.None));
        Assert.AreEqual(asked, credential.Calls, "Remembered: not asked again until forgotten.");

        session.SignIn.ForgetNeedsPerson();
        _ = await session.Graph.GetAsync(me, CancellationToken.None);
        _ = await session.SignIn.CheckAsync(CancellationToken.None);

        Assert.AreEqual(asked + 1, credential.Calls, "Graph asked once more; Resource Manager's token kept.");
        Assert.AreEqual(SignInState.SignedIn, session.SignIn.Status.State);
    }

    [TestMethod]
    public async Task Each_change_of_status_is_told()
    {
        ProfileSignIn signIn = sessions.For(Browser).SignIn;
        List<SignInState> seen = [];
        signIn.StatusChanged += (_, _) => seen.Add(signIn.Status.State);

        await signIn.CheckAsync(CancellationToken.None);

        Assert.AreEqual("Checking SignedIn", string.Join(' ', seen));
    }

    [TestMethod]
    public async Task A_check_given_up_on_puts_the_status_back()
    {
        ProfileSignIn signIn = sessions.For(Browser).SignIn;
        credential.Hold();
        using CancellationTokenSource stop = new();
        Task<SignInStatus> checking = signIn.CheckAsync(stop.Token);
        Assert.AreEqual(SignInState.Checking, signIn.Status.State);

        await stop.CancelAsync();

        await Assert.ThrowsAsync<OperationCanceledException>(() => checking);
        Assert.AreEqual(SignInState.NotChecked, signIn.Status.State);
        credential.Release();
    }

    [TestMethod]
    public async Task Signing_in_goes_to_the_first_scope_that_needed_the_person_then_checks_again()
    {
        ProfileSignIn signIn = sessions.For(Browser).SignIn;
        credential.FailFor = scope => scope == Cloud.ResourceManagerScope ? NeedsPerson(scope, null) : null;
        await signIn.CheckAsync(CancellationToken.None);

        SignInStatus status = await signIn.SignInAsync(null, CancellationToken.None);

        Assert.AreEqual(Cloud.ResourceManagerScope, string.Join(' ', credential.SignIns));
        Assert.AreEqual(SignInState.SignedIn, status.State);
        Assert.IsNotNull(status.Who);
    }

    [TestMethod]
    public async Task Signing_in_before_any_check_goes_to_the_first_scope_or_the_one_named()
    {
        ProfileSignIn signIn = sessions.For(Browser).SignIn;

        await signIn.SignInAsync(null, CancellationToken.None);
        await signIn.SignInAsync("https://example.test/.default", CancellationToken.None);

        Assert.AreEqual($"{Cloud.GraphScope} https://example.test/.default", string.Join(' ', credential.SignIns));
    }

    [TestMethod]
    public async Task A_refused_sign_in_fails_with_its_problem()
    {
        credential.SignInFailsWith = new AuthException(Broken.With());

        SignInStatus status = await sessions.For(Browser).SignIn.SignInAsync(null, CancellationToken.None);

        Assert.AreEqual(SignInState.Failed, status.State);
        Assert.AreEqual("The profile cannot work.", status.Problem?.Text);
    }

    [TestMethod]
    public async Task A_sign_in_the_person_gave_up_on_puts_the_status_back()
    {
        ProfileSignIn signIn = sessions.For(Browser).SignIn;
        credential.FailFor = scope => NeedsPerson(scope, null);
        await signIn.CheckAsync(CancellationToken.None);
        credential.HoldSignIn();
        using CancellationTokenSource stop = new();
        Task<SignInStatus> signingIn = signIn.SignInAsync(null, stop.Token);
        Assert.AreEqual(SignInState.SigningIn, signIn.Status.State);

        await stop.CancelAsync();

        await Assert.ThrowsAsync<OperationCanceledException>(() => signingIn);
        Assert.AreEqual(SignInState.SignedOut, signIn.Status.State);
        Assert.HasCount(2, signIn.Status.NeedsPerson);
    }

    [TestMethod]
    public async Task Signing_out_forgets_the_tokens_and_tells_the_credential()
    {
        ProfileSignIn signIn = sessions.For(Browser).SignIn;
        await signIn.CheckAsync(CancellationToken.None);

        await signIn.SignOutAsync(CancellationToken.None);
        await signIn.CheckAsync(CancellationToken.None);

        Assert.AreEqual(1, credential.SignOuts);
        Assert.AreEqual(4, credential.Calls);
    }

    [TestMethod]
    public async Task Signed_out_is_the_status_after_signing_out()
    {
        ProfileSignIn signIn = sessions.For(Browser).SignIn;
        await signIn.CheckAsync(CancellationToken.None);

        await signIn.SignOutAsync(CancellationToken.None);

        Assert.AreEqual(SignInState.SignedOut, signIn.Status.State);
        Assert.IsNull(signIn.Status.Who);
    }

    private static SignInNeededException NeedsPerson(string scope, string? entraCode) =>
        new(Needed.With()) { TenantId = FakeCredential.TenantId, Scope = scope, EntraCode = entraCode, CanSignInHere = true };
}
