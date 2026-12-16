namespace LibreDevOps.Ldo.Core.Http;

/// <summary>A request that changes something. It is sent again only when the service said it did not take it.</summary>
public sealed class WriteRequest : ApiRequest
{
    /// <summary>Makes a write.</summary>
    /// <param name="method">The method. Never a GET.</param>
    /// <param name="template">The path with its ids left as names.</param>
    /// <param name="path">The path to send.</param>
    /// <param name="json">The body, as JSON.</param>
    /// <param name="emptyAnswerAllowed">Whether the service may answer with nothing, as some do after a change.</param>
    /// <param name="query">The query's names and values, not yet encoded, or null.</param>
    /// <exception cref="ArgumentException">The method is a GET.</exception>
    public WriteRequest(HttpMethod method, string template, string path, ReadOnlyMemory<byte> json, bool emptyAnswerAllowed = false, IReadOnlyList<KeyValuePair<string, string>>? query = null)
        : base(method, template, path, query, json)
    {
        if (method == HttpMethod.Get)
        {
            throw new ArgumentException("A write is never a GET.", nameof(method));
        }

        EmptyAnswerAllowed = emptyAnswerAllowed;
    }

    /// <summary>Whether the service may answer with nothing.</summary>
    public bool EmptyAnswerAllowed { get; }
}
