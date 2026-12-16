namespace LibreDevOps.Ldo.Core.Http;

/// <summary>A request to a service: a read, which may be sent again, or a write, which is sent once.</summary>
/// <remarks>There are two kinds and no third: the kind decides the rules for sending again, so it cannot be set wrong.</remarks>
public abstract class ApiRequest
{
    private protected ApiRequest(HttpMethod method, string template, string path, IReadOnlyList<KeyValuePair<string, string>>? query, ReadOnlyMemory<byte> json)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        Method = method;
        Template = template;
        Path = path;
        Query = query is null || query.Count == 0 ? null : QueryText.Encode(query);
        Json = json;
    }

    /// <summary>The HTTP method.</summary>
    public HttpMethod Method { get; }

    /// <summary>The path with its ids left as names, such as /v1.0/roleManagement/directory/roleEligibilitySchedules/{id}: what a trace calls the request.</summary>
    public string Template { get; }

    /// <summary>The path under the service's address. Whatever went into it was checked first.</summary>
    public string Path { get; }

    /// <summary>The query, already encoded, or null when there is none.</summary>
    public string? Query { get; }

    /// <summary>The JSON body. Empty for a GET.</summary>
    public ReadOnlyMemory<byte> Json { get; }

    /// <summary>The path and its query, as they are sent.</summary>
    internal string Target => Query is null ? Path : Path + "?" + Query;
}
