using System.Net;
using System.Text.Json;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.MicrosoftCloud.Graph;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Hunting;

[TestClass]
public sealed class GraphHuntRunnerTests : IDisposable
{
    private const string Query = "DeviceEvents\n| where ActionType == \"x\"\n| take 2";
    private readonly FakeTimeProvider clock = new();
    private readonly FakeTransport network = new();
    private readonly GraphHuntRunner runner;

    public GraphHuntRunnerTests() =>
        runner = new GraphHuntRunner(new ApiClient(GraphApi.HuntingOptions(GraphApi.PublicCloud, "ldo-dotnet/0.1.0", HttpLimits.Default), network, new FakeTokens(clock), clock), clock);

    public void Dispose() => network.Dispose();

    [TestMethod]
    public async Task It_posts_the_query_to_graph_and_reads_the_columns_in_the_schemas_order()
    {
        network.Answer(HttpStatusCode.OK, """
            {"@odata.context": "https://graph.microsoft.com/v1.0/$metadata#microsoft.graph.security.huntingQueryResults",
             "schema": [{"name": "Timestamp", "type": "DateTime"}, {"name": "DeviceName", "type": "String"}, {"name": "Count", "type": "Int64"}],
             "results": [{"DeviceName": "LT-CON-0142", "Timestamp": "2026-12-16T02:00:00Z", "Count": 3},
                         {"Timestamp": "2026-12-16T02:05:00Z", "DeviceName": "WS-CON-0019"}]}
            """);

        HuntResult result = await runner.RunAsync(Query, HuntWindow.LastMonth, CancellationToken.None);

        SentRequest sent = network.Sent.Single();
        Assert.AreEqual("POST", sent.Method);
        Assert.AreEqual("https://graph.microsoft.com/v1.0/security/runHuntingQuery", sent.Url.AbsoluteUri);
        Assert.AreEqual(Query, JsonDocument.Parse(sent.BodyText!).RootElement.GetProperty("Query").GetString());
        Assert.IsFalse(JsonDocument.Parse(sent.BodyText!).RootElement.TryGetProperty("Timespan", out _));
        Assert.AreEqual("Timestamp DeviceName Count", string.Join(' ', result.Columns));
        Assert.AreEqual("2026-12-16T02:00:00Z|LT-CON-0142|3", string.Join('|', result.Rows[0]));
        Assert.AreEqual("2026-12-16T02:05:00Z|WS-CON-0019|", string.Join('|', result.Rows[1]));
        Assert.AreEqual("DateTime String Int64", string.Join(' ', result.ColumnTypes));
        Assert.AreEqual(("Int64", null, null), (result.TypeOf(2), result.TypeOf(3), result.TypeOf(-1)));
    }

    [TestMethod]
    [DataRow(HuntWindow.LastHour, "PT1H")]
    [DataRow(HuntWindow.LastDay, "P1D")]
    [DataRow(HuntWindow.LastWeek, "P7D")]
    public async Task A_window_shorter_than_graphs_default_is_sent_as_its_timespan(HuntWindow window, string timespan)
    {
        network.Answer(HttpStatusCode.OK, """{"schema": [], "results": []}""");

        await runner.RunAsync(Query, window, CancellationToken.None);

        JsonElement body = JsonDocument.Parse(network.Sent.Single().BodyText!).RootElement;
        Assert.AreEqual((Query, timespan), (body.GetProperty("Query").GetString(), body.GetProperty("Timespan").GetString()));
        Assert.AreEqual(System.Xml.XmlConvert.ToTimeSpan(timespan), HuntWindows.Length(window));
    }

    [TestMethod]
    public void The_windows_go_longest_first_and_the_default_is_thirty_days_with_nothing_sent()
    {
        Assert.AreEqual("LastMonth LastWeek LastDay LastHour", string.Join(' ', HuntWindows.All));
        Assert.AreEqual((null, TimeSpan.FromDays(30)), (HuntWindows.Timespan(HuntWindow.LastMonth), HuntWindows.Length(HuntWindow.LastMonth)));
    }

    [TestMethod]
    public void With_no_schema_the_columns_come_in_the_order_they_are_first_seen()
    {
        JsonElement body = JsonDocument.Parse("""{"results": [{"A": 1, "B": 2}, {"C": 3, "A": 4}, "stray"]}""").RootElement;

        HuntResult result = GraphHuntRunner.Read(body, TimeSpan.FromSeconds(2));

        Assert.AreEqual("A B C", string.Join(' ', result.Columns));
        Assert.AreEqual("4||3", string.Join('|', result.Rows[1]));
        Assert.HasCount(2, result.Rows);
        Assert.AreEqual(TimeSpan.FromSeconds(2), result.Took);
        Assert.IsNull(result.TypeOf(0));
    }

    [TestMethod]
    public void No_results_is_an_empty_table() =>
        Assert.IsEmpty(GraphHuntRunner.Read(JsonDocument.Parse("""{"schema": [], "results": []}""").RootElement, TimeSpan.Zero).Rows);

    [TestMethod]
    [DataRow("")]
    [DataRow("  \n ")]
    public async Task An_empty_query_is_refused_before_anything_is_sent(string query)
    {
        InputException error = await Assert.ThrowsExactlyAsync<InputException>(() => runner.RunAsync(query, HuntWindow.LastMonth, CancellationToken.None));

        Assert.AreEqual("hunting.empty", error.Code);
        Assert.IsEmpty(network.Sent);
    }

