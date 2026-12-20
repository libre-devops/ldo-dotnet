using System.Buffers.Text;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace LibreDevOps.Ldo.Core.Http;

/// <summary>
/// What a request is signed in with: a bearer token from a sign-in, or an account and its API
/// token sent as HTTP Basic, as Atlassian takes them. Its text goes into a request's header and
/// nowhere else.
/// </summary>
/// <remarks>
/// A class and not a record, so that no generated <see cref="object.ToString" /> or equality can read
/// the text. Nothing outside this assembly can read it at all; its claims can be read one at a time.
/// </remarks>
/// <param name="value">The bearer token's text.</param>
/// <param name="expiresOn">When it stops being accepted.</param>
public sealed class AccessToken(string value, DateTimeOffset expiresOn)
{
    private const string BearerScheme = "Bearer";
    private const string BasicScheme = "Basic";

    private readonly string value = value;
    private readonly string scheme = BearerScheme;

    private AccessToken(string scheme, string value, DateTimeOffset expiresOn)
        : this(value, expiresOn) => this.scheme = scheme;

    /// <summary>When the token stops being accepted.</summary>
    public DateTimeOffset ExpiresOn { get; } = expiresOn;

    /// <summary>No sign-in: a request sent with it has no Authorization header, as an API open to the network it is on takes it. It has no claims and does not lapse.</summary>
    public static AccessToken None { get; } = new(string.Empty, string.Empty, DateTimeOffset.MaxValue);

    /// <summary>Gives a fixed marker, so that the token's text cannot reach a log or a screen by accident.</summary>
    /// <returns>The marker.</returns>
    public override string ToString() => "[token]";

    /// <summary>
    /// Reads one claim from the token's payload, such as who it was issued to. The token's signature
    /// is not checked: a claim read here says who the app is signed in as, and never decides what
    /// it may do. A token that is not a JSON web token has no claims.
    /// </summary>
    /// <param name="name">The claim's name, such as oid.</param>
    /// <returns>The claim's text, or null when it is missing or not text.</returns>
    public string? Claim(string name)
    {
        string? text = null;
        Payload(name, claim => text = claim.ValueKind == JsonValueKind.String ? claim.GetString() : null);
        return text;
    }

    /// <summary>Says whether the token's payload has a claim, of any kind.</summary>
    /// <param name="name">The claim's name, such as roles.</param>
    /// <returns>Whether it is there and not null.</returns>
    public bool HasClaim(string name) => Payload(name) is { } kind && kind != JsonValueKind.Null;

    /// <summary>Puts the token in a request's Authorization header: the one place its text is read. <see cref="None" /> puts nothing there.</summary>
    /// <param name="request">The request.</param>
    internal void ApplyTo(HttpRequestMessage request)
    {
        if (scheme.Length > 0)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue(scheme, value);
        }
    }

    /// <summary>An account and its API token, sent together as HTTP Basic. It has no claims and does not lapse by itself.</summary>
    /// <param name="account">The account, such as the email an Atlassian API token belongs to.</param>
    /// <param name="secret">The API token.</param>
    /// <returns>The token.</returns>
    /// <exception cref="ArgumentException">Either is empty, or the account holds a colon, which Basic cannot carry.</exception>
    public static AccessToken Basic(string account, string secret)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(account);
        ArgumentException.ThrowIfNullOrWhiteSpace(secret);
        if (account.Contains(':', StringComparison.Ordinal))
        {
            throw new ArgumentException("HTTP Basic cannot carry an account with a colon in it.", nameof(account));
        }

        return new AccessToken(BasicScheme, Convert.ToBase64String(Encoding.UTF8.GetBytes($"{account}:{secret}")), DateTimeOffset.MaxValue);
    }

    private JsonValueKind? Payload(string name, Action<JsonElement>? read = null)
    {
        string[] parts = value.Split('.');
        if (parts.Length != 3)
        {
            return null;
        }

        try
        {
            using JsonDocument payload = JsonDocument.Parse(Base64Url.DecodeFromChars(parts[1]));
            if (payload.RootElement.ValueKind != JsonValueKind.Object || !payload.RootElement.TryGetProperty(name, out JsonElement claim))
            {
                return null;
            }

            read?.Invoke(claim);
            return claim.ValueKind;
        }
        catch (Exception error) when (error is FormatException or JsonException)
        {
            return null;
        }
    }
}
