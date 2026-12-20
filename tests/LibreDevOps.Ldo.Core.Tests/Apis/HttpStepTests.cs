using System.Diagnostics;
using System.Net;
using System.Text;
using LibreDevOps.Ldo.Core.Apis;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Secrets;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.Core.Tests.Apis;

[TestClass]
public sealed class HttpStepTests : IDisposable
{
    private const string Password = "pa55-Word!demo";
    private const string Token = "tok-0000-demo";
    private const string Changes = """[{"id": "CHG-1042", "title": "Patch web01"}, {"id": "CHG-1043", "title": "Rotate keys"}]""";

    private static readonly HttpApi Cmdb = new("cmdb", "CMDB", new Uri("https://cmdb.contoso.example/api/"), ApiAuth.Basic, "svc-ldo");
    private static readonly HttpApi Tickets = new("tickets", "Tickets", new Uri("https://tickets.contoso.example/v2/"), ApiAuth.Bearer, null);
    private static readonly HttpApi Status = new("status", "Status", new Uri("https://status.contoso.example/"), ApiAuth.None, null);

    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 20, 8, 30, 0, TimeSpan.Zero));
    private readonly FakeTransport network = new();
    private readonly MemorySecretStore secrets = new();
    private readonly HttpApis apis;

    public HttpStepTests()
    {
        apis = new HttpApis([Cmdb, Tickets, Status], network, secrets, clock, "ldo-dotnet/0.7.0");
        secrets.Write(Cmdb.SecretName, "svc-ldo", Password);
        secrets.Write(Tickets.SecretName, "tickets", Token);
    }

    public void Dispose() => network.Dispose();

    [TestMethod]
    public async Task A_get_goes_under_the_base_url_with_its_query_filled_from_the_runs_inputs_and_the_password_as_basic()
    {
        network.Answer(HttpStatusCode.OK, Changes);

        StepOutcome outcome = await Step(Cmdb, "v1/sites/{site}/changes", [new("date", "{date}"), new("site", "{site}")], inputs: Inputs(("site", "LON"))).RunAsync(Earlier(), CancellationToken.None);

        SentRequest sent = network.Sent.Single();
        Assert.AreEqual(("GET", "https://cmdb.contoso.example/api/v1/sites/LON/changes?date=2026-12-20&site=LON"), (sent.Method, sent.Url.AbsoluteUri));
        Assert.AreEqual("Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes("svc-ldo:" + Password)), sent.Authorization);
        Assert.AreEqual(("application/json", "ldo-dotnet/0.7.0"), (sent.Accept, sent.UserAgent));
        Assert.IsNull(sent.Body);
        Assert.AreEqual("request: GET https://cmdb.contoso.example/api/v1/sites/LON/changes?date=2026-12-20&site=LON | status: 200", Facts(outcome));
        Assert.AreEqual(("CMDB returned 2 rows.", "id title"), (outcome.Summary.ToString(), string.Join(' ', outcome.Table!.Columns)));
    }

    // The day is where the person is, as a Jira step's is: by the clock it is given, in its time zone.
    // At 12:30 UTC it is still the 20th in London and already the 21st in Auckland.
    [TestMethod]
    public async Task The_date_is_the_day_in_the_given_clocks_time_zone()
    {
        network.Answer(HttpStatusCode.OK, "[]").Answer(HttpStatusCode.OK, "[]");
        FakeTimeProvider auckland = new(new DateTimeOffset(2026, 12, 20, 12, 30, 0, TimeSpan.Zero));
        auckland.SetLocalTimeZone(TimeZoneInfo.CreateCustomTimeZone("NZDT", TimeSpan.FromHours(13), "NZDT", "NZDT"));
        HttpStep there = new("changes", CoreTexts.Written.With(new TextValue("text", "Changes today")), CoreTexts.Written.With(new TextValue("text", "Read-only.")), [], apis, Cmdb, "v1/changes", [new("date", "{date}")], today: auckland);

        _ = await Step(Cmdb, "v1/changes", [new("date", "{date}")]).RunAsync(Earlier(), CancellationToken.None);
        _ = await there.RunAsync(Earlier(), CancellationToken.None);

        Assert.AreEqual("date=2026-12-20 date=2026-12-21", string.Join(' ', network.Sent.Select(sent => sent.Url.Query.TrimStart('?'))));
    }

    [TestMethod]
    public async Task A_token_goes_as_a_bearer_token_and_an_api_with_no_sign_in_gets_no_authorization_header()
    {
        network.Answer(HttpStatusCode.OK, "[]").Answer(HttpStatusCode.OK, "[]");

        _ = await Step(Tickets, "queue").RunAsync(Earlier(), CancellationToken.None);
        _ = await Step(Status, "health").RunAsync(Earlier(), CancellationToken.None);

        Assert.AreEqual("Bearer " + Token, network.Sent[0].Authorization);
        Assert.AreEqual(("https://status.contoso.example/health", null), (network.Sent[1].Url.AbsoluteUri, network.Sent[1].Authorization));
    }

    [TestMethod]
    public async Task With_no_password_set_nothing_is_sent_and_the_step_says_where_to_set_it()
    {
        secrets.Delete(Cmdb.SecretName);

        AuthException error = await Assert.ThrowsExactlyAsync<AuthException>(() => Step(Cmdb, "v1/changes").RunAsync(Earlier(), CancellationToken.None));

        Assert.AreEqual(("apis.no.password", "apis.no.secret.hint"), (error.Code, error.Hint?.Code));
        Assert.IsEmpty(network.Sent);
    }

    [TestMethod]
    public async Task A_redirect_is_not_followed_and_the_password_goes_nowhere_else()
    {
        network.Answer(HttpStatusCode.Found, null, response => response.Headers.Location = new Uri("https://login.evil.example/sso?state=abc123"));

        ApiException error = await Assert.ThrowsExactlyAsync<ApiException>(() => Step(Cmdb, "v1/changes").RunAsync(Earlier(), CancellationToken.None));

        Assert.AreEqual(("apis.redirected", "apis.redirected.hint", 302), (error.Code, error.Hint?.Code, error.Status));
        Assert.AreEqual("CMDB: GET /api/v1/changes was redirected to https://login.evil.example/sso. Redirects aren't followed.", error.What.ToString());
        Assert.AreEqual("cmdb.contoso.example", network.Sent.Single().Url.Host);
    }

    [TestMethod]
    public async Task A_redirect_to_a_path_of_its_own_or_to_nowhere_is_said_too()
    {
        network.Answer(HttpStatusCode.MovedPermanently, null, response => response.Headers.Location = new Uri("/login?next=x", UriKind.Relative))
            .Answer(HttpStatusCode.TemporaryRedirect);

        ApiException relative = await Assert.ThrowsExactlyAsync<ApiException>(() => Step(Cmdb, "v1/changes").RunAsync(Earlier(), CancellationToken.None));
        ApiException nowhere = await Assert.ThrowsExactlyAsync<ApiException>(() => Step(Cmdb, "v1/changes").RunAsync(Earlier(), CancellationToken.None));

        StringAssert.Contains(relative.What.ToString(), "redirected to https://cmdb.contoso.example/login.", StringComparison.Ordinal);
        Assert.AreEqual(("apis.redirected.nowhere", 307), (nowhere.Code, nowhere.Status));
        Assert.HasCount(2, network.Sent);
    }

    // A refused password or token is sent once only, never again with the same request: an API whose
    // Basic sign-in is checked against a directory counts each refusal towards locking the account.
    [TestMethod]
    public async Task A_refused_password_or_token_is_sent_once_and_says_what_to_check()
    {
        network.Answer(HttpStatusCode.Unauthorized).Answer(HttpStatusCode.Unauthorized).Answer(HttpStatusCode.Unauthorized);

        ApiException basic = await Assert.ThrowsExactlyAsync<ApiException>(() => Step(Cmdb, "v1/changes").RunAsync(Earlier(), CancellationToken.None));
        Assert.AreEqual((1, 2), (network.Sent.Count, network.Left));
        ApiException bearer = await Assert.ThrowsExactlyAsync<ApiException>(() => Step(Tickets, "queue").RunAsync(Earlier(), CancellationToken.None));
        Assert.AreEqual((2, 1), (network.Sent.Count, network.Left));
        ApiException none = await Assert.ThrowsExactlyAsync<ApiException>(() => Step(Status, "health").RunAsync(Earlier(), CancellationToken.None));

        Assert.AreEqual((3, 0), (network.Sent.Count, network.Left), "One request each: nothing was sent again.");
        Assert.AreEqual((401, "apis.hint.password"), (basic.Status, basic.Hint?.Code));
        Assert.AreEqual((401, "apis.hint.token"), (bearer.Status, bearer.Hint?.Code));
        Assert.AreEqual("apis.hint.no.auth", none.Hint?.Code);
        Assert.AreEqual(Password, secrets.Read(Cmdb.SecretName), "A refusal leaves the password kept: it is the person's to change.");
    }

    [TestMethod]
    public async Task A_forbidden_or_missing_path_says_what_to_check_and_names_the_path()
    {
        network.Answer(HttpStatusCode.Forbidden).Answer(HttpStatusCode.NotFound, """{"error": {"code": "NoRoute", "message": "No route for v1/chnages"}}""");

        ApiException forbidden = await Assert.ThrowsExactlyAsync<ApiException>(() => Step(Cmdb, "v1/changes").RunAsync(Earlier(), CancellationToken.None));
        ApiException missing = await Assert.ThrowsExactlyAsync<ApiException>(() => Step(Cmdb, "v1/chnages").RunAsync(Earlier(), CancellationToken.None));

        Assert.AreEqual((403, "apis.hint.forbidden"), (forbidden.Status, forbidden.Hint?.Code));
        Assert.AreEqual((404, "apis.hint.not.found"), (missing.Status, missing.Hint?.Code));
        Assert.AreEqual("CMDB: GET /api/v1/chnages failed with HTTP 404 (NoRoute): No route for v1/chnages", missing.What.ToString());
    }

    [TestMethod]
    public async Task A_server_error_is_retried_as_a_read_then_said_in_the_services_words()
    {
        const string Down = """{"error": {"code": "Unavailable", "message": "Database down"}}""";
        network.Answer(HttpStatusCode.InternalServerError, Down).Answer(HttpStatusCode.InternalServerError, Down)
            .Answer(HttpStatusCode.InternalServerError, Down).Answer(HttpStatusCode.InternalServerError, Down);

        Task<StepOutcome> run = Step(Cmdb, "v1/changes").RunAsync(Earlier(), CancellationToken.None);
        Run(run);
        ApiException error = await Assert.ThrowsExactlyAsync<ApiException>(() => run);

        Assert.AreEqual((500, "http.refused.code"), (error.Status, error.Code));
        StringAssert.Contains(error.What.ToString(), "Database down", StringComparison.Ordinal);
        Assert.HasCount(HttpLimits.Default.MaxSends, network.Sent);
    }

    [TestMethod]
    public async Task A_get_the_api_was_too_busy_for_is_sent_again()
    {
        network.Answer(HttpStatusCode.ServiceUnavailable).Answer(HttpStatusCode.OK, Changes);

        Task<StepOutcome> run = Step(Cmdb, "v1/changes").RunAsync(Earlier(), CancellationToken.None);
        Run(run);

        Assert.AreEqual(2, (await run).Table!.Rows.Count);
        Assert.HasCount(2, network.Sent);
    }

    [TestMethod]
    public async Task Only_the_runs_inputs_go_into_a_request_never_an_earlier_steps_results_or_a_note()
    {
        network.Answer(HttpStatusCode.OK, "[]");
        Dictionary<string, StepOutcome> earlier = new(StringComparer.Ordinal)
        {
            ["incidents"] = new StepOutcome(CoreTexts.Written.With(new TextValue("text", "Found")), [], new StepTable(["site", "handover"], [["PARIS", "from-results"]])),
        };
        RunInputs inputs = new([new RunInput("site", RunInputKind.Text), new RunInput("handover", RunInputKind.Note, Optional: true)]);
        inputs.Give(new Dictionary<string, string>(StringComparer.Ordinal) { ["site"] = "LON", ["handover"] = "secret plans" });

        _ = await Step(Cmdb, "v1/{site}/{handover}", [new("note", "{handover}")], inputs: inputs).RunAsync(earlier, CancellationToken.None);

        string sent = network.Sent.Single().Url.AbsoluteUri;
        Assert.AreEqual("https://cmdb.contoso.example/api/v1/LON/%7Bhandover%7D?note=%7Bhandover%7D", sent);
        Assert.DoesNotContain("PARIS", sent);
        Assert.DoesNotContain("plans", sent);
    }

    [TestMethod]
    public async Task A_value_that_would_leave_the_base_url_is_refused_before_anything_is_sent()
    {
        InputException error = await Assert.ThrowsExactlyAsync<InputException>(() => Step(Cmdb, "v1/sites/{site}", inputs: Inputs(("site", "../admin"))).RunAsync(Earlier(), CancellationToken.None));

        Assert.AreEqual("apis.path.value", error.Code);
        Assert.IsEmpty(network.Sent);
    }

    [TestMethod]
    public async Task A_path_written_to_leave_the_base_url_is_refused_before_anything_is_sent()
    {
        ConfigException error = await Assert.ThrowsExactlyAsync<ConfigException>(() => Step(Cmdb, "v1/%2e%2e/admin").RunAsync(Earlier(), CancellationToken.None));

        Assert.AreEqual("apis.path.bad", error.Code);
        Assert.IsEmpty(network.Sent);
    }

    [TestMethod]
    public async Task The_answers_list_its_columns_and_what_is_expected_are_the_steps_own()
    {
        network.Answer(HttpStatusCode.OK, """{"data": {"items": []}}""");

        StepOutcome outcome = await Step(Cmdb, "v1/changes", rows: "data.items", columns: ["id", "owner.name"], expect: ApiExpect.SomeRows).RunAsync(Earlier(), CancellationToken.None);

        Assert.AreEqual(("apis.rows.missing", true, "id owner.name"), (outcome.Summary.Code, outcome.NeedsAttention, string.Join(' ', outcome.Table!.Columns)));
    }

    [TestMethod]
    public async Task It_only_reads_so_a_preview_runs_it()
    {
        network.Answer(HttpStatusCode.OK, Changes);
        HttpStep step = Step(Cmdb, "v1/changes");

        StepOutcome outcome = await step.PreviewAsync(Earlier(), CancellationToken.None);

        Assert.IsFalse(step.Changes);
        Assert.AreEqual((StepKind.Query, 2), (step.Kind, outcome.Table!.Rows.Count));
    }

    [TestMethod]
    public void Its_plan_says_the_api_and_the_request_as_written()
    {
        HttpStep step = Step(Cmdb, "/v1/changes", [new("date", "{date}")], rows: "items", columns: ["id"], expect: ApiExpect.NoRows);

        Assert.AreEqual(
            "API: CMDB, https://cmdb.contoso.example/api/ | request: GET https://cmdb.contoso.example/api/v1/changes?date={date} | rows: items | columns: id | expected: no rows (warning if any found)",
            string.Join(" | ", step.Plan.Select(fact => $"{fact.Label}: {fact.Value}")));
    }

    [TestMethod]
    public async Task No_password_or_token_reaches_an_error_a_fact_a_summary_a_span_or_any_text_of_the_steps()
    {
        List<Activity> spans = [];
        using ActivityListener listener = new()
        {
            ShouldListenTo = source => source.Name == ApiClient.SourceName,
            Sample = (ref _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = spans.Add,
        };
        ActivitySource.AddActivityListener(listener);
        network.Answer(HttpStatusCode.OK, Changes)
            .Answer(HttpStatusCode.Unauthorized, """{"error": {"message": "Bad credentials"}}""")
            .Answer(HttpStatusCode.OK, """{"status": "ok"}""");
        HttpStep step = Step(Cmdb, "v1/changes", [new("date", "{date}")]);

        StepOutcome read = await step.RunAsync(Earlier(), CancellationToken.None);
        ApiException refused = await Assert.ThrowsExactlyAsync<ApiException>(() => step.RunAsync(Earlier(), CancellationToken.None));
        StepOutcome bearer = await Step(Tickets, "queue").RunAsync(Earlier(), CancellationToken.None);

        string basic = Convert.ToBase64String(Encoding.UTF8.GetBytes("svc-ldo:" + Password));
        string everything = string.Join('\n', [
            Words(read), Words(bearer), refused.ToString(), refused.What.ToString(), refused.Hint?.ToString() ?? string.Empty,
            step.ToString() ?? string.Empty, Cmdb.ToString(), Tickets.ToString(), string.Join('\n', step.Plan.Select(fact => fact.Value)),
            .. spans.Select(span => span.DisplayName),
            .. spans.SelectMany(span => span.TagObjects).Select(tag => $"{tag.Key}={tag.Value}"),
        ]);
        Assert.DoesNotContain(Password, everything);
        Assert.DoesNotContain(basic, everything);
        Assert.DoesNotContain(Token, everything);
    }

    private HttpStep Step(HttpApi api, string path, IReadOnlyList<KeyValuePair<string, string>>? query = null, string? rows = null, IReadOnlyList<string>? columns = null, ApiExpect expect = ApiExpect.Anything, RunInputs? inputs = null) =>
        new("changes", CoreTexts.Written.With(new TextValue("text", "Changes today")), CoreTexts.Written.With(new TextValue("text", "Lists today's changes.")), [], apis, api, path, query, rows, columns, expect, inputs, "Morning checks");

    private static RunInputs Inputs(params (string Name, string Value)[] given)
    {
        RunInputs inputs = new([.. given.Select(each => new RunInput(each.Name, RunInputKind.Text))]);
        inputs.Give(given.ToDictionary(each => each.Name, each => each.Value, StringComparer.Ordinal));
        return inputs;
    }

    private static Dictionary<string, StepOutcome> Earlier() => new(StringComparer.Ordinal);

    private static string Facts(StepOutcome outcome) => string.Join(" | ", outcome.Facts.Select(fact => $"{fact.Label}: {fact.Value}"));

    private static string Words(StepOutcome outcome) =>
        string.Join('\n', [outcome.Summary.ToString(), Facts(outcome), .. outcome.Table?.Rows.SelectMany(row => row) ?? []]);

    // Moves the clock a second at a time until the run is done.
    private void Run(Task run)
    {
        for (int second = 0; second < 300 && !run.IsCompleted; second++)
        {
            clock.Advance(TimeSpan.FromSeconds(1));
        }
    }
}
