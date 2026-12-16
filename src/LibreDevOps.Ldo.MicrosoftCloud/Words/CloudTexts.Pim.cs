using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Words;

/// <summary>Microsoft's services' sentences. This part: Privileged Identity Management.</summary>
public static partial class CloudTexts
{
    /// <summary>A group role's name: being a member or an owner of a group.</summary>
    public static readonly TextEntry PimGroupRole = new("pim.group.role", "{access} of {group}");

    /// <summary>Hint: the tenant has no PIM licence.</summary>
    public static readonly TextEntry PimHintLicence = new("pim.hint.licence", "PIM needs Microsoft Entra ID P2 or ID Governance in the tenant.");

    /// <summary>Hint: the sign-in lacks PIM's Graph permissions.</summary>
    public static readonly TextEntry PimHintScopes = new("pim.hint.scopes", "Entra roles and groups need a sign-in with PIM's Graph permissions, which the Azure CLI's sign-in never carries: use a profile that signs in in a browser.");
}
