using System.Net;
using LibreDevOps.Ldo.Demo.Network;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.Demo.Tests.Network;

[TestClass]
public sealed class DemoUsersTests : IDisposable
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
    private readonly DemoNetwork network;

    public DemoUsersTests() => network = new DemoNetwork(clock, strict: true);

    public void Dispose() => network.Dispose();

    [TestMethod]
    [DataRow("/v1.0/users?$filter=startswith(displayName,'Sam')")]
    [DataRow("/v1.0/roleManagement/directory/roleEligibilitySchedules?$filter=roleDefinitionId eq 'x'")]
    [DataRow("/v1.0/auditLogs/signIns?$filter=userPrincipalName eq 'a@b'")]
    [DataRow("/v1.0/auditLogs/signIns?$filter=userId eq 'bbbbbbbb-0000-0000-0000-000000000001' and createdDateTime ge yesterday")]
    public async Task A_filter_graph_would_not_take_is_refused_as_graph_refuses_it(string path) =>
        Assert.AreEqual(HttpStatusCode.BadRequest, await StatusAsync(path));

    [TestMethod]
    [DataRow("/v1.0/users/nobody@contoso.example")]
    [DataRow("/v1.0/users/bbbbbbbb-0000-0000-0000-0000000000ff/memberOf")]
    [DataRow("/v1.0/users/bbbbbbbb-0000-0000-0000-0000000000ff/transitiveMemberOf")]
    public async Task Someone_not_in_the_tenant_is_not_found(string path) =>
        Assert.AreEqual(HttpStatusCode.NotFound, await StatusAsync(path));

    [TestMethod]
    public async Task Someone_with_no_eligibility_and_no_sign_ins_gets_empty_lists()
    {
        string eligible = await BodyAsync("/v1.0/roleManagement/directory/roleEligibilitySchedules?$filter=principalId eq 'bbbbbbbb-0000-0000-0000-0000000000ff'");
        string signIns = await BodyAsync("/v1.0/auditLogs/signIns?$filter=userId eq 'bbbbbbbb-0000-0000-0000-000000000006' and createdDateTime ge 2026-12-01T00:00:00Z&$top=5");

        Assert.AreEqual("""{"value":[]}""", eligible);
        Assert.AreEqual("""{"value":[]}""", signIns);
    }

    [TestMethod]
    public async Task Sign_ins_are_cut_to_the_number_asked_for()
    {
        string body = await BodyAsync("/v1.0/auditLogs/signIns?$filter=userId eq 'bbbbbbbb-0000-0000-0000-000000000002' and createdDateTime ge 2026-12-01T00:00:00Z&$top=2");

        Assert.AreEqual(2, System.Text.Json.JsonDocument.Parse(body).RootElement.GetProperty("value").GetArrayLength());
    }

    private async Task<HttpStatusCode> StatusAsync(string path)
    {
        using HttpRequestMessage request = new(HttpMethod.Get, "https://graph.microsoft.com" + path);
        using HttpResponseMessage answer = await network.GetInvoker().SendAsync(request, CancellationToken.None);
        return answer.StatusCode;
    }

    private async Task<string> BodyAsync(string path)
    {
        using HttpRequestMessage request = new(HttpMethod.Get, "https://graph.microsoft.com" + path);
        using HttpResponseMessage answer = await network.GetInvoker().SendAsync(request, CancellationToken.None);
        return await answer.Content.ReadAsStringAsync();
    }
}
