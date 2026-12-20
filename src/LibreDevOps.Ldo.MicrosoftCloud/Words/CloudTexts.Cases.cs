using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Words;

public static partial class CloudTexts
{
    /// <summary>A cloud without Graph's case management.</summary>
    public static readonly TextEntry CasesNoCloud = new("cases.no.cloud", "Defender XDR case management isn't available through the API in the {cloud} cloud.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry CasesNoCloudHint = new("cases.no.cloud.hint", "Use a profile in the public cloud. Microsoft Graph supports case management only in its global service.");

    /// <summary>A refusal to read cases, and what reading them needs.</summary>
    public static readonly TextEntry CasesHintScope = new("cases.hint.scope", "Reading cases requires CaseManagement.Read.All and the Global Reader, Security Reader, Security Operator or Security Administrator role. Azure CLI tokens include the permission only if an admin has consented to it for the Azure CLI app. Otherwise, use a profile with browser sign-in and an app registration that has it.");

    /// <summary>A refusal to read cases, and what reading them needs, on a profile that signs in as its own app registration.</summary>
    public static readonly TextEntry CasesHintScopeApp = new("cases.hint.scope.app", "Reading cases requires CaseManagement.Read.All and the Global Reader, Security Reader, Security Operator or Security Administrator role. Add the permission to the profile's app registration and grant admin consent.");

    /// <summary>A case ID that cannot go into a path.</summary>
    public static readonly TextEntry CaseIdBad = new("case.id.bad", "'{id}' isn't a valid case ID.");
}
