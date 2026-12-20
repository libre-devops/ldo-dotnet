using System.Net;
using LibreDevOps.Ldo.Atlassian;
using LibreDevOps.Ldo.Atlassian.Profiles;
using LibreDevOps.Ldo.Core.Apis;
using LibreDevOps.Ldo.Core.Secrets;
using LibreDevOps.Ldo.Demo.Hunting;
using LibreDevOps.Ldo.Demo.Jira;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.Demo.SignIn;
using LibreDevOps.Ldo.MicrosoftCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Clouds;
using LibreDevOps.Ldo.MicrosoftCloud.LogAnalytics;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;

namespace LibreDevOps.Ldo.Demo;

/// <summary>The made-up tenant that demo mode and the tests run over.</summary>
public static class DemoTenant
{
    /// <summary>The name of the profile that demo mode shows as signed in.</summary>
    public const string ProfileName = "contoso-demo";

    /// <summary>The made-up Sentinel workspace's Workspace ID.</summary>
    public const string WorkspaceId = "aaaaaaaa-0000-0000-0000-00000000a001";

    /// <summary>The made-up tenant's id.</summary>
    public const string TenantId = "aaaaaaaa-0000-0000-0000-000000000001";

    /// <summary>A hunting query to start the editor with: the made-up tenant answers it with the columns it asks for.</summary>
    public const string SampleHunt = DemoHunts.SampleQuery;

    /// <summary>The profile demo mode signs in with. Nothing in it is real.</summary>
    public static TenantProfile Profile { get; } = new(ProfileName, TenantId, SignInMethod.Interactive, Cloud.Public)
    {
        ClientId = "aaaaaaaa-0000-0000-0000-0000000000c1",
        Description = "A made-up Contoso tenant. Nothing here is real.",
        Workspace = WorkspaceRef.Parse(WorkspaceId),
        Vaults = DemoExpiry.Vaults,
    };

    /// <summary>A second profile on the same made-up tenant, so the demo has a profile to switch to.</summary>
    public static TenantProfile CliProfile { get; } = new("contoso-demo-cli", TenantId, SignInMethod.AzureCli, Cloud.Public)
    {
        Description = "The same made-up tenant, signed in as the Azure CLI would.",
    };

    /// <summary>Every profile demo mode offers, the one it opens on first.</summary>
    public static IReadOnlyList<TenantProfile> Profiles { get; } = [Profile, CliProfile];

    /// <summary>Gives the engine the made-up tenant's network and sign-in in place of Microsoft's.</summary>
    /// <param name="clock">Tells the time.</param>
    /// <param name="network">The made-up network.</param>
    /// <returns>The parts.</returns>
    public static EngineParts Parts(TimeProvider clock, DemoNetwork network)
    {
        ArgumentNullException.ThrowIfNull(network);
        return new EngineParts { Clock = clock, Transport = network, Credentials = new DemoCredentials(clock, network.Me), UserAgent = "ldo-dotnet/demo", Proxy = new WebProxy() };
    }

    /// <summary>The made-up Jira site's profile. Nothing in it is real.</summary>
    public static AtlassianProfile JiraProfile { get; } = new("contoso-demo", new Uri($"https://{DemoJiraSite.Host}"), DemoJiraSite.Email)
    {
        Description = "A made-up Jira site. Nothing here is real.",
    };

    /// <summary>
    /// Gives the Atlassian layer the made-up network, and a secret store that holds the made-up
    /// site's token for as long as the app runs, so the demo starts signed in.
    /// </summary>
    /// <param name="clock">Tells the time.</param>
    /// <param name="network">The made-up network.</param>
    /// <returns>The parts.</returns>
    public static AtlassianParts JiraParts(TimeProvider clock, DemoNetwork network)
    {
        MemorySecretStore secrets = new();
        secrets.Write(JiraProfile.SecretName, JiraProfile.Email, DemoJiraSite.Token);
        return new AtlassianParts { Clock = clock, Transport = network, Secrets = secrets, UserAgent = "ldo-dotnet/demo" };
    }

    /// <summary>The APIs the demo's settings name: the made-up CMDB, signed in to with HTTP Basic. Nothing in it is real.</summary>
    public static IReadOnlyList<HttpApi> ApiList { get; } = [new(DemoCmdb.Id, DemoCmdb.Name, DemoCmdb.BaseUrl, ApiAuth.Basic, DemoCmdb.User)];

    /// <summary>
    /// The demo's APIs over the made-up network, with a secret store that holds the made-up CMDB's
    /// password for as long as the app runs, so the demo's HTTP request steps sign in.
    /// </summary>
    /// <param name="clock">Tells the time.</param>
    /// <param name="network">The made-up network.</param>
    /// <returns>The APIs.</returns>
    public static HttpApis Apis(TimeProvider clock, DemoNetwork network)
    {
        MemorySecretStore secrets = new();
        HttpApis apis = new(ApiList, network, secrets, clock, "ldo-dotnet/demo");
        apis.Keep(ApiList[0], DemoCmdb.Password);
        return apis;
    }
}
