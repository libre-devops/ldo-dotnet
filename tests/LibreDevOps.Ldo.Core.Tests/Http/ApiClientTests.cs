using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using LibreDevOps.Ldo.Core.Changes;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Tracing;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Diagnostics.Metrics.Testing;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.Core.Tests.Http;

[TestClass]
public sealed class ApiClientTests : IDisposable
{
    private static readonly Uri Graph = new("https://graph.example");
    private static readonly TextEntry DeniedHint = new("test.hint.denied", "Ask for the role.");
    private static readonly TextEntry ForbiddenHint = new("test.hint.forbidden", "Any 403 here.");
    private readonly FakeTimeProvider clock = new();
    private readonly FakeTransport network = new();
    private readonly FakeTokens tokens;
    private readonly ApiClient client;

    public ApiClientTests()
    {
        tokens = new FakeTokens(clock);
        client = Client(new Dictionary<string, TextEntry>(), HttpLimits.Default);
    }

    public void Dispose() => network.Dispose();

    [TestMethod]
    public async Task A_read_goes_to_the_service_with_its_token_and_comes_back_as_json()
    {
        network.Answer(HttpStatusCode.OK, """{"id": "abc"}""", response => response.Headers.Add("request-id", "rid-1"));

        ApiResponse answer = await client.GetAsync(new ReadRequest("/v1.0/things/{id}", "/v1.0/things/abc", [new("$select", "id,name"), new("$filter", "name eq 'web 01'")]), CancellationToken.None);

        SentRequest sent = network.Sent.Single();
        Assert.AreEqual("GET", sent.Method);
        Assert.AreEqual("https://graph.example/v1.0/things/abc?%24select=id%2Cname&%24filter=name%20eq%20%27web%2001%27", sent.Url.AbsoluteUri);
        Assert.AreEqual("Bearer token-1", sent.Authorization);
        Assert.AreEqual("application/json", sent.Accept);
        Assert.AreEqual("ldo-dotnet/0.1.0", sent.UserAgent);
        Assert.AreEqual(HttpVersion.Version11, sent.Version);
        Assert.IsNull(sent.Body);
        Assert.AreEqual(200, answer.Status);
        Assert.AreEqual("abc", answer.Body.GetProperty("id").GetString());
        Assert.AreEqual("rid-1", answer.RequestId);
    }

    [TestMethod]
    public async Task A_read_is_sent_again_after_a_status_that_may_pass_waiting_longer_each_time()
    {
        network.Answer(HttpStatusCode.ServiceUnavailable).Answer(HttpStatusCode.BadGateway).Answer(HttpStatusCode.OK, "{}");

        Task<ApiResponse> answer = client.GetAsync(Read(), CancellationToken.None);
        Assert.HasCount(1, network.Sent);
        clock.Advance(TimeSpan.FromSeconds(1));
        Assert.HasCount(2, network.Sent);
        clock.Advance(TimeSpan.FromSeconds(1.9));
        Assert.HasCount(2, network.Sent);
        clock.Advance(TimeSpan.FromSeconds(0.1));

        Assert.AreEqual(200, (await answer).Status);
        Assert.HasCount(3, network.Sent);
    }

    [TestMethod]
    public async Task A_wait_the_service_asks_for_is_kept_in_seconds_or_as_a_date()
    {
        DateTimeOffset start = clock.GetUtcNow();
        network
            .Answer(HttpStatusCode.TooManyRequests, null, response => response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(7)))
            .Answer(HttpStatusCode.TooManyRequests, null, response => response.Headers.RetryAfter = new RetryConditionHeaderValue(start.AddSeconds(12)))
            .Answer(HttpStatusCode.OK, "{}");

        Task<ApiResponse> answer = client.GetAsync(Read(), CancellationToken.None);
        clock.Advance(TimeSpan.FromSeconds(6.9));
        Assert.HasCount(1, network.Sent);
        clock.Advance(TimeSpan.FromSeconds(0.1));
        Assert.HasCount(2, network.Sent);

