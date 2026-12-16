using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace LibreDevOps.Ldo.Demo.Network;

/// <summary>One reply the PIM specification recorded: the request it answers and what came back.</summary>
/// <param name="Key">The specification's name for it, such as G2.</param>
/// <param name="Method">The method.</param>
/// <param name="Host">The host.</param>
/// <param name="Path">The path, not escaped.</param>
/// <param name="Query">The query's names and values, not escaped.</param>
/// <param name="Status">The HTTP status.</param>
/// <param name="Body">The body.</param>
internal sealed record FixtureReply(string Key, string Method, string Host, string Path, IReadOnlyDictionary<string, string> Query, int Status, JsonNode? Body);

/// <summary>The made-up tenant's recorded replies, with every date moved by as long as the clock is past the fixture's own moment.</summary>
internal static partial class FixtureReplies
{
    private const string Resource = "pim-read-fixture.json";

    /// <summary>Reads the replies.</summary>
    /// <param name="clock">Tells the time the dates move to.</param>
    /// <returns>The replies, and the signed-in person's object id.</returns>
    public static (IReadOnlyList<FixtureReply> Replies, string Me) Load(TimeProvider clock)
    {
        using Stream stream = typeof(FixtureReplies).Assembly.GetManifestResourceStream(Resource)
            ?? throw new InvalidOperationException("The made-up tenant's replies are missing from the assembly.");
        JsonObject fixture = JsonNode.Parse(stream)?.AsObject() ?? throw new InvalidOperationException("The made-up tenant's replies are not a JSON object.");
        DateTimeOffset recorded = DateTimeOffset.Parse(Text(fixture, "clock"), CultureInfo.InvariantCulture);
        TimeSpan by = TimeSpan.FromSeconds(Math.Floor((clock.GetUtcNow() - recorded).TotalSeconds));
        List<FixtureReply> replies = [];
        foreach (JsonObject reply in (fixture["requests"]?.AsArray() ?? []).OfType<JsonObject>())
        {
            JsonNode? body = reply["body"]?.DeepClone();
            Shift(body, by);
            replies.Add(new FixtureReply(Text(reply, "key"), Text(reply, "method"), Text(reply, "host"), Text(reply, "path"), QueryOf(reply["query"] as JsonObject), (int)(reply["status"]?.GetValue<double>() ?? 200), body));
        }

        return (replies, Text(fixture["me"] as JsonObject, "id"));
    }

    /// <summary>Reads a request's query, not escaped.</summary>
    /// <param name="url">The request's address.</param>
    /// <returns>Its names and values.</returns>
    public static Dictionary<string, string> QueryOf(Uri url)
    {
        Dictionary<string, string> query = new(StringComparer.Ordinal);
        foreach (string part in url.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            int equals = part.IndexOf('=', StringComparison.Ordinal);
            string name = Uri.UnescapeDataString(equals < 0 ? part : part[..equals]);
            query[name] = equals < 0 ? string.Empty : Uri.UnescapeDataString(part[(equals + 1)..]);
        }

        return query;
    }

    /// <summary>Writes a moment as PIM's replies do.</summary>
    /// <param name="when">The moment.</param>
    /// <returns>Its text, in UTC to the second.</returns>
    public static string Stamp(DateTimeOffset when) => when.UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);

    /// <summary>Reads a text field, or gives empty text.</summary>
    /// <param name="item">The object, or null.</param>
    /// <param name="name">The field.</param>
    /// <returns>Its text.</returns>
    public static string Text(JsonObject? item, string name) =>
        item?[name] is JsonValue value && value.TryGetValue(out string? text) ? text : string.Empty;

    private static Dictionary<string, string> QueryOf(JsonObject? recorded)
    {
        Dictionary<string, string> query = new(StringComparer.Ordinal);
        foreach (KeyValuePair<string, JsonNode?> pair in recorded ?? [])
        {
            query[pair.Key] = pair.Value?.GetValue<string>() ?? string.Empty;
        }

        return query;
    }

    private static void Shift(JsonNode? node, TimeSpan by)
    {
        if (node is JsonArray list)
        {
            foreach (JsonNode? entry in list)
            {
                Shift(entry, by);
            }
        }
        else if (node is JsonObject item)
        {
            foreach (string name in item.Select(pair => pair.Key).ToList())
            {
                string text = Text(item, name);
                if (Moment().IsMatch(text))
                {
                    item[name] = Stamp(DateTimeOffset.Parse(text, CultureInfo.InvariantCulture) + by);
                }
                else
                {
                    Shift(item[name], by);
                }
            }
        }
    }

    [GeneratedRegex(@"\A[0-9]{4}-[0-9]{2}-[0-9]{2}T[0-9]{2}:[0-9]{2}:[0-9]{2}(\.[0-9]+)?Z\z", RegexOptions.CultureInvariant)]
    private static partial Regex Moment();
}
