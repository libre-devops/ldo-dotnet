namespace LibreDevOps.Ldo.MicrosoftCloud.Incidents;

/// <summary>Whose incidents an incidents step reads.</summary>
public enum IncidentOwner
{
    /// <summary>Everyone's, and those with no owner.</summary>
    Anyone,

    /// <summary>Only those with no owner.</summary>
    Unassigned,

    /// <summary>Only those assigned to the signed-in user.</summary>
    Me,
}
