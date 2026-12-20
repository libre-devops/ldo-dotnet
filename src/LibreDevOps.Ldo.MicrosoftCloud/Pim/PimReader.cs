using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Pim;

/// <summary>
/// Reads the signed-in person's roles in PIM, an area at a time. An area that cannot be read
/// gives a warning and no rows, so a sign-in without Graph's PIM permissions still shows the Azure roles.
/// </summary>
public sealed class PimReader
{
    private readonly AzureRoles azure;
    private readonly EntraRoles entra;
    private readonly GroupRoles groups;
    private readonly PimPolicies policies;
    private readonly Requesters requesters;
    private readonly TimeProvider clock;
    private readonly SignInMethod signIn;

    internal PimReader(ApiClient resourceManager, ApiClient graph, TimeProvider clock, SignInMethod signIn = SignInMethod.AzureCli)
    {
        azure = new AzureRoles(resourceManager);
        entra = new EntraRoles(graph);
        groups = new GroupRoles(graph);
        policies = new PimPolicies(resourceManager, graph);
        requesters = new Requesters(graph);
        this.clock = clock;
        this.signIn = signIn;
    }

    /// <summary>Reads one area: its roles joined into one row each, and its requests.</summary>
    /// <param name="area">The area.</param>
    /// <param name="cancellationToken">Stops the read.</param>
    /// <returns>What was read, or a warning.</returns>
    public async Task<AreaRead> ReadAreaAsync(PimArea area, CancellationToken cancellationToken)
    {
        try
        {
            RoleLists lists = area switch
            {
                PimArea.Azure => await azure.ReadAsync(cancellationToken).ConfigureAwait(false),
                PimArea.Entra => await entra.ReadAsync(cancellationToken).ConfigureAwait(false),
                PimArea.Groups => await groups.ReadAsync(cancellationToken).ConfigureAwait(false),
                _ => throw new ArgumentOutOfRangeException(nameof(area), area, "Not a PIM area."),
            };
            DateTimeOffset now = clock.GetUtcNow();
            return new AreaRead(area, Standings.Join(lists, now), lists.Requests, null, now);
        }
        catch (LdoException error)
        {
            return new AreaRead(area, [], [], Warning(area, error), clock.GetUtcNow());
        }
    }

    /// <summary>Reads one area's requests waiting on the signed-in person to approve them, naming who made each.</summary>
    /// <param name="area">The area.</param>
    /// <param name="cancellationToken">Stops the read.</param>
    /// <returns>What was read, or a warning.</returns>
    public async Task<ApprovalsRead> ReadApprovalsAsync(PimArea area, CancellationToken cancellationToken)
    {
        try
        {
            IReadOnlyList<PimRequest> waiting = area switch
            {
                PimArea.Azure => await azure.ApprovalsAsync(cancellationToken).ConfigureAwait(false),
                PimArea.Entra => await entra.ApprovalsAsync(cancellationToken).ConfigureAwait(false),
                PimArea.Groups => await groups.ApprovalsAsync(cancellationToken).ConfigureAwait(false),
                _ => throw new ArgumentOutOfRangeException(nameof(area), area, "Not a PIM area."),
            };
            return new ApprovalsRead(area, Standings.Newest(await requesters.NameAsync(waiting, cancellationToken).ConfigureAwait(false)), null, clock.GetUtcNow());
        }
        catch (LdoException error)
        {
            return new ApprovalsRead(area, [], Warning(area, error), clock.GetUtcNow());
        }
    }

    /// <summary>Reads what a role's PIM policy asks of an activation.</summary>
    /// <param name="role">A role as read.</param>
    /// <param name="cancellationToken">Stops the read.</param>
    /// <returns>The settings, or why they could not be read.</returns>
    public async Task<SettingsRead> ReadSettingsAsync(Standing role, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(role);
        try
        {
            return new SettingsRead(role.Key, await policies.ReadAsync(role, cancellationToken).ConfigureAwait(false), null);
        }
        catch (LdoException error)
        {
            return new SettingsRead(role.Key, null, Warning(role.Key.Area, error));
        }
    }

    // PIM's own hint comes first where it says more than the service's error does.
    private Problem Warning(PimArea area, LdoException error) => AreaHint(area, Problem.From(error), signIn);

    /// <summary>
    /// Puts PIM's hint for an area on a problem, where it says more than the service's own: a
    /// licence, or Graph's PIM permissions, which the Azure CLI's token never carries and a
    /// profile's own app registration is given.
    /// </summary>
    internal static Problem AreaHint(PimArea area, Problem problem, SignInMethod signIn)
    {
        string said = problem.Text + " " + problem.ServiceCode;
        if (said.Contains("AadPremiumLicenseRequired", StringComparison.Ordinal) || said.Contains("TenantNotOnboarded", StringComparison.Ordinal))
        {
            return problem with { Hint = CloudTexts.PimHintLicence.With().ToString(), HintCode = CloudTexts.PimHintLicence.Id };
        }

        bool graphArea = area is PimArea.Entra or PimArea.Groups;
        TextEntry hint = Refusals.ScopeHint(signIn, CloudTexts.PimHintScopes, area == PimArea.Groups ? CloudTexts.PimHintScopesGroups : CloudTexts.PimHintScopesEntra);
        return graphArea && (problem.Status == 403 || said.Contains("PermissionScopeNotGranted", StringComparison.Ordinal))
            ? problem with { Hint = hint.With().ToString(), HintCode = hint.Id }
            : problem;
    }
}
