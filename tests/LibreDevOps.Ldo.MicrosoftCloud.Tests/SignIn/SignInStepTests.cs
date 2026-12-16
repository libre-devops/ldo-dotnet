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
        Assert.AreEqual("The sign-in is not ready: Sign in to tenant contoso to go on.", failed.Message);
        Assert.IsEmpty(credential.SignIns);
    }

    [TestMethod]
    public void The_plan_names_the_profile_and_its_tenant() =>
        Assert.AreEqual($"profile contoso | tenant {FakeCredential.TenantId}", string.Join(" | ", Step.Plan.Select(fact => $"{fact.Label} {fact.Value}")));
}
