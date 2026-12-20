using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;

namespace LibreDevOps.Ldo.App.Builder;

/// <summary>A kind of step the builder offers, to drag into a runbook.</summary>
/// <param name="Kind">Its kind, as the settings file names it.</param>
/// <param name="Name">What it is called.</param>
/// <param name="Purpose">What it does.</param>
public sealed record StepBlock(string Kind, string Name, string Purpose)
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => Name;

    /// <summary>Whether it runs on the profile's Jira site: a check of its API token, a comment or a new issue.</summary>
    public bool NeedsJira => Kind is "jira-check" or "jira" or "jira-issue";

    /// <summary>What a profile that signs in with the Azure CLI is known not to reach of it, said when the runbook runs on one; empty when nothing is known.</summary>
    public string AzureCliNote => StepReach.OfBlock(Kind, SignInMethod.AzureCli) ?? string.Empty;

    /// <summary>Whether it has something to say on a profile that signs in with the Azure CLI.</summary>
    public bool HasAzureCliNote => AzureCliNote.Length > 0;

    /// <summary>Every kind, in the order a runbook usually takes them.</summary>
    public static IReadOnlyList<StepBlock> All { get; } =
    [
        new("sign-in", AppTexts.BlockSignInName.Format(), AppTexts.BlockSignInPurpose.Format()),
        new("pim", AppTexts.BlockPimName.Format(), AppTexts.BlockPimPurpose.Format()),
        new("incidents", AppTexts.BlockIncidentsName.Format(), AppTexts.BlockIncidentsPurpose.Format()),
        new("alerts", AppTexts.BlockAlertsName.Format(), AppTexts.BlockAlertsPurpose.Format()),
        new("devices", AppTexts.BlockDevicesName.Format(), AppTexts.BlockDevicesPurpose.Format()),
        new("expiry", AppTexts.BlockExpiryName.Format(), AppTexts.BlockExpiryPurpose.Format()),
        new("approvals", AppTexts.BlockApprovalsName.Format(), AppTexts.BlockApprovalsPurpose.Format()),
        new("hunt", AppTexts.BlockHuntName.Format(), AppTexts.BlockHuntPurpose.Format()),
        new("ingestion", AppTexts.BlockIngestionName.Format(), AppTexts.BlockIngestionPurpose.Format()),
        new("defender-for-cloud", AppTexts.BlockDefenderForCloudName.Format(), AppTexts.BlockDefenderForCloudPurpose.Format()),
        new("cases", AppTexts.BlockCasesName.Format(), AppTexts.BlockCasesPurpose.Format()),
        new("pivot", AppTexts.BlockPivotName.Format(), AppTexts.BlockPivotPurpose.Format()),
        new("device-checks", AppTexts.BlockDeviceChecksName.Format(), AppTexts.BlockDeviceChecksPurpose.Format()),
        new("incident", AppTexts.BlockIncidentReadName.Format(), AppTexts.BlockIncidentReadPurpose.Format()),
        new("detections", AppTexts.BlockDetectionsName.Format(), AppTexts.BlockDetectionsPurpose.Format()),
        new("conditional-access", AppTexts.BlockConditionalAccessName.Format(), AppTexts.BlockConditionalAccessPurpose.Format()),
        new("http", AppTexts.BlockHttpName.Format(), AppTexts.BlockHttpPurpose.Format()),
        new("manual", AppTexts.BlockManualName.Format(), AppTexts.BlockManualPurpose.Format()),
        new("pim-read", AppTexts.BlockPimReadName.Format(), AppTexts.BlockPimReadPurpose.Format()),
        new("jira-check", AppTexts.BlockJiraCheckName.Format(), AppTexts.BlockJiraCheckPurpose.Format()),
        new("jira", AppTexts.BlockJiraName.Format(), AppTexts.BlockJiraPurpose.Format()),
        new("jira-issue", AppTexts.BlockJiraIssueName.Format(), AppTexts.BlockJiraIssuePurpose.Format()),
    ];

    /// <summary>The block of a kind.</summary>
    /// <param name="kind">The kind.</param>
    /// <returns>Its block.</returns>
    public static StepBlock Of(string kind) => All.First(block => block.Kind == kind);
}
