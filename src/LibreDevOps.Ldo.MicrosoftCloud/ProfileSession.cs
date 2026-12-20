using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.MicrosoftCloud.Cases;
using LibreDevOps.Ldo.MicrosoftCloud.Defender;
using LibreDevOps.Ldo.MicrosoftCloud.DefenderForCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Detections;
using LibreDevOps.Ldo.MicrosoftCloud.Devices;
using LibreDevOps.Ldo.MicrosoftCloud.Entra;
using LibreDevOps.Ldo.MicrosoftCloud.Graph;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.Incidents;
using LibreDevOps.Ldo.MicrosoftCloud.Intune;
using LibreDevOps.Ldo.MicrosoftCloud.KeyVault;
using LibreDevOps.Ldo.MicrosoftCloud.LogAnalytics;
using LibreDevOps.Ldo.MicrosoftCloud.Pim;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;
using LibreDevOps.Ldo.MicrosoftCloud.ResourceManager;
using LibreDevOps.Ldo.MicrosoftCloud.SignIn;

namespace LibreDevOps.Ldo.MicrosoftCloud;

/// <summary>
/// One profile's sign-in and services, for as long as the app uses the profile. Its clients share
/// one token cache. Making it signs nothing in: the credential is made when a token is first needed.
/// </summary>
public sealed class ProfileSession : IDisposable
{
    private readonly TokenCache tokens;
    private readonly TimeProvider clock;

    internal ProfileSession(TenantProfile profile, EngineParts parts)
    {
        Profile = profile;
        Lazy<IProfileCredential> credential = new(() => parts.Credentials.Create(profile));
        tokens = new TokenCache(credential, parts.Clock, parts.SignInLimits);
        SignIn = new ProfileSignIn(profile, tokens, credential);
        Graph = new ApiClient(GraphApi.Options(profile.Cloud.Graph, parts.UserAgent) with { Limits = parts.Http }, parts.Transport, tokens.For(profile.Cloud.GraphScope), parts.Clock);
        ResourceManager = new ApiClient(ResourceManagerApi.Options(profile.Cloud.ResourceManager, parts.UserAgent) with { Limits = parts.Http }, parts.Transport, tokens.For(profile.Cloud.ResourceManagerScope), parts.Clock);
        Defender = profile.Cloud.Defender is { } defender && profile.Cloud.DefenderScope is { } defenderScope
            ? new ApiClient(DefenderApi.Options(defender, parts.UserAgent) with { Limits = parts.Http }, parts.Transport, tokens.For(defenderScope), parts.Clock)
            : null;
        Machines = new MachineReader(Defender, profile.Cloud.Name, parts.Clock);
        DeviceFindings = new DeviceFindingsReader(Defender, profile.Cloud.Name);
        Alerts = new AlertReader(Defender, profile.Cloud.Name, parts.Clock);
        SecurityAlerts = new SecurityAlertReader(Graph, parts.Clock, profile.Auth);
        Indicators = new IndicatorReader(Defender, profile.Cloud.Name);
        EntraDevices = new EntraDeviceReader(Graph);
        ManagedDevices = new ManagedDeviceReader(Graph, profile.Auth);
        EntraGroups = new EntraGroupReader(Graph);
        EntraUsers = new EntraUserReader(Graph);
        ConditionalAccess = new ConditionalAccessReader(Graph, profile.Auth);
        AppCredentials = new AppCredentialReader(Graph);
        DefenderForCloud = new DefenderForCloudReader(ResourceManager);
        Network = new NetworkProbe(parts.Probe ?? parts.Transport, parts.Proxy, parts.Clock, parts.UserAgent);
        KeyVaults = new KeyVaultReader(
            vault => new ApiClient(KeyVaultApi.Options(vault, parts.UserAgent, parts.Http), parts.Transport, tokens.For(profile.Cloud.KeyVaultScope), parts.Clock),
            profile.Cloud);
        Hunts = new GraphHuntRunner(
            new ApiClient(GraphApi.HuntingOptions(profile.Cloud.Graph, parts.UserAgent, parts.Http), parts.Transport, tokens.For(profile.Cloud.GraphScope), parts.Clock),
            parts.Clock,
            profile.Auth);
        Logs = new ApiClient(LogAnalyticsApi.Options(profile.Cloud.LogAnalytics, parts.UserAgent, parts.Http), parts.Transport, tokens.For(profile.Cloud.LogAnalyticsScope), parts.Clock);
        Workspaces = new WorkspaceFinder(ResourceManager);
        clock = parts.Clock;
        Timelines = new TimelineReader(Hunts, parts.Clock);
        Pivots = new PivotReader(Hunts, parts.Clock);
        Antivirus = new AntivirusReader(Hunts);
        DeviceChecks = new DeviceChecker(EntraDevices, EntraGroups, Machines, ManagedDevices, Antivirus);
        Incidents = new IncidentReader(Graph, profile.Auth, profile.Cloud);
        DetectionRules = new DetectionRuleReader(Graph, profile.Auth);
        Cases = new CaseReader(Graph, profile.Cloud.Name, profile.Auth);
        IncidentPlans = new IncidentPlanner(Incidents, parts.Clock);
        IncidentChanges = new IncidentSender(Graph, profile.Auth);
        Pim = new PimReader(ResourceManager, Graph, parts.Clock, profile.Auth);
        PimPlans = new PimPlanner(Pim, new TokenPrincipals(tokens.For(profile.Cloud.ResourceManagerScope), tokens.For(profile.Cloud.GraphScope)), ResourceManager, Graph, parts.Clock, parts.Pim);
        PimChanges = new PimSender(ResourceManager, Graph, parts.Clock, profile.Auth);
        PimDecisions = new DecisionPlanner(new ApprovalSteps(ResourceManager, Graph), parts.Clock, profile.Auth);
        PimDecisionSender = new DecisionSender(ResourceManager, Graph, profile.Auth);
    }

