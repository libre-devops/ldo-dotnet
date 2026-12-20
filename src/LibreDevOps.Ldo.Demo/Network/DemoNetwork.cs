using System.Collections.Concurrent;
using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Demo.Hunting;
using LibreDevOps.Ldo.Demo.Jira;

namespace LibreDevOps.Ldo.Demo.Network;

/// <summary>
/// The made-up tenant's network. The engine sends its requests here instead of to Microsoft,
/// Atlassian and a team's own APIs, so demo mode runs the real readers, planners and senders, and
/// nothing leaves the machine.
/// </summary>
public sealed class DemoNetwork : ITransportSource, IDisposable
{
    private readonly Lazy<HttpMessageInvoker> invoker;
    private readonly ConcurrentQueue<string> asked = new();

    /// <summary>Makes the network over a fresh copy of the made-up tenant.</summary>
    /// <param name="clock">Tells the time: the tenant's dates move to its day.</param>
    /// <param name="strict">Whether a request the tenant has no answer for throws, as the tests want, rather than answering 404.</param>
    /// <param name="latency">How long each answer takes, so that the app can be watched at work; zero answers at once.</param>
    /// <param name="provisioning">How long a PIM activation takes to provision, as Microsoft's can; zero for at once.</param>
    public DemoNetwork(TimeProvider clock, bool strict, TimeSpan latency = default, TimeSpan provisioning = default)
    {
        ArgumentNullException.ThrowIfNull(clock);
        (IReadOnlyList<FixtureReply> replies, string me) = FixtureReplies.Load(clock);
        Me = me;
        DemoPimTenant tenant = new(replies, clock, provisioning);
        Jira = new DemoJiraSite(clock);
        Approvals = new DemoApprovals(clock);
        Incidents = new DemoIncidents(clock);
        Defender = new DemoDefender(clock);
        DeviceRecords = new DemoDeviceRecords(clock);
        invoker = new(() => new HttpMessageInvoker(new Handler(tenant, Jira, Approvals, Incidents, Defender, DeviceRecords, asked, clock, strict, latency), disposeHandler: true));
    }

    /// <summary>The object id of the person signed in to the made-up tenant.</summary>
    public string Me { get; }

    /// <summary>The made-up Jira site.</summary>
    public DemoJiraSite Jira { get; }

    /// <summary>The requests waiting on the made-up person to approve them.</summary>
    public DemoApprovals Approvals { get; }

    /// <summary>The made-up incident queue.</summary>
    public DemoIncidents Incidents { get; }

    /// <summary>The made-up tenant's devices in Defender for Endpoint.</summary>
    public DemoDefender Defender { get; }

    /// <summary>The made-up tenant's devices in Entra ID and Intune.</summary>
    public DemoDeviceRecords DeviceRecords { get; }

    /// <summary>Every request made, in order, as its method and address: for a test to see what was asked, and how often.</summary>
    public IReadOnlyList<string> Asked => [.. asked];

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

    private sealed class Handler(DemoPimTenant tenant, DemoJiraSite jira, DemoApprovals approvals, DemoIncidents incidents, DemoDefender defender, DemoDeviceRecords deviceRecords, ConcurrentQueue<string> asked, TimeProvider clock, bool strict, TimeSpan latency) : HttpMessageHandler
    {
        private const string Hunting = "/v1.0/security/runHuntingQuery";

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Uri url = request.RequestUri ?? throw new InvalidOperationException("A request without an address.");
            asked.Enqueue($"{request.Method} {url.Host}{url.PathAndQuery}");
            if (latency > TimeSpan.Zero)
            {
                await Task.Delay(latency, clock, cancellationToken).ConfigureAwait(false);
            }

