using System.Net;
using System.Text.Json;
using LibreDevOps.Ldo.Testing.Http;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Pim;

/// <summary>The replies of a made-up Contoso tenant's PIM, as the specification records them, by key (A1, G2, F1 ...).</summary>
internal static class PimFixture
{
    private static readonly JsonDocument Document = Load();

    /// <summary>Queues the replies with these keys, in order.</summary>
    public static void Queue(FakeTransport network, params string[] keys)
    {
        foreach (JsonElement reply in keys.Select(Reply))
        {
            HttpStatusCode status = (HttpStatusCode)reply.GetProperty("status").GetInt32();
            string body = reply.GetProperty("body").GetRawText();

            // A recorded reply answers the request it was recorded for, whichever comes first; a
            // made-up failure answers the next request that has no reply of its own.
            if (reply.TryGetProperty("path", out _))
            {
                network.AnswerWhen(request => IsFor(reply, request), status, body);
            }
            else
            {
                network.Answer(status, body);
            }
        }
    }

    private static bool IsFor(JsonElement reply, HttpRequestMessage request)
    {
        Uri url = request.RequestUri!;
        Dictionary<string, string> sent = Query(url);
        Dictionary<string, string> recorded = [];
        foreach (JsonProperty field in reply.GetProperty("query").EnumerateObject())
        {
            recorded[field.Name] = field.Value.GetString() ?? string.Empty;
        }

        return request.Method.Method == reply.GetProperty("method").GetString()
            && url.Host == reply.GetProperty("host").GetString()
            && Uri.UnescapeDataString(url.AbsolutePath) == reply.GetProperty("path").GetString()
            && sent.Count == recorded.Count
            && recorded.All(field => sent.TryGetValue(field.Key, out string? value) && value == field.Value);
    }

    private static Dictionary<string, string> Query(Uri url)
    {
        Dictionary<string, string> fields = [];
        foreach (string pair in url.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            string[] parts = pair.Split('=', 2);
            fields[Uri.UnescapeDataString(parts[0])] = parts.Length > 1 ? Uri.UnescapeDataString(parts[1]) : string.Empty;
        }

        return fields;
    }

    /// <summary>The path and query the reference sent for a request, as the specification records them.</summary>
    public static string PathOf(string key) => Reply(key).GetProperty("path").GetString()!;

    private static JsonElement Reply(string key)
    {
        if (Document.RootElement.GetProperty("failures").TryGetProperty(key, out JsonElement failure))
        {
            return failure;
        }

        foreach (JsonElement request in Document.RootElement.GetProperty("requests").EnumerateArray())
        {
            if (request.GetProperty("key").GetString() == key)
            {
                return request;
            }
        }

        throw new ArgumentException($"No reply {key} in the fixture.", nameof(key));
    }

    private static JsonDocument Load()
    {
        using Stream stream = typeof(PimFixture).Assembly.GetManifestResourceStream("pim-read-fixture.json")!;
        return JsonDocument.Parse(stream);
    }
}
