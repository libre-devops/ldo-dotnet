using LibreDevOps.Ldo.App.Words;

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
