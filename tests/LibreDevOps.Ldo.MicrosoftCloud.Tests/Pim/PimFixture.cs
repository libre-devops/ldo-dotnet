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
        foreach (string key in keys)
        {
            JsonElement reply = Reply(key);
            network.Answer((HttpStatusCode)reply.GetProperty("status").GetInt32(), reply.GetProperty("body").GetRawText());
        }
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