    /// <summary>The profile.</summary>
    public TenantProfile Profile { get; }

    /// <summary>Its sign-in.</summary>
    public ProfileSignIn SignIn { get; }

    /// <summary>Its Microsoft Graph client.</summary>
    public ApiClient Graph { get; }

    /// <summary>Reads Defender XDR's cases, through Graph's beta.</summary>
    public CaseReader Cases { get; }

    /// <summary>Its Azure Resource Manager client.</summary>
    public ApiClient ResourceManager { get; }

    /// <summary>Reads the person's roles in PIM.</summary>
    public PimReader Pim { get; }

    /// <summary>Plans activations and deactivations of the person's own roles. Sends nothing.</summary>
    public PimPlanner PimPlans { get; }

    /// <summary>Sends a confirmed PIM change, once.</summary>
    public PimSender PimChanges { get; }

    /// <summary>Plans decisions on PIM requests waiting on the person. Sends nothing.</summary>
    public DecisionPlanner PimDecisions { get; }

    /// <summary>Records a confirmed decision on a PIM request, once.</summary>
    public DecisionSender PimDecisionSender { get; }

    /// <summary>Runs hunting queries in its tenant.</summary>
    public IHuntRunner Hunts { get; }

    /// <summary>The Log Analytics query API's client, for its workspaces and Microsoft Sentinel's.</summary>
    public ApiClient Logs { get; }

    /// <summary>Looks a workspace's Workspace ID up from its resource id or name.</summary>
    public WorkspaceFinder Workspaces { get; }

    /// <summary>Runs KQL in a Log Analytics (or Sentinel) workspace.</summary>
    /// <param name="workspace">The workspace, named any of its three ways.</param>
    /// <returns>What runs queries there.</returns>
    public LogAnalyticsHuntRunner HuntsIn(WorkspaceRef workspace) => new(Logs, workspace, Workspaces, clock);

    /// <summary>Defender for Endpoint's API, or null where its cloud has none.</summary>
    public ApiClient? Defender { get; }

    /// <summary>Reads its tenant's devices from Defender for Endpoint.</summary>
    public MachineReader Machines { get; }

    /// <summary>Reads what Defender for Endpoint has found on a device: its alerts and vulnerabilities.</summary>
    public DeviceFindingsReader DeviceFindings { get; }

    /// <summary>Reads the tenant's alerts in Defender for Endpoint.</summary>
    public AlertReader Alerts { get; }

    /// <summary>Reads the tenant's alerts from every service Defender XDR gathers them from, through Graph's security API.</summary>
    public SecurityAlertReader SecurityAlerts { get; }

    /// <summary>Reads the tenant's custom indicators in Defender for Endpoint.</summary>
    public IndicatorReader Indicators { get; }

    /// <summary>Reads a device's timeline from Advanced Hunting.</summary>
    public TimelineReader Timelines { get; }

    /// <summary>Finds where indicators have been seen, in Advanced Hunting.</summary>
    public PivotReader Pivots { get; }

    /// <summary>Reads its tenant's devices in Entra ID, and the groups they are in.</summary>
    public EntraDeviceReader EntraDevices { get; }

    /// <summary>Reads the devices Intune manages in its tenant.</summary>
    public ManagedDeviceReader ManagedDevices { get; }

    /// <summary>Reads its tenant's groups in Entra ID, and the devices in them.</summary>
    public EntraGroupReader EntraGroups { get; }

    /// <summary>Reads its tenant's users in Entra ID: their groups, roles and sign-ins.</summary>
    public EntraUserReader EntraUsers { get; }

    /// <summary>The tenant's Conditional Access policies, and the names behind their ids.</summary>
    public ConditionalAccessReader ConditionalAccess { get; }

    /// <summary>Reads the secrets and certificates the tenant's apps sign in with.</summary>
    public AppCredentialReader AppCredentials { get; }

    /// <summary>Reads the dates of what the vaults a person names hold, each vault with its own client.</summary>
    public KeyVaultReader KeyVaults { get; }

    /// <summary>Tries the way out to the services, without a sign-in.</summary>
    public NetworkProbe Network { get; }

    /// <summary>Reads how the subscriptions stand in Defender for Cloud.</summary>
    public DefenderForCloudReader DefenderForCloud { get; }

    /// <summary>Reads devices' antivirus versions from Advanced Hunting.</summary>
    public AntivirusReader Antivirus { get; }

    /// <summary>Checks devices against what is expected of them, across Entra, Defender and Intune.</summary>
    public DeviceChecker DeviceChecks { get; }

    /// <summary>Reads its tenant's incidents.</summary>
    public IncidentReader Incidents { get; }

    /// <summary>Reads its custom detection rules, from Graph's beta.</summary>
    public DetectionRuleReader DetectionRules { get; }

    /// <summary>Plans changes to its incidents, reading each first.</summary>
    public IncidentPlanner IncidentPlans { get; }

    /// <summary>Sends planned changes to its incidents.</summary>
    public IncidentSender IncidentChanges { get; }

    /// <summary>Forgets its tokens.</summary>
    public void Dispose()
    {
        tokens.Clear();
        tokens.Dispose();
    }
}
