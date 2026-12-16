using System.Globalization;
using System.Text.Json.Nodes;

namespace LibreDevOps.Ldo.Demo.Network;

/// <summary>
/// The made-up tenant's custom indicators, as Defender for Endpoint lists them: a blocked file
/// and address, a warned domain, an expired URL, an allowed certificate, an audited file and a
/// partner's domain allowed. Every address is from the ranges kept for documentation and every
/// domain is an example one.
/// </summary>
internal static class DemoIndicators
{
    /// <summary>The indicators, as Defender sends them.</summary>
    /// <param name="now">The time now.</param>
    /// <returns>The indicators.</returns>
    public static JsonArray All(DateTimeOffset now) =>
    [
        Indicator("9001", "5b2a7f3c9d1e4b8a6c0f2e7d9b3a1c5e8f0d2b4a6c8e0f1a3b5c7d9e1f2a4b6c", "FileSha256", "BlockAndRemediate", "High", "Cradle payload from incident 4127", "The file the PowerShell download cradle on lt-con-0142 fetched.", "Isolate any device that ran it.", true, [], "Avery Quinn", now.AddHours(-2), now.AddHours(-2), null),
        Indicator("9002", "203.0.113.66", "IpAddress", "Block", "High", "Command and control for incident 4127", "The address the cradle called back to.", string.Empty, true, [], "Avery Quinn", now.AddHours(-2).AddMinutes(5), now.AddHours(-2).AddMinutes(5), now.AddDays(30)),
        Indicator("9003", "login-contoso.example.net", "DomainName", "Warn", "Medium", "Look-alike sign-in page", "A phishing domain dressed as the tenant's sign-in page.", "Report it if you entered a password.", false, ["Laptops"], "Morgan Lee", now.AddDays(-6), now.AddDays(-1), now.AddDays(4)),
        Indicator("9004", "http://updates.contoso.example.org/agent.cab", "Url", "Block", "Medium", "Fake update cabinet", "Seen in certutil downloads in the process hunt.", string.Empty, true, [], "Jordan Blake", now.AddDays(-40), now.AddDays(-40), now.AddDays(-10)),
        Indicator("9005", "3c8d1e5f7a9b2c4d6e8f0a1b3c5d7e9f1a2b4c6d", "CertificateThumbprint", "Allowed", "Informational", "Line-of-business signing certificate", "The certificate the inventory agent is signed with.", string.Empty, false, ["Servers", "Workstations"], "Riley Chen", now.AddDays(-120), now.AddDays(-30), null),
        Indicator("9006", "a3f1c9e7b5d24f6a8c0e2b4d6f8a1c3e5b7d9f0a", "FileSha1", "Audit", "Low", "Inventory script under review", "Seen running from ProgramData; audited while the owner is found.", string.Empty, true, [], "Sam Okafor", now.AddDays(-9), now.AddDays(-9), now.AddDays(21)),
        Indicator("9007", "partner.example.com", "DomainName", "Allowed", "Informational", "Payroll partner", "Allowed so its links are not warned on.", string.Empty, false, [], "Priya Natarajan", now.AddDays(-200), now.AddDays(-200), null),
    ];

    private static JsonObject Indicator(string id, string value, string type, string action, string severity, string title, string description, string recommended, bool alert, string[] groups, string by, DateTimeOffset created, DateTimeOffset updated, DateTimeOffset? expires) => new()
    {
        ["id"] = id,
        ["indicatorValue"] = value,
        ["indicatorType"] = type,
        ["action"] = action,
        ["application"] = null,
        ["source"] = by,
        ["sourceType"] = "User",
        ["title"] = title,
        ["description"] = description,
        ["recommendedActions"] = recommended,
        ["severity"] = severity,
        ["generateAlert"] = alert,
        ["rbacGroupNames"] = new JsonArray([.. groups.Select(group => (JsonNode?)group)]),
        ["createdBy"] = by.ToUpperInvariant().Replace(' ', '.') + "@CONTOSO.EXAMPLE",
        ["createdBySource"] = by,
        ["creationTimeDateTimeUtc"] = Time(created),
        ["lastUpdatedBy"] = by,
        ["lastUpdateTime"] = Time(updated),
        ["expirationTime"] = expires is { } at ? Time(at) : null,
    };

    private static string Time(DateTimeOffset time) => time.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
}
