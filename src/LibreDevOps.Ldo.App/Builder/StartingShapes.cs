using LibreDevOps.Ldo.App.Hunt;
using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.LogAnalytics;
using LibreDevOps.Ldo.MicrosoftCloud.Pim;

namespace LibreDevOps.Ldo.App.Builder;

/// <summary>
/// The runbooks a new one can start from, in one place: a morning check, a device investigation
/// that asks for a device at Run, a weekly check and a shift handover with a manual check of the
/// shift log. Each is written as settings,
/// as any runbook is, and waits as the builder's order gives. Nothing of a tenant's is in them: the
/// sign-in runs on any profile, a role, a project and an issue are left to pick, a workspace is the
/// profile's own, and a hunt is the library's of its id, or named for what it looks for with its
/// query left to write.
/// </summary>
public static class StartingShapes
{
    /// <summary>Each, in the order offered.</summary>
    public static IReadOnlyList<StartingShape> All { get; } =
    [
        new(AppTexts.StartMorningName, AppTexts.StartMorningPurpose, Morning),
        new(AppTexts.StartDeviceName, AppTexts.StartDevicePurpose, Device),
        new(AppTexts.StartWeeklyName, AppTexts.StartWeeklyPurpose, _ => Weekly()),
        new(AppTexts.StartHandoverName, AppTexts.StartHandoverPurpose, Handover),
    ];

    // Signs in, activates a role, reads the open High incidents and three hunts side by side, then
    // comments what they found on an issue.
    private static RunbookSettings Morning(HuntLibrary library) => new(
        "morning-check",
        AppTexts.StartMorningName.Format(),
        AppTexts.StartMorningPurpose.Format(),
        [
            new SignInStepSettings(Basics("sign-in")),
            new PimStepSettings(Basics("pim", "sign-in"), new PimStepRole(PimArea.Entra, string.Empty, null, AppTexts.BuilderDefaultReason.Format(), "1h")),
            new IncidentsStepSettings(Basics("incidents", "pim"), HuntWindow.LastDay, "high", OpenOnly: true, HuntExpect.NoRows),
            Hunt(library, "updates", AppTexts.StartUpdatesName, AppTexts.StartUpdatesPurpose, HuntWindow.LastWeek, HuntExpect.Anything, "pim"),
            Hunt(library, "protection", AppTexts.StartProtectionName, AppTexts.StartProtectionPurpose, HuntWindow.LastMonth, HuntExpect.NoRows, "pim"),
            Hunt(library, "admins", AppTexts.StartAdminsName, AppTexts.StartAdminsPurpose, HuntWindow.LastMonth, HuntExpect.NoRows, "pim"),
            new JiraStepSettings(Basics("jira", "incidents", "updates", "protection", "admins"), string.Empty),
        ]);

    // Asks for a device at Run and runs three hunts on it, then creates an issue only if it is
    // missing security updates.
    private static RunbookSettings Device(HuntLibrary library) => new(
        "device-investigation",
        AppTexts.StartDeviceName.Format(),
        AppTexts.StartDevicePurpose.Format(),
        [
            new SignInStepSettings(Basics("sign-in")),
            Hunt(library, "fixes", AppTexts.StartFixesName, AppTexts.StartFixesPurpose, HuntWindow.LastWeek, HuntExpect.Anything, "sign-in"),
            Hunt(library, "processes", AppTexts.StartProcessesName, AppTexts.StartProcessesPurpose, HuntWindow.LastDay, HuntExpect.Anything, "sign-in"),
            Hunt(library, "events", AppTexts.StartEventsName, AppTexts.StartEventsPurpose, HuntWindow.LastDay, HuntExpect.Anything, "sign-in"),
            new JiraIssueStepSettings(
                new StepBasics("raise", null, AppTexts.StartRaisePurpose.Format(), ["fixes", "processes", "events"], string.Empty, new StepCondition("fixes", StepTest.FoundSome)),
                string.Empty),
        ],
        [new RunInput("device", RunInputKind.Device)]);

    // What a week leaves behind: credentials ending, devices gone quiet, tables gone quiet and
    // requests waiting on the person, commented on an issue.
    private static RunbookSettings Weekly() => new(
        "weekly-check",
        AppTexts.StartWeeklyName.Format(),
        AppTexts.StartWeeklyPurpose.Format(),
        [
            new SignInStepSettings(Basics("sign-in")),
            new ExpiryStepSettings(Basics("expiry", "sign-in")),
            new DevicesStepSettings(Basics("devices", "sign-in")),
            new IngestionStepSettings(Basics("ingestion", "sign-in"), Days: 7),
            new ApprovalsStepSettings(Basics("approvals", "sign-in")),
            new JiraStepSettings(Basics("jira", "expiry", "devices", "ingestion", "approvals"), string.Empty),
        ]);

    // What the next shift needs: the week's open incidents, devices behind on updates, tables gone
    // quiet and Defender for Cloud's High recommendations, and the shift log, read by the person
    // while the rest run.
    private static RunbookSettings Handover(HuntLibrary library) => new(
        "shift-handover",
        AppTexts.StartHandoverName.Format(),
        AppTexts.StartHandoverPurpose.Format(),
        [
            new SignInStepSettings(Basics("sign-in")),
            new IncidentsStepSettings(Basics("incidents", "sign-in"), HuntWindow.LastWeek),
            Hunt(library, "updates", AppTexts.StartUpdatesName, AppTexts.StartUpdatesPurpose, HuntWindow.LastWeek, HuntExpect.Anything, "sign-in"),
            new IngestionStepSettings(Basics("ingestion", "sign-in"), Days: 7),
            new DefenderForCloudStepSettings(Basics("defender-for-cloud", "sign-in")),
            new ManualStepSettings(
                new StepBasics("shift-log", AppTexts.StartShiftLogName.Format(), AppTexts.StartShiftLogPurpose.Format(), [], string.Empty),
                AppTexts.StartShiftLogInstructions.Format()),
        ]);

    // What every step has: its id and the steps it waits for, as its place in the order gives. Its
    // place in a file is the builder's to give.
    private static StepBasics Basics(string id, params string[] after) => new(id, null, null, after, string.Empty);

    // The library's hunt of the id, the team's own before a runbook's, as a runbook's step holds it,
    // with what the shape expects of it; without one, a hunt named for what it looks for, its query
    // left to write.
    private static HuntStepSettings Hunt(HuntLibrary library, string id, TextEntry name, TextEntry purpose, HuntWindow window, HuntExpect expect, params string[] after)
    {
        HuntEntry? kept = library.Entries.FirstOrDefault(entry => entry.Id == id && entry.Runbook is null) ?? library.Entries.FirstOrDefault(entry => entry.Id == id);
        return kept is null
            ? new HuntStepSettings(new StepBasics(id, name.Format(), purpose.Format(), after, string.Empty), string.Empty, window, expect)
            : new HuntStepSettings(
                new StepBasics(id, kept.Name, kept.Purpose, after, string.Empty),
                kept.ForStep,
                kept.Window,
                expect,
                kept.Workspace is { } workspace ? WorkspaceRef.Parse(workspace) : null);
    }
}
