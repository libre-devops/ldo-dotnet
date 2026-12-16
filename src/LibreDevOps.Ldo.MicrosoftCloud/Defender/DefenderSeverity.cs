namespace LibreDevOps.Ldo.MicrosoftCloud.Defender;

/// <summary>How Defender for Endpoint's severities rank: an alert's go up to high, a vulnerability's to critical.</summary>
public static class DefenderSeverity
{
    /// <summary>The rank of a severity: 0 informational up to 4 critical, or -1 for one not known, such as UnSpecified.</summary>
    /// <param name="severity">The severity as Defender writes it, in any case.</param>
    /// <returns>The rank.</returns>
    public static int Rank(string? severity) => (severity ?? string.Empty).Trim().ToUpperInvariant() switch
    {
        "INFORMATIONAL" => 0,
        "LOW" => 1,
        "MEDIUM" => 2,
        "HIGH" => 3,
        "CRITICAL" => 4,
        _ => -1,
    };
}
