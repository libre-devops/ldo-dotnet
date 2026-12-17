using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Words;

/// <summary>Microsoft's services' sentences. This part: Microsoft Graph's own refusals.</summary>
public static partial class CloudTexts
{
    /// <summary>Hint: the tenant lacks the Entra ID licence the call needs.</summary>
    public static readonly TextEntry GraphHintPremium = new("graph.hint.premium", "This requires a Microsoft Entra ID P1 or P2 licence, which the tenant doesn't have (or it's a B2C tenant). Token permissions don't change this.");

    /// <summary>Hint: the call is limited to some Entra roles.</summary>
    public static readonly TextEntry GraphHintRole = new("graph.hint.role", "This requires an Entra role such as Security Reader or Global Reader, and the signed-in account has none active. If you're eligible for one, activate it in PIM.");

    /// <summary>Hint: the service is not on in the tenant.</summary>
    public static readonly TextEntry GraphHintTenantDisabled = new("graph.hint.tenant.disabled", "The service isn't available in this tenant, usually because no licence in the tenant includes it.");
}
