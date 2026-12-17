using System.Net;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.Core.Tests.Http;

[TestClass]
public sealed class NetworkProbeTests : IDisposable
{
    private static readonly Uri Graph = new("https://graph.microsoft.com/v1.0/");
    private static readonly ProbeTarget GraphTarget = new(new TextEntry("test.graph", "Microsoft Graph").With(), Graph, ProbeTarget.Success);
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 17, 9, 0, 0, TimeSpan.Zero));
    private readonly FakeTransport network = new();

    public void Dispose() => network.Dispose();

    [TestMethod]
    public async Task A_service_that_answers_as_it_does_is_reached_directly_without_a_token()
    {
        network.Answer(HttpStatusCode.OK, "{}");

        ProbeResult result = await Probe().ProbeAsync(GraphTarget, CancellationToken.None);

        Assert.AreEqual((true, 200, "direct", "HTTP 200 in 0.00 s", null), (result.Reached, result.Status, result.Via, result.Detail.ToString(), result.Hint));
        Assert.AreEqual(("GET", Graph), (network.Sent[0].Method, network.Sent[0].Url));
        Assert.IsNull(network.Sent[0].Authorization);
        Assert.AreEqual("ldo-dotnet/test", network.Sent[0].UserAgent);
    }

    [TestMethod]
    public async Task A_401_counts_as_reached_where_it_is_the_answer_expected()
    {
        network.Answer(HttpStatusCode.Unauthorized);
        ProbeTarget defender = new(new TextEntry("test.defender", "Defender").With(), new Uri("https://api.securitycenter.microsoft.com/api/"), [.. ProbeTarget.Success, 401], CoreTexts.ProbeTokenNote.With());

        ProbeResult result = await Probe().ProbeAsync(defender, CancellationToken.None);

        Assert.AreEqual((true, 401), (result.Reached, result.Status));
    }

    [TestMethod]
    public async Task An_answer_the_service_does_not_give_says_something_answered_in_its_place()
    {
        network.Answer(HttpStatusCode.Forbidden, "<html>Blocked by policy</html>");

        ProbeResult result = await Probe().ProbeAsync(GraphTarget, CancellationToken.None);

        Assert.AreEqual((false, 403, "probe.unexpected", "probe.unexpected.hint"), (result.Reached, result.Status, result.Detail.Code, result.Hint?.Code));
        Assert.AreEqual("HTTP 403, which Microsoft Graph does not answer with", result.Detail.ToString());
    }

    [TestMethod]
    public async Task A_proxy_wanting_its_own_sign_in_says_so_and_which_proxy()
    {
        network.Answer(HttpStatusCode.ProxyAuthenticationRequired);

        ProbeResult result = await Probe(new WebProxy("http://proxy.contoso.example:8080")).ProbeAsync(GraphTarget, CancellationToken.None);

        Assert.AreEqual(("proxy.contoso.example:8080", "probe.proxy.sign.in", "probe.proxy.sign.in.hint"), (result.Via, result.Detail.Code, result.Hint?.Code));
        Assert.AreEqual("the proxy proxy.contoso.example:8080 wants a sign-in of its own", result.Detail.ToString());
    }

    [TestMethod]
    public async Task An_address_the_proxy_leaves_alone_goes_direct()
    {
        network.Answer(HttpStatusCode.OK);
        WebProxy proxy = new("http://proxy.contoso.example:8080", BypassOnLocal: false, BypassList: ["graph\\.microsoft\\.com"]);

        ProbeResult result = await Probe(proxy).ProbeAsync(GraphTarget, CancellationToken.None);

        Assert.AreEqual("direct", result.Via);
    }

    [TestMethod]
    [DataRow("The proxy tunnel request to proxy 'http://proxy.contoso.example:8080/' failed with status code '407'.", "probe.proxy.sign.in", "probe.proxy.sign.in.hint")]
    [DataRow("The proxy tunnel request to proxy 'http://proxy.contoso.example:8080/' failed with status code '403'.", "probe.proxy.refused", "probe.proxy.refused.hint")]
    [DataRow("The proxy tunnel request failed.", "probe.proxy.refused.quiet", "probe.proxy.refused.hint")]
    public async Task A_proxy_that_will_not_open_the_way_says_why_by_its_status(string message, string detail, string hint)
    {
        network.Fail(HttpRequestError.ProxyTunnelError, message);

        ProbeResult result = await Probe(new WebProxy("http://proxy.contoso.example:8080")).ProbeAsync(GraphTarget, CancellationToken.None);

        Assert.AreEqual((false, null, detail, hint), (result.Reached, result.Status, result.Detail.Code, result.Hint?.Code));
    }

    [TestMethod]
    public async Task A_refusal_says_the_proxys_status_and_the_host_it_may_block()
    {
        network.Fail(HttpRequestError.ProxyTunnelError, "The proxy tunnel request to proxy 'http://proxy.contoso.example:8080/' failed with status code '403'.");

        ProbeResult result = await Probe(new WebProxy("http://proxy.contoso.example:8080")).ProbeAsync(GraphTarget, CancellationToken.None);

        Assert.AreEqual(
            ("the proxy proxy.contoso.example:8080 would not open the way, and answered 403", "The proxy may block graph.microsoft.com: ask for it to be let through."),
            (result.Detail.ToString(), result.Hint?.ToString()));
    }

    [TestMethod]
    [DataRow(HttpRequestError.ConnectionError)]
    [DataRow(HttpRequestError.NameResolutionError)]
    public async Task A_proxy_that_cannot_be_reached_says_to_check_it(HttpRequestError error)
    {
        network.Fail(error);

        ProbeResult result = await Probe(new WebProxy("http://proxy.contoso.example:8080")).ProbeAsync(GraphTarget, CancellationToken.None);

        Assert.AreEqual(("probe.proxy.unreachable", "probe.proxy.hint"), (result.Detail.Code, result.Hint?.Code));
    }

    [TestMethod]
    [DataRow(HttpRequestError.ConnectionError, "probe.no.connection")]
    [DataRow(HttpRequestError.NameResolutionError, "probe.no.name")]
    public async Task Nothing_answering_directly_says_the_network_may_need_a_proxy(HttpRequestError error, string detail)
    {
        network.Fail(error);

        ProbeResult result = await Probe().ProbeAsync(GraphTarget, CancellationToken.None);

        Assert.AreEqual((detail, "probe.no.way.out.hint"), (result.Detail.Code, result.Hint?.Code));
    }

    [TestMethod]
    public async Task A_certificate_not_trusted_names_who_issued_it_when_the_transport_saw()
    {
        network.Fail(HttpRequestError.SecureConnectionError);
        Witnessed witnessed = new(network, "Contoso Inspection CA");

        ProbeResult result = await new NetworkProbe(witnessed, new WebProxy(), clock, "ldo-dotnet/test").ProbeAsync(GraphTarget, CancellationToken.None);

        Assert.AreEqual(("the certificate presented, from Contoso Inspection CA, was not trusted", "probe.certificate.hint"), (result.Detail.ToString(), result.Hint?.Code));
    }

    [TestMethod]
    public async Task A_certificate_not_trusted_without_a_witness_says_so_plainly()
    {
        network.Fail(HttpRequestError.SecureConnectionError);

        ProbeResult result = await Probe().ProbeAsync(GraphTarget, CancellationToken.None);

        Assert.AreEqual(("probe.certificate", "probe.certificate.hint"), (result.Detail.Code, result.Hint?.Code));
    }

    [TestMethod]
    [DataRow(HttpRequestError.ResponseEnded)]
    [DataRow(HttpRequestError.Unknown)]
    [DataRow((HttpRequestError)99)]
    public async Task Another_failure_is_said_as_dotnet_names_it(HttpRequestError error)
    {
        network.Fail(error);

        ProbeResult result = await Probe().ProbeAsync(GraphTarget, CancellationToken.None);

        Assert.AreEqual(("probe.failed", null), (result.Detail.Code, result.Hint));
    }

    [TestMethod]
    public async Task No_answer_in_time_ends_the_try_and_says_what_to_check_by_the_way_it_went()
    {
        network.Hang().Hang();

        Task<ProbeResult> direct = Probe().ProbeAsync(GraphTarget, CancellationToken.None);
        Task<ProbeResult> proxied = Probe(new WebProxy("http://proxy.contoso.example:8080")).ProbeAsync(GraphTarget, CancellationToken.None);
        clock.Advance(NetworkProbe.Patience);

        Assert.AreEqual(("no answer within 10 s", "probe.no.way.out.hint"), ((await direct).Detail.ToString(), (await direct).Hint?.Code));
        Assert.AreEqual("probe.proxy.hint", (await proxied).Hint?.Code);
    }

    [TestMethod]
    public async Task Stopping_it_stops_it_rather_than_saying_it_timed_out()
    {
        network.Hang();
        using CancellationTokenSource stop = new();

        Task<ProbeResult> probing = Probe().ProbeAsync(GraphTarget, stop.Token);
        await stop.CancelAsync();

        await Assert.ThrowsAsync<OperationCanceledException>(() => probing);
    }

    [TestMethod]
    public async Task Every_service_is_tried_and_said_in_the_order_given()
    {
        network
            .AnswerWhen(request => request.RequestUri!.Host == "management.azure.com", HttpStatusCode.OK)
            .AnswerWhen(request => request.RequestUri!.Host == "graph.microsoft.com", HttpStatusCode.Forbidden);
        ProbeTarget arm = new(new TextEntry("test.arm", "Azure Resource Manager").With(), new Uri("https://management.azure.com/metadata/endpoints?api-version=2022-09-01"), ProbeTarget.Success);

        IReadOnlyList<ProbeResult> results = await Probe().ProbeAllAsync([GraphTarget, arm], CancellationToken.None);

        Assert.AreEqual("Microsoft Graph False|Azure Resource Manager True", string.Join('|', results.Select(result => $"{result.Target.Service} {result.Reached}")));
    }

    [TestMethod]
    public async Task Nothing_to_try_is_a_mistake() =>
        await Assert.ThrowsExactlyAsync<ArgumentNullException>(() => Probe().ProbeAllAsync(null!, CancellationToken.None));

    private NetworkProbe Probe(IWebProxy? proxy = null) => new(network, proxy ?? new WebProxy(), clock, "ldo-dotnet/test");

    // A transport that saw a certificate refused, as the app's probe transport would have.
    private sealed class Witnessed(FakeTransport inner, string issuer) : ITransportSource, ICertificateWitness
    {
        public HttpMessageInvoker GetInvoker() => inner.GetInvoker();

        public string? IssuerRefused(string host) => issuer;
    }
}