        // The date is 12 s from the start, and the second answer came at 7 s: 5 s to wait.
        clock.Advance(TimeSpan.FromSeconds(4.9));
        Assert.HasCount(2, network.Sent);
        clock.Advance(TimeSpan.FromSeconds(0.1));
        await answer;
        Assert.HasCount(3, network.Sent);
    }

    [TestMethod]
    public async Task A_service_that_says_it_is_busy_holds_back_every_request_to_it_not_only_the_one_refused()
    {
        network
            .Answer(HttpStatusCode.TooManyRequests, null, response => response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(10)))
            .Answer(HttpStatusCode.OK, "{}")
            .Answer(HttpStatusCode.OK, "{}");

        Task<ApiResponse> refused = client.GetAsync(Read(), CancellationToken.None);
        Task<ApiResponse> other = client.GetAsync(new ReadRequest("/v1.0/others", "/v1.0/others"), CancellationToken.None);
        Assert.HasCount(1, network.Sent);
        clock.Advance(TimeSpan.FromSeconds(9.9));
        Assert.HasCount(1, network.Sent);
        clock.Advance(TimeSpan.FromSeconds(0.1));

        Assert.AreEqual((200, 200), ((await refused).Status, (await other).Status));
        Assert.HasCount(3, network.Sent);
    }

    [TestMethod]
    public async Task A_read_over_the_services_published_limit_waits_its_turn_and_the_pane_is_told_how_long()
    {
        using DiagnosticsRecorder recorder = new([ApiClient.SourceName]);
        ApiClient paced = new(new ApiClientOptions("Graph", Graph, "ldo-dotnet/0.1.0", new Dictionary<string, TextEntry>(), HttpLimits.Default)
        {
            Pace = new Pace(4, [new PaceRule("things", 1, TimeSpan.FromMinutes(1), ["/things"])]),
        }, network, tokens, clock)
        { Jitter = () => TimeSpan.Zero };
        network.Answer(HttpStatusCode.OK, "{}").Answer(HttpStatusCode.OK, "{}");

        _ = await paced.GetAsync(Read(), CancellationToken.None);
        Task<ApiResponse> second = paced.GetAsync(Read(), CancellationToken.None);
        Assert.HasCount(1, network.Sent);
        clock.Advance(TimeSpan.FromMinutes(1));
        _ = await second;

        Assert.AreEqual((TimeSpan.Zero, TimeSpan.FromMinutes(1)), (recorder.Exchanges[1].Exchange.Waited, recorder.Exchanges[0].Exchange.Waited));
    }

    [TestMethod]
    public async Task A_read_that_never_gets_an_answer_fails_after_four_tries_naming_why_and_not_the_address()
    {
        network.Fail(HttpRequestError.ConnectionError).Fail(HttpRequestError.ConnectionError).Fail(HttpRequestError.NameResolutionError).Fail(HttpRequestError.ConnectionError);

        Task<ApiResponse> answer = client.GetAsync(Read(), CancellationToken.None);

        // Waits of 1, 2 and 4 seconds between the four tries.
        Assert.AreEqual(7, Run(answer));
        ApiException error = await Assert.ThrowsExactlyAsync<ApiException>(() => answer);

        Assert.AreEqual("http.no.answer.after", error.Code);
        Assert.AreEqual("Graph: GET /v1.0/things failed after 4 attempts: connection failed.", error.Message);
        Assert.IsNull(error.Status);
        Assert.AreEqual("Graph", error.Api);
    }

    [TestMethod]
    public async Task An_attempt_that_takes_too_long_is_given_up_and_tried_again()
    {
        network.Hang().Answer(HttpStatusCode.OK, "{}");

        Task<ApiResponse> answer = client.GetAsync(Read(), CancellationToken.None);

        // 30 seconds for the first try, and 1 to wait before the second.
        Assert.AreEqual(31, Run(answer));
        Assert.AreEqual(200, (await answer).Status);
    }

    // A client for a service's long questions, such as a hunting query: given minutes, and when
    // they pass the question may be running still, so it is not asked a second time.
    [TestMethod]
    public async Task A_client_for_long_questions_gives_one_its_time_and_does_not_send_it_again_when_that_runs_out()
    {
        ApiClient patient = Client(new Dictionary<string, TextEntry>(), HttpLimits.Default with { AttemptTime = TimeSpan.FromMinutes(4), SendAgainAfterTimeout = false });
        network.Hang();

        Task<ApiResponse> answer = patient.GetAsync(ReadRequest.Post("/v1.0/hunt", "/v1.0/hunt", "{}"u8.ToArray()), CancellationToken.None);

        Assert.AreEqual(240, Run(answer));
        ApiException error = await Assert.ThrowsExactlyAsync<ApiException>(() => answer);
        Assert.AreEqual(("http.timed.out", "Graph: POST /v1.0/hunt timed out after 240 s.", null, "Graph"), (error.Code, error.Message, error.Status, error.Api));
        Assert.IsNull(error.Hint);
        Assert.HasCount(1, network.Sent);
    }

    // Only running out of time is final there: a connection that failed never reached the service,
    // and a service that says it is busy did not take the question.
    [TestMethod]
    public async Task A_client_for_long_questions_still_sends_again_after_a_failed_connection_or_a_busy_service()
    {
        ApiClient patient = Client(new Dictionary<string, TextEntry>(), HttpLimits.Default with { AttemptTime = TimeSpan.FromMinutes(4), SendAgainAfterTimeout = false });
        network.Fail(HttpRequestError.ConnectionError).Answer(HttpStatusCode.ServiceUnavailable).Answer(HttpStatusCode.OK, "{}");

        Task<ApiResponse> answer = patient.GetAsync(ReadRequest.Post("/v1.0/hunt", "/v1.0/hunt", "{}"u8.ToArray()), CancellationToken.None);

        // Waits of 1 and 2 seconds between the three tries.
        Assert.AreEqual(3, Run(answer));
        Assert.AreEqual(200, (await answer).Status);
        Assert.HasCount(3, network.Sent);
    }

    [TestMethod]
    public async Task Stopping_a_read_stops_it_and_is_not_a_failure_of_the_service()
    {
        network.Hang();
        using CancellationTokenSource stop = new();

        Task<ApiResponse> answer = client.GetAsync(Read(), stop.Token);
        await stop.CancelAsync();

        await Assert.ThrowsAsync<OperationCanceledException>(() => answer);
        Assert.HasCount(1, network.Sent);
    }

    [TestMethod]
    public async Task A_certificate_that_is_not_trusted_fails_at_once()
    {
        network.Fail(HttpRequestError.SecureConnectionError);

        ApiException error = await Assert.ThrowsExactlyAsync<ApiException>(() => client.GetAsync(Read(), CancellationToken.None));

        Assert.AreEqual("http.certificate", error.Code);
        Assert.AreEqual("http.certificate.hint", error.Hint?.Code);
        Assert.HasCount(1, network.Sent);
    }

    [TestMethod]
    public async Task The_first_401_is_answered_with_a_new_token_at_once_and_does_not_count()
    {
        network.Answer(HttpStatusCode.Unauthorized).Answer(HttpStatusCode.OK, "{}");

        await client.GetAsync(Read(), CancellationToken.None);

        Assert.AreEqual("Bearer token-1 Bearer token-2", string.Join(' ', network.Sent.Select(sent => sent.Authorization)));
        Assert.AreEqual(1, tokens.Dropped);
    }

    [TestMethod]
    public async Task A_second_401_fails_with_the_hint_for_a_refused_sign_in()
    {
        network.Answer(HttpStatusCode.Unauthorized).Answer(HttpStatusCode.Unauthorized);

        ApiException error = await Assert.ThrowsExactlyAsync<ApiException>(() => client.GetAsync(Read(), CancellationToken.None));

        Assert.AreEqual(401, error.Status);
        Assert.AreEqual("http.hint.token", error.Hint?.Code);
        Assert.AreEqual("Graph: GET /v1.0/things failed with HTTP 401: Unauthorized", error.Message);
    }

    // A source that would give the same password or token again can't renew it: its first 401 is
    // the answer, read or write, and nothing is sent again or dropped.
    [TestMethod]
    public async Task A_401_is_the_answer_when_the_token_source_cant_renew_and_nothing_is_sent_again()
    {
        network.Answer(HttpStatusCode.Unauthorized).Answer(HttpStatusCode.Unauthorized);
        KeptToken kept = new();
        ApiClient once = new(new ApiClientOptions("Graph", Graph, "ldo-dotnet/0.1.0", new Dictionary<string, TextEntry>(), HttpLimits.Default), network, kept, clock);

        ApiException read = await Assert.ThrowsExactlyAsync<ApiException>(() => once.GetAsync(Read(), CancellationToken.None));
        ApiException write = await Assert.ThrowsExactlyAsync<ApiException>(() => once.WriteAsync(Write(), Permit()));

        Assert.AreEqual((401, 401), (read.Status, write.Status));
        Assert.AreEqual((2, 0, 0), (network.Sent.Count, network.Left, kept.Dropped));
        Assert.IsTrue(((ITokenSource)tokens).CanRenew, "A source renews unless it says it can't.");
    }

    [TestMethod]
    public async Task A_demand_for_a_stronger_sign_in_is_kept_and_never_shown()
    {
        const string Claims = "eyJhY2Nlc3NfdG9rZW4iOnt9fQ";
        network.Answer(
            HttpStatusCode.Unauthorized,
            $$$"""{"error": {"code": "InvalidAuthenticationToken", "message": "Continuous access evaluation resulted in challenge, claims=\"{{{Claims}}}\""}}""",
            response => response.Headers.WwwAuthenticate.ParseAdd($"Bearer realm=\"\", error=\"insufficient_claims\", claims=\"{Claims}\""));

        ApiException error = await Assert.ThrowsExactlyAsync<ApiException>(() => client.GetAsync(Read(), CancellationToken.None));

        Assert.HasCount(1, network.Sent);
        Assert.IsNotNull(error.Challenge);
        Assert.AreEqual(401, error.Challenge.Status);
        Assert.AreEqual(Claims, error.Challenge.Claims);
        Assert.AreEqual("[claims challenge]", error.Challenge.ToString());
        Assert.AreEqual("http.hint.claims", error.Hint?.Code);
        Assert.DoesNotContain(Claims, error.Message);
    }

    [TestMethod]
    public async Task A_failing_sign_in_comes_through_as_it_is()
    {
        AuthException expired = new(DeniedHint.With());
        tokens.FailWith = expired;

        AuthException error = await Assert.ThrowsExactlyAsync<AuthException>(() => client.GetAsync(Read(), CancellationToken.None));

        Assert.AreSame(expired, error);
        Assert.IsEmpty(network.Sent);
    }

    [TestMethod]
    public async Task A_refusal_names_the_services_code_and_message_and_its_request_id()
    {
        network.Answer(HttpStatusCode.Forbidden, """{"error": {"code": "Authorization_RequestDenied", "message": "Insufficient privileges", "innerError": {"request-id": "rid-body"}}}""");

        ApiException error = await Assert.ThrowsExactlyAsync<ApiException>(() => client.GetAsync(Read(), CancellationToken.None));

        Assert.AreEqual("Graph: GET /v1.0/things failed with HTTP 403 (Authorization_RequestDenied): Insufficient privileges", error.Message);
        Assert.AreEqual("Authorization_RequestDenied", error.ServiceCode);
        Assert.AreEqual("rid-body", error.RequestId);
        Assert.AreEqual("http.hint.role", error.Hint?.Code);
    }

    [TestMethod]
    [DataRow("Authorization_RequestDenied", "test.hint.denied")]
    [DataRow("SomethingElse", "test.hint.forbidden")]
    public async Task A_services_own_hint_for_its_code_or_status_comes_before_the_general_ones(string code, string hint)
    {
        ApiClient own = Client(new Dictionary<string, TextEntry> { ["Authorization_RequestDenied"] = DeniedHint, ["HTTP 403"] = ForbiddenHint }, HttpLimits.Default);
        network.Answer(HttpStatusCode.Forbidden, $$$"""{"error": {"code": "{{{code}}}", "message": "no"}}""", response => response.Headers.Add("x-ms-request-id", "rid-header"));

        ApiException error = await Assert.ThrowsExactlyAsync<ApiException>(() => own.GetAsync(Read(), CancellationToken.None));

        Assert.AreEqual(hint, error.Hint?.Code);
        Assert.AreEqual("rid-header", error.RequestId);
    }

    [TestMethod]
    public async Task A_read_that_answers_with_something_other_than_a_json_object_is_an_error()
    {
        network.Answer(HttpStatusCode.OK, "<html>").Answer(HttpStatusCode.OK, "[1, 2]").Answer(HttpStatusCode.NoContent);

        ApiException notJson = await Assert.ThrowsExactlyAsync<ApiException>(() => client.GetAsync(Read(), CancellationToken.None));
        ApiException notObject = await Assert.ThrowsExactlyAsync<ApiException>(() => client.GetAsync(Read(), CancellationToken.None));
        ApiException empty = await Assert.ThrowsExactlyAsync<ApiException>(() => client.GetAsync(Read(), CancellationToken.None));

        Assert.AreEqual("http.not.json", notJson.Code);
        Assert.AreEqual(200, notJson.Status);
        Assert.AreEqual("http.not.object", notObject.Code);
        Assert.AreEqual("http.not.json", empty.Code);
    }

    [TestMethod]
    public async Task A_read_that_says_its_answer_is_a_list_takes_one_and_still_refuses_anything_else()
    {
        network.Answer(HttpStatusCode.OK, """[{"id":1},{"id":2}]""").Answer(HttpStatusCode.OK, "\"text\"");

        ApiResponse list = await client.GetAsync(Listed(), CancellationToken.None);
        ApiException notList = await Assert.ThrowsExactlyAsync<ApiException>(() => client.GetAsync(Listed(), CancellationToken.None));

        Assert.AreEqual(2, list.Body.GetArrayLength());
        Assert.AreEqual("http.not.object", notList.Code);
    }

    [TestMethod]
    public async Task A_read_that_takes_its_answer_as_it_is_gets_json_of_any_shape_or_the_bytes_that_are_not_json()
    {
        network.Answer(HttpStatusCode.OK, "\"text\"").Answer(HttpStatusCode.OK, "<html>").Answer(HttpStatusCode.NoContent);
        ReadRequest asIs = new("/v1.0/things", "/v1.0/things") { AnswerAsIs = true };

        ApiResponse text = await client.GetAsync(asIs, CancellationToken.None);
        ApiResponse html = await client.GetAsync(asIs, CancellationToken.None);
        ApiResponse empty = await client.GetAsync(asIs, CancellationToken.None);

        Assert.AreEqual(("text", null), (text.Body.GetString(), text.Raw));
        Assert.AreEqual("<html>", Encoding.UTF8.GetString(html.Raw!.Value.Span));
        Assert.AreEqual((204, 0), (empty.Status, empty.Raw!.Value.Length));
    }

    [TestMethod]
    public async Task A_redirect_is_not_followed_and_says_where_it_pointed()
    {
        network.Answer(HttpStatusCode.Found, null, response => response.Headers.Location = new Uri("/v2.0/things", UriKind.Relative))
            .Answer(HttpStatusCode.MovedPermanently, null, response => response.Headers.Location = new Uri("https://login.example/sso"));

        ApiException relative = await Assert.ThrowsExactlyAsync<ApiException>(() => client.GetAsync(Read(), CancellationToken.None));
        ApiException elsewhere = await Assert.ThrowsExactlyAsync<ApiException>(() => client.GetAsync(Read(), CancellationToken.None));

        Assert.AreEqual((302, new Uri("https://graph.example/v2.0/things")), (relative.Status, relative.Location));
        Assert.AreEqual(new Uri("https://login.example/sso"), elsewhere.Location);
        Assert.HasCount(2, network.Sent);
    }

    [TestMethod]
    public async Task A_question_sent_as_a_post_carries_its_body_and_is_sent_again_like_a_read()
    {
        byte[] query = Encoding.UTF8.GetBytes("""{"Query": "DeviceEvents | take 1"}""");
        network.Answer(HttpStatusCode.ServiceUnavailable).Answer(HttpStatusCode.OK, """{"results": []}""");

        Task<ApiResponse> answer = client.GetAsync(ReadRequest.Post("/v1.0/security/runHuntingQuery", "/v1.0/security/runHuntingQuery", query), CancellationToken.None);
        clock.Advance(TimeSpan.FromSeconds(1));
        await answer;

        Assert.HasCount(2, network.Sent);
        Assert.IsTrue(network.Sent.All(sent => sent.Method == "POST" && sent.BodyText == """{"Query": "DeviceEvents | take 1"}""" && sent.ContentType == "application/json" && sent.ExpectContinue == false));
    }

    [TestMethod]
    public async Task A_change_is_sent_once_with_its_body_and_the_answer_read()
    {
        network.Answer(HttpStatusCode.Created, """{"status": "Provisioned"}""");

        ApiResponse answer = await client.WriteAsync(Write(), Permit());

        SentRequest sent = network.Sent.Single();
        Assert.AreEqual("POST", sent.Method);
        Assert.AreEqual("""{"action": "selfActivate"}""", sent.BodyText);
        Assert.AreEqual("Provisioned", answer.Body.GetProperty("status").GetString());
    }

    [TestMethod]
    [DataRow(HttpStatusCode.InternalServerError)]
    [DataRow(HttpStatusCode.ServiceUnavailable)]
    [DataRow(HttpStatusCode.RequestTimeout)]
    public async Task A_change_is_not_sent_again_after_a_status_that_might_have_taken_it(HttpStatusCode status)
    {
        network.Answer(status);

        ApiException error = await Assert.ThrowsExactlyAsync<ApiException>(() => client.WriteAsync(Write(), Permit()));

        Assert.AreEqual((int)status, error.Status);
        Assert.HasCount(1, network.Sent);
    }

    [TestMethod]
    public async Task A_change_that_gets_no_answer_is_not_sent_again_and_says_to_look_first()
    {
        network.Fail(HttpRequestError.ResponseEnded);

        NotSentAgainException error = await Assert.ThrowsExactlyAsync<NotSentAgainException>(() => client.WriteAsync(Write(), Permit()));

        Assert.AreEqual("Graph: POST /v1.0/things failed: response ended early.", error.Message);
        Assert.AreEqual("http.not.sent.again.hint", error.Hint?.Code);
        Assert.HasCount(1, network.Sent);
    }

    [TestMethod]
    public async Task A_change_that_runs_out_of_time_is_not_sent_again_and_says_to_look_first()
    {
        network.Hang();

        Task<ApiResponse> answer = client.WriteAsync(Write(), Permit());

        Assert.AreEqual(30, Run(answer));
        NotSentAgainException error = await Assert.ThrowsExactlyAsync<NotSentAgainException>(() => answer);
        Assert.AreEqual(("http.no.answer", "Graph: POST /v1.0/things failed: timed out.", "http.not.sent.again.hint"), (error.Code, error.Message, error.Hint?.Code));
        Assert.HasCount(1, network.Sent);
    }

    [TestMethod]
    public async Task A_read_that_runs_out_of_time_every_time_fails_after_four_tries()
    {
        network.Hang().Hang().Hang().Hang();

        Task<ApiResponse> answer = client.GetAsync(Read(), CancellationToken.None);

        // Four tries of 30 seconds, and waits of 1, 2 and 4 seconds between them.
        Assert.AreEqual(127, Run(answer));
        ApiException error = await Assert.ThrowsExactlyAsync<ApiException>(() => answer);
        Assert.AreEqual(("http.no.answer.after", "Graph: GET /v1.0/things failed after 4 attempts: timed out."), (error.Code, error.Message));
    }

    [TestMethod]
    public async Task A_change_the_service_did_not_take_is_waited_out_and_sent_again_with_the_same_bytes()
    {
        network.Answer(HttpStatusCode.TooManyRequests, null, response => response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(3))).Answer(HttpStatusCode.OK, "{}");

        Task<ApiResponse> answer = client.WriteAsync(Write(), Permit());
        clock.Advance(TimeSpan.FromSeconds(3));
        await answer;

        Assert.HasCount(2, network.Sent);
        Assert.AreEqual(network.Sent[0].BodyText, network.Sent[1].BodyText);
    }

    [TestMethod]
    public async Task A_change_taken_with_an_answer_that_cannot_be_read_says_it_was_carried_out()
    {
        network.Answer(HttpStatusCode.OK, "not json");

        AcceptedUnreadException error = await Assert.ThrowsExactlyAsync<AcceptedUnreadException>(() => client.WriteAsync(Write(), Permit()));

        Assert.AreEqual("http.accepted.unread", error.Code);
        Assert.AreEqual("http.accepted.unread.hint", error.Hint?.Code);
    }

    [TestMethod]
    public async Task A_change_that_may_answer_with_nothing_gives_an_empty_object()
    {
        network.Answer(HttpStatusCode.NoContent, "  \n");

        ApiResponse answer = await client.WriteAsync(new WriteRequest(HttpMethod.Delete, "/v1.0/things/{id}", "/v1.0/things/abc", "{}"u8.ToArray(), emptyAnswerAllowed: true), Permit());

        Assert.AreEqual(204, answer.Status);
        Assert.AreEqual("{}", answer.Body.GetRawText());
    }

    [TestMethod]
    public async Task A_permit_is_spent_by_its_first_change()
    {
        WritePermit permit = Permit();
        network.Answer(HttpStatusCode.OK, "{}");
        await client.WriteAsync(Write(), permit);

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => client.WriteAsync(Write(), permit));
        Assert.HasCount(1, network.Sent);
    }

    [TestMethod]
    public async Task Every_page_of_a_list_is_read_and_only_objects_are_kept()
    {
        network
            .Answer(HttpStatusCode.OK, """{"value": [{"id": 1}, "stray", {"id": 2}], "@odata.nextLink": "https://GRAPH.example:443/v1.0/things?%24skiptoken=a%3D"}""")
            .Answer(HttpStatusCode.OK, """{"value": [{"id": 3}], "@odata.nextLink": null}""");

        PagedItems list = await client.ListAsync(new ReadRequest("/v1.0/things", "/v1.0/things", [new("$top", "2")]), "@odata.nextLink", CancellationToken.None);

        Assert.AreEqual("1 2 3", string.Join(' ', list.Items.Select(item => item.GetProperty("id").GetInt32())));
        Assert.AreEqual(2, list.Pages);
        Assert.AreEqual("https://graph.example/v1.0/things?%24skiptoken=a%3D", network.Sent[1].Url.AbsoluteUri);
        Assert.AreEqual("Bearer token-1", network.Sent[1].Authorization);
    }

    [TestMethod]
    public async Task A_list_read_up_to_a_number_of_items_stops_there_and_reads_no_further_page()
    {
        network
            .Answer(HttpStatusCode.OK, """{"value": [{"id": 1}, {"id": 2}], "@odata.nextLink": "https://graph.example/v1.0/things?page=2"}""")
            .Answer(HttpStatusCode.OK, """{"value": [{"id": 3}, {"id": 4}], "@odata.nextLink": "https://graph.example/v1.0/things?page=3"}""");

        PagedItems list = await client.ListAsync(new ReadRequest("/v1.0/things", "/v1.0/things"), "@odata.nextLink", 3, CancellationToken.None);

        Assert.AreEqual("1 2 3", string.Join(' ', list.Items.Select(item => item.GetProperty("id").GetInt32())));
        Assert.AreEqual((2, 2), (list.Pages, network.Sent.Count));
        await Assert.ThrowsExactlyAsync<ArgumentOutOfRangeException>(() => client.ListAsync(new ReadRequest("/v1.0/things", "/v1.0/things"), "@odata.nextLink", 0, CancellationToken.None));
    }

    [TestMethod]
    [DataRow("https://elsewhere.example/v1.0/things", "Graph: blocked a request to https://elsewhere.example. Tokens are only sent to the service's own address.")]
    [DataRow("https://graph.example:8443/v1.0/things", "Graph: blocked a request to https://graph.example. Tokens are only sent to the service's own address.")]
    [DataRow("http://graph.example/v1.0/things", "Graph: blocked a request to http://graph.example. Tokens are only sent to the service's own address.")]
    [DataRow("https://graph.example@elsewhere.example/v1.0/things", "Graph: blocked a request to https://elsewhere.example. Tokens are only sent to the service's own address.")]
    [DataRow("https://user:secret@graph.example/v1.0/things", "Graph: blocked a request to https://graph.example. Tokens are only sent to the service's own address.")]
    [DataRow("https://graph.example:notaport/v1.0/things", "Graph: blocked a request to an invalid address.")]
    public async Task A_next_page_anywhere_but_the_service_is_refused_before_anything_is_sent(string link, string message)
    {
        network.Answer(HttpStatusCode.OK, $$"""{"value": [], "nextLink": "{{link}}"}""");

        ApiException error = await Assert.ThrowsExactlyAsync<ApiException>(() => client.ListAsync(Read(), "nextLink", CancellationToken.None));

        Assert.AreEqual(message, error.Message);
        Assert.HasCount(1, network.Sent);
        Assert.DoesNotContain("secret", error.Message);
    }

    [TestMethod]
    public async Task A_page_with_no_list_a_link_that_repeats_and_too_many_pages_each_stop_the_reading()
    {
        ApiClient short_ = Client(new Dictionary<string, TextEntry>(), HttpLimits.Default with { MaxPages = 2 });
        network
            .Answer(HttpStatusCode.OK, """{"items": []}""")
            .Answer(HttpStatusCode.OK, """{"value": [], "nextLink": "/v1.0/things?page=2"}""")
            .Answer(HttpStatusCode.OK, """{"value": [], "nextLink": "/v1.0/things?page=2"}""")
            .Answer(HttpStatusCode.OK, """{"value": [], "nextLink": "/v1.0/things?page=2"}""")
            .Answer(HttpStatusCode.OK, """{"value": [], "nextLink": "/v1.0/things?page=3"}""");

        ApiException noList = await Assert.ThrowsExactlyAsync<ApiException>(() => client.ListAsync(Read(), "nextLink", CancellationToken.None));
        ApiException repeated = await Assert.ThrowsExactlyAsync<ApiException>(() => client.ListAsync(Read(), "nextLink", CancellationToken.None));
        ApiException tooMany = await Assert.ThrowsExactlyAsync<ApiException>(() => short_.ListAsync(Read(), "nextLink", CancellationToken.None));

        Assert.AreEqual("http.no.value", noList.Code);
        Assert.AreEqual("http.link.repeated", repeated.Code);
        Assert.AreEqual("Graph: /v1.0/things has more than 2 pages. Paging stopped.", tooMany.Message);
        Assert.AreEqual(0, network.Left);
    }

    [TestMethod]
    public void The_address_of_a_request_can_be_shown_before_it_is_sent() =>
        Assert.AreEqual("https://graph.example/v1.0/things?a=b%20c", client.AddressOf(new ReadRequest("/v1.0/things", "v1.0/things", [new("a", "b c")])).AbsoluteUri);

    [TestMethod]
    public async Task Each_attempt_is_a_client_span_with_only_reviewed_tags_and_no_address_beyond_the_host()
    {
        List<Activity> spans = [];
        using ActivityListener listener = new()
        {
            ShouldListenTo = source => source.Name == ApiClient.SourceName,
            Sample = (ref _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = spans.Add,
        };
        ActivitySource.AddActivityListener(listener);
        network.Answer(HttpStatusCode.ServiceUnavailable).Answer(HttpStatusCode.OK, "{}");

        Task<ApiResponse> answer = client.GetAsync(new ReadRequest("/v1.0/things/{id}", "/v1.0/things/abc", [new("secret", "value")]), CancellationToken.None);
        clock.Advance(TimeSpan.FromSeconds(1));
        await answer;

        Assert.HasCount(2, spans);
        Assert.IsTrue(spans.All(span => span.DisplayName == "GET /v1.0/things/{id}" && span.Kind == ActivityKind.Client));
        Assert.IsTrue(spans.SelectMany(span => span.TagObjects).All(tag => SpanTags.Allowed.Contains(tag.Key)));
        Assert.AreEqual(ActivityStatusCode.Error, spans[0].Status);
        Assert.AreEqual(503, spans[0].GetTagItem(SpanTags.StatusCode));
        Assert.AreEqual(1, spans[1].GetTagItem(SpanTags.ResendCount));
        Assert.AreEqual("graph.example", spans[1].GetTagItem(SpanTags.ServerAddress));
        Assert.AreEqual(new CodeSite("LibreDevOps.Ldo.Core.Http.ApiClient.AttemptAsync", "src/LibreDevOps.Ldo.Core/Http/ApiClient.cs", SpanTags.ReadCode(spans[0]).Line), SpanTags.ReadCode(spans[0]));
        Assert.IsGreaterThan(0, SpanTags.ReadCode(spans[0]).Line);
        Assert.IsFalse(spans.SelectMany(span => span.TagObjects).Any(tag => $"{tag.Value}".Contains("abc", StringComparison.Ordinal) || $"{tag.Value}".Contains("secret", StringComparison.Ordinal)));
    }

    [TestMethod]
    public async Task Each_attempt_is_measured_by_how_long_it_took_and_how_it_ended()
    {
        using MetricCollector<double> measured = new(CoreMetrics.RequestDuration);
        network.Answer(HttpStatusCode.ServiceUnavailable).Answer(HttpStatusCode.OK, "{}");

        Task<ApiResponse> answer = client.GetAsync(Read(), CancellationToken.None);
        clock.Advance(TimeSpan.FromSeconds(1));
        await answer;

        IReadOnlyList<CollectedMeasurement<double>> attempts = measured.GetMeasurementSnapshot();
        Assert.AreEqual("503:503 200:", string.Join(' ', attempts.Select(one => $"{one.Tags[SpanTags.StatusCode]}:{(one.Tags.TryGetValue(SpanTags.ErrorType, out object? failure) ? failure : string.Empty)}")));
        Assert.IsTrue(attempts.All(one => (string?)one.Tags[SpanTags.ServerAddress] == "graph.example" && (string?)one.Tags[SpanTags.HttpMethod] == "GET"));
    }

    [TestMethod]
    public async Task An_attempt_with_no_answer_is_measured_by_why()
    {
        using MetricCollector<double> measured = new(CoreMetrics.RequestDuration);
        network.Fail(HttpRequestError.ConnectionError).Answer(HttpStatusCode.OK, "{}");

        Task<ApiResponse> answer = client.GetAsync(Read(), CancellationToken.None);
        _ = Run(answer);
        await answer;

        CollectedMeasurement<double> first = measured.GetMeasurementSnapshot()[0];
        Assert.AreEqual("ConnectionError", first.Tags[SpanTags.ErrorType]);
        Assert.IsFalse(first.Tags.ContainsKey(SpanTags.StatusCode));
    }

    [TestMethod]
    public async Task An_attempt_carries_for_the_pane_its_whole_address_and_a_writes_body_but_never_its_token()
    {
        using DiagnosticsRecorder recorder = new([ApiClient.SourceName]);
        network.Answer(HttpStatusCode.OK, "{}").Answer(HttpStatusCode.Created, "{}", response => response.Headers.Add("request-id", "rid-9"));

        _ = await client.GetAsync(new ReadRequest("/v1.0/things/{id}", "/v1.0/things/abc", [new("$select", "id")]), CancellationToken.None);
        _ = await client.WriteAsync(Write(), Permit());

        HttpExchange write = recorder.Exchanges[0].Exchange;
        HttpExchange read = recorder.Exchanges[1].Exchange;
        Assert.AreEqual(("GET", "https://graph.example/v1.0/things/abc?%24select=id", null, false), (read.Method, read.Url.AbsoluteUri, read.RequestJson, read.SentOnce));
        Assert.AreEqual(("POST", 201, "rid-9", null, true), (write.Method, write.Status, write.RequestId, write.Failure, write.SentOnce));
        Assert.AreEqual(("""{"action": "selfActivate"}""", "Bearer", 1), (write.RequestJson, write.AuthScheme, write.Send));
        Assert.DoesNotContain("token-", $"{write} {read}");
    }

    [TestMethod]
    public async Task No_token_reaches_an_error_a_span_or_a_message()
    {
        List<Activity> spans = [];
        using ActivityListener listener = new()
        {
            ShouldListenTo = source => source.Name == ApiClient.SourceName,
            Sample = (ref _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = spans.Add,
        };
        ActivitySource.AddActivityListener(listener);
        network.Answer(HttpStatusCode.Unauthorized).Answer(HttpStatusCode.Forbidden, """{"error": {"code": "x", "message": "y"}}""");

        ApiException error = await Assert.ThrowsExactlyAsync<ApiException>(() => client.GetAsync(Read(), CancellationToken.None));

        string everything = string.Join('\n', [error.ToString(), error.Hint?.ToString() ?? string.Empty, .. spans.SelectMany(span => span.TagObjects).Select(tag => $"{tag.Key}={tag.Value}")]);
        Assert.DoesNotContain("token-", everything);
    }

    // Moves the clock a second at a time until the call is done, and says how many seconds it took.
    private double Run(Task call)
    {
        DateTimeOffset start = clock.GetUtcNow();
        for (int second = 0; second < 300 && !call.IsCompleted; second++)
        {
            clock.Advance(TimeSpan.FromSeconds(1));
        }

        return (clock.GetUtcNow() - start).TotalSeconds;
    }

    private static ReadRequest Read() => new("/v1.0/things", "/v1.0/things");

    private static ReadRequest Listed() => new("/v1.0/things", "/v1.0/things") { AnswerIsList = true };

    private static WriteRequest Write() => new(HttpMethod.Post, "/v1.0/things", "/v1.0/things", """{"action": "selfActivate"}"""u8.ToArray());

    private static WritePermit Permit() => new("row", 1);

    private ApiClient Client(IReadOnlyDictionary<string, TextEntry> hints, HttpLimits limits) =>
        new(new ApiClientOptions("Graph", Graph, "ldo-dotnet/0.1.0", hints, limits), network, tokens, clock) { Jitter = () => TimeSpan.Zero };

    // A token kept by a person, which a refusal can't replace: the same one comes back every time.
    private sealed class KeptToken : ITokenSource
    {
        private readonly AccessToken kept = new("kept-token", DateTimeOffset.MaxValue);

        public int Dropped { get; private set; }

        public bool CanRenew => false;

        public Task<AccessToken> GetAsync(CancellationToken cancellationToken) => Task.FromResult(kept);

        public void Drop(AccessToken used) => Dropped++;
    }
}
