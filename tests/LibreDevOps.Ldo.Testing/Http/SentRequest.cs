namespace LibreDevOps.Ldo.Testing.Http;

/// <summary>What a request held when it reached the fake network.</summary>
/// <param name="Method">The HTTP method.</param>
/// <param name="Url">The whole address.</param>
/// <param name="Authorization">The Authorization header, as sent, or null.</param>
/// <param name="Accept">The Accept header.</param>
/// <param name="UserAgent">The User-Agent header.</param>
/// <param name="Version">The HTTP version asked for.</param>
/// <param name="ExpectContinue">Whether Expect: 100-continue was asked for.</param>
/// <param name="ContentType">The body's type, or null with no body.</param>
/// <param name="Body">The body, or null with none.</param>
public sealed record SentRequest(string Method, Uri Url, string? Authorization, string Accept, string UserAgent, Version Version, bool? ExpectContinue, string? ContentType, ReadOnlyMemory<byte>? Body)
{
    /// <summary>The body as text, or null with none.</summary>
    public string? BodyText => Body is null ? null : System.Text.Encoding.UTF8.GetString(Body.Value.Span);
}
