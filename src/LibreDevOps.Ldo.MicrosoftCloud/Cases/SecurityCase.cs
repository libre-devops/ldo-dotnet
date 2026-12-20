using System.Text.Json;
using LibreDevOps.Ldo.Core.Fields;

namespace LibreDevOps.Ldo.MicrosoftCloud.Cases;

/// <summary>Which kind of case: one Defender made for an incident, one a person made, or a kind this does not know yet.</summary>
public enum CaseKind
{
    /// <summary>A kind this does not know.</summary>
    Other,

    /// <summary>A case Defender made for an incident (<c>incidentCase</c>).</summary>
    Incident,

    /// <summary>A case a person made (<c>genericCase</c>).</summary>
    Generic,
}

/// <summary>One service-level policy a case is held to, and how it stands.</summary>
/// <param name="PolicyId">The policy's ID.</param>
/// <param name="Name">The policy's name.</param>
/// <param name="Status">How it stands: active, atRisk, breached, paused, completedMet or completedBreached.</param>
/// <param name="BreachAt">When it is breached, or null when it is paused or completed.</param>
public sealed record CaseSla(string PolicyId, string Name, string Status, DateTimeOffset? BreachAt)
{
    // Worst first: a breach not yet closed, then one closed, then one at risk.
    private static readonly string[] Order = ["breached", "completedBreached", "atRisk", "active", "paused", "completedMet"];

    /// <summary>How bad it is, 0 the worst; a status this does not know comes last.</summary>
    public int Rank => Array.IndexOf(Order, Status) is var at and >= 0 ? at : Order.Length;

    /// <summary>Whether it is breached and still open.</summary>
    public bool IsBreached => Status == "breached";

    /// <summary>Whether it is close to being breached.</summary>
    public bool IsAtRisk => Status == "atRisk";
}

/// <summary>
/// A case in Defender XDR's case management, as Microsoft Graph's beta gives it: one Defender made
/// for an incident, with the incident's severity, determination and counts, or one a person made,
/// with a priority. Its status is a name the tenant chose. What a kind does not have is empty.
/// </summary>
/// <param name="Id">Its ID.</param>
/// <param name="Kind">Which kind of case.</param>
/// <param name="DisplayName">Its name.</param>
/// <param name="Status">Its status, one of the tenant's own.</param>
/// <param name="Priority">A person's case's priority: veryLow, low, medium, high or critical.</param>
/// <param name="Severity">An incident's case's severity.</param>
/// <param name="AssignedTo">Who it is assigned to.</param>
/// <param name="Description">What it is about.</param>
/// <param name="Summary">An incident's case's summary.</param>
/// <param name="IncidentId">The incident's ID, for an incident's case.</param>
/// <param name="IncidentUrl">The incident in the Defender portal, when Graph gave one over HTTPS; <see cref="CaseReader" /> keeps it only on the portal's own host.</param>
/// <param name="Classification">An incident's case's classification.</param>
/// <param name="Determination">An incident's case's determination.</param>
/// <param name="Due">When it is due.</param>
/// <param name="Created">When it was made.</param>
/// <param name="CreatedBy">Who made it.</param>
/// <param name="Modified">When it last changed.</param>
/// <param name="ModifiedBy">Who changed it last.</param>
/// <param name="Slas">The service-level policies it is held to, worst first.</param>
/// <param name="AlertsTotal">How many alerts an incident's case has.</param>
/// <param name="AlertsActive">How many of them are active.</param>
/// <param name="AssetsTotal">How many assets an incident's case touches.</param>
public sealed record SecurityCase(
    string Id,
    CaseKind Kind,
    string DisplayName,
    string Status,
    string Priority,
    string Severity,
    string AssignedTo,
    string Description,
    string Summary,
    long? IncidentId,
    Uri? IncidentUrl,
    string Classification,
    string Determination,
    DateTimeOffset? Due,
    DateTimeOffset? Created,
    string CreatedBy,
    DateTimeOffset? Modified,
    string ModifiedBy,
    IReadOnlyList<CaseSla> Slas,
    int? AlertsTotal,
    int? AlertsActive,
    int? AssetsTotal)
{
    private const string Namespace = "#microsoft.graph.security.caseManagement.";

    /// <summary>Its worst service-level policy, or null when it is held to none.</summary>
    public CaseSla? WorstSla => Slas.Count > 0 ? Slas[0] : null;

    /// <summary>Reads a case as Graph sends it.</summary>
    /// <param name="item">The case's JSON.</param>
    /// <returns>The case.</returns>
    public static SecurityCase Read(JsonElement item)
    {
        JsonElement alerts = JsonFields.Mapping(item, "alertCounts");
        JsonElement assets = JsonFields.Mapping(item, "impactedAssets");
        double? incident = JsonFields.Number(item, "incidentId");
        return new SecurityCase(
            JsonFields.Text(item, "id"),
            KindOf(JsonFields.Text(item, "@odata.type")),
            JsonFields.Text(item, "displayName"),
            JsonFields.Text(item, "status"),
            JsonFields.Text(item, "priority"),
            JsonFields.Text(item, "severity"),
            JsonFields.Text(item, "assignedTo"),
            JsonFields.Text(item, "description"),
            JsonFields.Text(item, "summary"),
            incident is { } number ? (long)number : null,
            Https(JsonFields.Text(item, "incidentWebUrl")),
            JsonFields.Text(item, "classification"),
            JsonFields.Text(item, "determination"),
            JsonFields.When(item, "dueDateTime"),
            JsonFields.When(item, "createdDateTime"),
            JsonFields.Text(item, "createdBy"),
            JsonFields.When(item, "lastModifiedDateTime"),
            JsonFields.Text(item, "lastModifiedBy"),
            [.. JsonFields.Items(item, "slaPolicies").Where(each => each.ValueKind == JsonValueKind.Object).Select(Sla).OrderBy(sla => sla.Rank)],
            Count(alerts, "total"),
            Count(alerts, "active"),
            Count(assets, "total"));
    }

    private static CaseKind KindOf(string type) => type switch
    {
        Namespace + "incidentCase" => CaseKind.Incident,
        Namespace + "genericCase" => CaseKind.Generic,
        _ => CaseKind.Other,
    };

    // Only an absolute HTTPS address is kept, since it may be opened in a browser.
    private static Uri? Https(string text) =>
        Uri.TryCreate(text, UriKind.Absolute, out Uri? address) && address.Scheme == Uri.UriSchemeHttps ? address : null;

    private static CaseSla Sla(JsonElement item) => new(
        JsonFields.Text(item, "policyId"),
        JsonFields.Text(item, "policyDisplayName"),
        JsonFields.Text(item, "status"),
        JsonFields.When(item, "breachTargetDateTime"));

    private static int? Count(JsonElement counts, string name) =>
        counts.ValueKind == JsonValueKind.Object && JsonFields.Number(counts, name) is { } number ? (int)number : null;
}
