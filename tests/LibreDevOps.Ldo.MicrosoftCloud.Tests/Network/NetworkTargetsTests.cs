using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.MicrosoftCloud.Clouds;
using LibreDevOps.Ldo.MicrosoftCloud.Network;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Network;

[TestClass]
public sealed class NetworkTargetsTests
{
    [TestMethod]
    public void The_public_cloud_tries_entra_graph_resource_manager_and_defender_where_ldo_does()
    {
        IReadOnlyList<ProbeTarget> targets = NetworkTargets.For(Cloud.Public);

        Assert.AreEqual(
            "Entra ID sign-in https://login.microsoftonline.com/common/v2.0/.well-known/openid-configuration|"
            + "Microsoft Graph https://graph.microsoft.com/v1.0/|"
            + "Azure Resource Manager https://management.azure.com/metadata/endpoints?api-version=2022-09-01|"
            + "Defender for Endpoint https://api.securitycenter.microsoft.com/api/",
            string.Join('|', targets.Select(target => $"{target.Service} {target.Address.AbsoluteUri}")));
        Assert.AreEqual((false, true, "probe.token.note"), (targets[1].Expected.Contains(401), targets[3].Expected.Contains(401), targets[3].Note?.Code));
    }

    [TestMethod]
    public void A_cloud_without_defender_tries_the_rest_at_its_own_addresses()
    {
        IReadOnlyList<ProbeTarget> targets = NetworkTargets.For(Cloud.China);

        Assert.AreEqual("login.chinacloudapi.cn microsoftgraph.chinacloudapi.cn management.chinacloudapi.cn", string.Join(' ', targets.Select(target => target.Address.Host)));
    }

    [TestMethod]
    public void Government_defender_is_tried_at_its_own_address() =>
        Assert.AreEqual("api-gov.securitycenter.microsoft.us", NetworkTargets.For(Cloud.UsGov)[3].Address.Host);

    [TestMethod]
    public void No_cloud_is_a_mistake() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => NetworkTargets.For(null!));
}
