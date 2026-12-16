using System.Globalization;
using System.Text.Json.Nodes;

namespace LibreDevOps.Ldo.Demo.Network;

/// <summary>
/// The made-up tenant's devices in Defender for Endpoint: a dozen, among them a laptop seen
/// minutes ago, a server with a stale second record, one known only by its short name, one
/// whose name starts like another's, and some not seen for days or months. It answers the
/// filters the app writes (a name, a name's start, and last seen before a time) and one device
/// by its id; any other filter is refused, as Defender refuses one it cannot read.
/// </summary>
public sealed class DemoDefender
{
    /// <summary>The API's host.</summary>
    public const string Host = "api.securitycenter.microsoft.com";

    private const string List = "/api/machines";
    private const string AlertList = "/api/alerts";
    private const string IndicatorList = "/api/indicators";
    private readonly List<JsonObject> machines;
    private readonly TimeProvider clock;

    internal DemoDefender(TimeProvider clock)
    {
        this.clock = clock;
        DateTimeOffset now = clock.GetUtcNow();
        machines =
        [
            Machine("186cfe7215d5730b6263b32d5b63215c8dcc0f39", "lt-con-0142.contoso.example", "Active", now.AddMinutes(-6), now.AddDays(-400), "Windows11", "24H2", 26100, ["Finance"], "High", "Medium", "10.20.4.142", "203.0.113.42", "Laptops", "Normal", "3f1d2c4b-6a7e-4b8f-9c0d-1e2f3a4b5c6d"),
            Machine("5f22eae02c33096ad93ed2aa568b176ff81f83c4", "lt-con-0087.contoso.example", "Active", now.AddMinutes(-22), now.AddDays(-610), "Windows11", "23H2", 22631, [], "Medium", "Medium", "10.20.4.87", "203.0.113.42", "Laptops", "Normal", "8c2b4a6d-1e3f-4a5b-8c7d-9e0f1a2b3c4d"),
            Machine("b37cd180817ddcd0d4f85cd9f2ad114678958e17", "ws-con-0019.contoso.example", "Active", now.AddMinutes(-41), now.AddDays(-820), "Windows11", "24H2", 26100, ["Kiosk"], "Low", "Low", "10.20.8.19", "203.0.113.42", "Workstations", "Low", "5a6b7c8d-9e0f-4a1b-8c2d-3e4f5a6b7c8d"),
            Machine("586a941ee1f8312d087696d0585976e8731a93d5", "web01.contoso.example", "Active", now.AddMinutes(-3), now.AddDays(-300), "Linux", "22.04", null, ["Production"], "Low", "Medium", "10.30.1.11", "198.51.100.7", "Servers", "High", ""),
            Machine("02789f742abda5529648ba67380cd759936ed643", "web01.contoso.example", "Inactive", now.AddMinutes(-136800), now.AddDays(-700), "Linux", "20.04", null, [], "None", "Low", "10.30.1.11", "198.51.100.7", "Servers", "Normal", ""),
            Machine("db6305a05c179841d00097a2601ae666231902bc", "web02", "Active", now.AddMinutes(-9), now.AddDays(-280), "Linux", "22.04", null, ["Production"], "Informational", "Medium", "10.30.1.12", "198.51.100.7", "Servers", "High", ""),
            Machine("26c55fd54b1a70b44b16e95142396f568a6bcdfc", "srv-sql-01.contoso.example", "Active", now.AddMinutes(-14), now.AddDays(-900), "WindowsServer2022", "21H2", 20348, ["Production", "Tier0"], "Medium", "High", "10.30.2.21", "198.51.100.7", "Servers", "High", ""),
            Machine("34ba63ebfead4d4e3f72869f30ff9828bf4726fb", "lt-con-0090.contoso.example", "Inactive", now.AddMinutes(-17280), now.AddDays(-500), "Windows11", "23H2", 22631, [], "Low", "Low", "10.20.4.90", "203.0.113.42", "Laptops", "Normal", "1b2c3d4e-5f6a-4b7c-8d9e-0f1a2b3c4d5e"),
            Machine("6ac9d21e0fa3b45f87c6f81988e73a2f006ee657", "lt-con-0077.contoso.example", "Inactive", now.AddMinutes(-64800), now.AddDays(-760), "Windows10", "22H2", 19045, ["Leaver"], "Medium", "Medium", "10.20.4.77", "203.0.113.42", "Laptops", "Normal", "7e8f9a0b-1c2d-4e3f-8a4b-5c6d7e8f9a0b"),
            Machine("2b01d76ea10628a2b9b139b9cf8b9aa90a59656e", "mac-con-0005.contoso.example", "ImpairedCommunication", now.AddMinutes(-1800), now.AddDays(-200), "macOS", "15.2", null, [], "Low", "Low", "10.20.6.5", "203.0.113.42", "Laptops", "Normal", ""),
            Machine("83ca8167a6e3f5e88bee3ab8543feaa2e252ef13", "kiosk-07.contoso.example", "NoSensorData", now.AddMinutes(-4320), now.AddDays(-120), "Windows11", "24H2", 26100, ["Kiosk"], "None", "Low", "10.20.9.7", "203.0.113.42", "UnassignedGroup", "Low", ""),
            Machine("72c5d289449b3bb484b10125096f7b6d91bd1668", "web010.contoso.example", "Active", now.AddMinutes(-30), now.AddDays(-90), "Linux", "22.04", null, [], "Low", "Low", "10.30.1.110", "198.51.100.7", "Servers", "Normal", "")
        ];
    }

