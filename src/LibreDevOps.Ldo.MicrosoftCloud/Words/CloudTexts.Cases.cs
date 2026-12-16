using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Words;

public static partial class CloudTexts
{
    /// <summary>A cloud without Graph's case management.</summary>
    public static readonly TextEntry CasesNoCloud = new("cases.no.cloud", "Defender XDR's case management has no API in the {cloud} cloud.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry CasesNoCloudHint = new("cases.no.cloud.hint", "Use a profile in the public cloud: Microsoft Graph has case management in its global service only.");

    /// <summary>A refusal to read cases, and what reading them needs.</summary>
    public static readonly TextEntry CasesHintScope = new("cases.hint.scope", "Cases need CaseManagement.Read.All on the sign-in, and the Entra role Global Reader, Security Reader, Security Operator or Security Administrator. The Azure CLI's sign-in carries the permission only if an admin consents it for the Azure CLI's own app: otherwise use a profile that signs in in a browser with an app that has it.");

    /// <summary>A case ID that cannot go into a path.</summary>
    public static readonly TextEntry CaseIdBad = new("case.id.bad", "'{id}' is not a case ID.");
}
