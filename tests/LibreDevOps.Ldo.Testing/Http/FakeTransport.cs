using System.Net;
using System.Text;
using LibreDevOps.Ldo.Core.Http;

namespace LibreDevOps.Ldo.Testing.Http;

/// <summary>
/// A network that answers from a script: each request takes the next answer queued, and is kept so
/// that a test can see what was sent. A request with nothing queued for it fails the test.
/// </summary>
public sealed class FakeTransport : ITransportSource, IDisposable
{
    private readonly Queue<Func<CancellationToken, Task<HttpResponseMessage>>> answers = new();
    private readonly List<SentRequest> sent = [];
    private readonly HttpMessageInvoker invoker;

    /// <summary>Makes a network with nothing queued.</summary>
    public FakeTransport() => invoker = new HttpMessageInvoker(new Handler(this));

    /// <summary>Every request that reached the network, in order.</summary>
    public IReadOnlyList<SentRequest> Sent => sent;

    /// <summary>How many answers are still queued.</summary>
    public int Left => answers.Count;

    /// <inheritdoc />
    public HttpMessageInvoker GetInvoker() => invoker;

    /// <summary>Queues an answer.</summary>
    /// <param name="status">The status.</param>
    /// <param name="json">The body, or null for none.</param>
    /// <param name="shape">Anything else to set on the answer, such as a header.</param>
    /// <returns>This network, to queue more.</returns>
    public FakeTransport Answer(HttpStatusCode status, string? json = null, Action<HttpResponseMessage>? shape = null)
    {
        answers.Enqueue(_ => Task.FromResult(Response(status, json, shape)));
        return this;
    }

    /// <summary>Queues a request that gets no answer.</summary>
    /// <param name="error">Why, as .NET would say it.</param>
    /// <returns>This network, to queue more.</returns>
    public FakeTransport Fail(HttpRequestError error)
    {
        answers.Enqueue(_ => Task.FromException<HttpResponseMessage>(new HttpRequestException(error, "the fake network failed")));
        return this;
    }

    /// <summary>Queues a request that never gets an answer, until it is cancelled.</summary>
    /// <remarks>
    /// It ends in line, inside the cancel, so that a test moving a fake clock sees everything the end
    /// sets off before its next move. (A cancelled Task.Delay would resume a moment later on the pool.)
    /// </remarks>
    /// <returns>This network, to queue more.</returns>
    public FakeTransport Hang()
    {
        answers.Enqueue(stop =>
        {
            TaskCompletionSource<HttpResponseMessage> never = new();
            stop.Register(() => never.TrySetCanceled(stop));
            return never.Task;
        });
        return this;
    }

    /// <summary>Lets the network go.</summary>
    public void Dispose() => invoker.Dispose();

    // The answer is the caller's to dispose, as a real network's is.
    private static HttpResponseMessage Response(HttpStatusCode status, string? json, Action<HttpResponseMessage>? shape)
    {
        HttpResponseMessage response = new(status) { Content = new ByteArrayContent(Encoding.UTF8.GetBytes(json ?? string.Empty)) };
        shape?.Invoke(response);
        return response;
    }

    private async Task<HttpResponseMessage> TakeAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        // Kept as null with no body: a null array would become an empty memory.
        ReadOnlyMemory<byte>? body = null;
        if (request.Content is not null)
        {
            body = await request.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
        }

        sent.Add(new SentRequest(
            request.Method.Method,
            request.RequestUri!,
            request.Headers.Authorization?.ToString(),
            request.Headers.Accept.ToString(),
            request.Headers.UserAgent.ToString(),
            request.Version,
            request.Headers.ExpectContinue,
            request.Content?.Headers.ContentType?.ToString(),
            body));
        if (answers.Count == 0)
        {
            throw new InvalidOperationException($"Nothing was queued for request {sent.Count}, {request.Method} {request.RequestUri}.");
        }

        return await answers.Dequeue()(cancellationToken).ConfigureAwait(false);
    }

    private sealed class Handler(FakeTransport owner) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            owner.TakeAsync(request, cancellationToken);
    }
}
