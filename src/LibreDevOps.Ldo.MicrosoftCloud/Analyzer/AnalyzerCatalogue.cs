namespace LibreDevOps.Ldo.MicrosoftCloud.Analyzer;

/// <summary>
/// What each Linux and macOS analyzer finding means. That analyzer records a finding as an id
/// alone: its platform (3 Linux, 2 macOS), then five digits, the second of which is the severity
/// (0 good, 1 warning, 2 error). Its catalogue ships beside the tool, not in its results, so the
/// checks it has are described here, as ldo-cli describes them, and one not known is still shown,
/// by id.
/// </summary>
public static class AnalyzerCatalogue
{
    private const string Connectivity = "Connectivity";
    private const string Environment = "Environment";
    private const string EdrCnc = "EDR cloud (command and control)";
    private const string EdrCyber = "EDR cloud (cyber data)";
    private const string AvCloud = "Antivirus cloud";
    private const string AllPassed = "every test connection succeeded";
    private const string SomeFailed = "some test connections failed";
    private const string AllFailed = "the test connections failed";

    // By the five digits after the platform: (category, check, result).
    private static readonly Dictionary<string, (string Category, string Check, string Result)> Checks = new(StringComparer.Ordinal)
    {
        ["30002"] = (Connectivity, EdrCnc, AllPassed),
        ["31001"] = (Connectivity, EdrCnc, SomeFailed),
        ["32003"] = (Connectivity, EdrCnc, AllFailed),
        ["30005"] = (Connectivity, EdrCyber, AllPassed),
        ["31004"] = (Connectivity, EdrCyber, SomeFailed),
        ["32006"] = (Connectivity, EdrCyber, AllFailed),
        ["30008"] = (Connectivity, AvCloud, AllPassed),
        ["31007"] = (Connectivity, AvCloud, SomeFailed),
        ["32009"] = (Connectivity, AvCloud, AllFailed),
        ["12001"] = (Environment, "Operating system", "not supported"),
        ["10038"] = (Environment, "Operating system", "supported in preview"),
        ["10002"] = ("Processes", "Defender processes", "running"),
        ["12002"] = ("Processes", "Defender processes", "not running"),
        ["11010"] = (Environment, "Conflicting binaries", "other software with audit rules found"),
        ["21035"] = ("Anti-spoofing", "Anti-spoofing", "ready, not yet stable"),
        ["21036"] = ("Anti-spoofing", "Anti-spoofing", "unstable"),
        ["20037"] = ("Anti-spoofing", "Anti-spoofing", "stable"),
    };

    // What to read when a category's check is not good, by platform.
    private static readonly Dictionary<(string Platform, string Category), string> Guidance = new()
    {
        [("linux", Connectivity)] = "Allow the Defender for Endpoint addresses through the proxy and firewall: https://learn.microsoft.com/defender-endpoint/linux-support-connectivity",
        [("linux", Environment)] = "Check the system requirements: https://learn.microsoft.com/defender-endpoint/microsoft-defender-endpoint-linux",
    };

    /// <summary>A Linux or macOS finding id described: one not known keeps its id as its check.</summary>
    /// <param name="id">The id, such as 331004.</param>
    /// <returns>Its platform, severity, category, check and result.</returns>
    public static (string Platform, string Severity, string Category, string Check, string Result) Describe(string id)
    {
        ArgumentNullException.ThrowIfNull(id);
        string platform = id.Length > 0 ? id[0] switch
        {
            '1' => "windows",
            '2' => "macos",
            '3' => "linux",
            _ => string.Empty,
        } : string.Empty;
        string code = id.Length > 0 ? id[1..] : string.Empty;
        string severity = code.Length > 1 ? code[1] switch
        {
            '1' => "warning",
            '2' => "error",
            _ => "informational",
        } : "informational";
        (string category, string check, string result) = Checks.TryGetValue(code, out (string, string, string) known) ? known : ("Other", $"check {id}", string.Empty);
        return (platform, severity, category, check, result);
    }

    /// <summary>What to read about a category's check that is not good, on a platform, or empty.</summary>
    /// <param name="platform">The platform.</param>
    /// <param name="category">The category.</param>
    /// <returns>The guidance.</returns>
    public static string GuidanceFor(string platform, string category) => Guidance.GetValueOrDefault((platform, category), string.Empty);
}
