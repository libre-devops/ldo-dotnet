using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Words;

/// <summary>The Microsoft layer's sentences. This part: Entra ID's users and sign-ins.</summary>
public static partial class CloudTexts
{
    /// <summary>No user has it.</summary>
    public static readonly TextEntry EntraUserNotFound = new("entra.user.not.found", "No Entra user is {user}.");

    /// <summary>A display name more than one user has.</summary>
    public static readonly TextEntry EntraUserAmbiguous = new("entra.user.ambiguous", "{count} Entra users are called {user}.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry EntraUserAmbiguousHint = new("entra.user.ambiguous.hint", "Give the one meant by their user principal name or object id.");

    /// <summary>Text that cannot name a user.</summary>
    public static readonly TextEntry EntraUserBad = new("entra.user.bad", "'{user}' is not a user principal name, object id or display name.");

    /// <summary>What reading users needs.</summary>
    public static readonly TextEntry EntraUserHintScope = new("entra.user.hint.scope", "Reading Entra's users needs User.Read.All or Directory.Read.All.");

    /// <summary>What reading a user's groups and roles needs.</summary>
    public static readonly TextEntry EntraMembershipHintScope = new("entra.membership.hint.scope", "Reading a user's groups and roles needs GroupMember.Read.All or Directory.Read.All.");

    /// <summary>What reading PIM eligibility needs.</summary>
    public static readonly TextEntry EntraEligibleHintScope = new("entra.eligible.hint.scope", "Reading the roles PIM makes someone eligible for needs RoleEligibilitySchedule.Read.Directory (or RoleManagement.Read.Directory), and Entra ID P2 in the tenant.");

    /// <summary>What reading sign-ins needs.</summary>
    public static readonly TextEntry SignInsHintScope = new("signins.hint.scope", "Reading sign-ins needs AuditLog.Read.All and Directory.Read.All, and a role that can read them, such as Security Reader or Reports Reader.");

    /// <summary>A tenant without the licence for sign-in logs.</summary>
    public static readonly TextEntry SignInsHintPremium = new("signins.hint.premium", "Sign-in logs can be read through Graph only in a tenant with Entra ID P1 or P2.");

    /// <summary>What reading Conditional Access policies needs.</summary>
    public static readonly TextEntry ConditionalAccessHintScope = new("ca.hint.scope", "Reading Conditional Access policies needs Policy.Read.All, and Entra ID P1 in the tenant. The Azure CLI's sign-in does not carry it: sign this profile in with a browser and an app registration that has it.");
}
