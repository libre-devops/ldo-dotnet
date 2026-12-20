using System.Text.Json;
using LibreDevOps.Ldo.Core.Fields;

namespace LibreDevOps.Ldo.MicrosoftCloud.Incidents;

/// <summary>One alert in an incident, with the devices and users its evidence names.</summary>
/// <param name="Id">Its id.</param>
/// <param name="Title">Its title.</param>
/// <param name="Severity">Graph's severity.</param>
/// <param name="Status">Graph's status.</param>
/// <param name="Source">The service that raised it: Graph's serviceSource.</param>
/// <param name="DetectionSource">What detected it: Graph's detectionSource.</param>
/// <param name="Created">When it was raised.</param>
/// <param name="Devices">The devices its evidence names, once each, in order.</param>
/// <param name="Users">The users its evidence names, once each, in order.</param>
public sealed record IncidentAlert(
    string Id,
    string Title,
    string Severity,
    string Status,
    string Source,
    string DetectionSource,
    DateTimeOffset? Created,
    IReadOnlyList<string> Devices,
    IReadOnlyList<string> Users)
{
    /// <summary>The service that raised it, by the name the portal gives it.</summary>
    public string SourceName => IncidentSources.Name(Source);

    /// <summary>Its page in the Defender portal, when Graph gave one: its alertWebUrl, kept only when it is https.</summary>
    public Uri? WebUrl { get; init; }

    /// <summary>Reads an alert as Graph gives it.</summary>
    /// <param name="item">The alert.</param>
    /// <returns>The alert.</returns>
    internal static IncidentAlert Read(JsonElement item)
    {
        List<string> devices = [];
        List<string> users = [];
        foreach (JsonElement evidence in JsonFields.Items(item, "evidence"))
        {
            string kind = JsonFields.Text(evidence, "@odata.type");
            if (kind.EndsWith("deviceEvidence", StringComparison.Ordinal))
            {
                Add(devices, JsonFields.Text(evidence, "deviceDnsName"), JsonFields.Text(evidence, "hostName"));
            }
            else if (kind.EndsWith("userEvidence", StringComparison.Ordinal))
            {
                JsonElement account = JsonFields.Mapping(evidence, "userAccount");
                Add(users, JsonFields.Text(account, "userPrincipalName"), JsonFields.Text(account, "accountName"));
            }
        }

        return new IncidentAlert(
            JsonFields.Text(item, "id"),
            JsonFields.Text(item, "title"),
            JsonFields.Text(item, "severity"),
            JsonFields.Text(item, "status"),
            JsonFields.Text(item, "serviceSource"),
            JsonFields.Text(item, "detectionSource"),
            JsonFields.When(item, "createdDateTime"),
            devices,
            users)
        {
            WebUrl = Incident.Page(JsonFields.Text(item, "alertWebUrl")),
        };
    }

    // The first name given, once.
    private static void Add(List<string> names, string name, string otherwise)
    {
        string chosen = name.Length > 0 ? name : otherwise;
        if (chosen.Length > 0 && !names.Contains(chosen, StringComparer.OrdinalIgnoreCase))
        {
            names.Add(chosen);
        }
    }
}
