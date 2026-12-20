using System.Collections.Concurrent;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Secrets;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Core.Apis;

/// <summary>
/// The APIs the settings file names, and what reaches them: the network, the store their passwords
/// and tokens are kept in, and the clock. Making it reads nothing from the store: a step that runs,
/// or the person in Settings, does. A password or token goes into the store and comes out only into
/// a request's Authorization header; nothing here keeps it.
/// </summary>
public sealed class HttpApis
{
    private readonly ITransportSource transport;
    private readonly ISecretStore secrets;
    private readonly string userAgent;
    private readonly HttpLimits limits;
    private readonly ConcurrentDictionary<string, ApiClient> clients = new(StringComparer.Ordinal);

    /// <summary>Makes the APIs.</summary>
    /// <param name="apis">The APIs, in the settings file's order.</param>
    /// <param name="transport">What sends over the network.</param>
    /// <param name="secrets">Where their passwords and tokens are kept.</param>
    /// <param name="clock">Tells the time, for waits, time limits and the day of a run.</param>
    /// <param name="userAgent">What the app calls itself, such as ldo-dotnet/0.7.0.</param>
    /// <param name="limits">The time limits each request is held to; the usual ones when not given.</param>
    public HttpApis(IReadOnlyList<HttpApi> apis, ITransportSource transport, ISecretStore secrets, TimeProvider clock, string userAgent, HttpLimits? limits = null)
    {
        ArgumentNullException.ThrowIfNull(apis);
        ArgumentNullException.ThrowIfNull(transport);
        ArgumentNullException.ThrowIfNull(secrets);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentException.ThrowIfNullOrWhiteSpace(userAgent);
        All = apis;
        this.transport = transport;
        this.secrets = secrets;
        Clock = clock;
        this.userAgent = userAgent;
        this.limits = limits ?? HttpLimits.Default;
    }

    /// <summary>The APIs, in the settings file's order.</summary>
    public IReadOnlyList<HttpApi> All { get; }

    /// <summary>Tells the time, for waits, time limits and the day of a run.</summary>
    public TimeProvider Clock { get; }

    /// <summary>An API by its id, or null when the settings file names none by it.</summary>
    /// <param name="id">Its id, as a step names it.</param>
    /// <returns>The API, or null.</returns>
    public HttpApi? Find(string id) => All.FirstOrDefault(api => string.Equals(api.Id, id, StringComparison.Ordinal));

    /// <summary>The client that sends an API's requests: made once, then shared.</summary>
    /// <param name="api">The API.</param>
    /// <returns>Its client.</returns>
    public ApiClient ClientFor(HttpApi api)
    {
        ArgumentNullException.ThrowIfNull(api);
        return clients.GetOrAdd(api.Id, _ => new ApiClient(Options(api, userAgent, limits), transport, new ApiSecretSource(api, secrets), Clock));
    }

    /// <summary>
    /// Whether a password or token is kept for an API, as far as the store can say: never for one
    /// that takes none. It says nothing of whether the API takes it.
    /// </summary>
    /// <param name="api">The API.</param>
    /// <returns>Whether one is kept.</returns>
    public bool IsSet(HttpApi api)
    {
        ArgumentNullException.ThrowIfNull(api);
        if (!api.TakesSecret)
        {
            return false;
        }

        try
        {
            return secrets.Read(api.SecretName) is { Length: > 0 };
        }
        catch (LdoException)
        {
            return false;
        }
    }

    /// <summary>Keeps a password or token for an API, in place of any kept before. Its text is not kept anywhere else.</summary>
    /// <param name="api">The API.</param>
    /// <param name="secret">The password or token, as the person typed it: its spaces at either end are left out.</param>
    /// <exception cref="ArgumentException">The API takes none, or the text is empty or holds a control character.</exception>
    /// <exception cref="LdoException">The store couldn't be used.</exception>
    public void Keep(HttpApi api, string secret)
    {
        ArgumentNullException.ThrowIfNull(api);
        ArgumentException.ThrowIfNullOrWhiteSpace(secret);
        if (!api.TakesSecret)
        {
            throw new ArgumentException("The API takes no password or token.", nameof(api));
        }

        string trimmed = secret.Trim();
        if (!IsSecret(trimmed))
        {
            throw new ArgumentException("A password or token is one line.", nameof(secret));
        }

        secrets.Write(api.SecretName, api.User ?? api.Id, trimmed);
    }

    /// <summary>Forgets the password or token kept for an API.</summary>
    /// <param name="api">The API.</param>
    /// <exception cref="LdoException">The store couldn't be used.</exception>
    public void Forget(HttpApi api)
    {
        ArgumentNullException.ThrowIfNull(api);
        secrets.Delete(api.SecretName);
    }

    /// <summary>Whether text can be kept as a password or token: something, on one line.</summary>
    /// <param name="secret">The text, trimmed.</param>
    /// <returns>Whether it can.</returns>
    public static bool IsSecret(string secret) => !string.IsNullOrWhiteSpace(secret) && !secret.Any(char.IsControl);

    // Its own hints for the refusals a person can do something about, by how it is signed in to.
    private static ApiClientOptions Options(HttpApi api, string userAgent, HttpLimits limits) => new(
        api.Name,
        api.BaseUrl,
        userAgent,
        new Dictionary<string, TextEntry>(StringComparer.Ordinal)
        {
            ["HTTP 401"] = api.Auth switch
            {
                ApiAuth.Basic => CoreTexts.ApisHintPassword,
                ApiAuth.Bearer => CoreTexts.ApisHintToken,
                ApiAuth.None or _ => CoreTexts.ApisHintNoAuth,
            },
            ["HTTP 403"] = CoreTexts.ApisHintForbidden,
            ["HTTP 404"] = CoreTexts.ApisHintNotFound,
        },
        limits);
}
