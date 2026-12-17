using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Words;

/// <summary>The words of the network test.</summary>
public static partial class CloudTexts
{
    /// <summary>Entra ID's sign-in.</summary>
    public static readonly TextEntry NetworkEntra = new("network.entra", "Entra ID sign-in");

    /// <summary>Microsoft Graph.</summary>
    public static readonly TextEntry NetworkGraph = new("network.graph", "Microsoft Graph");

    /// <summary>Azure Resource Manager.</summary>
    public static readonly TextEntry NetworkResourceManager = new("network.resource.manager", "Azure Resource Manager");

    /// <summary>Defender for Endpoint's API.</summary>
    public static readonly TextEntry NetworkDefender = new("network.defender", "Defender for Endpoint");

    /// <summary>The cloud fact's label.</summary>
    public static readonly TextEntry NetworkCloud = new("network.cloud", "Cloud");

    /// <summary>The services fact's label.</summary>
    public static readonly TextEntry NetworkServices = new("network.services", "Services");

    /// <summary>A service reached, in the table.</summary>
    public static readonly TextEntry NetworkReached = new("network.reached", "reached");

    /// <summary>A service not reached, in the table.</summary>
    public static readonly TextEntry NetworkNotReached = new("network.not.reached", "not reached");

    /// <summary>Every service was reached.</summary>
    public static readonly TextEntry NetworkAllReached = new("network.all.reached", "Reached all {count} services.");

    /// <summary>Some were not.</summary>
    public static readonly TextEntry NetworkSomeReached = new("network.some.reached", "{reached} of {count} services reached. See the details for each service that failed.");
}
