using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Words;

/// <summary>The Microsoft layer's sentences. This part: Entra ID's users and sign-ins.</summary>
public static partial class CloudTexts
{
    /// <summary>No user has it.</summary>
    public static readonly TextEntry EntraUserNotFound = new("entra.user.not.found", "No Entra user matches {user}.");

    /// <summary>A display name more than one user has.</summary>
    public static readonly TextEntry EntraUserAmbiguous = new("entra.user.ambiguous", "{count} Entra users match {user}.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry EntraUserAmbiguousHint = new("entra.user.ambiguous.hint", "Use the user principal name or object ID instead.");

    /// <summary>Text that cannot name a user.</summary>
    public static readonly TextEntry EntraUserBad = new("entra.user.bad", "'{user}' isn't a valid user principal name, object ID or display name.");

    /// <summary>What reading users needs.</summary>
    public static readonly TextEntry EntraUserHintScope = new("entra.user.hint.scope", "Reading users requires User.Read.All or Directory.Read.All.");

    /// <summary>What reading a user's groups and roles needs.</summary>
    public static readonly TextEntry EntraMembershipHintScope = new("entra.membership.hint.scope", "Reading a user's groups and roles requires GroupMember.Read.All or Directory.Read.All.");

    /// <summary>What reading PIM eligibility needs.</summary>
    public static readonly TextEntry EntraEligibleHintScope = new("entra.eligible.hint.scope", "Reading PIM eligible roles requires RoleEligibilitySchedule.Read.Directory or RoleManagement.Read.Directory, and an Entra ID P2 licence in the tenant.");

    /// <summary>What reading sign-ins needs.</summary>
    public static readonly TextEntry SignInsHintScope = new("signins.hint.scope", "Reading sign-in logs requires AuditLog.Read.All and Directory.Read.All, and a role such as Security Reader or Reports Reader.");

    /// <summary>A tenant without the licence for sign-in logs.</summary>
    public static readonly TextEntry SignInsHintPremium = new("signins.hint.premium", "Reading sign-in logs through Microsoft Graph requires an Entra ID P1 or P2 licence in the tenant.");

    /// <summary>What reading Conditional Access policies needs.</summary>
    public static readonly TextEntry ConditionalAccessHintScope = new("ca.hint.scope", "Reading Conditional Access policies requires Policy.Read.All and an Entra ID P1 licence in the tenant. Azure CLI tokens don't include this permission: use a profile with browser sign-in and an app registration that has it.");

    /// <summary>What reading Conditional Access policies needs, on a profile that signs in as its own app registration.</summary>
    public static readonly TextEntry ConditionalAccessHintScopeApp = new("ca.hint.scope.app", "Reading Conditional Access policies requires Policy.Read.All and an Entra ID P1 licence in the tenant. Add the permission to the profile's app registration and grant admin consent. The account also needs a role that can read them, such as Security Reader or Global Reader.");
}