    /// <summary>Whether a read is refused with 403, as Defender refuses one from a sign-in without the role.</summary>
    public bool RefusesReads { get; set; }

    /// <summary>The devices' names, in order, a repeated name once each time.</summary>
    public IReadOnlyList<string> Names => [.. machines.Select(machine => FixtureReplies.Text(machine, "computerDnsName"))];

    /// <summary>Answers a request, or gives null when it is not one of these.</summary>
    internal DemoAnswer? Answer(HttpMethod method, Uri url)
    {
        string path = Uri.UnescapeDataString(url.AbsolutePath);
        if (url.Host != Host || method != HttpMethod.Get)
        {
            return null;
        }

        if (path == AlertList)
        {
            return RefusesReads
                ? new DemoAnswer(403, Error("Forbidden", "The user does not have the View Data role."))
                : Alerts(FixtureReplies.QueryOf(url));
        }

        if (path == IndicatorList)
        {
            return RefusesIndicators
                ? new DemoAnswer(403, Error("Forbidden", "The application does not have Ti.ReadWrite."))
                : new DemoAnswer(200, new JsonObject { ["value"] = DemoIndicators.All(clock.GetUtcNow()) }.ToJsonString());
        }

        if (!path.StartsWith(List, StringComparison.Ordinal))
        {
            return null;
        }

        if (RefusesReads)
        {
            return new DemoAnswer(403, Error("Forbidden", "The user does not have the View Data role."));
        }

        return path[List.Length..].Trim('/').Split('/') switch
        {
            [""] => Listed(FixtureReplies.QueryOf(url).GetValueOrDefault("$filter") ?? string.Empty),
            [string id] => One(id),
            [string id, "alerts"] => Found(id, machine => DemoDefenderFindings.Alerts(id, FixtureReplies.Text(machine, "computerDnsName"), clock.GetUtcNow())),
            [string id, "vulnerabilities"] when RefusesVulnerabilities => new DemoAnswer(403, Error("Forbidden", "The application does not have Vulnerability.Read.")),
            [string id, "vulnerabilities"] => Found(id, _ => DemoDefenderFindings.Vulnerabilities(id, clock.GetUtcNow())),
            _ => new DemoAnswer(404, Error("ResourceNotFound", $"No such resource: {path}")),
        };
    }

    // Every device's alerts, raised since the filter's time, the newest first, as many as $top asks.
    private DemoAnswer Alerts(IReadOnlyDictionary<string, string> query)
    {
        DateTimeOffset now = clock.GetUtcNow();
        string filter = query.GetValueOrDefault("$filter") ?? string.Empty;
        DateTimeOffset since = filter.StartsWith("alertCreationTime ge ", StringComparison.Ordinal)
            && DateTimeOffset.TryParse(filter["alertCreationTime ge ".Length..], CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out DateTimeOffset from)
            ? from
            : DateTimeOffset.MinValue;
        int top = int.TryParse(query.GetValueOrDefault("$top"), NumberStyles.None, CultureInfo.InvariantCulture, out int asked) ? asked : 10000;
        JsonArray found = [.. machines
            .SelectMany(machine => DemoDefenderFindings.Alerts(FixtureReplies.Text(machine, "id"), FixtureReplies.Text(machine, "computerDnsName"), now).Select(alert => alert!.DeepClone()))
            .Where(alert => DateTimeOffset.Parse(FixtureReplies.Text((JsonObject)alert!, "alertCreationTime"), CultureInfo.InvariantCulture) >= since)
            .OrderByDescending(alert => FixtureReplies.Text((JsonObject)alert!, "alertCreationTime"), StringComparer.Ordinal)
            .Take(top)];
        return new DemoAnswer(200, new JsonObject { ["value"] = found }.ToJsonString());
    }