            string? body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            DemoAnswer answer = Hunt(request.Method, url, body)
                ?? Logs(request.Method, url, body)
                ?? jira.Answer(request.Method, url, request.Headers.Authorization?.ToString(), body)
                ?? approvals.Answer(request.Method, url, body)
                ?? incidents.Answer(request.Method, url, body)
                ?? DemoDetections.Answer(request.Method, url, clock.GetUtcNow())
                ?? DemoCases.Answer(request.Method, url, clock.GetUtcNow())
                ?? defender.Answer(request.Method, url)
                ?? deviceRecords.Answer(request.Method, url)
                ?? DemoUsers.Answer(request.Method, url, clock.GetUtcNow())
                ?? DemoExpiry.Answer(request.Method, url, clock.GetUtcNow())
                ?? DemoReach.Answer(request.Method, url)
                ?? DemoDefenderForCloud.Answer(request.Method, url)
                ?? DemoWorkspaces.Answer(request.Method, url, body)
                ?? DemoConditionalAccess.Answer(request.Method, url, body, clock.GetUtcNow())
                ?? DemoCmdb.Answer(request.Method, url, request.Headers.Authorization?.ToString(), clock.GetUtcNow())
                ?? tenant.Answer(request.Method, url, body)
                ?? (strict
                    ? throw new InvalidOperationException($"The made-up tenant has no answer for {request.Method} {url}.")
                    : new DemoAnswer(404, NotHere(url)));
            return new HttpResponseMessage((HttpStatusCode)answer.Status)
            {
                Content = new StringContent(answer.Json, Encoding.UTF8, "application/json"),
                RequestMessage = request,
            };
        }

        // A hunt is a question sent by POST: it changes nothing, so it is answered here, not by the tenant.
        private DemoAnswer? Hunt(HttpMethod method, Uri url, string? body)
        {
            if (method != HttpMethod.Post || url.Host != "graph.microsoft.com" || url.AbsolutePath != Hunting)
            {
                return null;
            }

            JsonObject? asked = JsonNode.Parse(body ?? "{}") as JsonObject;
            string query = asked?["Query"]?.GetValue<string>() ?? string.Empty;
            string? timespan = asked?["Timespan"]?.GetValue<string>();
            return query.Trim().Length == 0
                ? new DemoAnswer(400, new JsonObject { ["error"] = new JsonObject { ["code"] = "BadRequest", ["message"] = "A query is required." } }.ToJsonString())
                : new DemoAnswer(200, DemoHunts.Answer(query, clock.GetUtcNow(), timespan).ToJsonString());
        }

        // A Log Analytics query is answered from the same made-up tables, as a Sentinel workspace
        // fed by Defender XDR would be, in the query API's own shape: columns and rows of values.
        private DemoAnswer? Logs(HttpMethod method, Uri url, string? body)
        {
            if (method != HttpMethod.Post || url.Host != "api.loganalytics.io" || !url.AbsolutePath.EndsWith("/query", StringComparison.Ordinal))
            {
                return null;
            }

            JsonObject? asked = JsonNode.Parse(body ?? "{}") as JsonObject;
            string query = asked?["query"]?.GetValue<string>() ?? string.Empty;
            string? timespan = asked?["timespan"]?.GetValue<string>() is "P30D" ? null : asked?["timespan"]?.GetValue<string>();
            if (query.Trim().Length == 0)
            {
                return new DemoAnswer(400, new JsonObject { ["error"] = new JsonObject { ["code"] = "BadArgumentError", ["message"] = "The request had some invalid properties." } }.ToJsonString());
            }

            if (DemoIngestion.Asks(query))
            {
                return new DemoAnswer(200, DemoIngestion.Answer(clock.GetUtcNow()).ToJsonString());
            }

            JsonObject graph = DemoHunts.Answer(query, clock.GetUtcNow(), timespan);
            JsonArray columns = [];
            List<string> names = [];
            foreach (JsonNode? column in graph["schema"]?.AsArray() ?? [])
            {
                string name = column?["name"]?.GetValue<string>() ?? string.Empty;
                names.Add(name);
                columns.Add(new JsonObject { ["name"] = name, ["type"] = column?["type"]?.GetValue<string>() ?? "string" });
            }

            JsonArray rows = [];
            foreach (JsonNode? result in graph["results"]?.AsArray() ?? [])
            {
                JsonArray row = [];
                foreach (string name in names)
                {
                    row.Add(result?[name]?.DeepClone());
                }

                rows.Add(row);
            }

            JsonObject table = new() { ["name"] = "PrimaryResult", ["columns"] = columns, ["rows"] = rows };
            return new DemoAnswer(200, new JsonObject { ["tables"] = new JsonArray(table) }.ToJsonString());
        }

        private static string NotHere(Uri url) =>
            new JsonObject { ["error"] = new JsonObject { ["code"] = "DemoNotFound", ["message"] = $"The made-up tenant has nothing at {url.AbsolutePath}." } }.ToJsonString();
    }
}
