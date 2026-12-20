using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Atlassian;
using LibreDevOps.Ldo.Atlassian.Jira;
using LibreDevOps.Ldo.Core.Apis;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Cases;
using LibreDevOps.Ldo.MicrosoftCloud.Defender;
using LibreDevOps.Ldo.MicrosoftCloud.DefenderForCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Detections;
using LibreDevOps.Ldo.MicrosoftCloud.Devices;
using LibreDevOps.Ldo.MicrosoftCloud.Entra;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.Incidents;
using LibreDevOps.Ldo.MicrosoftCloud.LogAnalytics;
using LibreDevOps.Ldo.MicrosoftCloud.Pim;
using LibreDevOps.Ldo.MicrosoftCloud.SignIn;

namespace LibreDevOps.Ldo.App.Runs;

/// <summary>Builds a runbook from the settings file over the open profiles: the same steps the demo's runbook is made of.</summary>
/// <param name="session">The Microsoft profile's session.</param>
/// <param name="jira">The Atlassian profile's session, or null when there is none.</param>
/// <param name="clock">Tells the time.</param>
/// <param name="apis">The APIs the settings file names, which its HTTP request steps read; none when null.</param>
public sealed class RunbookBuilder(ProfileSession session, AtlassianSession? jira, TimeProvider clock, HttpApis? apis = null)
{
    /// <summary>Builds a runbook.</summary>
    /// <param name="settings">The runbook as the file writes it.</param>
    /// <param name="turnedOff">Gives the ids of the steps turned off on this device as a run starts, whose services its Sign in step leaves alone; none when null.</param>
    /// <returns>The runbook.</returns>
    /// <exception cref="ConfigException">It records in Jira and there is no Atlassian profile.</exception>
    public Runbook Build(RunbookSettings settings, Func<IReadOnlySet<string>>? turnedOff = null)
    {
        ArgumentNullException.ThrowIfNull(settings);

        // One set of values for the runbook, which its page gives before a run and its hunts read.
        RunInputs inputs = new(settings.Inputs ?? []);
        List<RunbookStep> steps = [];
        foreach (StepSettings step in settings.Steps)
        {
            steps.Add(Step(step, settings, inputs, steps, turnedOff));
        }

        Dictionary<string, StepCondition> onlyIf = [];
        foreach (StepSettings step in settings.Steps.Where(step => step.Basics.OnlyIf is not null))
        {
            onlyIf[step.Basics.Id] = step.Basics.OnlyIf!;
        }

        // A sign-in refused in an earlier run is asked again as each run starts: the person may have
        // signed in elsewhere since, such as with az login in a terminal.
        return new Runbook(settings.Id, Written(settings.Name), Written(settings.Purpose ?? string.Empty), steps, onlyIf, inputs) { Starting = session.SignIn.ForgetNeedsPerson };
    }

