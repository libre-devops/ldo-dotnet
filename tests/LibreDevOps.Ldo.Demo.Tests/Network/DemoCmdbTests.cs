using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using LibreDevOps.Ldo.Core.Apis;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.Demo.Network;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.Demo.Tests.Network;

[TestClass]
public sealed class DemoCmdbTests : IDisposable
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 20, 8, 30, 0, TimeSpan.Zero));
    private readonly DemoNetwork network;

    public DemoCmdbTests() => network = new DemoNetwork(clock, strict: true);

    public void Dispose() => network.Dispose();

    // The demo's API, its password kept in memory: an HTTP request step lists the day's changes at a
    // site, as it would a team's own CMDB.
    [TestMethod]
    public async Task The_demos_cmdb_lists_the_days_changes_at_a_site_to_its_service_account()
    {
        HttpApis apis = DemoTenant.Apis(clock, network);
        HttpStep step = new("changes", CoreTexts.Written.With(new TextValue("text", "Changes")), CoreTexts.Written.With(new TextValue("text", "Read-only.")), [], apis, apis.Find(DemoCmdb.Id)!, "v1/changes", [new("site", "LON"), new("date", "{date}")], "items");

        StepOutcome outcome = await step.RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual(("CMDB", "https://cmdb.contoso.example/api/", ApiAuth.Basic, "svc-ldo"), (DemoTenant.ApiList[0].Name, DemoTenant.ApiList[0].BaseUrl.AbsoluteUri, DemoTenant.ApiList[0].Auth, DemoTenant.ApiList[0].User));
        Assert.AreEqual("id title device owner window risk site", string.Join(' ', outcome.Table!.Columns));
        Assert.AreEqual("CHG0041021 CHG0041022 CHG0041025", string.Join(' ', outcome.Table.Rows.Select(row => row[0])));
        Assert.AreEqual("2026-12-20 22:00-23:30", outcome.Table.Rows[0][4]);
        Assert.AreEqual("GET cmdb.contoso.example/api/v1/changes?site=LON&date=2026-12-20", network.Asked.Single());
    }

    // As a real API would: a wrong password is 401, a write 405, a path it lacks 404, a date it can't
    // read 400; one change by its id is one object.
    [TestMethod]
    [DataRow("GET", "v1/changes", "demo-password-not-real", 200, DisplayName = "the list")]
    [DataRow("GET", "v1/changes/CHG0041023", "demo-password-not-real", 200, DisplayName = "one change")]
    [DataRow("GET", "v1/changes", "wrong", 401, DisplayName = "a wrong password")]
    [DataRow("GET", "v1/changes", null, 401, DisplayName = "no sign-in")]
    [DataRow("POST", "v1/changes", "demo-password-not-real", 405, DisplayName = "a write")]
    [DataRow("GET", "v1/servers", "demo-password-not-real", 404, DisplayName = "a path it lacks")]
    [DataRow("GET", "v1/changes/CHG9", "demo-password-not-real", 404, DisplayName = "a change it lacks")]
    [DataRow("GET", "v1/changes?date=today", "demo-password-not-real", 400, DisplayName = "a date it can't read")]
    public async Task The_demos_cmdb_answers_as_a_real_api_would(string method, string path, string? password, int status)
    {
        using HttpRequestMessage request = new(new HttpMethod(method), new Uri(DemoCmdb.BaseUrl, path));
        if (password is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes($"{DemoCmdb.User}:{password}")));
        }

        using HttpResponseMessage response = await network.GetInvoker().SendAsync(request, CancellationToken.None);
        using JsonDocument answer = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.AreEqual((HttpStatusCode)status, response.StatusCode);
        Assert.AreEqual(status == 200 ? JsonValueKind.Undefined : JsonValueKind.Object, answer.RootElement.TryGetProperty("error", out JsonElement error) ? error.ValueKind : JsonValueKind.Undefined);
    }

    [TestMethod]
    public async Task Anything_for_another_host_is_left_to_the_rest_of_the_tenant()
    {
        using HttpRequestMessage request = new(HttpMethod.Get, "https://itsm.contoso.example/api/v1/changes");

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => network.GetInvoker().SendAsync(request, CancellationToken.None));
    }
}
