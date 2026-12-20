using System.Text.Json;
using LibreDevOps.Ldo.Core.Fields;

namespace LibreDevOps.Ldo.MicrosoftCloud.Incidents;

/// <summary>
/// An alert from any of the services Defender XDR gathers alerts from, as Graph's security API
/// lists them: what an incident's alert holds, with its category and the incident it is in.
/// </summary>
/// <param name="Alert">The alert, read as an incident's alert is: its service, devices and users among the rest.</param>
/// <param name="Category">What sort of attack it points to, such as Execution or CredentialAccess.</param>
/// <param name="IncidentId">The incident it is in; empty when Graph gave none.</param>
public sealed record SecurityAlert(IncidentAlert Alert, string Category, string IncidentId)
{
    /// <summary>The statuses an alert is not resolved in: new, or in progress.</summary>
    public static IReadOnlyList<string> Open { get; } = ["new", "inProgress"];

    /// <summary>Whether it is not resolved: new, or in progress.</summary>
    public bool IsOpen => Open.Contains(Alert.Status, StringComparer.Ordinal);

    /// <summary>Reads an alert as Graph lists it.</summary>
    /// <param name="item">The alert.</param>
    /// <returns>The alert.</returns>
    internal static SecurityAlert Read(JsonElement item) =>
        new(IncidentAlert.Read(item), JsonFields.Text(item, "category"), JsonFields.Text(item, "incidentId"));
}
