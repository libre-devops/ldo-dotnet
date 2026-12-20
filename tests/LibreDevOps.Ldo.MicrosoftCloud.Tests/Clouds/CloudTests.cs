using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.MicrosoftCloud.Clouds;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Clouds;

[TestClass]
public sealed class CloudTests
{
    [TestMethod]
    [DataRow("public", "https://graph.microsoft.com/.default", "https://management.azure.com/.default")]
    [DataRow(" USGov ", "https://graph.microsoft.us/.default", "https://management.usgovcloudapi.net/.default")]
    [DataRow("china", "https://microsoftgraph.chinacloudapi.cn/.default", "https://management.chinacloudapi.cn/.default")]
    public void Each_cloud_is_found_by_name_and_gives_its_scopes(string name, string graph, string resourceManager)
    {
        Cloud cloud = Cloud.Parse(name);

        Assert.AreEqual(graph, cloud.GraphScope);
        Assert.AreEqual(resourceManager, cloud.ResourceManagerScope);
    }

    [TestMethod]
    public void Every_address_is_https_and_only_the_public_cloud_has_been_tried()
    {
        Assert.HasCount(3, Cloud.All);
        Assert.IsTrue(Cloud.All.SelectMany(cloud => new[] { cloud.Login, cloud.Graph, cloud.ResourceManager }).All(address => address.Scheme == Uri.UriSchemeHttps));
        Assert.AreEqual("public", string.Join(' ', Cloud.All.Where(cloud => cloud.Tried).Select(cloud => cloud.Name)));
    }

    [TestMethod]
    [DataRow("public", "https://api.loganalytics.io/.default")]
    [DataRow("usgov", "https://api.loganalytics.us/.default")]
    [DataRow("china", "https://api.loganalytics.azure.cn/.default")]
    public void Each_cloud_has_its_own_log_analytics_query_api(string name, string scope) => Assert.AreEqual(scope, Cloud.Parse(name).LogAnalyticsScope);

    [TestMethod]
    [DataRow("public", "vault.azure.net", "https://vault.azure.net/.default")]
    [DataRow("usgov", "vault.usgovcloudapi.net", "https://vault.usgovcloudapi.net/.default")]
    [DataRow("china", "vault.azure.cn", "https://vault.azure.cn/.default")]
    public void Each_cloud_has_its_own_key_vault_domain_and_one_scope_for_every_vault(string name, string domain, string scope)
    {
        Cloud cloud = Cloud.Parse(name);

        Assert.AreEqual((domain, scope), (cloud.KeyVaultSuffix, cloud.KeyVaultScope));
    }

    [TestMethod]
    [DataRow("public", "https://management.azure.com/.default https://graph.microsoft.com/.default https://api.securitycenter.microsoft.com/.default https://api.loganalytics.io/.default https://vault.azure.net/.default")]
    [DataRow("usgov", "https://management.usgovcloudapi.net/.default https://graph.microsoft.us/.default https://api-gov.securitycenter.microsoft.us/.default https://api.loganalytics.us/.default https://vault.usgovcloudapi.net/.default")]
    [DataRow("china", "https://management.chinacloudapi.cn/.default https://microsoftgraph.chinacloudapi.cn/.default - https://api.loganalytics.azure.cn/.default https://vault.azure.cn/.default")]
    public void Each_service_has_the_scope_its_token_is_asked_for_and_none_where_the_cloud_has_no_such_service(string name, string scopes)
    {
        Cloud cloud = Cloud.Parse(name);

        Assert.AreEqual(scopes, string.Join(' ', Enum.GetValues<CloudService>().Select(service => cloud.ScopeOf(service) ?? "-")));
        _ = Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => cloud.ScopeOf((CloudService)99));
    }

    [TestMethod]
    [DataRow("public", "https://security.microsoft.com/")]
    [DataRow("usgov", "https://security.microsoft.us/")]
    [DataRow("china", null)]
    public void Each_cloud_has_its_own_defender_portal_or_none(string name, string? portal) =>
        Assert.AreEqual(portal, Cloud.Parse(name).DefenderPortal?.AbsoluteUri);

    // An address a service gave is offered to be opened only on the portal's own host, as https,
    // on its port and with no user name in it.
    [TestMethod]
    [DataRow("https://security.microsoft.com/incidents/7?tid=00000000-0000-0000-0000-000000000001", true)]
    [DataRow("https://SECURITY.microsoft.com/incidents/7", true)]
    [DataRow("https://security.microsoft.com:443/incidents/7", true)]
    [DataRow("http://security.microsoft.com/incidents/7", false)]
    [DataRow("https://security.microsoft.com.evil.example/incidents/7", false)]
    [DataRow("https://evil.example/security.microsoft.com/incidents/7", false)]
    [DataRow("https://avery.quinn@security.microsoft.com/incidents/7", false)]
    [DataRow("https://security.microsoft.com:8443/incidents/7", false)]
    [DataRow("https://security.microsoft.us/incidents/7", false)]
    public void Only_an_https_address_on_the_clouds_own_defender_portal_is_kept(string address, bool kept) =>
        Assert.AreEqual(kept, Cloud.Public.InDefenderPortal(new Uri(address)) is not null);

    [TestMethod]
    public void A_cloud_with_no_defender_portal_keeps_no_address_and_no_address_is_none()
    {
        Assert.IsNull(Cloud.China.InDefenderPortal(new Uri("https://security.microsoft.com/incidents/7")));
        Assert.IsNull(Cloud.Public.InDefenderPortal(null));
        Assert.IsNull(Cloud.Public.InDefenderPortal(new Uri("/incidents/7", UriKind.Relative)));
        Assert.IsNotNull(Cloud.UsGov.InDefenderPortal(new Uri("https://security.microsoft.us/incidents/7")));
    }

    [TestMethod]
    public void An_unknown_cloud_is_refused_with_the_names_that_work()
    {
        ConfigException error = Assert.ThrowsExactly<ConfigException>(() => Cloud.Parse("moon"));

        Assert.AreEqual("Unknown cloud 'moon'.", error.Message);
        Assert.AreEqual("Use public, usgov or china.", error.Hint?.ToString());
    }
}
