using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Clouds;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;
using LibreDevOps.Ldo.MicrosoftCloud.SignIn;
using LibreDevOps.Ldo.MicrosoftCloud.Words;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.SignIn;

[TestClass]
public sealed class SignInStepTests : IDisposable
{
    private static readonly TenantProfile Contoso = new("contoso", FakeCredential.TenantId, SignInMethod.Interactive, Cloud.Public) { ClientId = "c" };
    private static readonly TenantProfile Cli = new("contoso-cli", FakeCredential.TenantId, SignInMethod.AzureCli, Cloud.Public);
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 15, 9, 30, 0, TimeSpan.Zero));
    private readonly FakeTransport network = new();
    private readonly FakeCredential credential;
    private readonly ProfileSessions sessions;

    public SignInStepTests()
    {
        credential = new FakeCredential(clock);
        sessions = new ProfileSessions(new EngineParts { Clock = clock, Transport = network, Credentials = new FakeCredentials(credential), UserAgent = "ldo-dotnet/test" });
    }

    private SignInStep Step => new("sign-in", CloudTexts.StepAccount.With(), CloudTexts.StepAccount.With(), sessions.For(Contoso));

    public void Dispose()
    {
        sessions.Dispose();
        network.Dispose();
    }

    [TestMethod]
    public async Task A_good_sign_in_gives_who_is_signed_in()
    {
        StepOutcome outcome = await Step.RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        string who = sessions.For(Contoso).SignIn.Status.Who?.Name ?? FakeCredential.ObjectId;
        Assert.AreEqual($"Signed in as {who}.", outcome.Summary.ToString());
        Assert.AreEqual($"account {who}", string.Join(" | ", outcome.Facts.Select(fact => $"{fact.Label} {fact.Value}")));
        Assert.IsEmpty(network.Sent);
    }

    [TestMethod]
    public async Task A_sign_in_the_person_must_make_fails_the_step_and_never_starts_one()
    {
        credential.FailWith = new SignInNeededException(CloudTexts.SignInNeeded.With(new TextValue("tenant", "contoso"))) { TenantId = FakeCredential.TenantId, Scope = "s" };

        AuthException failed = await Assert.ThrowsExactlyAsync<AuthException>(() => Step.RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None));

        Assert.AreEqual(("step.sign.in.not.ready", "step.sign.in.not.ready.hint"), (failed.Code, failed.Hint?.Code));
        Assert.AreEqual("Not signed in: Sign in to tenant contoso to continue.", failed.Message);
        Assert.IsEmpty(credential.SignIns);
    }

    // Nothing is asked of the sign-in, so nothing can be read or changed in a tenant the runbook was not made for.
    [TestMethod]
    public async Task A_runbook_set_to_another_profile_fails_before_the_sign_in_is_looked_at_and_says_which()
    {
        SignInStep step = new("sign-in", CloudTexts.StepAccount.With(), CloudTexts.StepAccount.With(), sessions.For(Contoso), "fabrikam");

        ConfigException failed = await Assert.ThrowsExactlyAsync<ConfigException>(() => step.RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None));

        Assert.AreEqual(("step.other.profile", "step.other.profile.hint"), (failed.Code, failed.Hint?.Code));
        Assert.AreEqual("This runbook runs on fabrikam only. The open profile is contoso.", failed.Message);
        Assert.AreEqual("Switch to fabrikam from the header, or change the Sign in step's profile on the My runbooks page.", failed.Hint?.ToString());
        Assert.AreEqual((0, 0), (credential.Calls, credential.SignIns.Count));
        Assert.IsEmpty(network.Sent);
    }

    [TestMethod]
    public async Task A_runbook_set_to_the_open_profile_signs_in_as_any_other_and_a_name_of_another_case_is_another_profile()
    {
        SignInStep same = new("sign-in", CloudTexts.StepAccount.With(), CloudTexts.StepAccount.With(), sessions.For(Contoso), "contoso");
        SignInStep cased = new("sign-in", CloudTexts.StepAccount.With(), CloudTexts.StepAccount.With(), sessions.For(Contoso), "Contoso");

        StepOutcome outcome = await same.RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual("step.signed.in", outcome.Summary.Code);
        Assert.AreEqual("step.other.profile", (await Assert.ThrowsExactlyAsync<ConfigException>(() => cased.RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None))).Code);
    }

    [TestMethod]
    public void The_plan_names_the_profile_its_tenant_how_it_signs_in_and_the_services_checked() =>
        Assert.AreEqual(
            $"profile contoso | tenant {FakeCredential.TenantId} | sign-in Browser, with an app registration | services Microsoft Graph, Azure Resource Manager",
            string.Join(" | ", Step.Plan.Select(fact => $"{fact.Label} {fact.Value}")));

    [TestMethod]
    public void The_plan_of_an_azure_cli_profile_names_each_service_its_runbook_uses_once_and_none_its_cloud_lacks()
    {
        SignInStep cli = new("sign-in", CloudTexts.StepAccount.With(), CloudTexts.StepAccount.With(), sessions.For(Cli), services: () => [CloudService.Graph, CloudService.ResourceManager, CloudService.DefenderForEndpoint, CloudService.LogAnalytics, CloudService.KeyVault, CloudService.Graph]);
        SignInStep china = new("sign-in", CloudTexts.StepAccount.With(), CloudTexts.StepAccount.With(), sessions.For(Cli with { Name = "contoso-china", Cloud = Cloud.China }), services: () => [CloudService.DefenderForEndpoint]);

        Assert.AreEqual(
            "sign-in Azure CLI | services Azure Resource Manager, Microsoft Graph, Defender for Endpoint, Log Analytics, Key Vault",
            string.Join(" | ", cli.Plan.Skip(2).Select(fact => $"{fact.Label} {fact.Value}")));
        Assert.AreEqual("services Azure Resource Manager", string.Join(" | ", china.Plan.Skip(3).Select(fact => $"{fact.Label} {fact.Value}")));
    }

    // az login --scope signs the Azure CLI in to one service: each the runbook uses is asked for as
    // the run starts, without a person, so one that needs the person stops the run here, named.
    [TestMethod]
    public async Task A_service_the_runbook_uses_that_needs_the_person_fails_the_step_naming_it_and_is_what_sign_in_signs_in_to()
    {
        ProfileSession session = sessions.For(Cli);
        credential.FailFor = scope => scope == Cloud.Public.DefenderScope || scope == Cloud.Public.LogAnalyticsScope ? NeedsPerson(scope) : null;
        SignInStep step = new("sign-in", CloudTexts.StepAccount.With(), CloudTexts.StepAccount.With(), session, services: () => [CloudService.Graph, CloudService.DefenderForEndpoint, CloudService.LogAnalytics]);

        AuthException failed = await Assert.ThrowsExactlyAsync<AuthException>(() => step.RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None));
        Assert.IsEmpty(credential.SignIns);
        _ = await session.SignIn.SignInAsync(null, CancellationToken.None);

        Assert.AreEqual(("step.sign.in.service", "step.sign.in.not.ready.hint"), (failed.Code, failed.Hint?.Code));
        Assert.AreEqual("Not signed in to Defender for Endpoint and Log Analytics.", failed.Message);
        Assert.AreEqual($"{Cloud.Public.ResourceManagerScope} {Cloud.Public.GraphScope} {Cloud.Public.DefenderScope} {Cloud.Public.LogAnalyticsScope}", string.Join(' ', credential.Scopes.Take(4)));
        Assert.AreEqual(Cloud.Public.DefenderScope, string.Join(' ', credential.SignIns));
        Assert.AreEqual(SignInState.SignedIn, session.SignIn.Status.State);
        Assert.IsEmpty(network.Sent);
    }

    [TestMethod]
    public async Task The_profiles_own_sign_in_needing_the_person_says_so_as_before_whatever_the_services()
    {
        credential.FailFor = NeedsPerson;
        SignInStep step = new("sign-in", CloudTexts.StepAccount.With(), CloudTexts.StepAccount.With(), sessions.For(Cli), services: () => [CloudService.DefenderForEndpoint]);

        AuthException failed = await Assert.ThrowsExactlyAsync<AuthException>(() => step.RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None));

        Assert.AreEqual("step.sign.in.not.ready", failed.Code);
    }

    // A tenant without Defender for Endpoint gives no token for it: no sign-in helps, so the run
    // goes on and the step that uses it says why, as it did before services were checked here.
    [TestMethod]
    public async Task A_service_no_sign_in_can_help_leaves_the_step_signed_in()
    {
        ProfileSession session = sessions.For(Cli);
        credential.FailFor = scope => scope == Cloud.Public.DefenderScope ? new AuthException(CloudTexts.SignInCliFailed.With(new TextValue("tenant", FakeCredential.TenantId), new TextValue("code", "AADSTS500011"))) : null;
        SignInStep step = new("sign-in", CloudTexts.StepAccount.With(), CloudTexts.StepAccount.With(), session, services: () => [CloudService.DefenderForEndpoint, CloudService.Graph]);

        StepOutcome outcome = await step.RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual("step.signed.in", outcome.Summary.Code);
        Assert.AreEqual(SignInState.SignedIn, session.SignIn.Status.State);
        Assert.AreEqual($"{Cloud.Public.ResourceManagerScope} {Cloud.Public.DefenderScope} {Cloud.Public.GraphScope}", string.Join(' ', credential.Scopes));
    }

    private static SignInNeededException NeedsPerson(string scope) =>
        new(CloudTexts.SignInNeeded.With(new TextValue("tenant", "contoso"))) { TenantId = FakeCredential.TenantId, Scope = scope, CanSignInHere = true };
}
