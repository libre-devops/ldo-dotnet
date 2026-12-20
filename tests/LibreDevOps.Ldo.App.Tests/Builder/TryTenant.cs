using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using LibreDevOps.Ldo.App.Builder;
using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Tests.Runs;
using LibreDevOps.Ldo.App.Tests.Shell;
using LibreDevOps.Ldo.Atlassian;
using LibreDevOps.Ldo.Core.Apis;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Secrets;
using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.MicrosoftCloud;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.App.Tests.Builder;

/// <summary>
/// The made-up tenant on a fake clock, for trying a step on its own: the open profile's session,
/// whose sign-in answers as it is told, the made-up Jira site's, the made-up CMDB, and what tries a
/// step over them.
/// </summary>
internal sealed class TryTenant : IDisposable
{
    /// <summary>What Graph says of a query it can't parse.</summary>
    public const string Unparsed = "Query could not be parsed at 'whre' on line [2,3]";

    private readonly ProfileSessions sessions;
    private readonly RefusesHunts? transport;

    /// <summary>Opens the made-up tenant's profile.</summary>
    /// <param name="answer">How its sign-in answers.</param>
    /// <param name="refusesHunts">Whether Graph refuses every hunt's query, as one it can't parse.</param>
    /// <param name="jiraToken">Whether the Jira site's API token has been added.</param>
    /// <param name="latency">How long each answer takes, on the fake clock.</param>
    public TryTenant(TokenAnswer answer = TokenAnswer.Fine, bool refusesHunts = false, bool jiraToken = true, TimeSpan latency = default)
    {
        Network = new DemoNetwork(Clock, strict: true, latency);
        Credentials = new ScriptedCredentials(Clock, Network.Me, answer);
        transport = refusesHunts ? new RefusesHunts(Network) : null;
        sessions = new ProfileSessions(DemoTenant.Parts(Clock, Network) with { Credentials = Credentials, Transport = (ITransportSource?)transport ?? Network });
        AtlassianParts jira = DemoTenant.JiraParts(Clock, Network);
        Jira = new AtlassianSession(DemoTenant.JiraProfile, jiraToken ? jira : jira with { Secrets = new MemorySecretStore() });
        Session = sessions.For(DemoTenant.Profile);
        Apis = DemoTenant.Apis(Clock, Network);
        Trials = new StepTrials(Session, Jira, Clock, Apis);
    }

    /// <summary>The clock, which moves only when told.</summary>
    public FakeTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 12, 15, 9, 30, 0, TimeSpan.Zero));

    /// <summary>The made-up network, which says what it was sent.</summary>
    public DemoNetwork Network { get; }

    /// <summary>The profile's sign-in.</summary>
    public ScriptedCredentials Credentials { get; }

    /// <summary>The made-up tenant's profile's session.</summary>
    public ProfileSession Session { get; }

    /// <summary>The made-up Jira site's session.</summary>
    public AtlassianSession Jira { get; }

    /// <summary>The demo's APIs: the made-up CMDB, its password kept.</summary>
    public HttpApis Apis { get; }

    /// <summary>What tries a step over the open profile.</summary>
    public StepTrials Trials { get; }

    /// <summary>A runbook written as the settings file has it, for the builder to try a step of.</summary>
    /// <param name="runbooks">The runbooks table, holding one.</param>
    /// <returns>The runbook.</returns>
    public static RunbookSettings Runbook(string runbooks) => RunbookSettings.AllFrom(RunbookSettingsTests.File(runbooks)).Single();

    /// <summary>Waits for work on the made-up tenant, moving the clock on a little at a time, as a person's moves.</summary>
    /// <param name="work">The work.</param>
    /// <returns>When it has ended.</returns>
    public async Task Until(Task work)
    {
        ArgumentNullException.ThrowIfNull(work);
        for (int tick = 0; tick < 2000 && !work.IsCompleted; tick++)
        {
            Clock.Advance(TimeSpan.FromSeconds(0.1));
            await Task.Delay(2);
        }

        await work;
    }

    /// <summary>As <see cref="Until(Task)" />, for work that gives something.</summary>
    /// <typeparam name="T">What it gives.</typeparam>
    /// <param name="work">The work.</param>
    /// <returns>What it gave.</returns>
    public async Task<T> Until<T>(Task<T> work)
    {
        await Until((Task)work);
        return await work;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        sessions.Dispose();
        transport?.Dispose();
        Network.Dispose();
    }

    // Refuses every hunt as Graph refuses a query it can't parse, and passes the rest to the made-up tenant.
    private sealed class RefusesHunts(DemoNetwork network) : ITransportSource, IDisposable
    {
        private readonly HttpMessageInvoker invoker = new(new Handler(network));

        public HttpMessageInvoker GetInvoker() => invoker;

        public void Dispose() => invoker.Dispose();

        private sealed class Handler(DemoNetwork network) : HttpMessageHandler
        {
#pragma warning disable CA2000 // A handler hands its response to the caller, which disposes it.
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
                request.RequestUri?.AbsolutePath == "/v1.0/security/runHuntingQuery"
                    ? Task.FromResult(Refusal(request))
                    : network.GetInvoker().SendAsync(request, cancellationToken);
#pragma warning restore CA2000

            // The caller disposes the answer, as it does any a handler gives.
            private static HttpResponseMessage Refusal(HttpRequestMessage request) => new(HttpStatusCode.BadRequest)
            {
                Content = new StringContent(new JsonObject { ["error"] = new JsonObject { ["code"] = "BadRequest", ["message"] = Unparsed } }.ToJsonString(), Encoding.UTF8, "application/json"),
                RequestMessage = request,
            };
        }
    }
}
