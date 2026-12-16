using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using LibreDevOps.Ldo.Demo.Network;

namespace LibreDevOps.Ldo.Demo.Jira;

/// <summary>
/// A made-up Jira Cloud site: it answers who the token reads as and reads its issues, as Jira's
/// REST API version 3 does. It takes only its own made-up token, so the demo can show a token
/// being refused too.
/// </summary>
/// <param name="clock">Tells the time, for when an issue changed.</param>
public sealed partial class DemoJiraSite(TimeProvider clock)
{
    /// <summary>The site's host.</summary>
    public const string Host = "contoso-demo.atlassian.net";

    /// <summary>The made-up account's email.</summary>
    public const string Email = "avery.quinn@contoso.example";

    /// <summary>The only API token the site takes. Nothing in it is real.</summary>
    public const string Token = "demo-token-not-real";

    /// <summary>The issue the daily checks record in.</summary>
    public const string ChecksIssue = "SOC-1042";

    private const string AccountId = "712020:aaaaaaaa-0000-0000-0000-0000000000a1";
    private const string Person = "Avery Quinn";

    private readonly Dictionary<string, (string Summary, string Status, string Category)> issues = new(StringComparer.Ordinal)
    {
        [ChecksIssue] = ("Windows 11 daily checks: findings", "In Progress", "indeterminate"),
        ["SOC-1001"] = ("Onboard the new hunting workspace", "Done", "done"),
    };

    /// <summary>Answers a request for the site, or null when it is for another host.</summary>
    /// <param name="method">The request's method.</param>
    /// <param name="url">Its address.</param>
    /// <param name="authorization">Its Authorization header, or null.</param>
    /// <returns>The answer, or null.</returns>
    internal DemoAnswer? Answer(HttpMethod method, Uri url, string? authorization)
    {
        if (url.Host != Host)
        {
            return null;
        }

        if (authorization != "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes($"{Email}:{Token}")))
        {
            return Refusal(401, "Client must be authenticated to access this resource.");
        }

        if (method == HttpMethod.Get && url.AbsolutePath == "/rest/api/3/myself")
        {
            return new DemoAnswer(200, new JsonObject { ["accountId"] = AccountId, ["displayName"] = Person, ["emailAddress"] = Email, ["active"] = true }.ToJsonString());
        }

        return method == HttpMethod.Get && IssuePath().Match(url.AbsolutePath) is { Success: true } match
            ? Issue(match.Groups[1].Value)
            : null;
    }

    private DemoAnswer Issue(string key)
    {
        if (!issues.TryGetValue(key, out (string Summary, string Status, string Category) issue))
        {
            return Refusal(404, "Issue does not exist or you do not have permission to see it.");
        }

        JsonObject fields = new()
        {
            ["summary"] = issue.Summary,
            ["status"] = new JsonObject { ["name"] = issue.Status, ["statusCategory"] = new JsonObject { ["key"] = issue.Category } },
            ["assignee"] = new JsonObject { ["accountId"] = AccountId, ["displayName"] = Person },
            ["updated"] = clock.GetUtcNow().AddHours(-3).ToString("yyyy-MM-dd'T'HH:mm:ss.fffzzz", CultureInfo.InvariantCulture),
        };
        return new DemoAnswer(200, new JsonObject { ["key"] = key, ["fields"] = fields }.ToJsonString());
    }

    private static DemoAnswer Refusal(int status, string message) =>
        new(status, new JsonObject { ["errorMessages"] = new JsonArray(message), ["errors"] = new JsonObject() }.ToJsonString());

    [GeneratedRegex("^/rest/api/3/issue/([A-Z][A-Z0-9_]*-[0-9]+)\\z")]
    private static partial Regex IssuePath();
}