    [TestMethod]
    [DataRow(HttpStatusCode.Forbidden)]
    [DataRow(HttpStatusCode.Unauthorized)]
    public async Task A_refusal_of_the_sign_in_says_hunting_needs_its_own_permission(HttpStatusCode status)
    {
        network.Answer(status, """{"error": {"code": "Forbidden", "message": "Missing role permissions on the request."}}""").Answer(status, """{"error": {"code": "Forbidden", "message": "Missing role permissions on the request."}}""");

        ApiException error = await Assert.ThrowsExactlyAsync<ApiException>(() => runner.RunAsync(Query, HuntWindow.LastMonth, CancellationToken.None));

        Assert.AreEqual("hunting.hint.scope", error.Hint?.Code);
        Assert.AreEqual((int)status, error.Status);
        Assert.AreEqual("Forbidden", error.ServiceCode);
        Assert.AreEqual(GraphApi.Name, error.Api);
    }

    [TestMethod]
    public async Task On_a_profile_with_browser_sign_in_a_refusal_names_what_its_app_registration_needs()
    {
        GraphHuntRunner browser = new(new ApiClient(GraphApi.HuntingOptions(GraphApi.PublicCloud, "ldo-dotnet/0.1.0", HttpLimits.Default), network, new FakeTokens(clock), clock), clock, SignInMethod.Interactive);
        network.Answer(HttpStatusCode.Forbidden, """{"error": {"code": "Forbidden", "message": "Missing role permissions on the request."}}""");

        ApiException error = await Assert.ThrowsExactlyAsync<ApiException>(() => browser.RunAsync(Query, HuntWindow.LastMonth, CancellationToken.None));

        Assert.AreEqual("hunting.hint.scope.app", error.Hint?.Code);
        Assert.Contains("ThreatHunting.Read.All", error.Hint!.ToString());
        Assert.DoesNotContain("Azure CLI", error.Hint!.ToString());
    }

    [TestMethod]
    public async Task A_suspended_service_keeps_the_hint_that_says_so()
    {
        network.Answer(HttpStatusCode.Forbidden, """{"error": {"code": "Forbidden", "message": "The tenant is suspended."}}""");

        ApiException error = await Assert.ThrowsExactlyAsync<ApiException>(() => runner.RunAsync(Query, HuntWindow.LastMonth, CancellationToken.None));

        Assert.AreEqual("http.hint.suspended", error.Hint?.Code);
    }

    [TestMethod]
    public async Task A_bad_query_keeps_graphs_own_words()
    {
        network.Answer(HttpStatusCode.BadRequest, """{"error": {"code": "BadRequest", "message": "Query could not be parsed at 'whre' on line [2,3]"}}""");

        ApiException error = await Assert.ThrowsExactlyAsync<ApiException>(() => runner.RunAsync(Query, HuntWindow.LastMonth, CancellationToken.None));

        Assert.AreEqual("Microsoft Graph: POST /v1.0/security/runHuntingQuery failed with HTTP 400 (BadRequest): Query could not be parsed at 'whre' on line [2,3]", error.Message);
        Assert.IsNull(error.Hint);
    }

    [TestMethod]
    public async Task A_licence_refusal_gets_graphs_own_hint()
    {
        network.Answer(HttpStatusCode.Forbidden, """{"error": {"code": "Authentication_RequestFromNonPremiumTenantOrB2CTenant", "message": "no"}}""");

        ApiException error = await Assert.ThrowsExactlyAsync<ApiException>(() => runner.RunAsync(Query, HuntWindow.LastMonth, CancellationToken.None));

        Assert.AreEqual("graph.hint.premium", error.Hint?.Code);
    }

    // Other requests are given up at 30 seconds and sent again. Defender may work on a query for
    // three minutes, so a query is waited for; one with no answer after four may be running
    // still, so it fails saying what to do and is not run a second time.
    [TestMethod]
    public async Task A_query_still_running_is_waited_for_four_minutes_then_fails_once_saying_to_narrow_it()
    {
        network.Hang();

        Task<HuntResult> hunt = runner.RunAsync(Query, HuntWindow.LastMonth, CancellationToken.None);

        Pass(239, hunt);
        Assert.HasCount(1, network.Sent);
        Assert.IsFalse(hunt.IsCompleted);

        Pass(1, hunt);
        ApiException error = await Assert.ThrowsExactlyAsync<ApiException>(() => hunt);
        Assert.AreEqual(("http.timed.out", "hunting.hint.timed.out", "Microsoft Graph"), (error.Code, error.Hint?.Code, error.Api));
        Assert.AreEqual("Microsoft Graph: POST /v1.0/security/runHuntingQuery timed out after 240 s.", error.Message);
        Assert.HasCount(1, network.Sent);
        Assert.AreEqual(TimeSpan.FromMinutes(4), GraphApi.HuntTime);
    }

    [TestMethod]
    public async Task A_query_whose_connection_failed_or_that_found_the_service_busy_is_sent_again()
    {
        network.Fail(HttpRequestError.ConnectionError).Answer(HttpStatusCode.TooManyRequests).Answer(HttpStatusCode.OK, """{"schema": [], "results": []}""");

        Task<HuntResult> hunt = runner.RunAsync(Query, HuntWindow.LastMonth, CancellationToken.None);

        Pass(10, hunt);
        Assert.IsEmpty((await hunt).Rows);
        Assert.HasCount(3, network.Sent);
    }

    // Moves the clock a second at a time: one move past several waits would fire them out of order.
    private void Pass(int seconds, Task until)
    {
        for (int second = 0; second < seconds && !until.IsCompleted; second++)
        {
            clock.Advance(TimeSpan.FromSeconds(1));
        }
    }
}