    /// <summary>Whether listing indicators is refused with 403, as for a sign-in without Ti.ReadWrite.</summary>
    public bool RefusesIndicators { get; set; }

    /// <summary>Whether reading a device's vulnerabilities is refused with 403, as for a sign-in without Vulnerability.Read.</summary>
    public bool RefusesVulnerabilities { get; set; }

    // A device's alerts or vulnerabilities, or 404 for a device Defender does not have.
    private DemoAnswer Found(string id, Func<JsonObject, JsonArray> findings) =>
        machines.FirstOrDefault(machine => FixtureReplies.Text(machine, "id") == id) is { } machine
            ? new DemoAnswer(200, new JsonObject { ["value"] = findings(machine) }.ToJsonString())
            : new DemoAnswer(404, Error("ResourceNotFound", $"Machine {id} was not found."));

    private DemoAnswer One(string id) =>
        machines.FirstOrDefault(machine => FixtureReplies.Text(machine, "id") == id) is { } machine
            ? new DemoAnswer(200, machine.ToJsonString())
            : new DemoAnswer(404, Error("ResourceNotFound", $"Machine {id} was not found."));

    // Defender answers a list with nothing recent in it with 404.
    private DemoAnswer Listed(string filter)
    {
        Func<JsonObject, bool>? keep = Filter(filter.Trim());
        if (keep is null)
        {
            return new DemoAnswer(400, Error("InvalidRequestBody", $"Invalid filter: {filter}"));
        }

        JsonArray found = [.. machines.Where(keep).Select(machine => machine.DeepClone())];
        return found.Count == 0
            ? new DemoAnswer(404, Error("ResourceNotFound", "No recent machines."))
            : new DemoAnswer(200, new JsonObject { ["value"] = found }.ToJsonString());
    }

    private static Func<JsonObject, bool>? Filter(string filter)
    {
        const string Named = "computerDnsName eq ";
        const string Starting = "startswith(computerDnsName,";
        const string Before = "lastSeen lt ";
        if (filter.StartsWith(Named, StringComparison.Ordinal) && Literal(filter[Named.Length..]) is { } name)
        {
            return machine => string.Equals(FixtureReplies.Text(machine, "computerDnsName"), name, StringComparison.OrdinalIgnoreCase);
        }

        if (filter.StartsWith(Starting, StringComparison.Ordinal) && filter.EndsWith(')') && Literal(filter[Starting.Length..^1]) is { } start)
        {
            return machine => FixtureReplies.Text(machine, "computerDnsName").StartsWith(start, StringComparison.OrdinalIgnoreCase);
        }

        if (filter.StartsWith(Before, StringComparison.Ordinal)
            && DateTimeOffset.TryParse(filter[Before.Length..], CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out DateTimeOffset cutoff))
        {
            return machine => DateTimeOffset.Parse(FixtureReplies.Text(machine, "lastSeen"), CultureInfo.InvariantCulture) < cutoff;
        }

        return null;
    }

    // 'text' with any quote inside doubled, or null when it is not one literal.
    internal static string? Literal(string text)
    {
        if (text.Length < 2 || text[0] != '\'' || text[^1] != '\'')
        {
            return null;
        }

        string inside = text[1..^1];
        return inside.Replace("''", string.Empty, StringComparison.Ordinal).Contains('\'', StringComparison.Ordinal) ? null : inside.Replace("''", "'", StringComparison.Ordinal);
    }

    private static JsonObject Machine(string id, string name, string health, DateTimeOffset lastSeen, DateTimeOffset firstSeen, string platform, string version, int? build, string[] tags, string risk, string exposure, string ip, string external, string group, string value, string entra) => new()
    {
        ["id"] = id,
        ["computerDnsName"] = name,
        ["firstSeen"] = Time(firstSeen),
        ["lastSeen"] = Time(lastSeen),
        ["osPlatform"] = platform,
        ["version"] = version,
        ["osBuild"] = build,
        ["lastIpAddress"] = ip,
        ["lastExternalIpAddress"] = external,
        ["healthStatus"] = health,
        ["onboardingStatus"] = "onboarded",
        ["rbacGroupName"] = group,
        ["riskScore"] = risk,
        ["exposureLevel"] = exposure,
        ["deviceValue"] = value,
        ["aadDeviceId"] = entra.Length > 0 ? entra : null,
        ["machineTags"] = new JsonArray([.. tags.Select(tag => (JsonNode?)tag)]),
        ["osArchitecture"] = "64-bit",
    };

    private static string Time(DateTimeOffset time) => time.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fffffff'Z'", CultureInfo.InvariantCulture);

    private static string Error(string code, string message) =>
        new JsonObject { ["error"] = new JsonObject { ["code"] = code, ["message"] = message } }.ToJsonString();
}
