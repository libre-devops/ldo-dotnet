using System.Text.Json;
using LibreDevOps.Ldo.Core.Fields;

namespace LibreDevOps.Ldo.MicrosoftCloud.Defender;

/// <summary>An alert Defender for Endpoint raised on a device.</summary>
/// <param name="Id">Its id.</param>
/// <param name="Title">Its title.</param>
/// <param name="Severity">Its severity: Informational, Low, Medium or High, or UnSpecified.</param>
/// <param name="Status">Its status: New, InProgress or Resolved, or Unknown.</param>
/// <param name="Category">Its category, such as Execution.</param>
/// <param name="DetectionSource">What raised it, such as WindowsDefenderAtp.</param>
/// <param name="MachineId">The device's Defender id.</param>
/// <param name="DeviceName">The device's name.</param>
/// <param name="IncidentId">The incident it is in, or empty.</param>
/// <param name="Created">When it was raised.</param>
/// <param name="LastActivity">When what it saw last happened, or it was last changed.</param>
/// <param name="AssignedTo">Who has it, or empty.</param>
/// <param name="Classification">Its classification, such as TruePositive, or empty.</param>
/// <param name="Determination">Its determination, such as Malware, or empty.</param>
/// <param name="Techniques">The MITRE ATT&amp;CK techniques it names.</param>
public sealed record MachineAlert(
    string Id,
    string Title,
    string Severity,
    string Status,
    string Category,
    string DetectionSource,
    string MachineId,
    string DeviceName,
    string IncidentId,
    DateTimeOffset? Created,
    DateTimeOffset? LastActivity,
    string AssignedTo,
    string Classification,
    string Determination,
    IReadOnlyList<string> Techniques)
{
    /// <summary>Whether it is resolved.</summary>
    public bool IsResolved => string.Equals(Status, "Resolved", StringComparison.OrdinalIgnoreCase);

    /// <summary>An alert as Defender for Endpoint sends it.</summary>
    /// <param name="item">The alert's JSON.</param>
    /// <returns>The alert.</returns>
    public static MachineAlert Read(JsonElement item) =>
        new(
            JsonFields.Text(item, "id"),
            JsonFields.Text(item, "title"),
            JsonFields.Text(item, "severity"),
            JsonFields.Text(item, "status"),
            JsonFields.Text(item, "category"),
            JsonFields.Text(item, "detectionSource"),
            JsonFields.Text(item, "machineId"),
            JsonFields.Text(item, "computerDnsName"),
            JsonFields.Text(item, "incidentId"),
            JsonFields.When(item, "alertCreationTime"),
            JsonFields.When(item, "lastEventTime") ?? JsonFields.When(item, "lastUpdateTime"),
            JsonFields.Text(item, "assignedTo"),
            JsonFields.Text(item, "classification"),
            JsonFields.Text(item, "determination"),
            TechniquesOf(item));

    // Microsoft's reference calls it a string and shows a list: both are taken.
    private static List<string> TechniquesOf(JsonElement item)
    {
        IReadOnlyList<JsonElement> listed = JsonFields.Items(item, "mitreTechniques");
        if (listed.Count > 0)
        {
            return [.. listed.Where(technique => technique.ValueKind == JsonValueKind.String).Select(technique => technique.GetString() ?? string.Empty).Where(technique => technique.Length > 0)];
        }

        string one = JsonFields.Text(item, "mitreTechniques");
        return [.. one.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)];
    }
}