    private RunbookStep Step(StepSettings step, RunbookSettings runbook, RunInputs inputs, List<RunbookStep> built, Func<IReadOnlySet<string>>? turnedOff)
    {
        StepBasics basics = step.Basics;
        return step switch
        {
            // It asks for a token for each service the steps on will use, so one that needs the person is found first.
            SignInStepSettings signIn => new SignInStep(basics.Id, Named(basics, AppTexts.StepSignInName.With()), Meant(basics, AppTexts.StepSignInPurpose.With()), session, signIn.Profile, () => StepReach.ServicesOf(runbook, session.Profile, turnedOff?.Invoke())),
            PimStepSettings pim => new PimActivateStep(
                basics.Id,
                Named(basics, AppTexts.StepPimName.With(new TextValue("role", pim.Role.Role))),
                Meant(basics, AppTexts.StepPimPurpose.With()),
                basics.After,
                pim.Role,
                session,
                clock),
            PimReadStepSettings => new PimReadStep(basics.Id, Named(basics, AppTexts.StepPimReadName.With()), Meant(basics, AppTexts.StepPimReadPurpose.With()), basics.After, session),
            JiraCheckStepSettings when jira is null => new NoSiteStep(basics.Id, Named(basics, AppTexts.StepJiraCheckName.With()), Meant(basics, AppTexts.StepJiraCheckPurpose.With()), basics.After),
            JiraCheckStepSettings => new JiraCheckStep(basics.Id, Named(basics, AppTexts.StepJiraCheckName.With()), Meant(basics, AppTexts.StepJiraCheckPurpose.With()), basics.After, jira),
            HuntStepSettings hunt => new HuntStep(
                basics.Id,
                Named(basics, Written(basics.Id)),
                Meant(basics, AppTexts.StepHuntPurpose.With()),
                hunt.Query,
                hunt.Workspace is { } workspace ? session.HuntsIn(workspace) : session.Hunts,
                basics.After,
                hunt.Window,
                hunt.Expect,
                hunt.Workspace?.Value,
                Given(hunt.Uses, built),
                inputs),
            IncidentsStepSettings incidents => new IncidentsStep(
                basics.Id,
                Named(basics, AppTexts.StepIncidentsName.With()),
                Meant(basics, AppTexts.StepIncidentsPurpose.With()),
                session.Incidents,
                clock,
                basics.After,
                incidents.Window,
                incidents.Severity,
                incidents.OpenOnly,
                incidents.Expect,
                incidents.Owner,
                incidents.AnyTime,
                incidents.ByUpdated,
                [.. incidents.Sources.Select(IncidentSources.FromWord).OfType<string>()]),
            AlertsStepSettings alerts => new AlertsStep(
                basics.Id,
                Named(basics, AppTexts.StepAlertsName.With()),
                Meant(basics, (alerts.Source == AlertSource.All ? AppTexts.StepAlertsAllPurpose : AppTexts.StepAlertsPurpose).With()),
                session.Alerts,
                basics.After,
                alerts.Window,
                alerts.Severity,
                alerts.OpenOnly,
                alerts.Expect,
                alerts.Source == AlertSource.All ? session.SecurityAlerts : null),
            DevicesStepSettings devices => new DevicesStep(
                basics.Id,
                Named(basics, AppTexts.StepDevicesName.With()),
                Meant(basics, AppTexts.StepDevicesPurpose.With()),
                session.Machines,
                basics.After,
                devices.Days,
                devices.Expect),
            ApprovalsStepSettings => new ApprovalsStep(basics.Id, Named(basics, AppTexts.StepApprovalsName.With()), Meant(basics, AppTexts.StepApprovalsPurpose.With()), session.Pim, basics.After),
            ExpiryStepSettings expiry => new ExpiryStep(
                basics.Id,
                Named(basics, AppTexts.StepExpiryName.With()),
                Meant(basics, AppTexts.StepExpiryPurpose.With()),
                session.AppCredentials,
                session.KeyVaults,
                session.Profile.Vaults,
                clock,
                basics.After,
                expiry.Days,
                expiry.ServicePrincipals),
            IngestionStepSettings ingestion => new IngestionStep(
                basics.Id,
                Named(basics, AppTexts.StepIngestionName.With()),
                Meant(basics, AppTexts.StepIngestionPurpose.With()),
                (ingestion.Workspace ?? session.Profile.Workspace) is { } workspace ? session.HuntsIn(workspace) : null,
                basics.After,
                clock,
                ingestion.Days,
                ingestion.QuietHours),
            DefenderForCloudStepSettings cloud => new DefenderForCloudStep(
                basics.Id,
                Named(basics, AppTexts.StepDefenderForCloudName.With()),
                Meant(basics, AppTexts.StepDefenderForCloudPurpose.With()),
                basics.After,
                session.Profile,
                session.DefenderForCloud,
                cloud.Severity),
            CasesStepSettings cases => new CasesStep(
                basics.Id,
                Named(basics, AppTexts.StepCasesName.With()),
                Meant(basics, AppTexts.StepCasesPurpose.With()),
                basics.After,
                session.Cases,
                clock,
                cases.Show),

            // A pivot runs on advanced hunting as a hunt in Defender XDR does.
            PivotStepSettings pivot => new PivotStep(
                basics.Id,
                Named(basics, AppTexts.StepPivotName.With()),
                Meant(basics, AppTexts.StepPivotPurpose.With()),
                basics.After,
                session.Pivots,
                pivot.Type,
                pivot.Input,
                Given(pivot.Uses, built),
                pivot.Window,
                inputs),
            DeviceChecksStepSettings check => new DeviceChecksStep(
                basics.Id,
                Named(basics, AppTexts.StepDeviceChecksName.With()),
                Meant(basics, AppTexts.StepDeviceChecksPurpose.With()),
                basics.After,
                session.DeviceChecks,
                check.Checks,
                check.Devices,
                Given(check.Uses, built),
                inputs),
            IncidentReadStepSettings read => new IncidentReadStep(
                basics.Id,
                Named(basics, AppTexts.StepIncidentReadName.With()),
                Meant(basics, AppTexts.StepIncidentReadPurpose.With()),
                session.Incidents,
                basics.After,
                read.Input,
                inputs),
            DetectionsStepSettings detections => new DetectionsStep(
                basics.Id,
                Named(basics, AppTexts.StepDetectionsName.With()),
                Meant(basics, AppTexts.StepDetectionsPurpose.With()),
                session.DetectionRules,
                basics.After,
                detections.Status),
            ConditionalAccessStepSettings access => new ConditionalAccessStep(
                basics.Id,
                Named(basics, AppTexts.StepConditionalAccessName.With()),
                Meant(basics, AppTexts.StepConditionalAccessPurpose.With()),
                session.ConditionalAccess,
                clock,
                basics.After,
                access.Window,
                access.State),
            HttpStepSettings http => Http(http, runbook, inputs),
            ManualStepSettings manual => new ManualStep(basics.Id, Named(basics, AppTexts.StepManualName.With()), Meant(basics, AppTexts.StepManualPurpose.With()), basics.After, manual.Instructions, manual.Link),
            JiraStepSettings record => Jira(record, runbook, inputs, built),
            JiraIssueStepSettings raise => Raise(raise, runbook, inputs, built),
            _ => throw new ArgumentException($"The step {basics.Id} is of a kind the builder does not know.", nameof(step)),
        };
    }

