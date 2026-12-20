using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Clouds;
using LibreDevOps.Ldo.MicrosoftCloud.Defender;
using LibreDevOps.Ldo.MicrosoftCloud.Devices;
using LibreDevOps.Ldo.MicrosoftCloud.Pim;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.App.Runs;

/// <summary>
/// What a profile's sign-in is known not to reach, for one step: said before a run, on the
/// builder's card and the run page, and never a reason to stop either. It knows only what each
/// step's own reader says when it is refused. The Azure CLI's token carries the Graph permissions
/// Microsoft gave the Azure CLI's own app, and no others: not hunting through Graph, incidents,
/// alerts from every service, Conditional Access, or PIM for Entra roles and groups, so those steps
/// can't run on it, and the approvals check reads Azure roles alone. The permissions of cases and
/// detection rules are there only once an admin has consented them for the Azure CLI's app. A service
/// the Azure CLI signs in to one at a time with az login --scope,
/// such as Defender for Endpoint, is not here: the runbook's Sign in step asks for its token as a
/// run starts, and names it when it needs the person. A profile with browser sign-in reaches what
/// its own app registration is given, which the app can't know until it asks.
/// </summary>
/// <param name="CantRun">Whether the step can't run at all with this sign-in, rather than reading less.</param>
/// <param name="Line">What to say, with what to do.</param>
/// <param name="Why">Why: the hint the step's reader gives this sign-in when it is refused.</param>
public sealed record StepReach(bool CantRun, string Line, string Why)
{
    /// <summary>
    /// What a runbook's page says of the step, in its panel and on its box: the card's line, but
    /// for a step that can't run only that it can't, as nothing on the page changes the step. The
    /// page's own line says what to do.
    /// </summary>
    public string RunLine => CantRun ? AppTexts.ReachBlockCant.Format() : Line;

    /// <summary>What a sign-in is known not to reach of a step, as the settings file writes it.</summary>
    /// <param name="step">The step.</param>
    /// <param name="signIn">How the profile it runs on signs in; null when that isn't known.</param>
    /// <returns>What to say, or null when nothing is known.</returns>
    public static StepReach? Of(StepSettings step, SignInMethod? signIn) => signIn != SignInMethod.AzureCli ? null : step switch
    {
        HuntStepSettings { Workspace: null } => Cant(AppTexts.ReachCantHunt, CloudTexts.HuntingHintScope),
        IncidentsStepSettings => Cant(AppTexts.ReachCant, CloudTexts.IncidentHintScope),
        AlertsStepSettings { Source: AlertSource.All } => Cant(AppTexts.ReachCant, CloudTexts.AlertsAllHintScope),
        IncidentReadStepSettings => Cant(AppTexts.ReachCant, CloudTexts.IncidentHintScope),
        ConditionalAccessStepSettings => Cant(AppTexts.ReachCant, CloudTexts.ConditionalAccessHintScope),

        // The Azure CLI's token carries the permissions of cases and detection rules once an admin has consented them for the Azure CLI's app.
        CasesStepSettings => new StepReach(false, AppTexts.ReachCases.Format(), CloudTexts.CasesHintScope.Format()),
        DetectionsStepSettings => new StepReach(false, AppTexts.ReachDetections.Format(), CloudTexts.DetectionsHintScope.Format()),

        // The PIM read fails when any area can't be read, so it can't run either.
        PimStepSettings { Role.Area: not PimArea.Azure } or PimReadStepSettings => Cant(AppTexts.ReachCant, CloudTexts.PimHintScopes),
        ApprovalsStepSettings => new StepReach(false, AppTexts.ReachApprovals.Format(), CloudTexts.PimHintScopes.Format()),

        // A pivot is a hunt in Defender XDR, which has no workspace to run in instead.
        PivotStepSettings => Cant(AppTexts.ReachCant, CloudTexts.HuntingHintScope),
        DeviceChecksStepSettings check => DeviceChecks(check),
        _ => null,
    };

    /// <summary>What a sign-in is known not to reach of a kind of step, as the builder's list of steps to add says it.</summary>
    /// <param name="kind">The kind, as the settings file names it.</param>
    /// <param name="signIn">How the profile the runbook runs on signs in; null when that isn't known.</param>
    /// <returns>What to say, or null when nothing is known.</returns>
    public static string? OfBlock(string kind, SignInMethod? signIn) => signIn != SignInMethod.AzureCli ? null : kind switch
    {
        "hunt" => AppTexts.ReachBlockHunt.Format(),
        "incidents" or "pim-read" => AppTexts.ReachBlockCant.Format(),
        "pim" => AppTexts.ReachBlockPim.Format(),
        "approvals" => AppTexts.ReachBlockApprovals.Format(),
        "pivot" => AppTexts.ReachBlockCant.Format(),
        "device-checks" => AppTexts.ReachBlockDeviceChecks.Format(),
        "incident" or "conditional-access" => AppTexts.ReachBlockCant.Format(),
        "cases" or "detections" => AppTexts.ReachBlockConsent.Format(),
        _ => null,
    };

