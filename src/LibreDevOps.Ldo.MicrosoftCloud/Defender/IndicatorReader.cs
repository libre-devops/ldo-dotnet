using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Defender;

/// <summary>
/// Reads the tenant's custom indicators in Defender for Endpoint, as <c>ldo xdr indicators</c> does,
/// the newest first. It only reads, though Defender has no read-only permission for them.
/// </summary>
/// <param name="defender">Defender for Endpoint's API, or null where the cloud has none.</param>
/// <param name="cloud">The cloud's name, for saying it has no Defender.</param>
public sealed class IndicatorReader(ApiClient? defender, string cloud)
{
    private const string Path = "/api/indicators";
    private const string NextLink = "@odata.nextLink";

    /// <summary>Every custom indicator the sign-in can see, the newest first.</summary>
    /// <param name="cancellationToken">Stops the read.</param>
    /// <returns>The indicators.</returns>
    public async Task<IReadOnlyList<Indicator>> ReadAsync(CancellationToken cancellationToken)
    {
        ApiClient client = defender ?? throw new ConfigException(CloudTexts.DefenderNoCloud.With(new TextValue("cloud", cloud)), CloudTexts.DefenderNoCloudHint.With());
        try
        {
            PagedItems read = await client.ListAsync(new ReadRequest(Path, Path, null), NextLink, cancellationToken).ConfigureAwait(false);
            return [.. read.Items.Select(Indicator.Read).OrderByDescending(indicator => indicator.Created ?? DateTimeOffset.MinValue)];
        }
        catch (ApiException error) when (Refusals.NeedsScopeHint(error))
        {
            throw Refusals.Explained(error, CloudTexts.IndicatorsHintScope.With());
        }
    }
}
