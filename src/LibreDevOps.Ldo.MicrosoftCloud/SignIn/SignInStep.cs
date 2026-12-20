using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Clouds;
using LibreDevOps.Ldo.MicrosoftCloud.Defender;
using LibreDevOps.Ldo.MicrosoftCloud.Graph;
using LibreDevOps.Ldo.MicrosoftCloud.KeyVault;
using LibreDevOps.Ldo.MicrosoftCloud.LogAnalytics;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;
using LibreDevOps.Ldo.MicrosoftCloud.ResourceManager;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.SignIn;

/// <summary>
/// A runbook step that looks at a profile's sign-in, without a person, and gives who is signed in.
/// It never signs in: when the person must, the step fails and says so, and the rest wait. A
/// runbook set to one profile fails here on any other, before anything is asked of the tenant, so
/// the steps that wait for it never run where they were not meant to. Given the services the
/// runbook's steps use, it asks for a token for each, so a service the person must sign in to on
/// its own (as <c>az login --scope</c> does for the Azure CLI) is found as the run starts, named,
/// and signed in to with the header's Sign in.
/// </summary>
/// <param name="id">A short fixed name, unique in its runbook.</param>
/// <param name="name">The step's name, as a person reads it.</param>
/// <param name="purpose">What the step is for.</param>
/// <param name="session">The profile's session.</param>
/// <param name="profile">The name of the one profile the runbook is set to; null for whichever is open.</param>
/// <param name="services">Gives the services the runbook's steps will use, asked as a run starts, as a step may be turned off between runs; the profile's own sign-in alone is checked when null.</param>
public sealed class SignInStep(string id, Phrase name, Phrase purpose, ProfileSession session, string? profile = null, Func<IReadOnlyList<CloudService>>? services = null)
    : RunbookStep(id, StepKind.SignIn, name, purpose, [])
{
    /// <inheritdoc />
    public override IReadOnlyList<StepFact> Plan => Facts();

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

        SignInStatus status = await session.SignIn.CheckAsync(Also(), cancellationToken).ConfigureAwait(false);
        if (status is { State: SignInState.SignedIn, Who: { } who })
        {
            string account = who.Name ?? who.ObjectId;
            return new StepOutcome(CloudTexts.StepSignedIn.With(new TextValue("account", account)), [new StepFact(CloudTexts.StepAccount.With(), account)]);
        }

        // Only services of the runbook's own need the person: they are named, and the reason left
        // out, as the Azure CLI gives the reason for its whole sign-in. Sign in signs in to each.
        if (status.State != SignInState.Failed && status.NeedsPerson.Count > 0 && !status.NeedsPerson.Any(session.SignIn.Scopes.Contains))
        {
            throw new AuthException(CloudTexts.StepSignInService.With(new TextValue("services", Listed([.. status.NeedsPerson.Select(Named)]))), CloudTexts.StepSignInNotReadyHint.With());
        }

        string why = status.Problem is { } problem ? string.Join(' ', new[] { problem.Text, problem.Hint }.OfType<string>()) : status.State.ToString();
        throw new AuthException(CloudTexts.StepSignInNotReady.With(new TextValue("problem", why)), CloudTexts.StepSignInNotReadyHint.With());
    }

    private List<StepFact> Facts()
    {
        TenantProfile open = session.Profile;
        return
        [
            new StepFact(CloudTexts.StepProfile.With(), open.Name),
            new StepFact(CloudTexts.StepTenant.With(), open.TenantId),
            new StepFact(CloudTexts.StepSignInMethod.With(), (open.Auth == SignInMethod.AzureCli ? CloudTexts.StepSignInCli : CloudTexts.StepSignInBrowser).Format()),
            new StepFact(CloudTexts.StepSignInServices.With(), string.Join(", ", session.SignIn.Scopes.Concat(Also()).Distinct(StringComparer.Ordinal).Select(Named))),
        ];
    }

    // The scopes of the services given that the profile's cloud has: Defender for Endpoint is in
    // no China cloud, and its steps say so themselves.
    private IReadOnlyList<string> Also() => [.. (services?.Invoke() ?? []).Select(session.Profile.Cloud.ScopeOf).OfType<string>().Distinct(StringComparer.Ordinal)];

    private static string Listed(IReadOnlyList<string> names) => names.Count < 2
        ? string.Concat(names)
        : CloudTexts.StepSignInServicesAnd.Format(new TextValue("rest", string.Join(", ", names.Take(names.Count - 1))), new TextValue("last", names[^1]));

    // A service by the name its errors give it, found by the scope its token is asked for.
    private string Named(string scope) =>
        Enum.GetValues<CloudService>().FirstOrDefault(service => string.Equals(session.Profile.Cloud.ScopeOf(service), scope, StringComparison.Ordinal)) switch
        {
            CloudService.Graph => GraphApi.Name,
            CloudService.DefenderForEndpoint => DefenderApi.Name,
            CloudService.LogAnalytics => LogAnalyticsApi.Name,
            CloudService.KeyVault => KeyVaultApi.Name,
            CloudService.ResourceManager or _ => ResourceManagerApi.Name,
        };
}
