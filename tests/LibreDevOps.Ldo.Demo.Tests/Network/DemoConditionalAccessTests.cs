using System.Net;
using System.Text;
using System.Text.Json;
using LibreDevOps.Ldo.Demo.Network;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.Demo.Tests.Network;

[TestClass]
public sealed class DemoConditionalAccessTests : IDisposable
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
    private readonly DemoNetwork network;

    public DemoConditionalAccessTests() => network = new DemoNetwork(clock, strict: true);

    public void Dispose() => network.Dispose();

    [TestMethod]
    [DataRow("/v1.0/servicePrincipals?$filter=displayName eq 'x'")]
    [DataRow("/v1.0/servicePrincipals?$filter=appId in ('not-an-id')")]
    public async Task An_app_filter_graph_would_not_take_is_refused_as_graph_refuses_it(string path)
    {
        using HttpResponseMessage answer = await SendAsync(HttpMethod.Get, path, null);

        Assert.AreEqual(HttpStatusCode.BadRequest, answer.StatusCode);
    }

    [TestMethod]
    public async Task Apps_are_named_by_app_id_and_one_the_tenant_has_not_is_left_out()
    {
        using HttpResponseMessage answer = await SendAsync(HttpMethod.Get, "/v1.0/servicePrincipals?$filter=appId in ('a1a1a1a1-0000-0000-0000-000000000001','ffffffff-0000-0000-0000-000000000000')&$select=appId,displayName", null);

        Assert.AreEqual("""{"value":[{"appId":"a1a1a1a1-0000-0000-0000-000000000001","displayName":"Contoso Expenses"}]}""", await answer.Content.ReadAsStringAsync());
    }

    [TestMethod]
    public async Task Directory_objects_are_named_by_id_and_a_request_without_ids_is_refused()
    {
        using HttpResponseMessage named = await SendAsync(HttpMethod.Post, "/v1.0/directoryObjects/getByIds", """{"ids":["bbbbbbbb-0000-0000-0000-000000000001","eeeeeeee-1111-0000-0000-000000000004","ffffffff-0000-0000-0000-000000000000"],"types":["user","group"]}""");
        using HttpResponseMessage refused = await SendAsync(HttpMethod.Post, "/v1.0/directoryObjects/getByIds", """{"types":["user"]}""");

        JsonElement found = JsonDocument.Parse(await named.Content.ReadAsStringAsync()).RootElement.GetProperty("value");
        Assert.AreEqual("#microsoft.graph.user Avery Quinn|#microsoft.graph.group Finance", string.Join('|', found.EnumerateArray().Select(item => $"{item.GetProperty("@odata.type").GetString()} {item.GetProperty("displayName").GetString()}")));
        Assert.AreEqual(HttpStatusCode.BadRequest, refused.StatusCode);
    }

    [TestMethod]
    public async Task Role_names_asked_for_with_template_ids_are_answered_here_and_without_them_by_the_pim_tenant()
    {
        using HttpResponseMessage withTemplates = await SendAsync(HttpMethod.Get, "/v1.0/roleManagement/directory/roleDefinitions?$select=id,displayName,templateId", null);
        using HttpResponseMessage without = await SendAsync(HttpMethod.Get, "/v1.0/roleManagement/directory/roleDefinitions?$select=id,displayName", null);

        Assert.Contains("Conditional Access Administrator", await withTemplates.Content.ReadAsStringAsync());
        Assert.Contains("User Administrator", await without.Content.ReadAsStringAsync());
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, string? body)
    {
        using HttpRequestMessage request = new(method, "https://graph.microsoft.com" + path);
        if (body is not null)
        {
            request.Content = new StringContent(body, Encoding.UTF8, "application/json");
        }

        return await network.GetInvoker().SendAsync(request, CancellationToken.None);
    }
}
