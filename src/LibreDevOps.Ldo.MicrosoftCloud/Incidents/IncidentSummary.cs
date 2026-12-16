namespace LibreDevOps.Ldo.MicrosoftCloud.Incidents;

/// <summary>How many incidents there are, by severity, status and the service that raised them.</summary>
/// <param name="Total">How many.</param>
/// <param name="BySeverity">How many of each severity, most severe first, those with none left out.</param>
/// <param name="ByStatus">How many in each status, the most first.</param>
/// <param name="BySource">How many each service raised an alert in, the most first.</param>
public sealed record IncidentSummary(
    int Total,
    IReadOnlyList<KeyValuePair<string, int>> BySeverity,
    IReadOnlyList<KeyValuePair<string, int>> ByStatus,
    IReadOnlyList<KeyValuePair<string, int>> BySource)
{
    /// <summary>Counts the incidents.</summary>
    /// <param name="incidents">The incidents.</param>
    /// <returns>The counts.</returns>
    public static IncidentSummary Of(IReadOnlyCollection<Incident> incidents)
    {
        ArgumentNullException.ThrowIfNull(incidents);
        List<KeyValuePair<string, int>> severities = [.. incidents
            .GroupBy(incident => IncidentSeverities.Name(incident.Severity), StringComparer.Ordinal)
            .OrderBy(group => IncidentSeverities.Rank(group.Key))
            .ThenBy(group => group.Key, StringComparer.Ordinal)
            .Select(group => KeyValuePair.Create(group.Key, group.Count()))];
        return new IncidentSummary(incidents.Count, severities, Most(incidents.Select(incident => incident.Status)), Most(incidents.SelectMany(incident => incident.SourceNames)));
    }

    private static List<KeyValuePair<string, int>> Most(IEnumerable<string> names) =>
        [.. names.GroupBy(name => name, StringComparer.Ordinal).OrderByDescending(group => group.Count()).ThenBy(group => group.Key, StringComparer.Ordinal).Select(group => KeyValuePair.Create(group.Key, group.Count()))];
}
