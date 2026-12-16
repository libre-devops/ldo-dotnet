namespace LibreDevOps.Ldo.MicrosoftCloud.Analyzer;

/// <summary>
/// One thing the analyzer recorded about a device: its OS, a version, a service's state, with the
/// analyzer's own judgement of it when it gave one.
/// </summary>
/// <param name="Section">The section it is in: General, Device, EDR, Configuration, Antivirus.</param>
/// <param name="Name">What it is.</param>
/// <param name="Value">Its value.</param>
/// <param name="Alert">The analyzer's judgement, such as High, or empty.</param>
public sealed record AnalyzerFact(string Section, string Name, string Value, string Alert = "");

/// <summary>One check's result: its id, severity, category, the check, what it found, and what to do about it (plain text, links kept).</summary>
/// <param name="Id">Its id.</param>
/// <param name="Severity">error, warning or informational.</param>
/// <param name="Category">Its category.</param>
/// <param name="Check">The check.</param>
/// <param name="Result">What it found.</param>
/// <param name="Guidance">What to do about it, or empty.</param>
public sealed record AnalyzerFinding(string Id, string Severity, string Category, string Check, string Result, string Guidance = "")
{
    private static readonly string[] Order = ["error", "warning", "informational"];

    /// <summary>The severities, worst first: the order findings are shown in.</summary>
    public static IReadOnlyList<string> Severities => Order;

    /// <summary>Where its severity comes among <see cref="Severities"/>: 0 is the worst.</summary>
    public int Rank
    {
        get
        {
            int at = Array.IndexOf(Order, Severity);
            return at < 0 ? Order.Length : at;
        }
    }
}

/// <summary>What one MDE Client Analyzer run found on one device: where it came from, the platform, the device, its facts and its findings, errors first.</summary>
/// <param name="Source">The file or folder it was read from.</param>
/// <param name="Platform">windows, linux or macos.</param>
/// <param name="Host">The device's name, or empty.</param>
/// <param name="Facts">Its facts.</param>
/// <param name="Findings">Its findings, errors first.</param>
/// <param name="AnalyzerVersion">The analyzer's version, or empty.</param>
/// <param name="RunAt">When it ran, as it wrote it, or empty.</param>
public sealed record AnalyzerReport(
    string Source,
    string Platform,
    string Host,
    IReadOnlyList<AnalyzerFact> Facts,
    IReadOnlyList<AnalyzerFinding> Findings,
    string AnalyzerVersion = "",
    string RunAt = "")
{
    /// <summary>The value of the first fact of a name, whatever its case, or empty.</summary>
    /// <param name="name">The name.</param>
    /// <returns>The value.</returns>
    public string Fact(string name) =>
        Facts.FirstOrDefault(fact => string.Equals(fact.Name, name, StringComparison.OrdinalIgnoreCase))?.Value ?? string.Empty;

    /// <summary>How many findings have a severity.</summary>
    /// <param name="severity">error, warning or informational.</param>
    /// <returns>How many.</returns>
    public int Count(string severity) => Findings.Count(finding => finding.Severity == severity);
}
