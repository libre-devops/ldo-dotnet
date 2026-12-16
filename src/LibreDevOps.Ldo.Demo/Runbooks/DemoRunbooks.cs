using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.Demo.Words;
using LibreDevOps.Ldo.MicrosoftCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.Pim;
using LibreDevOps.Ldo.MicrosoftCloud.SignIn;

namespace LibreDevOps.Ldo.Demo.Runbooks;

/// <summary>The runbooks of the made-up tenant. Every name in them is invented, and nothing is sent.</summary>
public static class DemoRunbooks
{
    private static readonly PimStepRole SecurityReader = new(PimArea.Entra, "Security Reader", null, "Windows 11 daily checks", "1h");

    private const string UpdatesQuery = """
        DeviceTvmSoftwareVulnerabilities
        | where OSPlatform == "Windows11"
        | summarize Missing = dcount(CveId) by DeviceName
        | where Missing > 25
        """;

    private const string ProtectionQuery = """
        DeviceTvmSecureConfigurationAssessment
        | where OSPlatform == "Windows11"
        | where ConfigurationId == "scid-2012" and IsCompliant == 0
        | distinct DeviceName
        """;

    private const string AdminsQuery = """
        DeviceEvents
        | where Timestamp > ago(1d)
        | where ActionType == "UserAccountAddedToLocalGroup"
        | where AdditionalFields has "S-1-5-32-544"
        | project Timestamp, DeviceName, AccountName
        """;

    private static readonly string[] Hunts = ["updates", "protection", "admins"];

    /// <summary>
    /// A threat hunter's morning as one runbook: sign in, activate a role, run three hunts side by
    /// side, record the findings. Every step but the last runs the real engine on the session given;
    /// the record step is still made up, and fails on its first try, as an expired sign-in would, to
    /// show that the rest of a run stands and one step can be run again.
    /// </summary>
    /// <param name="session">The session the steps run on.</param>
    /// <param name="clock">Tells the time, for how long each step takes.</param>
    /// <returns>The runbook.</returns>
    public static Runbook Windows11DailyChecks(ProfileSession session, TimeProvider clock) => new(
        "windows-11-daily-checks",
        DemoTexts.DailyName.With(),
        DemoTexts.DailyPurpose.With(),
        [
            new SignInStep("sign-in", DemoTexts.SignInName.With(), DemoTexts.SignInPurpose.With(), session),
            new PimActivateStep("pim", DemoTexts.PimName.With(), DemoTexts.PimPurpose.With(), ["sign-in"], SecurityReader, session, clock),
            new HuntStep("updates", DemoTexts.UpdatesName.With(), DemoTexts.UpdatesPurpose.With(), UpdatesQuery, session.Hunts, ["pim"]),
            new HuntStep("protection", DemoTexts.ProtectionName.With(), DemoTexts.ProtectionPurpose.With(), ProtectionQuery, session.Hunts, ["pim"]),
            new HuntStep("admins", DemoTexts.AdminsName.With(), DemoTexts.AdminsPurpose.With(), AdminsQuery, session.Hunts, ["pim"]),
            Jira(clock),
        ]);

    private static DemoStep Jira(TimeProvider clock) => new(
        "jira",
        StepKind.Record,
        DemoTexts.JiraName.With(),
        DemoTexts.JiraPurpose.With(),
        Hunts,
        [
            new StepFact(DemoTexts.LabelSite.With(), "jira.contoso.example"),
            new StepFact(DemoTexts.LabelProject.With(), "SOC"),
            new StepFact(DemoTexts.LabelSummary.With(), "Windows 11 daily checks"),
        ],
        clock,
        TimeSpan.FromSeconds(0.7),
        Record);

    private static StepOutcome Record(int attempt, IReadOnlyDictionary<string, StepOutcome> earlier)
    {
        if (attempt == 1)
        {
            throw new AuthException(DemoTexts.JiraExpired.With(), DemoTexts.JiraExpiredHint.With());
        }

        // The record is made from what the hunts really gave: every row is a finding.
        int findings = earlier.Values.Sum(outcome => outcome.Table?.Rows.Count ?? 0);
        return new StepOutcome(
            DemoTexts.JiraDone.With(new TextValue("issue", "SOC-1042"), new TextValue("findings", findings), new TextValue("checks", earlier.Count)),
            [
                new StepFact(DemoTexts.LabelIssue.With(), "SOC-1042"),
                new StepFact(DemoTexts.LabelLink.With(), "https://jira.contoso.example/browse/SOC-1042"),
            ]);
    }
}
