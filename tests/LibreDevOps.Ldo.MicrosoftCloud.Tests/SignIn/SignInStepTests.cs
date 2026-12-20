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
    public void The_plan_names_the_profile_and_its_tenant() =>
        Assert.AreEqual($"profile contoso | tenant {FakeCredential.TenantId}", string.Join(" | ", Step.Plan.Select(fact => $"{fact.Label} {fact.Value}")));
}
