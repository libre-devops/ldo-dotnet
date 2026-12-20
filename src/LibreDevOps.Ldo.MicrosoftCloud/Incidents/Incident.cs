using System.Text.Json;
using LibreDevOps.Ldo.Core.Fields;

namespace LibreDevOps.Ldo.MicrosoftCloud.Incidents;

/// <summary>One incident in Defender XDR's queue, Sentinel's included, with its alerts.</summary>
/// <param name="Id">Its id: a number.</param>
/// <param name="Title">Its title.</param>
/// <param name="Severity">Graph's severity.</param>
/// <param name="Status">Graph's status.</param>
/// <param name="Created">When it was raised.</param>
/// <param name="Updated">When it last changed.</param>
/// <param name="AssignedTo">Who owns it, or empty.</param>
/// <param name="Classification">What it was found to be, or empty.</param>
/// <param name="Determination">The determination under the classification, or empty.</param>
/// <param name="WebUrl">Its page in the Defender portal, when Graph gave one.</param>
/// <param name="Tags">Its tags: those people gave it, then Defender's own.</param>
/// <param name="Alerts">Its alerts, when they were asked for.</param>
public sealed record Incident(
    string Id,
    string Title,
    string Severity,
    string Status,
    DateTimeOffset? Created,
    DateTimeOffset? Updated,
    string AssignedTo,
    string Classification,
    string Determination,
    Uri? WebUrl,
    IReadOnlyList<string> Tags,
    IReadOnlyList<IncidentAlert> Alerts)
{
    /// <summary>The tags people gave it, without Defender's own.</summary>
    public IReadOnlyList<string> CustomTags { get; init; } = [];

    /// <summary>Its comments' text, oldest first.</summary>
    public IReadOnlyList<string> Comments { get; init; } = [];

    /// <summary>Why it was resolved, or empty.</summary>
    public string ResolvingComment { get; init; } = string.Empty;

    /// <summary>The incident it was merged into, when it was, or empty.</summary>
    public string RedirectedTo { get; init; } = string.Empty;

    /// <summary>Whether it is still open: active, in progress, or awaiting action.</summary>
    public bool IsOpen => IncidentSeverities.IsOpen(Status);

    /// <summary>The services that raised its alerts, by the portal's names, once each, in order.</summary>
    public IReadOnlyList<string> SourceNames => [.. Alerts.Where(alert => alert.Source.Length > 0).Select(alert => alert.SourceName).Distinct(StringComparer.Ordinal)];

    /// <summary>Every device its alerts name, once each, in order.</summary>
    public IReadOnlyList<string> Devices => [.. Alerts.SelectMany(alert => alert.Devices).Distinct(StringComparer.OrdinalIgnoreCase)];

    /// <summary>Every user its alerts name, once each, in order.</summary>
    public IReadOnlyList<string> Users => [.. Alerts.SelectMany(alert => alert.Users).Distinct(StringComparer.OrdinalIgnoreCase)];

    /// <summary>Reads an incident as Graph gives it, with its alerts when they were expanded.</summary>
    /// <param name="item">The incident.</param>
    /// <returns>The incident.</returns>
    internal static Incident Read(JsonElement item)
    {
        List<string> custom = Strings(item, "customTags");
        return new Incident(
            JsonFields.Text(item, "id"),
            JsonFields.Text(item, "displayName"),
            JsonFields.Text(item, "severity"),
            JsonFields.Text(item, "status"),
            JsonFields.When(item, "createdDateTime"),
            JsonFields.When(item, "lastUpdateDateTime"),
            JsonFields.Text(item, "assignedTo"),
            JsonFields.Text(item, "classification"),
            JsonFields.Text(item, "determination"),
            Page(JsonFields.Text(item, "incidentWebUrl")),
            [.. custom, .. Strings(item, "systemTags")],
            [.. JsonFields.Items(item, "alerts").Where(alert => alert.ValueKind == JsonValueKind.Object).Select(IncidentAlert.Read)])
        {
            CustomTags = custom,
            Comments = [.. JsonFields.Items(item, "comments").Select(comment => JsonFields.Text(comment, "comment")).Where(text => text.Length > 0)],
            ResolvingComment = JsonFields.Text(item, "resolvingComment"),
            RedirectedTo = JsonFields.Text(item, "redirectIncidentId"),
        };
    }

    // Only an https address is a page to show: an incident's, or one of its alerts'.
    internal static Uri? Page(string text) =>
        Uri.TryCreate(text, UriKind.Absolute, out Uri? page) && page.Scheme == Uri.UriSchemeHttps ? page : null;

    private static List<string> Strings(JsonElement item, string name) =>
        [.. JsonFields.Items(item, name).Where(value => value.ValueKind == JsonValueKind.String).Select(value => value.GetString() ?? string.Empty).Where(text => text.Length > 0)];
}
