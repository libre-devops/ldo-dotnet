using LibreDevOps.Ldo.Atlassian;
using LibreDevOps.Ldo.Atlassian.Jira;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Demo.Hunting;
using LibreDevOps.Ldo.Demo.Jira;
using LibreDevOps.Ldo.Demo.Words;
using LibreDevOps.Ldo.MicrosoftCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.Incidents;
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

    private const string AlertsQuery = """
        AlertInfo
        | where Timestamp > ago(1d)
        | project Timestamp, Title, Severity
        | order by Timestamp desc
        """;

    /// <summary>The made-up team's hunts, then the daily checks' own, as the settings file would give them.</summary>
    public static IReadOnlyList<DemoHunt> Hunts { get; } =
    [
        new("logons", DemoTexts.LogonsName.Format(), DemoTexts.LogonsPurpose.Format(), DemoHunts.SampleQuery, null, HuntWindow.LastDay),
        new("alerts", DemoTexts.AlertsName.Format(), DemoTexts.AlertsPurpose.Format(), AlertsQuery, null),
        new("script-hosts", DemoTexts.ScriptHostsName.Format(), DemoTexts.ScriptHostsPurpose.Format(), DemoHunts.ProcessQuery, null),
        new("updates", DemoTexts.UpdatesName.Format(), DemoTexts.UpdatesPurpose.Format(), UpdatesQuery, DemoTexts.DailyName.Format(), HuntWindow.LastWeek),
        new("protection", DemoTexts.ProtectionName.Format(), DemoTexts.ProtectionPurpose.Format(), ProtectionQuery, DemoTexts.DailyName.Format()),
        new("admins", DemoTexts.AdminsName.Format(), DemoTexts.AdminsPurpose.Format(), AdminsQuery, DemoTexts.DailyName.Format()),
    ];

    /// <summary>The Windows 11 daily checks: sign in, activate, read the open high incidents and hunt side by side, then record what they found on the checks issue.</summary>
    /// <param name="session">The made-up tenant's session.</param>
    /// <param name="jira">The made-up Jira site's session.</param>
    /// <param name="clock">The clock.</param>
    /// <returns>The runbook.</returns>
    public static Runbook Windows11DailyChecks(ProfileSession session, AtlassianSession jira, TimeProvider clock)
    {
        RunbookStep[] checks =
        [
            new IncidentsStep("incidents", DemoTexts.IncidentsName.With(), DemoTexts.IncidentsPurpose.With(), session.Incidents, clock, ["pim"], HuntWindow.LastDay, "high", expect: HuntExpect.NoRows),
            new HuntStep("updates", DemoTexts.UpdatesName.With(), DemoTexts.UpdatesPurpose.With(), UpdatesQuery, session.Hunts, ["pim"], HuntWindow.LastWeek),
            new HuntStep("protection", DemoTexts.ProtectionName.With(), DemoTexts.ProtectionPurpose.With(), ProtectionQuery, session.Hunts, ["pim"], expect: HuntExpect.NoRows),
            new HuntStep("admins", DemoTexts.AdminsName.With(), DemoTexts.AdminsPurpose.With(), AdminsQuery, session.Hunts, ["pim"], expect: HuntExpect.NoRows),
        ];
        JiraRecord record = new(DemoJiraSite.ChecksIssue, DemoTexts.DailyName.Format(), checks);
        return new Runbook(
            "windows-11-daily-checks",
            DemoTexts.DailyName.With(),
            DemoTexts.DailyPurpose.With(),
            [
                new SignInStep("sign-in", DemoTexts.SignInName.With(), DemoTexts.SignInPurpose.With(), session),
                new PimActivateStep("pim", DemoTexts.PimName.With(), DemoTexts.PimPurpose.With(), ["sign-in"], SecurityReader, session, clock),
                .. checks,
                new JiraRecordStep("jira", DemoTexts.JiraName.With(), DemoTexts.JiraPurpose.With(), record, jira, clock),
            ]);
    }
}
