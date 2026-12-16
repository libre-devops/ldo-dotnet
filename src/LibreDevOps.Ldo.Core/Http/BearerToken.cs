using System.Net.Http.Headers;

namespace LibreDevOps.Ldo.Core.Http;

/// <summary>An access token. Its text goes into a request's header and nowhere else.</summary>
/// <remarks>
/// A class and not a record, so that no generated <see cref="object.ToString" /> or equality can read
/// the text. Nothing outside this assembly can read it at all.
/// </remarks>
/// <param name="value">The token's text.</param>
/// <param name="expiresOn">When it stops being accepted.</param>
public sealed class BearerToken(string value, DateTimeOffset expiresOn)
{
    private readonly string value = value;

    /// <summary>When the token stops being accepted.</summary>
    public DateTimeOffset ExpiresOn { get; } = expiresOn;

    /// <summary>Gives a fixed marker, so that the token's text cannot reach a log or a screen by accident.</summary>
    /// <returns>The marker.</returns>
    public override string ToString() => "[token]";

    /// <summary>Puts the token in a request's Authorization header: the one place its text is read.</summary>
    /// <param name="request">The request.</param>
    internal void ApplyTo(HttpRequestMessage request) => request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", value);
}
