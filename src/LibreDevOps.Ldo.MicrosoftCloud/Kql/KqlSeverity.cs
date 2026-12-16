namespace LibreDevOps.Ldo.MicrosoftCloud.Kql;

/// <summary>How much a finding matters.</summary>
public enum KqlSeverity
{
    /// <summary>The query cannot run as it stands.</summary>
    Error,

    /// <summary>The query can run, and probably does not do what was meant.</summary>
    Warning,
}
