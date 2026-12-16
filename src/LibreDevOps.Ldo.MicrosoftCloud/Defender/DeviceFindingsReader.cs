using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Defender;

/// <summary>
/// Reads what Defender for Endpoint has found on one device: its alerts and its vulnerabilities.
/// It only reads.
/// </summary>
/// <param name="defender">Defender for Endpoint's API, or null where the cloud has none.</param>
/// <param name="cloud">The cloud's name, for saying it has no Defender.</param>
public sealed class DeviceFindingsReader(ApiClient? defender, string cloud)
{
    private const string NextLink = "@odata.nextLink";

    /// <summary>The device's alerts, resolved ones included, the newest first.</summary>
    /// <param name="machineId">The device's Defender id: 40 hex characters.</param>
    /// <param name="cancellationToken">Stops the read.</param>
    /// <returns>The alerts.</returns>
    /// <exception cref="InputException">The id is not a Defender device id.</exception>
    /// <exception cref="NotFoundException">Defender has no device with that id.</exception>
    public async Task<IReadOnlyList<MachineAlert>> AlertsAsync(string machineId, CancellationToken cancellationToken)
    {
        IReadOnlyList<System.Text.Json.JsonElement> items = await ListAsync(machineId, "alerts", CloudTexts.AlertHintScope.With(), cancellationToken).ConfigureAwait(false);
        return [.. items.Select(MachineAlert.Read).OrderByDescending(alert => alert.Created ?? DateTimeOffset.MinValue)];
    }

    /// <summary>The device's vulnerabilities, the most severe first, and the highest scored first within a severity.</summary>
    /// <param name="machineId">The device's Defender id: 40 hex characters.</param>
    /// <param name="cancellationToken">Stops the read.</param>
    /// <returns>The vulnerabilities.</returns>
    /// <exception cref="InputException">The id is not a Defender device id.</exception>
    /// <exception cref="NotFoundException">Defender has no device with that id.</exception>
    public async Task<IReadOnlyList<Vulnerability>> VulnerabilitiesAsync(string machineId, CancellationToken cancellationToken)
    {
        IReadOnlyList<System.Text.Json.JsonElement> items = await ListAsync(machineId, "vulnerabilities", CloudTexts.VulnerabilityHintScope.With(), cancellationToken).ConfigureAwait(false);
        return [.. items.Select(Vulnerability.Read).OrderByDescending(found => DefenderSeverity.Rank(found.Severity)).ThenByDescending(found => found.Cvss ?? 0)];
    }

    private async Task<IReadOnlyList<System.Text.Json.JsonElement>> ListAsync(string machineId, string what, Phrase scopeHint, CancellationToken cancellationToken)
    {
        string id = MachineReader.Id(machineId);
        ApiClient client = defender ?? throw new ConfigException(CloudTexts.DefenderNoCloud.With(new TextValue("cloud", cloud)), CloudTexts.DefenderNoCloudHint.With());
        try
        {
            PagedItems read = await client.ListAsync(new ReadRequest($"/api/machines/{{id}}/{what}", $"/api/machines/{id}/{what}", null), NextLink, cancellationToken).ConfigureAwait(false);
            return read.Items;
        }
        catch (ApiException error) when (error.Status == 404)
        {
            throw new NotFoundException(CloudTexts.MachineNotFound.With(new TextValue("id", id)));
        }
        catch (ApiException error) when (error.Status == 413)
        {
            // Too many vulnerabilities to send at once: Microsoft points to its export instead.
            throw DefenderErrors.Explained(error, CloudTexts.VulnerabilityHintTooMany.With());
        }
        catch (ApiException error) when (DefenderErrors.NeedsScopeHint(error))
        {
            throw DefenderErrors.Explained(error, scopeHint);
        }
    }
}
