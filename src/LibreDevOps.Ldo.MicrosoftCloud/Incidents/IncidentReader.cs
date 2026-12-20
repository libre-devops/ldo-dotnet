using System.Globalization;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Fields;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Clouds;
using LibreDevOps.Ldo.MicrosoftCloud.Graph;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Incidents;

/// <summary>
/// Reads Defender XDR's incident queue, Sentinel's incidents included, through Graph's security
/// API. Graph filters on the window, the status, the severity and a named owner; incidents with no
/// owner, and those from some services, are picked here, as Graph's filter takes neither. The
/// order is decided here too. Each incident comes with its alerts.
/// </summary>
/// <param name="graph">Graph, for the signed-in person.</param>
/// <param name="signIn">How the profile signs in, for the hint a refusal is given; the Azure CLI, the settings' own default, when not said.</param>
/// <param name="cloud">The tenant's cloud, whose Defender portal an incident's page must be on to be offered; none is offered when null.</param>
public sealed class IncidentReader(ApiClient graph, SignInMethod signIn = SignInMethod.AzureCli, Cloud? cloud = null)
{
    /// <summary>The most incidents Graph gives on one page.</summary>
    public const int PageSize = 50;

    /// <summary>The longest owner's name a query may filter on: longer than any user principal name.</summary>
    public const int LongestOwner = 256;

    private const string Path = "/v1.0/security/incidents";
    private const string MePath = "/v1.0/me";
    private const string GraphRequestsNextLink = "@odata.nextLink";

    /// <summary>Reads the incidents a query asks for, most severe first and newest first within a severity.</summary>
    /// <param name="query">Which to read.</param>
    /// <param name="cancellationToken">Stops the read.</param>
    /// <returns>The incidents.</returns>
    /// <exception cref="InputException">The query's owner is too long, or holds a character that can't go into a filter.</exception>
    /// <exception cref="ApiException">Graph refused, or did not answer: a refusal for want of a permission says which.</exception>
    public async Task<IReadOnlyList<Incident>> ListAsync(IncidentQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (query.AssignedTo is { } owner && (owner.Length > LongestOwner || owner.Any(char.IsControl)))
        {
            throw new InputException(CloudTexts.IncidentOwnerBad.With());
        }

        string filter = Filter(query);
        KeyValuePair<string, string>[] asked =
        [
            new("$expand", "alerts"),
            new("$top", PageSize.ToString(CultureInfo.InvariantCulture)),
            .. filter.Length > 0 ? [new KeyValuePair<string, string>("$filter", filter)] : Array.Empty<KeyValuePair<string, string>>(),
        ];
        try
        {
            PagedItems read = await graph.ListAsync(new ReadRequest(Path, Path, asked), GraphRequestsNextLink, cancellationToken).ConfigureAwait(false);
            return MostSevere(read.Items.Select(Incident.Read).Where(incident => Wanted(incident, query)));
        }
        catch (ApiException error) when (NeedsScopeHint(error))
        {
            throw Explained(error);
        }
    }

    /// <summary>
    /// The signed-in user's principal name, read from Graph as the user it signs in as: what an
    /// incident's owner holds when it is theirs. Null when the profile signs in as an app, which
    /// is no user.
    /// </summary>
    /// <param name="cancellationToken">Stops the read.</param>
    /// <returns>The name, or null.</returns>
    /// <exception cref="ApiException">Graph refused for another reason, or did not answer.</exception>
    public async Task<string?> SignedInUserAsync(CancellationToken cancellationToken)
    {
        try
        {
            ApiResponse answer = await graph.GetAsync(new ReadRequest(MePath, MePath, [new("$select", "userPrincipalName")]), cancellationToken).ConfigureAwait(false);
            string name = JsonFields.Text(answer.Body, "userPrincipalName");
            return name.Length > 0 ? name : null;
        }
        catch (ApiException error) when (error.Status is 400 or 404)
        {
            // Graph answers a sign-in that is no user's with one of these.
            return null;
        }
    }

    /// <summary>Reads one incident, with its alerts.</summary>
    /// <param name="id">Its id.</param>
    /// <param name="cancellationToken">Stops the read.</param>
    /// <returns>The incident.</returns>
    /// <exception cref="InputException">The id is not an incident's.</exception>
    /// <exception cref="NotFoundException">There is no such incident.</exception>
    /// <exception cref="ApiException">Graph refused, or did not answer.</exception>
    public async Task<Incident> ReadAsync(string id, CancellationToken cancellationToken)
    {
        string path = $"{Path}/{Id(id)}";
        try
        {
            ApiResponse answer = await graph.GetAsync(new ReadRequest(Path + "/{id}", path, [new("$expand", "alerts")]), cancellationToken).ConfigureAwait(false);
            return Incident.Read(answer.Body);
        }
        catch (ApiException error) when (error.Status == 404)
        {
            throw new NotFoundException(CloudTexts.IncidentNotFound.With(new TextValue("id", id)));
        }
        catch (ApiException error) when (NeedsScopeHint(error))
        {
            throw Explained(error);
        }
    }

