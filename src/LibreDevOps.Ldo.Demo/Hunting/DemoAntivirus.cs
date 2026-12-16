using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace LibreDevOps.Ldo.Demo.Hunting;

/// <summary>
/// The made-up tenant's answer to the antivirus versions query: what each of its devices last
/// reported to DeviceTvmInfoGathering, with Defender's check that its signatures are current.
/// Only the devices the query names are in it.
/// </summary>
internal static partial class DemoAntivirus
{
    private static readonly (string Name, string Type)[] Columns =
    [
        ("DeviceId", "String"), ("DeviceName", "String"), ("OSPlatform", "String"), ("Reported", "DateTime"),
        ("AvSignatureVersion", "String"), ("AvEngineVersion", "String"), ("AvPlatformVersion", "String"),
        ("AvMode", "String"), ("SignatureUpToDate", "Boolean"),
    ];

    /// <summary>Whether a query is the antivirus versions query.</summary>
    /// <param name="query">The query.</param>
    /// <returns>Whether it is.</returns>
    public static bool Asks(string query) =>
        query.Contains("DeviceTvmInfoGathering", StringComparison.Ordinal) && query.Contains("scid-2011", StringComparison.Ordinal);

    /// <summary>The answer as Graph would send it.</summary>
    /// <param name="query">The query, naming the devices in its dynamic list.</param>
    /// <param name="now">When it is asked.</param>
    /// <returns>The answer's body.</returns>
    public static JsonObject Answer(string query, DateTimeOffset now)
    {
        HashSet<string> wanted = new(Wanted(query), StringComparer.OrdinalIgnoreCase);
        JsonArray schema = [];
        foreach ((string name, string type) in Columns)
        {
            schema.Add(new JsonObject { ["name"] = name, ["type"] = type });
        }

        JsonArray results = [];
        foreach (Report report in Reports(now).Where(report => wanted.Contains(report.Name) || wanted.Contains(report.Name.Split('.')[0])))
        {
            results.Add(new JsonObject
            {
                ["DeviceId"] = report.Id,
                ["DeviceName"] = report.Name,
                ["OSPlatform"] = report.Platform,
                ["Reported"] = report.When.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fffffff'Z'", CultureInfo.InvariantCulture),
                ["AvSignatureVersion"] = report.Signature,
                ["AvEngineVersion"] = report.Engine,
                ["AvPlatformVersion"] = report.PlatformVersion,
                ["AvMode"] = report.Mode,
                ["SignatureUpToDate"] = report.UpToDate is { } upToDate ? JsonValue.Create(upToDate) : null,
            });
        }

        return new JsonObject { ["schema"] = schema, ["results"] = results };
    }

    private static string[] Wanted(string query) =>
        WantedList().Match(query) is { Success: true } found && JsonNode.Parse(found.Groups[1].Value) is JsonArray names
            ? [.. names.Select(name => name?.GetValue<string>() ?? string.Empty)]
            : [];

    // Each device as it last reported: most current, some behind, a server in passive mode, and
    // the Mac and the Linux server with no check of their signatures.
    private static Report[] Reports(DateTimeOffset now) =>
    [
        new("186cfe7215d5730b6263b32d5b63215c8dcc0f39", "lt-con-0142.contoso.example", "Windows11", now.AddHours(-3), "1.421.1530.0", "1.1.24090.11", "4.18.24090.11", "0", true),
        new("5f22eae02c33096ad93ed2aa568b176ff81f83c4", "lt-con-0087.contoso.example", "Windows11", now.AddHours(-5), "1.419.402.0", "1.1.24080.9", "4.18.24080.9", "0", false),
        new("b37cd180817ddcd0d4f85cd9f2ad114678958e17", "ws-con-0019.contoso.example", "Windows11", now.AddHours(-1), "1.421.1530.0", "1.1.24090.11", "4.18.24090.11", "0", true),
        new("586a941ee1f8312d087696d0585976e8731a93d5", "web01.contoso.example", "Linux", now.AddHours(-2), "1.421.1520.0", "1.1.24090.11", "101.24092.0002", "0", null),
        new("26c55fd54b1a70b44b16e95142396f568a6bcdfc", "srv-sql-01.contoso.example", "WindowsServer2022", now.AddHours(-4), "1.421.1490.0", "1.1.24090.11", "4.18.24090.11", "1", true),
        new("34ba63ebfead4d4e3f72869f30ff9828bf4726fb", "lt-con-0090.contoso.example", "Windows11", now.AddDays(-12), "1.413.88.0", "1.1.24060.5", "4.18.24060.7", "0", false),
        new("2b01d76ea10628a2b9b139b9cf8b9aa90a59656e", "mac-con-0005.contoso.example", "macOS", now.AddDays(-1), "1.421.1500.0", "1.1.24090.11", "101.24092.0004", "0", null),
        new("83ca8167a6e3f5e88bee3ab8543feaa2e252ef13", "kiosk-07.contoso.example", "Windows11", now.AddDays(-3), "1.405.12.0", "1.1.24030.4", "4.18.24030.9", "4", false),
    ];

    [GeneratedRegex(@"dynamic\((\[[^\]]*\])\)")]
    private static partial Regex WantedList();

    private sealed record Report(string Id, string Name, string Platform, DateTimeOffset When, string Signature, string Engine, string PlatformVersion, string Mode, bool? UpToDate);
}
