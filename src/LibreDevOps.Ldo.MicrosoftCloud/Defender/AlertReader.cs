using System.Globalization;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Defender;

/// <summary>
/// Reads the tenant's alerts in Defender for Endpoint, as <c>ldo xdr alerts</c> does: those raised
/// over a window, the newest first. The window is filtered by Defender; severity and status are left
/// to the caller, as the CLI does. It only reads.
/// </summary>
/// <param name="defender">Defender for Endpoint's API, or null where the cloud has none.</param>
/// <param name="cloud">The cloud's name, for saying it has no Defender.</param>
/// <param name="clock">The time now, for the window.</param>
public sealed class AlertReader(ApiClient? defender, string cloud, TimeProvider clock)
{
    /// <summary>The most alerts read at once.</summary>
    public const int Most = 1000;

    private const string Path = "/api/alerts";
    private const string NextLink = "@odata.nextLink";

    /// <summary>The alerts raised over a window, resolved ones included, the newest first.</summary>
    /// <param name="window">How far back.</param>
    /// <param name="cancellationToken">Stops the read.</param>
    /// <returns>The alerts, and whether there may be more than <see cref="Most"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The window is not more than nothing.</exception>
    public Task<AlertList> ReadAsync(TimeSpan window, CancellationToken cancellationToken) =>
        ReadAsync(window, static _ => true, cancellationToken);

    /// <summary>
    /// The alerts raised over a window that are wanted, the newest first. What is wanted is chosen
    /// before the newest <see cref="Most"/> are kept, so an older alert that is wanted is never left
    /// out for newer ones that are not.
    /// </summary>
    /// <param name="window">How far back.</param>
    /// <param name="wanted">Whether an alert is wanted, such as one not resolved, from a severity up.</param>
    /// <param name="cancellationToken">Stops the read.</param>
    /// <returns>The alerts wanted, and whether there may be more of them than were given.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The window is not more than nothing.</exception>
    public async Task<AlertList> ReadAsync(TimeSpan window, Func<MachineAlert, bool> wanted, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(window, TimeSpan.Zero);
        ArgumentNullException.ThrowIfNull(wanted);
        ApiClient client = defender ?? throw new ConfigException(CloudTexts.DefenderNoCloud.With(new TextValue("cloud", cloud)), CloudTexts.DefenderNoCloudHint.With());
        DateTimeOffset since = clock.GetUtcNow() - window;
        string from = since.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
        PagedItems read;
        try
        {
            read = await client.ListAsync(new ReadRequest(Path, Path, [new("$filter", $"alertCreationTime ge {from}"), new("$top", Most.ToString(CultureInfo.InvariantCulture))]), NextLink, cancellationToken).ConfigureAwait(false);
        }
        catch (ApiException error) when (Refusals.NeedsScopeHint(error))
        {
            throw Refusals.Explained(error, CloudTexts.AlertsHintScope.With());
        }

        List<MachineAlert> alerts = [.. read.Items
            .Select(MachineAlert.Read)
            .Where(alert => (alert.Created is null || alert.Created >= since) && wanted(alert))
            .OrderByDescending(alert => alert.Created ?? DateTimeOffset.MinValue)];

        // A full first page with no next one may be every alert in the window, or only the first
        // Most of them if Defender stops at $top: the read cannot tell, so it says there may be more.
        bool stopped = read.Pages == 1 && read.Items.Count >= Most;
        return new AlertList([.. alerts.Take(Most)], stopped || alerts.Count > Most);
    }
}

/// <summary>Alerts read over a window.</summary>
/// <param name="Alerts">The alerts, the newest first.</param>
/// <param name="Capped">Whether there may be more than were given: more were found than <see cref="AlertReader.Most"/>, or Defender may have stopped there.</param>
public sealed record AlertList(IReadOnlyList<MachineAlert> Alerts, bool Capped);
