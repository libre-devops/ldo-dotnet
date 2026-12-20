using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;

namespace LibreDevOps.Ldo.Demo.Network;

/// <summary>
/// The made-up CMDB, an API of the kind a team names in its settings file for an HTTP request step:
/// it lists a day's change records, or one of them, to its service account signed in with HTTP
/// Basic, and answers 401 to anyone else. Nothing in it is real.
/// </summary>
public static class DemoCmdb
{
    /// <summary>The made-up CMDB's host.</summary>
    public const string Host = "cmdb.contoso.example";

    /// <summary>The id the demo's settings give the API.</summary>
    public const string Id = "cmdb";

    /// <summary>The name the demo's settings give the API.</summary>
    public const string Name = "CMDB";

    /// <summary>The made-up service account the demo signs in to it with.</summary>
    public const string User = "svc-ldo";

    /// <summary>The made-up service account's password, which the demo keeps in memory only.</summary>
    public const string Password = "demo-password-not-real";

    /// <summary>The API's base URL, as the demo's settings give it.</summary>
    public static Uri BaseUrl { get; } = new($"https://{Host}/api/");

    // The day's change records, each with the hours of its window and the site it is at.
    private static readonly (string Id, string Title, string Device, string Owner, string Start, string End, string Risk, string Site)[] Changes =
    [
        ("CHG0041021", "Install SQL Server cumulative update", "srv-sql-01.contoso.example", "Morgan Reyes", "22:00", "23:30", "high", "LON"),
        ("CHG0041022", "Replace laptop battery", "lt-con-0142.contoso.example", "Avery Quinn", "10:00", "10:30", "low", "LON"),
        ("CHG0041023", "Reimage kiosk", "kiosk-07.contoso.example", "Morgan Reyes", "13:00", "14:00", "medium", "NYC"),
        ("CHG0041024", "Upgrade macOS", "mac-con-0005.contoso.example", "Avery Quinn", "16:00", "17:00", "low", "NYC"),
        ("CHG0041025", "Move workstation to the finance VLAN", "ws-con-0019.contoso.example", "Morgan Reyes", "18:00", "18:30", "medium", "LON"),
    ];

    /// <summary>
    /// Answers a request to the made-up CMDB: GET /api/v1/changes lists the day's change records,
    /// or the date's when its date parameter gives one, at its site parameter's site when it gives
    /// one; GET /api/v1/changes/{id} gives one record. Null for a request to another host.
    /// </summary>
    /// <param name="method">The request's method.</param>
    /// <param name="url">Its address.</param>
    /// <param name="authorization">Its Authorization header, or null.</param>
    /// <param name="now">The time now, which gives the day.</param>
    /// <returns>The answer, or null.</returns>
    internal static DemoAnswer? Answer(HttpMethod method, Uri url, string? authorization, DateTimeOffset now)
    {
        if (!string.Equals(url.Host, Host, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        if (method != HttpMethod.Get)
        {
            return Refused(405, "MethodNotAllowed", "Only GET is allowed.");
        }

        if (!string.Equals(authorization, "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes($"{User}:{Password}")), StringComparison.Ordinal))
        {
            return Refused(401, "Unauthorized", "Sign in with a service account.");
        }

        Dictionary<string, string> query = QueryOf(url);
        string day = query.GetValueOrDefault("date") ?? now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        if (!DateOnly.TryParseExact(day, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
        {
            return Refused(400, "BadRequest", "date must be a date such as 2026-12-20.");
        }

        string path = url.AbsolutePath;
        if (string.Equals(path, "/api/v1/changes", StringComparison.Ordinal))
        {
            string? site = query.GetValueOrDefault("site");
            JsonArray items = [.. Changes.Where(change => site is null || string.Equals(change.Site, site, StringComparison.OrdinalIgnoreCase)).Select(change => (JsonNode)Record(change, day))];
            return new DemoAnswer(200, new JsonObject { ["count"] = items.Count, ["items"] = items }.ToJsonString());
        }

        const string One = "/api/v1/changes/";
        return path.StartsWith(One, StringComparison.Ordinal) && Changes.FirstOrDefault(change => string.Equals(change.Id, path[One.Length..], StringComparison.Ordinal)) is { Id: not null } found
            ? new DemoAnswer(200, Record(found, day).ToJsonString())
            : Refused(404, "NotFound", $"No route for {path}.");
    }

    private static JsonObject Record((string Id, string Title, string Device, string Owner, string Start, string End, string Risk, string Site) change, string day) => new()
    {
        ["id"] = change.Id,
        ["title"] = change.Title,
        ["device"] = change.Device,
        ["owner"] = change.Owner,
        ["window"] = $"{day} {change.Start}-{change.End}",
        ["risk"] = change.Risk,
        ["site"] = change.Site,
    };

    private static Dictionary<string, string> QueryOf(Uri url)
    {
        Dictionary<string, string> query = new(StringComparer.Ordinal);
        foreach (string pair in url.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            string[] parts = pair.Split('=', 2);
            query[Uri.UnescapeDataString(parts[0])] = parts.Length > 1 ? Uri.UnescapeDataString(parts[1]) : string.Empty;
        }

        return query;
    }

    private static DemoAnswer Refused(int status, string code, string message) =>
        new(status, new JsonObject { ["error"] = new JsonObject { ["code"] = code, ["message"] = message } }.ToJsonString());
}
