using System.Globalization;
using System.Text.Json.Nodes;

namespace LibreDevOps.Ldo.Demo.Network;

/// <summary>
/// What Defender for Endpoint has found on the made-up tenant's devices: alerts that match the
/// demo's incidents, and vulnerabilities with made-up CVE ids.
/// </summary>
internal static class DemoDefenderFindings
{
    private const string FinanceLaptop = "186cfe7215d5730b6263b32d5b63215c8dcc0f39";
    private const string OtherLaptop = "5f22eae02c33096ad93ed2aa568b176ff81f83c4";
    private const string Kiosk = "b37cd180817ddcd0d4f85cd9f2ad114678958e17";
    private const string Database = "26c55fd54b1a70b44b16e95142396f568a6bcdfc";
    private const string Web = "586a941ee1f8312d087696d0585976e8731a93d5";

    /// <summary>A device's alerts, as Defender sends them, or none.</summary>
    /// <param name="id">The device's Defender id.</param>
    /// <param name="name">The device's name.</param>
    /// <param name="now">The time now.</param>
    /// <returns>The alerts.</returns>
    public static JsonArray Alerts(string id, string name, DateTimeOffset now) => id switch
    {
        FinanceLaptop =>
        [
            Alert("da4127-1", "Suspicious PowerShell download cradle", "High", "New", "Execution", "WindowsDefenderAtp", id, name, 4127, now.AddMinutes(-38), ["T1059.001", "T1105"]),
            Alert("da4127-2", "A file downloaded from the internet was run from a Downloads folder", "Medium", "New", "InitialAccess", "WindowsDefenderAtp", id, name, 4127, now.AddMinutes(-36), ["T1204.002"]),
            Alert("da3990-1", "Suspicious sign-in to a browser profile", "Low", "Resolved", "CredentialAccess", "WindowsDefenderAtp", id, name, 3990, now.AddDays(-41), []),
        ],
        Kiosk =>
        [
            Alert("da4118-1", "'Presenoker' unwanted software was detected", "Low", "New", "UnwantedSoftware", "WindowsDefenderAv", id, name, 4118, now.AddHours(-20), []),
        ],
        OtherLaptop =>
        [
            Alert("da4112-1", "[Test Alert] Suspicious PowerShell command line", "Informational", "New", "Execution", "WindowsDefenderAtp", id, name, 4112, now.AddDays(-2), ["T1059.001"]),
            Alert("da4109-1", "Ransomware behaviour was detected in the file system", "High", "Resolved", "Ransomware", "WindowsDefenderAtp", id, name, 4109, now.AddDays(-3), ["T1486"]),
        ],
        _ => [],
    };

    /// <summary>A device's vulnerabilities, as Defender sends them, or none.</summary>
    /// <param name="id">The device's Defender id.</param>
    /// <param name="now">The time now.</param>
    /// <returns>The vulnerabilities.</returns>
    public static JsonArray Vulnerabilities(string id, DateTimeOffset now) => id switch
    {
        Database =>
        [
            Vulnerability("CVE-2026-21301", "Database engine remote code execution in the network listener", "Critical", 9.8, verified: true, publicExploit: true, now.AddDays(-12), 1),
            Vulnerability("CVE-2026-20977", "Windows privilege escalation in the print spooler", "High", 7.8, verified: false, publicExploit: true, now.AddDays(-40), 9),
            Vulnerability("CVE-2026-20410", "Windows kernel information disclosure", "Medium", 5.5, verified: false, publicExploit: false, now.AddDays(-70), 9),
            Vulnerability("CVE-2025-49012", "TLS library denial of service", "Medium", 6.5, verified: false, publicExploit: false, now.AddDays(-160), 4),
        ],
        FinanceLaptop =>
        [
            Vulnerability("CVE-2026-20977", "Windows privilege escalation in the print spooler", "High", 7.8, verified: false, publicExploit: true, now.AddDays(-40), 9),
            Vulnerability("CVE-2026-21188", "Web browser use after free in the rendering engine", "High", 8.8, verified: true, publicExploit: true, now.AddDays(-6), 5),
            Vulnerability("CVE-2026-19044", "PDF reader out-of-bounds read", "Low", 3.3, verified: false, publicExploit: false, now.AddDays(-95), 3),
        ],
        Web =>
        [
            Vulnerability("CVE-2026-18820", "OpenSSH agent forwarding flaw", "Medium", 6.1, verified: false, publicExploit: false, now.AddDays(-30), 3),
        ],
        _ => [],
    };

    private static JsonObject Alert(string alertId, string title, string severity, string status, string category, string source, string machineId, string name, long incident, DateTimeOffset created, string[] techniques) => new()
    {
        ["id"] = alertId,
        ["incidentId"] = incident,
        ["title"] = title,
        ["severity"] = severity,
        ["status"] = status,
        ["category"] = category,
        ["detectionSource"] = source,
        ["machineId"] = machineId,
        ["computerDnsName"] = name,
        ["alertCreationTime"] = Time(created),
        ["firstEventTime"] = Time(created.AddMinutes(-2)),
        ["lastEventTime"] = Time(created.AddMinutes(-1)),
        ["lastUpdateTime"] = Time(created),
        ["assignedTo"] = status == "Resolved" ? "avery.quinn@contoso.example" : null,
        ["classification"] = status == "Resolved" ? "TruePositive" : null,
        ["determination"] = status == "Resolved" ? "Malware" : null,
        ["mitreTechniques"] = new JsonArray([.. techniques.Select(technique => (JsonNode?)technique)]),
    };

    private static JsonObject Vulnerability(string cve, string name, string severity, double cvss, bool verified, bool publicExploit, DateTimeOffset published, long exposed) => new()
    {
        ["id"] = cve,
        ["name"] = cve,
        ["description"] = name,
        ["severity"] = severity,
        ["cvssV3"] = cvss,
        ["exposedMachines"] = exposed,
        ["publishedOn"] = Time(published),
        ["updatedOn"] = Time(published.AddDays(2)),
        ["publicExploit"] = publicExploit,
        ["exploitVerified"] = verified,
        ["exploitInKit"] = false,
        ["exploitTypes"] = new JsonArray(),
    };

    private static string Time(DateTimeOffset time) => time.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
}
