using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Words;

/// <summary>Microsoft's services' sentences. This part: Microsoft Graph's own refusals.</summary>
public static partial class CloudTexts
{
    /// <summary>Hint: the tenant lacks the Entra ID licence the call needs.</summary>
    public static readonly TextEntry GraphHintPremium = new("graph.hint.premium", "This needs a Microsoft Entra ID P1 or P2 licence in the tenant, which it does not have (or it is a B2C tenant), whatever the sign-in carries.");

    /// <summary>Hint: the call is limited to some Entra roles.</summary>
    public static readonly TextEntry GraphHintRole = new("graph.hint.role", "This is limited to some Entra roles, such as Security Reader or Global Reader, and none is active for the signed-in account: activate one in PIM if it is eligible.");

    /// <summary>Hint: the service is not on in the tenant.</summary>
    public static readonly TextEntry GraphHintTenantDisabled = new("graph.hint.tenant.disabled", "The service is not available in this tenant, usually for want of a licence that includes it.");
}
