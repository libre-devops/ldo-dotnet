using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Clouds;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Network;

/// <summary>What the network test asks of each Microsoft service, in a cloud: something each answers without a sign-in, as <c>ldo network test</c> asks.</summary>
public static class NetworkTargets
{
    /// <summary>Gives the services to try in a cloud: Entra ID's sign-in, Graph, Resource Manager, and Defender for Endpoint where the cloud has it.</summary>
    /// <param name="cloud">The profile's cloud.</param>
    /// <returns>The services, in that order.</returns>
    public static IReadOnlyList<ProbeTarget> For(Cloud cloud)
    {
        ArgumentNullException.ThrowIfNull(cloud);
        List<ProbeTarget> targets =
        [
            new(CloudTexts.NetworkEntra.With(), new Uri(cloud.Login, "/common/v2.0/.well-known/openid-configuration"), ProbeTarget.Success),
            new(CloudTexts.NetworkGraph.With(), new Uri(cloud.Graph, "/v1.0/"), ProbeTarget.Success),
            new(CloudTexts.NetworkResourceManager.With(), new Uri(cloud.ResourceManager, "/metadata/endpoints?api-version=2022-09-01"), ProbeTarget.Success),
        ];

        // The Defender API has nothing to show without a token: its 401 proves the way in.
        if (cloud.Defender is { } defender)
        {
            targets.Add(new(CloudTexts.NetworkDefender.With(), new Uri(defender, "/api/"), [.. ProbeTarget.Success, 401], CoreTexts.ProbeTokenNote.With()));
        }

        return targets;
    }
}
