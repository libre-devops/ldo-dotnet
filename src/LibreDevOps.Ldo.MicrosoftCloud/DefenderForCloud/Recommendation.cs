using System.Text.Json;
using LibreDevOps.Ldo.Core.Fields;

namespace LibreDevOps.Ldo.MicrosoftCloud.DefenderForCloud;

/// <summary>How one resource stands against one Defender for Cloud recommendation (an assessment).</summary>
/// <param name="Id">The assessment's id: the resource's id with the assessment after it.</param>
/// <param name="Name">The recommendation, such as Storage accounts should restrict network access.</param>
/// <param name="Status">Healthy, Unhealthy or NotApplicable.</param>
/// <param name="Severity">High, Medium or Low.</param>
/// <param name="ResourceId">The resource it is about.</param>
/// <param name="Cause">Why it stands so, when Defender for Cloud says.</param>
public sealed record Recommendation(string Id, string Name, string Status, string Severity, string ResourceId, string Cause)
{
    private const string Assessments = "/providers/Microsoft.Security/assessments/";

    /// <summary>Gives whether the resource fails it.</summary>
    public bool Unhealthy => string.Equals(Status, "Unhealthy", StringComparison.OrdinalIgnoreCase);

    /// <summary>Gives the resource's own name: the last part of its id.</summary>
    public string ResourceName => ResourceId.TrimEnd('/') is { Length: > 0 } id ? id[(id.LastIndexOf('/') + 1)..] : string.Empty;

    /// <summary>Gives its severity as a rank: 0 for High, 1 Medium, 2 Low, 3 anything else.</summary>
    public int Rank => Severity.ToUpperInvariant() switch
    {
        "HIGH" => 0,
        "MEDIUM" => 1,
        "LOW" => 2,
        _ => 3,
    };

    /// <summary>Reads an assessment as Defender for Cloud gives it, read with its metadata.</summary>
    /// <param name="item">It, as Defender for Cloud gives it.</param>
    /// <returns>The recommendation as it stands for the resource.</returns>
    public static Recommendation Read(JsonElement item)
    {
        JsonElement properties = JsonFields.Mapping(item, "properties");
        JsonElement status = JsonFields.Mapping(properties, "status");
        string id = JsonFields.Text(item, "id");
        string name = JsonFields.Text(properties, "displayName");
        string cause = JsonFields.Text(status, "cause");

        // An assessment is an extension resource: what it is about is its id up to the assessment.
        int at = id.IndexOf(Assessments, StringComparison.OrdinalIgnoreCase);
        return new(
            id,
            name.Length > 0 ? name : JsonFields.Text(item, "name"),
            JsonFields.Text(status, "code"),
            JsonFields.Text(JsonFields.Mapping(properties, "metadata"), "severity"),
            at > 0 ? id[..at] : string.Empty,
            cause.Length > 0 ? cause : JsonFields.Text(status, "description"));
    }
}
