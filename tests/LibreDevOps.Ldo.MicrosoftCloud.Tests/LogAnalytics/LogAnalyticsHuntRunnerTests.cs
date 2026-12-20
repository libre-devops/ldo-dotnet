using System.Net;
using System.Text.Json;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.MicrosoftCloud.Clouds;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.LogAnalytics;
using LibreDevOps.Ldo.MicrosoftCloud.ResourceManager;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.LogAnalytics;

[TestClass]
public sealed class LogAnalyticsHuntRunnerTests : IDisposable
{
    private const string Query = "SigninLogs\n| where ResultType != 0\n| take 2";
    private const string WorkspaceId = "aaaaaaaa-0000-0000-0000-00000000a001";
    private readonly FakeTimeProvider clock = new();
    private readonly FakeTransport network = new();

    public void Dispose() => network.Dispose();

    [TestMethod]
    public async Task It_posts_the_query_to_the_workspace_and_reads_its_first_table()
    {
        network.Answer(HttpStatusCode.OK, """
            {"tables": [{"name": "PrimaryResult",
              "columns": [{"name": "TimeGenerated", "type": "datetime"}, {"name": "UserPrincipalName", "type": "string"}, {"name": "ResultType", "type": "long"}, {"name": "Status", "type": "dynamic"}, {"name": "Risky", "type": "bool"}],
              "rows": [["2026-12-16T02:00:00Z", "ada@contoso.example", 50126, {"errorCode": 50126}, false],
                       ["2026-12-16T02:05:00Z", null, 50053],
                       ["2026-12-16T02:06:00Z", "bo@contoso.example", 1, null, true, "one too many"]]},
              {"name": "Second", "columns": [], "rows": []}]}
            """);

        HuntResult result = await Runner(WorkspaceRef.Parse(WorkspaceId.ToUpperInvariant())).RunAsync(Query, HuntWindow.LastMonth, CancellationToken.None);

        SentRequest sent = network.Sent.Single();
        Assert.AreEqual(("POST", $"https://api.loganalytics.io/v1/workspaces/{WorkspaceId}/query"), (sent.Method, sent.Url.AbsoluteUri));
        JsonElement body = JsonDocument.Parse(sent.BodyText!).RootElement;
        Assert.AreEqual((Query, "P30D"), (body.GetProperty("query").GetString(), body.GetProperty("timespan").GetString()));
        Assert.AreEqual("TimeGenerated UserPrincipalName ResultType Status Risky", string.Join(' ', result.Columns));
        Assert.AreEqual("datetime string long dynamic bool", string.Join(' ', result.ColumnTypes));
        Assert.AreEqual("2026-12-16T02:00:00Z|ada@contoso.example|50126|{\"errorCode\": 50126}|false", string.Join('|', result.Rows[0]));
        Assert.AreEqual("2026-12-16T02:05:00Z||50053||", string.Join('|', result.Rows[1]));
        Assert.AreEqual("2026-12-16T02:06:00Z|bo@contoso.example|1||true", string.Join('|', result.Rows[2]));
        Assert.IsEmpty(result.Warnings);
    }

    [TestMethod]
    [DataRow(HuntWindow.LastHour, "PT1H")]
    [DataRow(HuntWindow.LastDay, "P1D")]
    [DataRow(HuntWindow.LastWeek, "P7D")]
    public async Task The_window_is_always_sent_as_its_timespan(HuntWindow window, string timespan)
    {
        network.Answer(HttpStatusCode.OK, """{"tables": []}""");

        HuntResult result = await Runner(WorkspaceRef.Parse(WorkspaceId)).RunAsync(Query, window, CancellationToken.None);

        Assert.AreEqual(timespan, JsonDocument.Parse(network.Sent.Single().BodyText!).RootElement.GetProperty("timespan").GetString());
        Assert.AreEqual((0, 0), (result.Columns.Count, result.Rows.Count));
    }

    [TestMethod]
    public async Task A_partial_result_is_kept_with_what_the_service_said()
    {
        network.Answer(HttpStatusCode.OK, """
            {"tables": [{"name": "PrimaryResult", "columns": [{"name": "Count", "type": "long"}], "rows": [[7]]}],
             "error": {"code": "PartialError", "message": "There were some errors when processing your query."}}
            """);

        HuntResult result = await Runner(WorkspaceRef.Parse(WorkspaceId)).RunAsync(Query, HuntWindow.LastDay, CancellationToken.None);

        Assert.AreEqual("7", result.Rows.Single().Single());
        Assert.AreEqual("Log Analytics returned partial results: There were some errors when processing your query.", result.Warnings.Single());
    }

    [TestMethod]
    public async Task An_error_with_no_table_fails_with_what_the_service_said()
    {
        network.Answer(HttpStatusCode.OK, """{"error": {"code": "SemanticError"}}""");

        ApiException error = await Assert.ThrowsExactlyAsync<ApiException>(() => Runner(WorkspaceRef.Parse(WorkspaceId)).RunAsync(Query, HuntWindow.LastDay, CancellationToken.None));

        Assert.AreEqual(("Log Analytics query failed: SemanticError", "Log Analytics", "SemanticError"), (error.Message, error.Api, error.ServiceCode));
    }

