using System.Net;

namespace LibreDevOps.Ldo.Core.Http;

/// <summary>The one connection pool of the process, made the first time it is asked for.</summary>
public sealed class HttpTransport : ITransportSource, IDisposable
{
    private readonly Lock gate = new();
    private HttpMessageInvoker? invoker;
    private bool disposed;

    /// <inheritdoc />
    /// <exception cref="ObjectDisposedException">The transport has been disposed.</exception>
    public HttpMessageInvoker GetInvoker()
    {
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            return invoker ??= new HttpMessageInvoker(CreateHandler(), disposeHandler: true);
        }
    }

    /// <summary>Closes the pool's connections.</summary>
    public void Dispose()
    {
        lock (gate)
        {
            disposed = true;
            invoker?.Dispose();
            invoker = null;
        }
    }

    /// <summary>Makes the handler, set as the app needs it.</summary>
    /// <returns>A handler that follows no redirect, keeps no cookies, takes compressed answers, and sends no trace headers.</returns>
    internal static SocketsHttpHandler CreateHandler() => new()
    {
        // A redirect could carry a token to another host: none is followed.
        AllowAutoRedirect = false,
        UseCookies = false,
        AutomaticDecompression = DecompressionMethods.All,
        PooledConnectionLifetime = TimeSpan.FromMinutes(5),
        ConnectTimeout = TimeSpan.FromSeconds(10),

        // The app's traces are its own: no trace header goes to a service.
        ActivityHeadersPropagator = null,
        DefaultProxyCredentials = CredentialCache.DefaultCredentials,
    };
}
