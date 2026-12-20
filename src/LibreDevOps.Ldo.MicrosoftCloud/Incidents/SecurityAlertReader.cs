using System.Globalization;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.MicrosoftCloud.Defender;
using LibreDevOps.Ldo.MicrosoftCloud.Graph;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Incidents;

/// <summary>
/// Reads the tenant's alerts from every service Defender XDR gathers them from (Defender for
/// Endpoint, Office 365, Identity, Cloud Apps, Entra ID Protection and the rest) through Graph's
/// security API, as the incident queue is read: Graph filters on the window, the status and the
/// severity, and every page is read. The order is decided here, and the newest
/// <see cref="AlertReader.Most" /> are kept, as Defender for Endpoint's alerts are. It only reads.
/// </summary>
/// <param name="graph">Graph, for the signed-in person.</param>
/// <param name="clock">The time now, for the window.</param>
/// <param name="signIn">How the profile signs in, for the hint a refusal is given; the Azure CLI, the settings' own default, when not said.</param>
public sealed class SecurityAlertReader(ApiClient graph, TimeProvider clock, SignInMethod signIn = SignInMethod.AzureCli)
{
    private const string Path = "/v1.0/security/alerts_v2";
    private const string GraphRequestsNextLink = "@odata.nextLink";

    /// <summary>
    /// The alerts raised over a window, the newest first: from a severity up, and only those not
    /// resolved when asked. What is wanted is chosen before the newest are kept, so an older alert
    /// that is wanted is never left out for newer ones that are not.
    /// </summary>
    /// <param name="window">How far back.</param>
    /// <param name="severity">The least severe read (high, medium, low or informational), or null for every severity.</param>
    /// <param name="openOnly">Whether only alerts not resolved are read: new, or in progress.</param>
    /// <param name="cancellationToken">Stops the read.</param>
    /// <returns>The alerts, and whether there were more than were kept.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The window is not more than nothing.</exception>
    /// <exception cref="ArgumentException">The severity is not one.</exception>
    /// <exception cref="ApiException">Graph refused, or did not answer: a refusal for want of a permission says which.</exception>
    public async Task<SecurityAlertList> ReadAsync(TimeSpan window, string? severity, bool openOnly, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(window, TimeSpan.Zero);
        IReadOnlyList<string> severities = severity is null ? [] : IncidentSeverities.From(severity);
        DateTimeOffset since = clock.GetUtcNow() - window;
        PagedItems read;
        try
        {
            read = await graph.ListAsync(new ReadRequest(Path, Path, [new("$filter", Filter(since, severities, openOnly))]), GraphRequestsNextLink, cancellationToken).ConfigureAwait(false);
        }
        catch (ApiException error) when (NeedsScopeHint(error))
        {
            throw Refusals.Explained(error, Refusals.ScopeHint(signIn, CloudTexts.AlertsAllHintScope, CloudTexts.AlertsAllHintScopeApp).With());
        }

        // Graph has filtered on each of these already: checked again, as it costs nothing, and a
        // check never shows more than it asked for.
        List<SecurityAlert> alerts = [.. read.Items
            .Select(SecurityAlert.Read)
            .Where(alert => alert.Alert.Created is null || alert.Alert.Created >= since)
            .Where(alert => !openOnly || alert.IsOpen)
            .Where(alert => severities.Count == 0 || severities.Contains(alert.Alert.Severity, StringComparer.OrdinalIgnoreCase))
            .OrderByDescending(alert => alert.Alert.Created ?? DateTimeOffset.MinValue)];
        return new SecurityAlertList([.. alerts.Take(AlertReader.Most)], alerts.Count > AlertReader.Most);
    }

    /// <summary>The filter Graph is sent: the window, then the statuses and the severities when only some are wanted.</summary>
    /// <param name="since">The start of the window.</param>
    /// <param name="severities">The severities wanted; every one when none.</param>
    /// <param name="openOnly">Whether only alerts not resolved are wanted.</param>
    /// <returns>The OData filter.</returns>
    internal static string Filter(DateTimeOffset since, IReadOnlyList<string> severities, bool openOnly)
    {
        List<string> terms = [$"createdDateTime ge {since.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture)}"];
        AddEither(terms, "status", openOnly ? SecurityAlert.Open : []);
        AddEither(terms, "severity", severities);
        return string.Join(" and ", terms);
    }

    // Each value is one the app knows, never one typed: quoted as OData quotes a string all the same.
    private static void AddEither(List<string> terms, string field, IReadOnlyList<string> values)
    {
        if (values.Count == 0)
        {
            return;
        }

        string either = string.Join(" or ", values.Select(value => $"{field} eq '{value.Replace("'", "''", StringComparison.Ordinal)}'"));
        terms.Add(values.Count > 1 ? $"({either})" : either);
    }

    // As the incident queue's reader decides: Graph's own hint for its code, a suspended service,
    // and a demand for a stronger sign-in each say more than the permission alerts need.
    private static bool NeedsScopeHint(ApiException error) =>
        Refusals.NeedsScopeHint(error) && !GraphApi.Hints.ContainsKey(error.ServiceCode ?? string.Empty);
}