    [TestMethod]
    public async Task A_refusal_says_access_rests_on_azure_roles_and_an_unknown_workspace_to_check_its_id()
    {
        network
            .Answer(HttpStatusCode.Forbidden, """{"error": {"code": "InsufficientAccessError", "message": "The provided credentials have insufficient access."}}""")
            .Answer(HttpStatusCode.NotFound, """{"error": {"code": "WorkspaceNotFoundError", "message": "Workspace could not be found."}}""");
        LogAnalyticsHuntRunner runner = Runner(WorkspaceRef.Parse(WorkspaceId));

        ApiException denied = await Assert.ThrowsExactlyAsync<ApiException>(() => runner.RunAsync(Query, HuntWindow.LastDay, CancellationToken.None));
        ApiException missing = await Assert.ThrowsExactlyAsync<ApiException>(() => runner.RunAsync(Query, HuntWindow.LastDay, CancellationToken.None));

        Assert.AreEqual((403, "InsufficientAccessError", "Log Analytics"), (denied.Status, denied.ServiceCode, denied.Api));
        Assert.StartsWith("Querying a workspace requires Log Analytics Reader", denied.Hint!.ToString());
        Assert.StartsWith("No workspace with that Workspace ID exists in this cloud", missing.Hint!.ToString());
    }

    [TestMethod]
    public async Task A_workspace_named_by_its_name_is_looked_up_once_then_queried_by_its_workspace_id()
    {
        network
            .AnswerWhen(request => request.RequestUri!.Host == "management.azure.com", HttpStatusCode.OK, $$"""{"data": [{{WorkspaceFinderTests.Found}}]}""")
            .Answer(HttpStatusCode.OK, """{"tables": []}""")
            .Answer(HttpStatusCode.OK, """{"tables": []}""");
        LogAnalyticsHuntRunner runner = Runner(WorkspaceRef.Parse("law-soc"));

        _ = await runner.RunAsync(Query, HuntWindow.LastDay, CancellationToken.None);
        _ = await runner.RunAsync(Query, HuntWindow.LastDay, CancellationToken.None);

        Assert.AreEqual(1, network.Sent.Count(sent => sent.Url.Host == "management.azure.com"));
        Assert.AreEqual(2, network.Sent.Count(sent => sent.Url.AbsoluteUri == $"https://api.loganalytics.io/v1/workspaces/{WorkspaceId}/query"));
        Assert.AreEqual("law-soc", runner.Workspace.Value);
    }

    [TestMethod]
    public async Task An_empty_query_is_not_sent()
    {
        _ = await Assert.ThrowsExactlyAsync<InputException>(() => Runner(WorkspaceRef.Parse(WorkspaceId)).RunAsync(" \n", HuntWindow.LastDay, CancellationToken.None));

        Assert.IsEmpty(network.Sent);
    }

    [TestMethod]
    public async Task A_query_can_look_back_over_any_span_which_is_sent_as_the_timespan()
    {
        network.Answer(HttpStatusCode.OK, """{"tables": [{"name": "PrimaryResult", "columns": [], "rows": []}]}""");

        _ = await Runner(WorkspaceRef.Parse(WorkspaceId)).QueryAsync("Usage", TimeSpan.FromDays(90), CancellationToken.None);

        Assert.AreEqual("P90D", JsonDocument.Parse(network.Sent.Single().BodyText!).RootElement.GetProperty("timespan").GetString());
    }

    // The service gives a query up at three minutes itself: one with no answer after four may be
    // running still, so it fails once, saying what to do, and is not run a second time.
    [TestMethod]
    public async Task A_query_with_no_answer_after_four_minutes_fails_once_saying_to_narrow_it()
    {
        network.Hang();

        Task<HuntResult> hunt = Runner(WorkspaceRef.Parse(WorkspaceId)).RunAsync(Query, HuntWindow.LastMonth, CancellationToken.None);
        for (int second = 0; second < 300 && !hunt.IsCompleted; second++)
        {
            clock.Advance(TimeSpan.FromSeconds(1));
        }

        ApiException error = await Assert.ThrowsExactlyAsync<ApiException>(() => hunt);
        Assert.AreEqual(("http.timed.out", "hunting.hint.timed.out", "Log Analytics"), (error.Code, error.Hint?.Code, error.Api));
        Assert.AreEqual($"Log Analytics: POST /v1/workspaces/{WorkspaceId}/query timed out after 240 s.", error.Message);
        Assert.HasCount(1, network.Sent);
    }

    private LogAnalyticsHuntRunner Runner(WorkspaceRef workspace)
    {
        FakeTokens tokens = new(clock);
        ApiClient logs = new(LogAnalyticsApi.Options(Cloud.Public.LogAnalytics, "ldo-dotnet/0.1.0", HttpLimits.Default), network, tokens, clock);
        ApiClient arm = new(ResourceManagerApi.Options(Cloud.Public.ResourceManager, "ldo-dotnet/0.1.0"), network, tokens, clock);
        return new LogAnalyticsHuntRunner(logs, workspace, new WorkspaceFinder(arm), clock);
    }
}
