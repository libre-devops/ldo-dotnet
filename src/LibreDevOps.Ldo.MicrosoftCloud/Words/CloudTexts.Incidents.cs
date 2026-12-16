using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Words;

/// <summary>The Microsoft layer's sentences. This part: Defender XDR's incidents.</summary>
public static partial class CloudTexts
{
    /// <summary>Incidents refused for want of a permission.</summary>
    public static readonly TextEntry IncidentHintScope = new("incident.hint.scope", "Incidents need SecurityIncident.Read.All on the sign-in, which the Azure CLI's sign-in never carries: use a profile that signs in in a browser with an app that has it. The account also needs a Defender XDR role, such as Security Reader.");

    /// <summary>No incident with an id.</summary>
    public static readonly TextEntry IncidentNotFound = new("incident.not.found", "There is no incident {id}.");

    /// <summary>An id that is not an incident's.</summary>
    public static readonly TextEntry IncidentIdBad = new("incident.id.bad", "'{id}' is not an incident ID: they are numbers.");
}
