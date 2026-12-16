using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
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
    private readonly TimeProvider clock;

    internal PimReader(ApiClient resourceManager, ApiClient graph, TimeProvider clock)
    {
        azure = new AzureRoles(resourceManager);
        entra = new EntraRoles(graph);
        groups = new GroupRoles(graph);
        this.clock = clock;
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
            return new AreaRead(area, Standings.Join(lists), lists.Requests, null, clock.GetUtcNow());
        }
        catch (LdoException error)
        {
            return new AreaRead(area, [], [], Warning(area, error), clock.GetUtcNow());
        }
    }

    // PIM's own hint comes first where it says more than the service's error does.
    private static Problem Warning(PimArea area, LdoException error)
    {
        Problem problem = Problem.From(error);
        string said = problem.Text + " " + problem.ServiceCode;
        if (said.Contains("AadPremiumLicenseRequired", StringComparison.Ordinal) || said.Contains("TenantNotOnboarded", StringComparison.Ordinal))
        {
            return problem with { Hint = CloudTexts.PimHintLicence.With().ToString(), HintCode = CloudTexts.PimHintLicence.Id };
        }

        bool graphArea = area is PimArea.Entra or PimArea.Groups;
        return graphArea && (problem.Status == 403 || said.Contains("PermissionScopeNotGranted", StringComparison.Ordinal))
            ? problem with { Hint = CloudTexts.PimHintScopes.With().ToString(), HintCode = CloudTexts.PimHintScopes.Id }
            : problem;
    }
}