    /// <summary>
    /// What the open profile's sign-in is known not to reach of each step of a runbook, by the
    /// step's id. None for a runbook set to another profile: it stops at its Sign in step here,
    /// before anything else is asked.
    /// </summary>
    /// <param name="runbook">The runbook, as the settings file writes it.</param>
    /// <param name="open">The profile it runs on.</param>
    /// <returns>What to say of each step that has something said of it.</returns>
    public static IReadOnlyDictionary<string, StepReach> Of(RunbookSettings runbook, TenantProfile open)
    {
        ArgumentNullException.ThrowIfNull(runbook);
        ArgumentNullException.ThrowIfNull(open);
        Dictionary<string, StepReach> found = new(StringComparer.Ordinal);

        // Profile names are told apart by case, as the Sign in step tells them apart.
        if (runbook.Steps.OfType<SignInStepSettings>().Any(signIn => signIn.Profile is { } named && !string.Equals(named, open.Name, StringComparison.Ordinal)))
        {
            return found;
        }

        foreach ((string id, StepReach? reach) in runbook.Steps.Select(step => (step.Basics.Id, Reach: Of(step, open.Auth))).Where(each => each.Reach is not null))
        {
            found[id] = reach!;
        }

        return found;
    }

    /// <summary>
    /// The services a runbook's steps ask a token for on a profile, each once, in the order the
    /// steps first use them: what its Sign in step looks at as a run starts. A step turned off on
    /// this device asks for nothing.
    /// </summary>
    /// <param name="runbook">The runbook, as the settings file writes it.</param>
    /// <param name="profile">The profile it runs on: its vaults and its own workspace are used too.</param>
    /// <param name="turnedOff">The ids of the steps turned off; none when null.</param>
    /// <returns>The services.</returns>
    public static IReadOnlyList<CloudService> ServicesOf(RunbookSettings runbook, TenantProfile profile, IReadOnlySet<string>? turnedOff = null)
    {
        ArgumentNullException.ThrowIfNull(runbook);
        ArgumentNullException.ThrowIfNull(profile);
        return [.. runbook.Steps.Where(step => turnedOff?.Contains(step.Basics.Id) != true).SelectMany(step => Uses(step, profile)).Distinct()];
    }

    // As each step's readers ask: Resource Manager for Azure, Graph for Entra, and each service of
    // its own. A step with nothing to read, such as one with no workspace, asks for nothing.
    private static IEnumerable<CloudService> Uses(StepSettings step, TenantProfile profile) => step switch
    {
        PimStepSettings { Role.Area: PimArea.Azure } or DefenderForCloudStepSettings => [CloudService.ResourceManager],
        PimStepSettings or IncidentsStepSettings or AlertsStepSettings { Source: AlertSource.All } or HuntStepSettings { Workspace: null } => [CloudService.Graph],
        IncidentReadStepSettings or DetectionsStepSettings or ConditionalAccessStepSettings => [CloudService.Graph],
        PimReadStepSettings or ApprovalsStepSettings => [CloudService.ResourceManager, CloudService.Graph],
        HuntStepSettings => [CloudService.LogAnalytics],
        AlertsStepSettings or DevicesStepSettings => [CloudService.DefenderForEndpoint],
        ExpiryStepSettings when profile.Vaults.Count > 0 => [CloudService.Graph, CloudService.KeyVault],
        ExpiryStepSettings => [CloudService.Graph],
        IngestionStepSettings ingestion when (ingestion.Workspace ?? profile.Workspace) is not null => [CloudService.LogAnalytics],
        CasesStepSettings or PivotStepSettings => [CloudService.Graph],
        DeviceChecksStepSettings check => DeviceServices(check.Checks ?? DeviceChecksStep.CheckKeys),
        _ => [],
    };

    // Entra ID, Intune and the antivirus hunt through Graph, and Defender for Endpoint of its own.
    private static IEnumerable<CloudService> DeviceServices(IReadOnlyList<string> checks)
    {
        if (checks.Any(key => key is "entra" or "intune" or "compliant" or "antivirus"))
        {
            yield return CloudService.Graph;
        }

        if (checks.Any(key => key is "defender" or "active"))
        {
            yield return CloudService.DefenderForEndpoint;
        }
    }

    // Intune's devices and the antivirus hunt refuse the Azure CLI's token, as their readers say;
    // Entra ID and Defender for Endpoint do not. A step that makes only refused checks can't run,
    // and one that makes others too checks those.
    private static StepReach? DeviceChecks(DeviceChecksStepSettings check)
    {
        IReadOnlyList<string> checks = check.Checks ?? DeviceChecksStep.CheckKeys;
        string[] refused = [.. checks.Where(key => key is "intune" or "compliant" or "antivirus")];
        if (refused.Length == 0)
        {
            return null;
        }

        string why = string.Join(
            ' ',
            new[] { refused.Any(key => key is "intune" or "compliant") ? CloudTexts.IntuneHintScope : null, refused.Contains("antivirus") ? CloudTexts.HuntingHintScope : null }
                .OfType<TextEntry>()
                .Select(hint => hint.Format()));
        return refused.Length == checks.Count
            ? new StepReach(true, AppTexts.ReachCant.Format(), why)
            : new StepReach(false, AppTexts.ReachDeviceChecks.Format(new TextValue("checks", string.Join(", ", DeviceChecksStep.Labels(refused)))), why);
    }

    private static StepReach Cant(TextEntry line, TextEntry why) => new(true, line.Format(), why.Format());
}
