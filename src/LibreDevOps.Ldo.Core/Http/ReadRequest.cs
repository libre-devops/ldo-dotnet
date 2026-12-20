namespace LibreDevOps.Ldo.Core.Http;

/// <summary>A request that changes nothing, so it may be sent again after a failure.</summary>
public sealed class ReadRequest : ApiRequest
{
    /// <summary>Makes a GET.</summary>
    /// <param name="template">The path with its ids left as names.</param>
    /// <param name="path">The path to send.</param>
    /// <param name="query">The query's names and values, not yet encoded, or null.</param>
    public ReadRequest(string template, string path, IReadOnlyList<KeyValuePair<string, string>>? query = null)
        : base(HttpMethod.Get, template, path, query, ReadOnlyMemory<byte>.Empty)
    {
    }

    private ReadRequest(string template, string path, ReadOnlyMemory<byte> json, IReadOnlyList<KeyValuePair<string, string>>? query)
        : base(HttpMethod.Post, template, path, query, json)
    {
    }

    /// <summary>Whether the answer is a JSON list rather than an object, as a few services give for a search.</summary>
    public bool AnswerIsList { get; init; }

    /// <summary>
    /// Whether the answer is taken as it comes, as an API a person names may give it: JSON of any
    /// shape, or bytes that aren't JSON (<see cref="ApiResponse.Raw" />), where any other request
    /// takes only a JSON object.
    /// </summary>
    public bool AnswerAsIs { get; init; }

    /// <summary>Makes a POST that only asks a question, such as a hunting query, so it may be sent again like a GET.</summary>
    /// <param name="template">The path with its ids left as names.</param>
    /// <param name="path">The path to send.</param>
    /// <param name="json">The question, as JSON.</param>
    /// <param name="query">The query's names and values, not yet encoded, or null.</param>
    /// <returns>The request.</returns>
    public static ReadRequest Post(string template, string path, ReadOnlyMemory<byte> json, IReadOnlyList<KeyValuePair<string, string>>? query = null) => new(template, path, json, query);
}