    /// <summary>
    /// An incident's own page in the Defender portal, to offer to open: the address Graph gave for
    /// it, only when it is https on the portal of the tenant's cloud. Null for any other, and for
    /// every incident when the reader was not told the cloud.
    /// </summary>
    /// <param name="incident">The incident.</param>
    /// <returns>The page, or null.</returns>
    public Uri? PageOf(Incident incident)
    {
        ArgumentNullException.ThrowIfNull(incident);
        return cloud?.InDefenderPortal(incident.WebUrl);
    }

    /// <summary>
    /// An alert's own page in the Defender portal, to offer to open: the address Graph gave for it,
    /// only when it is https on the portal of the tenant's cloud. Null for any other, and for every
    /// alert when the reader was not told the cloud.
    /// </summary>
    /// <param name="alert">The alert.</param>
    /// <returns>The page, or null.</returns>
    public Uri? PageOf(IncidentAlert alert)
    {
        ArgumentNullException.ThrowIfNull(alert);
        return cloud?.InDefenderPortal(alert.WebUrl);
    }

    /// <summary>An incident's id, once it is one: it goes into a path. Written one way, so that 007 and 7 are the same.</summary>
    /// <param name="id">The id as given.</param>
    /// <returns>The id.</returns>
    /// <exception cref="InputException">It is not a number.</exception>
    public static string Id(string id)
    {
        string trimmed = (id ?? string.Empty).Trim();
        if (trimmed.Length == 0 || trimmed.Length > 18 || !trimmed.All(char.IsAsciiDigit))
        {
            throw new InputException(CloudTexts.IncidentIdBad.With(new TextValue("id", id ?? string.Empty)));
        }

        return long.Parse(trimmed, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>Most severe first, and newest first within a severity.</summary>
    /// <param name="incidents">The incidents.</param>
    /// <returns>Them, in that order.</returns>
    public static IReadOnlyList<Incident> MostSevere(IEnumerable<Incident> incidents) =>
        [.. incidents.OrderBy(incident => IncidentSeverities.Rank(incident.Severity)).ThenByDescending(incident => incident.Created ?? DateTimeOffset.MinValue)];

    /// <summary>The filter Graph is sent for a query: empty when it asks for nothing Graph filters on.</summary>
    /// <param name="query">The query.</param>
    /// <returns>The OData filter.</returns>
    internal static string Filter(IncidentQuery query)
    {
        List<string> terms = [];
        if (query.Since is { } since)
        {
            string field = query.ByUpdated ? "lastUpdateDateTime" : "createdDateTime";
            terms.Add($"{field} ge {since.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture)}");
        }

        AddEither(terms, "status", query.OpenOnly ? IncidentSeverities.Open : []);
        AddEither(terms, "severity", query.Severities);

        // A named owner is Graph's to filter on. No owner is not: its documents give assignedTo
        // only as a name, null when there is none, so Wanted picks those.
        AddEither(terms, "assignedTo", query.AssignedTo is { Length: > 0 } owner ? [owner] : []);
        return string.Join(" and ", terms);
    }

    // What Graph's filter can't say: no owner, and an alert from one of some services. A named
    // owner, which Graph has filtered on, is checked again whatever its case: it costs nothing, and
    // a check never reads more than it was asked for.
    private static bool Wanted(Incident incident, IncidentQuery query) =>
        (query.AssignedTo is null || string.Equals(incident.AssignedTo.Trim(), query.AssignedTo, StringComparison.OrdinalIgnoreCase))
        && (query.Sources.Count == 0 || incident.Alerts.Any(alert => query.Sources.Contains(alert.Source, StringComparer.Ordinal)));

    private static void AddEither(List<string> terms, string field, IReadOnlyList<string> values)
    {
        if (values.Count == 0)
        {
            return;
        }

        string either = string.Join(" or ", values.Select(value => $"{field} eq '{value.Replace("'", "''", StringComparison.Ordinal)}'"));
        terms.Add(values.Count > 1 ? $"({either})" : either);
    }

    // Graph's own hint for its code, a suspended service, and a demand for a stronger sign-in
    // each say more than the permission incidents need.
    private static bool NeedsScopeHint(ApiException error) =>
        error.Status is 401 or 403
        && error.Challenge is null
        && error.Hint?.Code is not "http.hint.suspended"
        && !GraphApi.Hints.ContainsKey(error.ServiceCode ?? string.Empty);

    private ApiException Explained(ApiException error) =>
        new(error.What, Refusals.ScopeHint(signIn, CloudTexts.IncidentHintScope, CloudTexts.IncidentHintScopeApp).With(), error)
        {
            Api = error.Api,
            Status = error.Status,
            ServiceCode = error.ServiceCode,
            RequestId = error.RequestId,
        };
}
