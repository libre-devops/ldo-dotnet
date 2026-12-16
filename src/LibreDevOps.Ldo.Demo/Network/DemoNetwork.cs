using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using LibreDevOps.Ldo.Core.Http;

namespace LibreDevOps.Ldo.Demo.Network;

/// <summary>
/// The made-up tenant's network. The engine sends its requests here instead of to Microsoft, so
/// demo mode runs the real readers, planners and senders, and nothing leaves the machine.
/// </summary>
public sealed class DemoNetwork : ITransportSource, IDisposable
{
    private readonly Lazy<HttpMessageInvoker> invoker;

    /// <summary>Makes the network over a fresh copy of the made-up tenant.</summary>
    /// <param name="clock">Tells the time: the tenant's dates move to its day.</param>
    /// <param name="strict">Whether a request the tenant has no answer for throws, as the tests want, rather than answering 404.</param>
    public DemoNetwork(TimeProvider clock, bool strict)
    {
        ArgumentNullException.ThrowIfNull(clock);
        (IReadOnlyList<FixtureReply> replies, string me) = FixtureReplies.Load(clock);
        Me = me;
        DemoPimTenant tenant = new(replies, clock);
        invoker = new(() => new HttpMessageInvoker(new Handler(tenant, strict), disposeHandler: true));
    }

    /// <summary>The object id of the person signed in to the made-up tenant.</summary>
    public string Me { get; }

    /// <inheritdoc />
    public HttpMessageInvoker GetInvoker() => invoker.Value;

    /// <inheritdoc />
    public void Dispose()
    {
        if (invoker.IsValueCreated)
        {
            invoker.Value.Dispose();
        }
    }

    private sealed class Handler(DemoPimTenant tenant, bool strict) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Uri url = request.RequestUri ?? throw new InvalidOperationException("A request without an address.");
            string? body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            DemoAnswer answer = tenant.Answer(request.Method, url, body)
                ?? (strict
                    ? throw new InvalidOperationException($"The made-up tenant has no answer for {request.Method} {url}.")
                    : new DemoAnswer(404, NotHere(url)));
            return new HttpResponseMessage((HttpStatusCode)answer.Status)
            {
                Content = new StringContent(answer.Json, Encoding.UTF8, "application/json"),
                RequestMessage = request,
            };
        }

        private static string NotHere(Uri url) =>
            new JsonObject { ["error"] = new JsonObject { ["code"] = "DemoNotFound", ["message"] = $"The made-up tenant has nothing at {url.AbsolutePath}." } }.ToJsonString();
    }
}
