using System.Net;
using System.Text;
using LibreDevOps.Ldo.Core.Http;

namespace LibreDevOps.Ldo.Testing.Http;

/// <summary>
/// A network that answers from a script, and keeps each request so that a test can see what was
/// sent. A request takes the first answer set aside for a request like it, else the next answer
/// queued; one with nothing for it fails the test. Answers set aside by request let code that
/// sends several requests at once be tested without caring which goes first.
/// </summary>
public sealed class FakeTransport : ITransportSource, IDisposable
{
    private readonly Queue<Func<CancellationToken, Task<HttpResponseMessage>>> answers = new();
    private readonly List<(Func<HttpRequestMessage, bool> Matches, Func<CancellationToken, Task<HttpResponseMessage>> Answer)> setAside = [];
    private readonly Lock gate = new();
    private readonly List<SentRequest> sent = [];
    private readonly HttpMessageInvoker invoker;

    /// <summary>Makes a network with nothing queued.</summary>
    public FakeTransport() => invoker = new HttpMessageInvoker(new Handler(this));

    /// <summary>Every request that reached the network, in order.</summary>
    public IReadOnlyList<SentRequest> Sent => sent;

    /// <summary>How many answers are still queued or set aside.</summary>
    public int Left
    {
        get
        {
            lock (gate)
            {
                return answers.Count + setAside.Count;
            }
        }
    }

    /// <inheritdoc />
    public HttpMessageInvoker GetInvoker() => invoker;

    /// <summary>Queues an answer.</summary>
    /// <param name="status">The status.</param>
    /// <param name="json">The body, or null for none.</param>
    /// <param name="shape">Anything else to set on the answer, such as a header.</param>
    /// <returns>This network, to queue more.</returns>
    public FakeTransport Answer(HttpStatusCode status, string? json = null, Action<HttpResponseMessage>? shape = null)
    {
        lock (gate)
        {
            answers.Enqueue(_ => Task.FromResult(Response(status, json, shape)));
        }

        return this;
    }

    /// <summary>Sets an answer aside for the first request it matches, whenever that request comes.</summary>
    /// <param name="matches">Whether a request is the one.</param>
    /// <param name="status">The status.</param>
    /// <param name="json">The body, or null for none.</param>
    /// <returns>This network, to set aside or queue more.</returns>
    public FakeTransport AnswerWhen(Func<HttpRequestMessage, bool> matches, HttpStatusCode status, string? json = null)
    {
        lock (gate)
        {
            setAside.Add((matches, _ => Task.FromResult(Response(status, json, null))));
        }

        return this;
    }

    /// <summary>Queues a request that gets no answer.</summary>
    /// <param name="error">Why, as .NET would say it.</param>
    /// <param name="message">What .NET's message says, which for a proxy's refusal holds its status.</param>
    /// <returns>This network, to queue more.</returns>
    public FakeTransport Fail(HttpRequestError error, string message = "the fake network failed")
    {
        lock (gate)
        {
            answers.Enqueue(_ => Task.FromException<HttpResponseMessage>(new HttpRequestException(error, message)));
        }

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
        lock (gate)
        {
            answers.Enqueue(stop =>
            {
                TaskCompletionSource<HttpResponseMessage> never = new();
                stop.Register(() => never.TrySetCanceled(stop));
                return never.Task;
            });
        }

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

        Func<CancellationToken, Task<HttpResponseMessage>> answer;
        lock (gate)
        {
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
            answer = Next(request) ?? throw new InvalidOperationException($"Nothing was queued for request {sent.Count}, {request.Method} {request.RequestUri}.");
        }

        return await answer(cancellationToken).ConfigureAwait(false);
    }

    private Func<CancellationToken, Task<HttpResponseMessage>>? Next(HttpRequestMessage request)
    {
        int index = setAside.FindIndex(item => item.Matches(request));
        if (index >= 0)
        {
            Func<CancellationToken, Task<HttpResponseMessage>> found = setAside[index].Answer;
            setAside.RemoveAt(index);
            return found;
        }

        return answers.Count > 0 ? answers.Dequeue() : null;
    }

    private sealed class Handler(FakeTransport owner) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            owner.TakeAsync(request, cancellationToken);
    }
}
