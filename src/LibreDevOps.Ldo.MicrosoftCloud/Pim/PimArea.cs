namespace LibreDevOps.Ldo.MicrosoftCloud.Pim;

/// <summary>The three places a role can be held through Privileged Identity Management.</summary>
public enum PimArea
{
    /// <summary>A directory role in Entra ID.</summary>
    Entra,

    /// <summary>A role on an Azure scope: a management group, a subscription, a resource group or a resource.</summary>
    Azure,

    /// <summary>Membership or ownership of a group.</summary>
    Groups,
}
