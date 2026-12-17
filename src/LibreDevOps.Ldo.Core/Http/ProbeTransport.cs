using System.Net.Security;

namespace LibreDevOps.Ldo.Core.Http;

/// <summary>
/// The connection pool the network test goes through: made as the app's own is (the same proxy,
/// the same proxy sign-in, the same certificate checks), with a witness that names who issued a
/// certificate that was not trusted.
/// </summary>
public sealed class ProbeTransport : ITransportSource, IDisposable
{
    private readonly Lock gate = new();
    private HttpMessageInvoker? invoker;
    private bool disposed;

    /// <summary>Notes the certificates refused.</summary>
    public CertificateWitness Witness { get; } = new();

    /// <inheritdoc />
    /// <exception cref="ObjectDisposedException">The transport has been disposed.</exception>
    public HttpMessageInvoker GetInvoker()
    {
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            if (invoker is null)
            {
                SocketsHttpHandler handler = HttpTransport.CreateHandler();
                handler.SslOptions.RemoteCertificateValidationCallback = (sender, certificate, _, errors) =>
                    Witness.Check((sender as SslStream)?.TargetHostName, certificate, errors);
                invoker = new HttpMessageInvoker(handler, disposeHandler: true);
            }

            return invoker;
        }
    }

    /// <summary>Closes its connections.</summary>
    public void Dispose()
    {
        lock (gate)
        {
            disposed = true;
            invoker?.Dispose();
            invoker = null;
        }
    }
}
