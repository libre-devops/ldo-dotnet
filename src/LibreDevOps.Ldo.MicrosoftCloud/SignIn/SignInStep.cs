using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.SignIn;

/// <summary>
/// A runbook step that looks at a profile's sign-in, without a person, and gives who is signed in.
/// It never signs in: when the person must, the step fails and says so, and the rest wait. A
/// runbook set to one profile fails here on any other, before anything is asked of the tenant, so
/// the steps that wait for it never run where they were not meant to.
/// </summary>
/// <param name="id">A short fixed name, unique in its runbook.</param>
/// <param name="name">The step's name, as a person reads it.</param>
/// <param name="purpose">What the step is for.</param>
/// <param name="session">The profile's session.</param>
/// <param name="profile">The name of the one profile the runbook is set to; null for whichever is open.</param>
public sealed class SignInStep(string id, Phrase name, Phrase purpose, ProfileSession session, string? profile = null)
    : RunbookStep(id, StepKind.SignIn, name, purpose, [])
{
    /// <inheritdoc />
    public override IReadOnlyList<StepFact> Plan { get; } =
    [
        new StepFact(CloudTexts.StepProfile.With(), session.Profile.Name),
        new StepFact(CloudTexts.StepTenant.With(), session.Profile.TenantId),
    ];

    /// <inheritdoc />
    public override async Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken)
    {
        // Profile names are told apart by case, as the settings file tells them apart.
        if (profile is { } wanted && !string.Equals(wanted, session.Profile.Name, StringComparison.Ordinal))
        {
            throw new ConfigException(
                CloudTexts.StepOtherProfile.With(new TextValue("profile", wanted), new TextValue("open", session.Profile.Name)),
                CloudTexts.StepOtherProfileHint.With(new TextValue("profile", wanted)));
        }

        SignInStatus status = await session.SignIn.CheckAsync(cancellationToken).ConfigureAwait(false);
        if (status is { State: SignInState.SignedIn, Who: { } who })
        {
            string account = who.Name ?? who.ObjectId;
            return new StepOutcome(CloudTexts.StepSignedIn.With(new TextValue("account", account)), [new StepFact(CloudTexts.StepAccount.With(), account)]);
        }

        string why = status.Problem is { } problem ? string.Join(' ', new[] { problem.Text, problem.Hint }.OfType<string>()) : status.State.ToString();
        throw new AuthException(CloudTexts.StepSignInNotReady.With(new TextValue("problem", why)), CloudTexts.StepSignInNotReadyHint.With());
    }
}