    // The columns of earlier steps a hunt, a pivot or a device check is given, each with its step's
    // name. A step it is given a column of that isn't in the runbook, as when the builder runs one
    // step on its own, gives an empty list, and is named by its id.
    private static HuntInput[] Given(IReadOnlyList<HuntUse>? uses, List<RunbookStep> built) =>
        [.. (uses ?? []).Select(use => new HuntInput(use.Name, use.Step, use.Column, built.FirstOrDefault(step => step.Id == use.Step)?.Name.ToString() ?? use.Step))];

    // With no Atlassian profile on this computer the step stands in, passing needing a look, so
    // the rest of the team's runbook still runs.
    private RunbookStep Jira(JiraStepSettings record, RunbookSettings runbook, RunInputs inputs, List<RunbookStep> built)
    {
        StepBasics basics = record.Basics;
        Phrase name = Named(basics, AppTexts.StepJiraName.With());
        Phrase purpose = Meant(basics, (record.Results ? AppTexts.StepJiraPurpose : AppTexts.StepJiraPurposeOnly).With(new TextValue("issue", record.Issue)));
        if (jira is null)
        {
            return new NoSiteStep(basics.Id, name, purpose, basics.After, record.Results);
        }

        RunbookStep[] checks = [.. basics.After.Select(id => built.First(step => step.Id == id))];
        JiraRecord said = new(record.Issue, runbook.Name, checks) { Comment = record.Comment, Results = record.Results };
        return new JiraRecordStep(basics.Id, name, purpose, said, jira, clock, inputs);
    }

    // As a record, a step that raises an issue stands in when there is no Atlassian profile.
    private RunbookStep Raise(JiraIssueStepSettings raise, RunbookSettings runbook, RunInputs inputs, List<RunbookStep> built)
    {
        StepBasics basics = raise.Basics;
        Phrase name = Named(basics, AppTexts.StepJiraIssueName.With());
        TextEntry meant = (raise.Results, raise.Once) switch
        {
            (true, JiraOnce.PerDay) => AppTexts.StepJiraIssuePurpose,
            (true, _) => AppTexts.StepJiraIssuePurposeOpen,
            (false, JiraOnce.PerDay) => AppTexts.StepJiraIssuePurposeOnly,
            (false, _) => AppTexts.StepJiraIssuePurposeOnlyOpen,
        };
        Phrase purpose = Meant(basics, meant.With(new TextValue("project", raise.Project), new TextValue("type", raise.Type)));
        if (jira is null)
        {
            return new NoSiteStep(basics.Id, name, purpose, basics.After, raise.Results);
        }

        RunbookStep[] checks = [.. basics.After.Select(id => built.First(step => step.Id == id))];
        JiraRaise asked = new(raise.Project, raise.Type, runbook.Name, raise.Labels ?? [], checks)
        {
            Summary = raise.Summary,
            Description = raise.Description,
            Results = raise.Results,
            Once = raise.Once,
            Priority = raise.Priority,
            Assignee = raise.Assignee,
            AssigneeName = raise.AssigneeName,
        };
        return new JiraIssueStep(basics.Id, name, purpose, asked, jira, clock, inputs);
    }

    // An API the settings file on this computer doesn't name, as one copied from another computer's
    // runbook, gives a step that stands in and fails saying so: the rest of the runbook still runs.
    private RunbookStep Http(HttpStepSettings http, RunbookSettings runbook, RunInputs inputs)
    {
        StepBasics basics = http.Basics;
        Phrase name = Named(basics, AppTexts.StepHttpName.With());
        Phrase purpose = Meant(basics, AppTexts.StepHttpPurpose.With());
        return apis?.Find(http.Api) is { } api
            ? new HttpStep(basics.Id, name, purpose, basics.After, apis, api, http.Path, http.Query, http.Rows, http.Columns, http.Expect, inputs, runbook.Name, clock)
            : new NoApiStep(basics.Id, name, purpose, basics.After, http.Api);
    }

    private static Phrase Named(StepBasics basics, Phrase otherwise) => basics.Name is { Length: > 0 } name ? Written(name) : otherwise;

    private static Phrase Meant(StepBasics basics, Phrase otherwise) => basics.Purpose is { Length: > 0 } purpose ? Written(purpose) : otherwise;

    private static Phrase Written(string text) => CoreTexts.Written.With(new TextValue("text", text));
}
