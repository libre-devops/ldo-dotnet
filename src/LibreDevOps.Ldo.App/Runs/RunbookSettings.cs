using System.Globalization;
using System.Text.RegularExpressions;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Atlassian.Jira;
using LibreDevOps.Ldo.Core.Apis;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Settings;
using LibreDevOps.Ldo.Core.Words;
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
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;

namespace LibreDevOps.Ldo.App.Runs;

/// <summary>What every step in the settings file has.</summary>
/// <param name="Id">The step's id in its runbook.</param>
/// <param name="Name">What it is called, or null for its kind's own name.</param>
/// <param name="Purpose">Why it is there, or null for its kind's own words.</param>
/// <param name="After">The steps it waits for, each listed before it.</param>
/// <param name="Place">Where it is in the file, such as runbooks.daily.steps[2], for a problem to name.</param>
/// <param name="OnlyIf">What it runs only if, such as only if the alerts check found some; null when it always runs. The steps it asks about are among those it waits for: when it names none, it asks about all of them.</param>
public sealed record StepBasics(string Id, string? Name, string? Purpose, IReadOnlyList<string> After, string Place, StepCondition? OnlyIf = null);

/// <summary>A step as the settings file writes it.</summary>
/// <param name="Basics">What every step has.</param>
public abstract record StepSettings(StepBasics Basics);

/// <summary>Signing in to the Microsoft profile.</summary>
/// <param name="Basics">What every step has.</param>
/// <param name="Profile">The name of the one profile the runbook runs on: profile in the file; null for whichever profile is open.</param>
public sealed record SignInStepSettings(StepBasics Basics, string? Profile = null) : StepSettings(Basics);

/// <summary>Activating a PIM role.</summary>
/// <param name="Basics">What every step has.</param>
/// <param name="Role">The role, where, why and for how long.</param>
public sealed record PimStepSettings(StepBasics Basics, PimStepRole Role) : StepSettings(Basics);

/// <summary>Running a hunting query.</summary>
/// <param name="Basics">What every step has.</param>
/// <param name="Query">The KQL.</param>
/// <param name="Window">How far back it looks: 30d, 7d, 24h or 1h in the file, 30d when not given.</param>
/// <param name="Expect">What it expects to find: none or some in the file, anything when not given.</param>
/// <param name="Workspace">The Log Analytics (or Sentinel) workspace it runs in, or null for Defender XDR's advanced hunting.</param>
/// <param name="Uses">The columns of earlier steps' tables it is given, each as a list before the query; none when null.</param>
public sealed record HuntStepSettings(StepBasics Basics, string Query, HuntWindow Window = HuntWindow.LastMonth, HuntExpect Expect = HuntExpect.Anything, WorkspaceRef? Workspace = null, IReadOnlyList<HuntUse>? Uses = null) : StepSettings(Basics);

/// <summary>A column of an earlier step's table that a hunt is given, as a list it calls by name.</summary>
/// <param name="Step">The step whose table it is, before the hunt.</param>
/// <param name="Column">The column.</param>
/// <param name="Name">What the query calls the list.</param>
public sealed record HuntUse(string Step, string Column, string Name);

/// <summary>Reading Defender XDR's incident queue.</summary>
/// <param name="Basics">What every step has.</param>
/// <param name="Window">How far back it looks: 30d, 7d, 24h or 1h in the file, 24h when not given; the last 30 days with <see cref="AnyTime" />, which the Incidents page opens at.</param>
/// <param name="Severity">The least severe read, or null for every severity.</param>
/// <param name="OpenOnly">Whether only open incidents are read: open in the file, the default, or any.</param>
/// <param name="Expect">What it expects to find: none or some in the file, anything when not given.</param>
public sealed record IncidentsStepSettings(StepBasics Basics, HuntWindow Window = HuntWindow.LastDay, string? Severity = null, bool OpenOnly = true, HuntExpect Expect = HuntExpect.Anything) : StepSettings(Basics)
{
    /// <summary>Whether open incidents are read whenever they were created: window any in the file, which only open ones may have.</summary>
    public bool AnyTime { get; init; }

    /// <summary>Whether the window is on when each incident was last updated: by updated in the file, created when not given.</summary>
    public bool ByUpdated { get; init; }

    /// <summary>Whose incidents are read: owner anyone, unassigned or me in the file, anyone when not given.</summary>
    public IncidentOwner Owner { get; init; }

    /// <summary>The services read from, by the file's words (such as sentinel), in the order the app offers them; empty for every one.</summary>
    public IReadOnlyList<string> Sources { get; init; } = [];
}

/// <summary>Reading Defender for Endpoint's alerts, or those of every service Defender XDR gathers them from.</summary>
/// <param name="Basics">What every step has.</param>
/// <param name="Window">How far back it looks: 30d, 7d, 24h or 1h in the file, 24h when not given.</param>
/// <param name="Severity">The least severe read, or null for every severity.</param>
/// <param name="OpenOnly">Whether only alerts not resolved are read: open in the file, the default, or any.</param>
/// <param name="Expect">What it expects to find: none or some in the file, anything when not given.</param>
public sealed record AlertsStepSettings(StepBasics Basics, HuntWindow Window = HuntWindow.LastDay, string? Severity = null, bool OpenOnly = true, HuntExpect Expect = HuntExpect.Anything) : StepSettings(Basics)
{
    /// <summary>
    /// Which services it reads alerts from: endpoint in the file, the default, for Defender for
    /// Endpoint's own API, or all for every service's through Graph's security API.
    /// </summary>
    public AlertSource Source { get; init; }
}

/// <summary>Recording what the steps it waits for found, as a comment on a Jira issue.</summary>
/// <param name="Basics">What every step has.</param>
/// <param name="Issue">The issue's key.</param>
public sealed record JiraStepSettings(StepBasics Basics, string Issue) : StepSettings(Basics)
{
    /// <summary>The person's comment, above the results: comment in the file, with line breaks and placeholders; null when not given.</summary>
    public string? Comment { get; init; }

    /// <summary>Whether what the checks found goes in the comment: results in the file, true when not given.</summary>
    public bool Results { get; init; } = true;
}

/// <summary>Raising a Jira issue in a project with what the steps it waits for found, once a day or only while none is open.</summary>
/// <param name="Basics">What every step has.</param>
/// <param name="Project">The project's key.</param>
/// <param name="Type">The kind of issue, as the project names it: Task when not given.</param>
/// <param name="Labels">Labels it gets besides the app's own; none when not given.</param>
public sealed record JiraIssueStepSettings(StepBasics Basics, string Project, string Type = JiraIssueStepSettings.DefaultType, IReadOnlyList<string>? Labels = null) : StepSettings(Basics)
{
    /// <summary>The kind of issue raised when none is given.</summary>
    public const string DefaultType = "Task";

    /// <summary>The summary, one line with placeholders: summary in the file; null for the runbook's name.</summary>
    public string? Summary { get; init; }

    /// <summary>The person's description, above the results: description in the file, with line breaks and placeholders; null when not given.</summary>
    public string? Description { get; init; }

    /// <summary>Whether what the checks found goes in the description: results in the file, true when not given.</summary>
    public bool Results { get; init; } = true;

    /// <summary>When the issue is created: once in the file, day (once a day) when not given, or open (only if none is open).</summary>
    public JiraOnce Once { get; init; }

    /// <summary>The priority's name: priority in the file; null for the project's default.</summary>
    public string? Priority { get; init; }

    /// <summary>me, unassigned, or a person's account ID: assignee in the file; null for the project's default.</summary>
    public string? Assignee { get; init; }

    /// <summary>The name of the person the account ID is, for the builder to show: assignee_name in the file; null when not given.</summary>
    public string? AssigneeName { get; init; }
}

/// <summary>A step that lists the devices Defender for Endpoint has not seen for a number of days.</summary>
/// <param name="Basics">What every step has.</param>
/// <param name="Days">How many days without a report makes a device stale.</param>
/// <param name="Expect">What it expects.</param>
public sealed record DevicesStepSettings(StepBasics Basics, int Days = 30, HuntExpect Expect = HuntExpect.Anything) : StepSettings(Basics);

/// <summary>A step that finds the app secrets and certificates, and the profile's vault items, that have ended or end soon.</summary>
/// <param name="Basics">What every step has.</param>
/// <param name="Days">How many days ahead counts as ending soon: within in the file, 30d when not given.</param>
/// <param name="ServicePrincipals">Whether the enterprise apps (service principals) are read too: service_principals in the file, false when not given.</param>
public sealed record ExpiryStepSettings(StepBasics Basics, int Days = 30, bool ServicePrincipals = false) : StepSettings(Basics);

/// <summary>A step that reads how each subscription stands in Defender for Cloud, and lists the recommendations failing.</summary>
/// <param name="Basics">What every step has.</param>
/// <param name="Severity">The least severe counted: high, medium or low.</param>
public sealed record DefenderForCloudStepSettings(StepBasics Basics, string Severity = "high") : StepSettings(Basics);

/// <summary>A step that lists Defender XDR's open cases it is asked for, as the Cases page reads them.</summary>
/// <param name="Basics">What every step has.</param>
/// <param name="Show">Which open cases: sla (overdue or due within a day), unassigned or open in the file, sla when not given.</param>
public sealed record CasesStepSettings(StepBasics Basics, CaseFilter Show = CaseFilter.Overdue) : StepSettings(Basics);

/// <summary>A step that looks for indicators everywhere advanced hunting holds them, as the Pivot page does.</summary>
/// <param name="Basics">What every step has.</param>
/// <param name="Type">What it looks for: ip, hash or user in the file.</param>
/// <param name="Input">The name of the runbook's input that holds an indicator, of the matching kind: indicators in the file, as its placeholder, such as {ip}; null when not given.</param>
/// <param name="Window">How far back it looks: 30d, 7d, 24h or 1h in the file, 7d when not given.</param>
/// <param name="Uses">The columns of earlier steps' tables whose values it looks for; none when null.</param>
public sealed record PivotStepSettings(StepBasics Basics, PivotKind Type, string? Input = null, HuntWindow Window = HuntWindow.LastWeek, IReadOnlyList<HuntUse>? Uses = null) : StepSettings(Basics);

/// <summary>A step that checks named devices as the Device checks page does.</summary>
/// <param name="Basics">What every step has.</param>
/// <param name="Devices">The devices it names, each a device name or the placeholder of one of the runbook's device inputs, such as {device}: devices in the file; none when null.</param>
/// <param name="Checks">The checks it makes, by the file's words (entra, defender, active, intune, compliant, antivirus), in that order: checks in the file; every one when null.</param>
/// <param name="Uses">The columns of earlier steps' tables whose values are devices it checks; none when null.</param>
public sealed record DeviceChecksStepSettings(StepBasics Basics, IReadOnlyList<string>? Devices = null, IReadOnlyList<string>? Checks = null, IReadOnlyList<HuntUse>? Uses = null) : StepSettings(Basics);

/// <summary>A step that reads one incident and its alerts, the incident's id given at Run by one of the runbook's Incident inputs.</summary>
/// <param name="Basics">What every step has.</param>
/// <param name="Input">The name of the Incident input: incident in the file, written as a placeholder, such as {incident}.</param>
public sealed record IncidentReadStepSettings(StepBasics Basics, string Input) : StepSettings(Basics);

/// <summary>A step that reads the custom detection rules, and lists those that are off.</summary>
/// <param name="Basics">What every step has.</param>
/// <param name="Status">Which rules it lists: auto-disabled (turned off by Defender), disabled, or any (either of the two).</param>
public sealed record DetectionsStepSettings(StepBasics Basics, string Status = "auto-disabled") : StepSettings(Basics);

/// <summary>A step that reads the Conditional Access policies, and lists those created or modified over a window.</summary>
/// <param name="Basics">What every step has.</param>
/// <param name="Window">How far back a change is listed: the last week when not given.</param>
/// <param name="State">Which policies it lists: enabled, report-only, disabled, or any.</param>
public sealed record ConditionalAccessStepSettings(StepBasics Basics, HuntWindow Window = HuntWindow.LastWeek, string State = "any") : StepSettings(Basics);

/// <summary>
/// A step that sends one GET to an API the settings file names under <c>apis</c>, and lists what
/// comes back. Its path and query are filled at Run with the runbook's inputs, {date} and
/// {runbook}, and never with an earlier step's results.
/// </summary>
/// <param name="Basics">What every step has.</param>
/// <param name="Api">The API's id: its key in the apis table.</param>
/// <param name="Path">The path under the API's base URL, with placeholders.</param>
/// <param name="Query">The query's parameters, in order, each value text with placeholders; none when null.</param>
/// <param name="Rows">Where the list is in the response, such as data.items; null when the response is the list.</param>
/// <param name="Columns">The fields of each row it shows; null for the first row's own.</param>
/// <param name="Expect">What it expects to find: none or some in the file, anything when not given.</param>
public sealed record HttpStepSettings(StepBasics Basics, string Api, string Path, IReadOnlyList<KeyValuePair<string, string>>? Query = null, string? Rows = null, IReadOnlyList<string>? Columns = null, ApiExpect Expect = ApiExpect.Anything) : StepSettings(Basics);

/// <summary>
/// A step that reads which tables a Log Analytics workspace is receiving, and finds those gone
/// quiet, as <c>ldo logs ingestion</c> does.
/// </summary>
/// <param name="Basics">What every step has.</param>
/// <param name="Workspace">The workspace, or null for the profile's.</param>
/// <param name="Days">How many days back to look.</param>
/// <param name="QuietHours">How many hours without data makes a table quiet.</param>
public sealed record IngestionStepSettings(StepBasics Basics, WorkspaceRef? Workspace = null, int Days = 30, int QuietHours = 24) : StepSettings(Basics);

/// <summary>A step that reads the person's PIM roles in every area, changing nothing.</summary>
/// <param name="Basics">What every step has.</param>
public sealed record PimReadStepSettings(StepBasics Basics) : StepSettings(Basics);

/// <summary>A step that lists the PIM requests waiting on the person to approve them, changing nothing.</summary>
/// <param name="Basics">What every step has.</param>
public sealed record ApprovalsStepSettings(StepBasics Basics) : StepSettings(Basics);

/// <summary>A step that checks the Jira token kept, changing nothing.</summary>
/// <param name="Basics">What every step has.</param>
public sealed record JiraCheckStepSettings(StepBasics Basics) : StepSettings(Basics);

/// <summary>A check a person makes by hand: what to do, in the team's own words, and a page that helps, when there is one.</summary>
/// <param name="Basics">What every step has.</param>
/// <param name="Instructions">What the person is to do, its line breaks \n: at most 2,000 characters.</param>
/// <param name="Link">A page that helps them do it, an absolute https address; null for none.</param>
public sealed record ManualStepSettings(StepBasics Basics, string Instructions, Uri? Link = null) : StepSettings(Basics);

/// <summary>
/// A runbook as the settings file writes it, under <c>runbooks.ID</c>: a name, a purpose, and its
/// steps in order, each waiting only for steps listed before it. Everything is checked as it is
/// read, and a problem names the key in full.
/// </summary>
/// <param name="Id">The runbook's id: its key in the file.</param>
/// <param name="Name">What it is called.</param>
/// <param name="Purpose">Why it is there, or null.</param>
/// <param name="Steps">Its steps, in order.</param>
/// <param name="Inputs">What it asks for when it is run, given to its hunts by name; nothing when null.</param>
public sealed partial record RunbookSettings(string Id, string Name, string? Purpose, IReadOnlyList<StepSettings> Steps, IReadOnlyList<RunInput>? Inputs = null)
{
    /// <summary>The words the settings file uses for the kinds of thing a runbook asks for, in order.</summary>
    public static IReadOnlyList<string> InputKinds { get; } = ["device", "user", "ip", "incident", "hash", "text", "note"];

    /// <summary>The settings file's table for runbooks.</summary>
    public const string Section = "runbooks";

    /// <summary>The id of the app's own runbook, which no runbook in the file may have.</summary>
    public const string SetupCheckId = "setup-check";

    /// <summary>
    /// The team runbook it was copied from, for one of the person's own: copied_from in their own
    /// file, which no other file writes. Null for one not copied, or copied before it was kept.
    /// </summary>
    public CopiedFrom? CopiedFrom { get; init; }

    private static readonly string[] Kinds = ["sign-in", "pim", "pim-read", "hunt", "incidents", "alerts", "devices", "expiry", "approvals", "ingestion", "defender-for-cloud", "cases", "pivot", "device-checks", "incident", "detections", "conditional-access", "http", "manual", "jira", "jira-check", "jira-issue"];
    private static readonly string[] ReadKeys = ["id", "kind", "name", "purpose", "after", "only_if"];
    private static readonly string[] Areas = ["entra", "groups", "azure"];
    private static readonly string[] SignInKeys = ["id", "kind", "name", "purpose", "profile"];
    private static readonly string[] PimKeys = ["id", "kind", "name", "purpose", "after", "only_if", "area", "role", "scope", "reason", "duration", "ticket", "ticket_system"];
    private static readonly string[] HuntKeys = ["id", "kind", "name", "purpose", "after", "only_if", "query", "window", "expect", "workspace", "use"];
    private static readonly string[] IncidentsKeys = ["id", "kind", "name", "purpose", "after", "only_if", "window", "severity", "status", "expect", "owner", "by", "sources"];
    private static readonly string[] AlertsKeys = ["id", "kind", "name", "purpose", "after", "only_if", "window", "severity", "status", "expect", "source"];
    private static readonly string[] AlertSources = ["endpoint", "all"];
    private static readonly string[] Statuses = ["open", "any"];
    private static readonly string[] IncidentWindows = [.. HuntWindows.Names, "any"];
    private static readonly string[] Owners = ["anyone", "unassigned", "me"];
    private static readonly string[] IncidentTimes = ["created", "updated"];
    private static readonly string[] OnlyIfKeys = ["step", "steps", "found", "needs_look"];
    private static readonly string[] UseKeys = ["step", "column", "as"];
    private static readonly string[] InputKeys = ["as", "kind", "optional"];
    private static readonly string[] CopiedFromKeys = ["id", "name", "hash"];
    private const int MostInputs = 5;
    private const int MostUses = 5;
    private static readonly string[] Founds = ["some", "none"];
    private static readonly string[] JiraKeys = ["id", "kind", "name", "purpose", "after", "only_if", "issue", "comment", "results"];
    private static readonly string[] JiraIssueKeys = ["id", "kind", "name", "purpose", "after", "only_if", "project", "type", "summary", "description", "results", "once", "priority", "assignee", "assignee_name", "labels"];
    private static readonly string[] Onces = ["day", "open"];
    private const int MostLabels = 10;
    private const int LongestType = 60;
    private const int LongestPriority = 60;
    private const int LongestAssigneeName = 255;
    private static readonly string[] DevicesKeys = ["id", "kind", "name", "purpose", "after", "only_if", "older_than", "expect"];
    private static readonly string[] ExpiryKeys = ["id", "kind", "name", "purpose", "after", "only_if", "within", "service_principals"];
    private static readonly string[] IngestionKeys = ["id", "kind", "name", "purpose", "after", "only_if", "workspace", "window", "quiet_after"];
    private static readonly string[] DefenderForCloudKeys = ["id", "kind", "name", "purpose", "after", "only_if", "severity"];
    private static readonly string[] CasesKeys = ["id", "kind", "name", "purpose", "after", "only_if", "show"];
    private static readonly string[] CaseShows = ["sla", "unassigned", "open"];
    private static readonly string[] PivotKeys = ["id", "kind", "name", "purpose", "after", "only_if", "type", "indicators", "window", "use"];
    private static readonly string[] PivotTypes = ["ip", "hash", "user"];
    private static readonly string[] DeviceChecksKeys = ["id", "kind", "name", "purpose", "after", "only_if", "devices", "checks", "use"];
    private static readonly string[] IncidentReadKeys = ["id", "kind", "name", "purpose", "after", "only_if", "incident"];
    private const string IncidentInputWanted = "one of the runbook's Incident inputs, written in braces, such as {incident}";
    private static readonly string[] DetectionsKeys = ["id", "kind", "name", "purpose", "after", "only_if", "status"];
    private static readonly string[] ConditionalAccessKeys = ["id", "kind", "name", "purpose", "after", "only_if", "window", "state"];
    private static readonly string[] HttpKeys = ["id", "kind", "name", "purpose", "after", "only_if", "api", "path", "query", "rows", "columns", "expect"];
    private static readonly string[] ManualKeys = ["id", "kind", "name", "purpose", "after", "only_if", "instructions", "link"];

    /// <summary>Every runbook in the settings file, in its order; none when it has no runbooks table.</summary>
    /// <param name="root">The settings file's top level.</param>
    /// <returns>The runbooks.</returns>
    /// <exception cref="ConfigException">A runbook or a step in it cannot be used.</exception>
    public static IReadOnlyList<RunbookSettings> AllFrom(SettingsTable root)
    {
        ArgumentNullException.ThrowIfNull(root);
        return root.Table(Section) is { } runbooks ? [.. runbooks.Tables().Select(One)] : [];
    }

    private static RunbookSettings One(SettingsTable table)
    {
        if (!IdShape().IsMatch(table.Key))
        {
            throw new ConfigException(AppTexts.SettingsRunbookBadId.With(new TextValue("name", table.Key)), AppTexts.SettingsRunbookBadIdHint.With());
        }

        if (table.Key == SetupCheckId)
        {
            throw new ConfigException(AppTexts.SettingsRunbookReserved.With(new TextValue("name", table.Key)), AppTexts.SettingsRunbookReservedHint.With());
        }

        table.AllowOnly(["name", "purpose", "copied_from", "inputs", "steps"]);
        string name = table.Required("name");
        List<RunInput>? inputs = AskedFor(table);
        IReadOnlyList<SettingsTable> written = table.TableList("steps") is { Count: > 0 } found ? found : throw table.Wrong("steps", "a list of one or more steps");
        List<StepSettings> steps = [];
        foreach (SettingsTable step in written)
        {
            steps.Add(Step(step, steps));
        }

        // A hunt's list and what the runbook asks for are both declared before its query: one name, once.
        for (int place = 0; place < steps.Count; place++)
        {
            if (steps[place] is HuntStepSettings { Uses: { } uses } && uses.FirstOrDefault(use => inputs?.Any(input => input.Name == use.Name) == true) is { } clash)
            {
                throw written[place].TableList("use")![uses.ToList().IndexOf(clash)].Wrong("as", "a name the runbook's inputs do not have already");
            }
        }

        // A Jira step's text may name the runbook's inputs, which are read before its steps; a note
        // only where the person's own words go.
        for (int place = 0; place < steps.Count; place++)
        {
            Placeholders(written[place], steps[place], inputs);
            Notes(written[place], steps[place], inputs);
        }

        // So may a pivot's indicators and a device check's devices, each an input of the kind it takes.
        for (int place = 0; place < steps.Count; place++)
        {
            Given(written[place], steps[place], inputs);
        }

        // A step that reads an incident is given its id at Run by one of the runbook's Incident inputs.
        for (int place = 0; place < steps.Count; place++)
        {
            if (steps[place] is IncidentReadStepSettings read && inputs?.Any(input => input.Name == read.Input && input.Kind == RunInputKind.Incident) != true)
            {
                throw written[place].Wrong("incident", IncidentInputWanted);
            }
        }

        return new RunbookSettings(table.Key, name, table.Text("purpose"), steps, inputs) { CopiedFrom = Copied(table) };
    }

    // "copied_from": {"id": "daily", "name": "Daily checks", "hash": "..."}: the team runbook a
    // person's own was copied from, and its hash then, as 64 lower-case hex digits.
    private static CopiedFrom? Copied(SettingsTable table)
    {
        if (table.Table("copied_from") is not { } copied)
        {
            return null;
        }

        copied.AllowOnly(CopiedFromKeys);
        string id = copied.Required("id");
        if (!IdShape().IsMatch(id))
        {
            throw copied.Wrong("id", "a team runbook's id");
        }

        string name = copied.Required("name");
        if (name.Any(char.IsControl))
        {
            throw copied.Wrong("name", "a team runbook's name, on one line");
        }

        string hash = copied.Required("hash");
        return HashShape().IsMatch(hash) ? new CopiedFrom(id, name, hash) : throw copied.Wrong("hash", "a SHA-256 hash, as 64 lower-case hex digits");
    }

    // "inputs": [{"as": "device", "kind": "device"}, {"as": "ip", "kind": "ip", "optional": true}],
    // at most five, each named once as a KQL name.
    private static List<RunInput>? AskedFor(SettingsTable table)
    {
        if (table.TableList("inputs") is not { } list)
        {
            return null;
        }

        if (list.Count is 0 or > MostInputs)
        {
            throw table.Wrong("inputs", $"a list of one to {MostInputs} things the runbook asks for");
        }

        List<RunInput> inputs = [];
        foreach (SettingsTable each in list)
        {
            each.AllowOnly(InputKeys);
            string name = each.Required("as");
            if (!HuntInput.IsName(name) || inputs.Any(earlier => earlier.Name == name))
            {
                throw each.Wrong("as", "a name of letters, digits and underscores, starting with a letter, not one of KQL's own words, and used once");
            }

            RunInputKind kind = (each.OneOf("kind", InputKinds) ?? each.Required("kind")) switch
            {
                "device" => RunInputKind.Device,
                "user" => RunInputKind.User,
                "ip" => RunInputKind.Ip,
                "incident" => RunInputKind.Incident,
                "hash" => RunInputKind.Hash,
                "note" => RunInputKind.Note,
                _ => RunInputKind.Text,
            };
            inputs.Add(new RunInput(name, kind, each.Flag("optional") ?? false));
        }

        return inputs;
    }

    /// <summary>The settings file's word for a kind of thing a runbook asks for.</summary>
    /// <param name="kind">The kind.</param>
    /// <returns>The word, such as device.</returns>
    public static string InputKindName(RunInputKind kind) => InputKinds[(int)kind];

    private static StepSettings Step(SettingsTable table, List<StepSettings> before)
    {
        StepBasics basics = Basics(table, before);

        // OneOf gives null only when there is no kind, and then Required says so.
        return (table.OneOf("kind", Kinds) ?? table.Required("kind")) switch
        {
            "sign-in" => SignIn(table, basics),
            "pim" => Pim(table, basics),
            "pim-read" => Reads(table, new PimReadStepSettings(basics)),
            "hunt" => Hunt(table, basics, before),
            "incidents" => Incidents(table, basics),
            "alerts" => Alerts(table, basics),
            "devices" => Devices(table, basics),
            "expiry" => Expiry(table, basics),
            "approvals" => Reads(table, new ApprovalsStepSettings(basics)),
            "ingestion" => Ingestion(table, basics),
            "defender-for-cloud" => DefenderForCloud(table, basics),
            "cases" => Cases(table, basics),
            "pivot" => Pivot(table, basics, before),
            "device-checks" => DeviceChecks(table, basics, before),
            "incident" => OneIncident(table, basics),
            "detections" => DetectionRules(table, basics),
            "conditional-access" => AccessPolicies(table, basics),
            "http" => Http(table, basics),
            "manual" => Manual(table, basics),
            "jira-check" => Reads(table, new JiraCheckStepSettings(basics)),
            "jira-issue" => JiraIssue(table, basics),
            _ => Jira(table, basics),
        };
    }

    private static StepBasics Basics(SettingsTable table, List<StepSettings> before)
    {
        string id = table.Required("id");
        if (!IdShape().IsMatch(id))
        {
            throw table.Wrong("id", "a name of lower-case letters, digits and hyphens");
        }

        if (before.Any(step => step.Basics.Id == id))
        {
            throw new ConfigException(AppTexts.SettingsStepTwice.With(new TextValue("key", $"{table.Name}.id"), new TextValue("id", id)), CoreTexts.SettingsFixHint.With());
        }

        IReadOnlyList<string> after = table.TextList("after") ?? [];
        foreach (string earlier in after.Where(earlier => before.All(step => step.Basics.Id != earlier)))
        {
            throw new ConfigException(AppTexts.SettingsStepAfter.With(new TextValue("key", $"{table.Name}.after"), new TextValue("id", earlier)), CoreTexts.SettingsFixHint.With());
        }

        StepCondition? onlyIf = table.Table("only_if") is { } condition ? OnlyIf(condition, before, after) : null;

        // A step waits for the steps it runs only if, whether or not after names them.
        if (onlyIf is not null)
        {
            IReadOnlyList<string> named = after;
            after = [.. named, .. onlyIf.StepIds.Where(id => !named.Contains(id, StringComparer.Ordinal))];
        }

        return new StepBasics(id, table.Text("name"), table.Text("purpose"), after, table.Name, onlyIf);
    }

    // Only if steps before it found some or none (only a step that lists rows finds any), or
    // need a look or not. It asks about one step, several, or every step it waits for:
    // {"step": "alerts", "found": "some"}, {"steps": ["alerts", "incidents"], "needs_look": true},
    // or {"found": "some"}.
    private static StepCondition OnlyIf(SettingsTable table, List<StepSettings> before, IReadOnlyList<string> after)
    {
        table.AllowOnly(OnlyIfKeys);
        string? one = table.Text("step");
        IReadOnlyList<string>? several = table.TextList("steps");
        if (one is not null && several is not null)
        {
            throw table.Wrong("steps", "left out when step is given");
        }

        if (several is not null && (several.Count < 2 || several.Distinct(StringComparer.Ordinal).Count() < several.Count))
        {
            throw table.Wrong("steps", "a list of two or more different steps");
        }

        IReadOnlyList<string> named = one is null ? several ?? [] : [one];
        foreach (string id in named.Where(id => before.All(earlier => earlier.Basics.Id != id)))
        {
            throw new ConfigException(AppTexts.SettingsStepAfter.With(new TextValue("key", $"{table.Name}.{(one is null ? "steps" : "step")}"), new TextValue("id", id)), CoreTexts.SettingsFixHint.With());
        }

        // Naming none, it asks about every step it waits for; waiting for none, it has to name one.
        IReadOnlyList<string> asked = named.Count > 0 ? named : after.Count > 0 ? after : [table.Required("step")];
        string? found = table.OneOf("found", Founds);
        bool? look = table.Flag("needs_look");
        if ((found is null) == (look is null))
        {
            throw table.Wrong("found", "some or none, or needs_look in its place, true or false: one of the two");
        }

        if (found is not null && !asked.All(id => FindsRows(before.First(earlier => earlier.Basics.Id == id))))
        {
            throw table.Wrong("found", asked.Count == 1 ? "used only on a step that lists rows: a hunt or a check" : "used only on steps that list rows: hunts and checks");
        }

        StepTest test = (found, look) switch
        {
            ("some", _) => StepTest.FoundSome,
            ("none", _) => StepTest.FoundNone,
            (_, true) => StepTest.NeedsLook,
            _ => StepTest.LooksFine,
        };
        return new StepCondition(named, test);
    }

    /// <summary>Whether a step lists rows, so that what it runs only if may ask whether it found some.</summary>
    /// <param name="step">The step.</param>
    /// <returns>Whether it does.</returns>
    public static bool FindsRows(StepSettings step) => step is HuntStepSettings or IncidentsStepSettings or AlertsStepSettings or DevicesStepSettings
        or ExpiryStepSettings or ApprovalsStepSettings or IngestionStepSettings or DefenderForCloudStepSettings or CasesStepSettings or PivotStepSettings
        or DeviceChecksStepSettings or IncidentReadStepSettings or DetectionsStepSettings or ConditionalAccessStepSettings or HttpStepSettings;

    // A step that only reads takes no keys beyond those every step has.
    private static StepSettings Reads(SettingsTable table, StepSettings step)
    {
        table.AllowOnly(ReadKeys);
        return step;
    }

    // A profile is named as the settings file names one. Whether this computer has such a profile
    // is not asked here: a runbook made on another computer still opens, and its step says so.
    private static SignInStepSettings SignIn(SettingsTable table, StepBasics basics)
    {
        table.AllowOnly(SignInKeys);
        string? profile = table.Text("profile");
        return profile is null || ProfileSettings.IsName(profile)
            ? new SignInStepSettings(basics, profile)
            : throw table.Wrong("profile", "a profile's name: letters, digits, dots, underscores and hyphens");
    }

    private static PimStepSettings Pim(SettingsTable table, StepBasics basics)
    {
        table.AllowOnly(PimKeys);
        PimArea area = (table.OneOf("area", Areas) ?? table.Required("area")) switch
        {
            "entra" => PimArea.Entra,
            "groups" => PimArea.Groups,
            _ => PimArea.Azure,
        };
        // Ticket information is checked as PIM's own form checks it when the step runs, as the reason is.
        return new PimStepSettings(basics, new PimStepRole(area, table.Required("role"), table.Text("scope"), table.Required("reason"), table.Text("duration"), table.Text("ticket"), table.Text("ticket_system")));
    }

    private static HuntStepSettings Hunt(SettingsTable table, StepBasics basics, List<StepSettings> before)
    {
        table.AllowOnly(HuntKeys);
        string query = table.Lines("query") ?? table.Required("query");
        HuntWindow window = HuntWindows.FromName(table.OneOf("window", HuntWindows.Names));
        HuntExpect expect = HuntExpects.FromName(table.OneOf("expect", HuntExpects.Names));
        if (string.IsNullOrWhiteSpace(query))
        {
            throw table.Wrong("query", "a KQL query");
        }

        IReadOnlyList<HuntUse>? uses = Uses(table, before);

        // A hunt waits for each step it is given a column of, whether or not after names it.
        IReadOnlyList<string> after = [.. basics.After, .. (uses ?? []).Select(use => use.Step).Where(step => !basics.After.Contains(step, StringComparer.Ordinal)).Distinct(StringComparer.Ordinal)];
        return new HuntStepSettings(basics with { After = after }, query, window, expect, WorkspaceOf(table), uses);
    }

    // "use": [{"step": "alerts", "column": "Device", "as": "alerts_Device"}], at most five: a step
    // before it that lists rows, one of its columns (any name for a hunt, whose columns are its
    // query's), and a KQL name, each once.
    private static List<HuntUse>? Uses(SettingsTable table, List<StepSettings> before)
    {
        if (table.TableList("use") is not { } list)
        {
            return null;
        }

        if (list.Count is 0 or > MostUses)
        {
            throw table.Wrong("use", $"a list of one to {MostUses} columns of steps before it");
        }

        List<HuntUse> uses = [];
        foreach (SettingsTable each in list)
        {
            each.AllowOnly(UseKeys);
            string step = each.Required("step");
            if (before.FirstOrDefault(earlier => earlier.Basics.Id == step) is not { } used)
            {
                throw new ConfigException(AppTexts.SettingsStepAfter.With(new TextValue("key", $"{each.Name}.step"), new TextValue("id", step)), CoreTexts.SettingsFixHint.With());
            }

            if (!FindsRows(used))
            {
                throw each.Wrong("step", "a step that lists rows: a hunt or a check");
            }

            string column = each.Required("column");
            if (ColumnsOf(used) is { } columns ? !columns.Contains(column, StringComparer.Ordinal) : column.Trim().Length == 0 || column.Length > 128 || column.Any(char.IsControl))
            {
                throw each.Wrong("column", ColumnsOf(used) is { } known ? $"one of {step}'s columns: {string.Join(", ", known)}"
                    : used is HttpStepSettings ? "the name of a field each row of the response has"
                    : "the name of a column the hunt gives");
            }

            string name = each.Required("as");
            if (!HuntInput.IsName(name) || uses.Any(earlier => earlier.Name == name))
            {
                throw each.Wrong("as", "a name for the list of letters, digits and underscores, starting with a letter, not one of KQL's own words, and used once");
            }

            uses.Add(new HuntUse(step, column, name));
        }

        return uses;
    }

    /// <summary>The columns a step's table has, when they are known before it runs: null for a hunt, whose columns are its query's, and for an HTTP request that names none, whose columns are its response's.</summary>
    /// <param name="step">The step.</param>
    /// <returns>The columns, or null.</returns>
    public static IReadOnlyList<string>? ColumnsOf(StepSettings step) => step switch
    {
        AlertsStepSettings { Source: AlertSource.All } => AlertsStep.AllColumns,
        HttpStepSettings http => http.Columns,
        _ => ColumnsOf(RunbookJson.KindOf(step)),
    };

    /// <summary>The columns a kind of step's table has, when they are known before it runs: null for a hunt, whose columns are its query's.</summary>
    /// <param name="kind">The kind, as the settings file names it.</param>
    /// <returns>The columns, or null.</returns>
    public static IReadOnlyList<string>? ColumnsOf(string kind) => kind switch
    {
        "incidents" => IncidentsStep.Columns,
        "alerts" => AlertsStep.Columns,
        "devices" => DevicesStep.Columns,
        "expiry" => ExpiryStep.Columns,
        "approvals" => ApprovalsStep.Columns,
        "ingestion" => IngestionStep.Columns,
        "defender-for-cloud" => DefenderForCloudStep.Columns,
        "cases" => CasesStep.Columns,
        "pivot" => PivotStep.Columns,
        "device-checks" => DeviceChecksStep.Columns,
        "incident" => IncidentReadStep.Columns,
        "detections" => DetectionsStep.Columns,
        "conditional-access" => ConditionalAccessStep.Columns,
        _ => null,
    };

    // A workspace by any of its three names; none runs a hunt in Defender XDR, and reads the
    // profile's workspace for an ingestion step.
    private static WorkspaceRef? WorkspaceOf(SettingsTable table)
    {
        if (table.Text("workspace") is not { } text)
        {
            return null;
        }

        try
        {
            return WorkspaceRef.Parse(text);
        }
        catch (InputException)
        {
            throw table.Wrong("workspace", "a Log Analytics workspace's Workspace ID, resource id or name");
        }
    }

    // A window not given is the last day: a daily check's. Any time is for the open queue only, and
    // has no time to be by. Whose and which services are words, each service once, kept in the
    // order the app offers them.
    private static IncidentsStepSettings Incidents(SettingsTable table, StepBasics basics)
    {
        table.AllowOnly(IncidentsKeys);
        string? window = table.OneOf("window", IncidentWindows);
        bool openOnly = table.OneOf("status", Statuses) is not "any";
        bool anyTime = window == "any";
        if (anyTime && !openOnly)
        {
            throw table.Wrong("window", $"{string.Join(", ", HuntWindows.Names.SkipLast(1))} or {HuntWindows.Names[^1]} when status is any: any time is for open incidents only");
        }

        string? by = table.OneOf("by", IncidentTimes);
        if (anyTime && by is not null)
        {
            throw table.Wrong("by", "left out when window is any");
        }

        IReadOnlyList<string>? sources = table.TextList("sources");
        if (sources is not null && (sources.Count == 0 || sources.Any(word => IncidentSources.FromWord(word) is null) || sources.Distinct(StringComparer.Ordinal).Count() < sources.Count))
        {
            throw table.Wrong("sources", $"a list of service sources, each once: {string.Join(", ", IncidentSources.FileWords)}");
        }

        return new IncidentsStepSettings(
            basics,
            anyTime ? HuntWindow.LastMonth : window is null ? HuntWindow.LastDay : HuntWindows.FromName(window),
            table.OneOf("severity", IncidentSeverities.Order),
            openOnly,
            HuntExpects.FromName(table.OneOf("expect", HuntExpects.Names)))
        {
            AnyTime = anyTime,
            ByUpdated = by == "updated",
            Owner = table.OneOf("owner", Owners) switch
            {
                "unassigned" => IncidentOwner.Unassigned,
                "me" => IncidentOwner.Me,
                _ => IncidentOwner.Anyone,
            },
            Sources = [.. IncidentSources.FileWords.Where(word => sources?.Contains(word, StringComparer.Ordinal) == true)],
        };
    }

    // An incidents step's first keys, read the same way: the alerts are Defender for Endpoint's.
    private static AlertsStepSettings Alerts(SettingsTable table, StepBasics basics)
    {
        table.AllowOnly(AlertsKeys);
        string? window = table.OneOf("window", HuntWindows.Names);
        return new AlertsStepSettings(
            basics,
            window is null ? HuntWindow.LastDay : HuntWindows.FromName(window),
            table.OneOf("severity", IncidentSeverities.Order),
            table.OneOf("status", Statuses) is not "any",
            HuntExpects.FromName(table.OneOf("expect", HuntExpects.Names)))
        {
            Source = table.OneOf("source", AlertSources) is "all" ? AlertSource.All : AlertSource.Endpoint,
        };
    }

    // A number of days, as the CLI's --older-than takes it: 30d, from 1 to 365.
    private static DevicesStepSettings Devices(SettingsTable table, StepBasics basics)
    {
        table.AllowOnly(DevicesKeys);
        string older = table.Text("older_than") ?? "30d";
        Match shape = DaysShape().Match(older);
        int days = shape.Success ? int.Parse(shape.Groups[1].Value, CultureInfo.InvariantCulture) : 0;
        if (days is < 1 or > 365)
        {
            throw table.Wrong("older_than", "a number of days from 1d to 365d, such as 30d");
        }

        return new DevicesStepSettings(basics, days, HuntExpects.FromName(table.OneOf("expect", HuntExpects.Names)));
    }

    // A number of days ahead, as the CLI's keyvault expiry --within takes it: 30d, from 1 to 365.
    private static ExpiryStepSettings Expiry(SettingsTable table, StepBasics basics)
    {
        table.AllowOnly(ExpiryKeys);
        Match shape = DaysShape().Match(table.Text("within") ?? "30d");
        int days = shape.Success ? int.Parse(shape.Groups[1].Value, CultureInfo.InvariantCulture) : 0;
        if (days is < 1 or > 365)
        {
            throw table.Wrong("within", "a number of days from 1d to 365d, such as 30d");
        }

        return new ExpiryStepSettings(basics, days, table.Flag("service_principals") ?? false);
    }

    // As the CLI's recommendations --severity takes it: high, medium or low, the least severe counted.
    private static DefenderForCloudStepSettings DefenderForCloud(SettingsTable table, StepBasics basics)
    {
        table.AllowOnly(DefenderForCloudKeys);
        return new DefenderForCloudStepSettings(basics, table.OneOf("severity", DefenderForCloudStep.Severities) ?? "high");
    }

    // Which open cases: sla (overdue or due within a day), what a shift wants first, when not
    // given; unassigned; or open, every one.
    private static CasesStepSettings Cases(SettingsTable table, StepBasics basics)
    {
        table.AllowOnly(CasesKeys);
        return new CasesStepSettings(basics, table.OneOf("show", CaseShows) switch
        {
            "unassigned" => CaseFilter.Unassigned,
            "open" => CaseFilter.AllOpen,
            _ => CaseFilter.Overdue,
        });
    }

    // What it looks for, as the Pivot page takes it: ip, hash or user. Where from: one of the
    // runbook's inputs, by its placeholder ({ip}), and the columns of steps before it, as a hunt
    // takes them, one or both. How far back: a week when not given, as on the page.
    private static PivotStepSettings Pivot(SettingsTable table, StepBasics basics, List<StepSettings> before)
    {
        table.AllowOnly(PivotKeys);
        PivotKind type = (table.OneOf("type", PivotTypes) ?? table.Required("type")) switch
        {
            "hash" => PivotKind.Hash,
            "user" => PivotKind.User,
            _ => PivotKind.Ip,
        };
        string? input = null;
        if (table.Text("indicators") is { } indicators && (input = InputOf(indicators)) is null)
        {
            throw table.Wrong("indicators", "the placeholder of one of the runbook's inputs, such as {ip}");
        }

        IReadOnlyList<HuntUse>? uses = Uses(table, before);
        if (input is null && uses is null)
        {
            throw table.Wrong("indicators", "the placeholder of one of the runbook's inputs, such as {ip}, or use in its place: one of the two at least");
        }

        string? window = table.OneOf("window", HuntWindows.Names);
        return new PivotStepSettings(basics with { After = Waits(basics, uses) }, type, input, window is null ? HuntWindow.LastWeek : HuntWindows.FromName(window), uses);
    }

    // Which devices: names, or the placeholders of the runbook's device inputs ({device}), each
    // once, and the columns of steps before it, as a hunt takes them, one or both. Which checks: the
    // Device checks page's, each once, kept in the order the page shows them; every one when not given.
    private static DeviceChecksStepSettings DeviceChecks(SettingsTable table, StepBasics basics, List<StepSettings> before)
    {
        table.AllowOnly(DeviceChecksKeys);
        IReadOnlyList<string>? devices = table.TextList("devices");
        if (devices is not null && (devices.Count is 0 or > MachineNames.Most || devices.Any(device => InputOf(device) is null && Host(device) is null)
            || devices.Select(device => Host(device) ?? device).Distinct(StringComparer.OrdinalIgnoreCase).Count() < devices.Count))
        {
            throw table.Wrong("devices", $"a list of up to {MachineNames.Most} device names, such as web01, or the placeholders of the runbook's device inputs, such as {{device}}, each once");
        }

        IReadOnlyList<string>? checks = table.TextList("checks");
        if (checks is not null && (checks.Count == 0 || checks.Any(check => !DeviceChecksStep.CheckKeys.Contains(check, StringComparer.Ordinal)) || checks.Distinct(StringComparer.Ordinal).Count() < checks.Count))
        {
            throw table.Wrong("checks", $"a list of checks, each once: {string.Join(", ", DeviceChecksStep.CheckKeys)}");
        }

        IReadOnlyList<HuntUse>? uses = Uses(table, before);
        if (devices is null && uses is null)
        {
            throw table.Wrong("devices", "a list of device names or the placeholders of the runbook's device inputs, or use in its place: one of the two at least");
        }

        return new DeviceChecksStepSettings(
            basics with { After = Waits(basics, uses) },
            devices,
            checks is null ? null : [.. DeviceChecksStep.CheckKeys.Where(key => checks.Contains(key, StringComparer.Ordinal))],
            uses);
    }

    // A step waits for each step it is given a column of, as a hunt does, whether or not after names it.
    private static IReadOnlyList<string> Waits(StepBasics basics, IReadOnlyList<HuntUse>? uses) =>
        [.. basics.After, .. (uses ?? []).Select(use => use.Step).Where(step => !basics.After.Contains(step, StringComparer.Ordinal)).Distinct(StringComparer.Ordinal)];

    /// <summary>The input a text names when it is its placeholder alone, such as {device}; null for any other text.</summary>
    /// <param name="text">The text as written.</param>
    /// <returns>The input's name, or null.</returns>
    internal static string? InputOf(string text) =>
        RunText.Names(text) is [string name] && text == RunText.Placeholder(name) ? name : null;

    // A device's name as a device check looks it up, or null when it is not one.
    private static string? Host(string device)
    {
        try
        {
            return MachineNames.Host(device);
        }
        catch (InputException)
        {
            return null;
        }
    }

    // A pivot's indicators and a device check's devices name inputs the runbook asks for, of the
    // kind the step takes, which are read before its steps; and its lists, named as a hunt's are,
    // do not take an input's name.
    private static void Given(SettingsTable table, StepSettings step, IReadOnlyList<RunInput>? inputs)
    {
        if (step is PivotStepSettings pivot)
        {
            Named(table, "indicators", pivot.Input is { } input ? [input] : [], InputKindOf(pivot.Type), inputs);
            Apart(table, pivot.Uses, inputs);
        }
        else if (step is DeviceChecksStepSettings check)
        {
            Named(table, "devices", [.. (check.Devices ?? []).Select(InputOf).OfType<string>()], RunInputKind.Device, inputs);
            Apart(table, check.Uses, inputs);
        }
    }

    // Each input named is one the runbook asks for, of the kind the step takes.
    private static void Named(SettingsTable table, string key, IReadOnlyList<string> names, RunInputKind kind, IReadOnlyList<RunInput>? inputs)
    {
        foreach (string name in names.Where(name => inputs?.Any(input => input.Name == name && input.Kind == kind) != true))
        {
            throw table.Wrong(key, $"placeholders of the runbook's {InputKindName(kind)} inputs: {RunText.Placeholder(name)} is none of them");
        }
    }

    // A list's name is not an input's, as a hunt's is not.
    private static void Apart(SettingsTable table, IReadOnlyList<HuntUse>? uses, IReadOnlyList<RunInput>? inputs)
    {
        if (uses?.FirstOrDefault(use => inputs?.Any(input => input.Name == use.Name) == true) is { } clash)
        {
            throw table.TableList("use")![uses.ToList().IndexOf(clash)].Wrong("as", "a name the runbook's inputs do not have already");
        }
    }

    /// <summary>The kind of input that holds what a pivot looks for: an IP address, a file hash or a user.</summary>
    /// <param name="type">What the pivot looks for.</param>
    /// <returns>The kind of input.</returns>
    public static RunInputKind InputKindOf(PivotKind type) => type switch
    {
        PivotKind.Hash => RunInputKind.Hash,
        PivotKind.User => RunInputKind.User,
        PivotKind.Ip or _ => RunInputKind.Ip,
    };

    // The incident is the runbook's to give at Run: one of its inputs, named in braces as a Jira
    // step's text names one, {incident}. That it is an Incident input is checked once the
    // runbook's steps are read.
    private static IncidentReadStepSettings OneIncident(SettingsTable table, StepBasics basics)
    {
        table.AllowOnly(IncidentReadKeys);
        string written = table.Required("incident");
        string name = written.Length > 2 && written[0] == '{' && written[^1] == '}' ? written[1..^1] : string.Empty;
        return HuntInput.IsName(name) ? new IncidentReadStepSettings(basics, name) : throw table.Wrong("incident", IncidentInputWanted);
    }

    // The rules Defender turned off itself, unless told otherwise.
    private static DetectionsStepSettings DetectionRules(SettingsTable table, StepBasics basics)
    {
        table.AllowOnly(DetectionsKeys);
        return new DetectionsStepSettings(basics, table.OneOf("status", DetectionsStep.Statuses) ?? "auto-disabled");
    }

    // A window as the other checks name theirs, the last week when not given, and policies in any state.
    private static ConditionalAccessStepSettings AccessPolicies(SettingsTable table, StepBasics basics)
    {
        table.AllowOnly(ConditionalAccessKeys);
        string? window = table.OneOf("window", HuntWindows.Names);
        return new ConditionalAccessStepSettings(
            basics,
            window is null ? HuntWindow.LastWeek : HuntWindows.FromName(window),
            table.OneOf("state", ConditionalAccessStep.States) ?? "any");
    }

    // One GET to an API the apis table names, by its id: a path under its base URL and a query,
    // each checked as it would be sent, where the list is in the response, the fields shown, and
    // what it expects. Whether the apis table has the API is asked when the runbook is built, as a
    // sign-in's profile is, so a runbook made on another computer still opens. Its placeholders are
    // checked once the runbook's inputs are read.
    private static HttpStepSettings Http(SettingsTable table, StepBasics basics)
    {
        table.AllowOnly(HttpKeys);
        string api = table.Required("api");
        if (!ApiSettings.IsId(api))
        {
            throw table.Wrong("api", "the id of an API in the apis table, such as cmdb");
        }

        string path = table.Required("path");
        if (!ApiTarget.IsPath(path))
        {
            throw table.Wrong("path", "a path under the API's base URL, such as v1/changes, with no .. or . segments, no //, and no \\, ? or #");
        }

        List<KeyValuePair<string, string>>? query = null;
        if (table.Table("query") is { } written)
        {
            query = [.. written.Texts()];
            if (query.Count is 0 or > ApiTarget.MostParameters)
            {
                throw table.Wrong("query", $"a table of one to {ApiTarget.MostParameters} parameters, each name with its value as text");
            }

            foreach ((string name, string value) in query)
            {
                if (!ApiTarget.IsQueryName(name))
                {
                    throw written.Wrong(name, "the value of a parameter whose name is letters, digits, dots, hyphens and underscores, and not one for a key, token or password: those go in the API's sign-in");
                }

                if (!ApiTarget.IsQueryValue(value))
                {
                    throw written.Wrong(name, $"text on one line of up to {ApiTarget.LongestValue} characters");
                }
            }
        }

        string? rows = table.Text("rows");
        if (rows is not null && !ApiRows.IsField(rows))
        {
            throw table.Wrong("rows", $"where the list is in the response, such as data.items: one line of up to {ApiRows.LongestField} characters");
        }

        IReadOnlyList<string>? columns = table.TextList("columns");
        if (columns is not null && (columns.Count is 0 or > ApiRows.MostColumns || columns.Any(column => !ApiRows.IsColumn(column)) || columns.Distinct(StringComparer.Ordinal).Count() < columns.Count))
        {
            throw table.Wrong("columns", $"a list of up to {ApiRows.MostColumns} field names or paths, such as owner.name, each once and with no commas");
        }

        return new HttpStepSettings(basics, api, path, query, rows, columns, ApiExpects.FromName(table.OneOf("expect", ApiExpects.Names)));
    }

    // As the CLI's logs ingestion takes them: a window of whole days, up to the two years Usage
    // can keep, and a quiet time in hours or days that is shorter than the window, or no table
    // could ever be quiet.
    private static IngestionStepSettings Ingestion(SettingsTable table, StepBasics basics)
    {
        table.AllowOnly(IngestionKeys);
        Match window = DaysShape().Match(table.Text("window") ?? "30d");
        int days = window.Success ? int.Parse(window.Groups[1].Value, CultureInfo.InvariantCulture) : 0;
        if (days is < 1 or > 730)
        {
            throw table.Wrong("window", "a number of days from 1d to 730d, such as 30d");
        }

        Match quiet = QuietShape().Match(table.Text("quiet_after") ?? "24h");
        int hours = quiet.Success ? int.Parse(quiet.Groups[1].Value, CultureInfo.InvariantCulture) * (quiet.Groups[2].Value == "d" ? 24 : 1) : 0;
        if (hours < 1 || hours >= days * 24)
        {
            throw table.Wrong("quiet_after", "a number of hours or days shorter than the window, such as 24h or 2d");
        }

        return new IngestionStepSettings(basics, WorkspaceOf(table), days, hours);
    }

    // A check made by hand: what to do, one string or a list of lines, and a page that helps, an
    // https address with no name or password in it, as the browser is given it.
    private static ManualStepSettings Manual(SettingsTable table, StepBasics basics)
    {
        table.AllowOnly(ManualKeys);
        string instructions = table.Lines("instructions") ?? table.Required("instructions");
        if (!ManualStep.IsInstructions(instructions))
        {
            throw table.Wrong("instructions", $"text of up to {ManualStep.LongestInstructions} characters, with no control characters but tabs and line breaks");
        }

        Uri? link = null;
        if (table.Text("link") is { } written && (link = ManualStep.LinkFrom(written)) is null)
        {
            throw table.Wrong("link", "an https address, such as https://contoso.sharepoint.com/sites/soc");
        }

        return new ManualStepSettings(basics, instructions.ReplaceLineEndings("\n"), link);
    }

    private static JiraStepSettings Jira(SettingsTable table, StepBasics basics)
    {
        table.AllowOnly(JiraKeys);
        if (basics.After.Count == 0)
        {
            throw table.Wrong("after", "the steps whose findings it records");
        }

        string issue = table.Required("issue");
        string key;
        try
        {
            key = IssueKeys.Require(issue);
        }
        catch (InputException)
        {
            throw table.Wrong("issue", "an issue key, such as OPS-123");
        }

        string? comment = Written(table, "comment");
        bool results = table.Flag("results") ?? true;
        if (!results && comment is null)
        {
            throw table.Wrong("comment", "text when results is false: there is nothing else to add");
        }

        return new JiraStepSettings(basics, key) { Comment = comment, Results = results };
    }

    private static JiraIssueStepSettings JiraIssue(SettingsTable table, StepBasics basics)
    {
        table.AllowOnly(JiraIssueKeys);
        if (basics.After.Count == 0)
        {
            throw table.Wrong("after", "the steps whose findings it raises");
        }

        string project;
        try
        {
            project = JiraQueries.RequireProject(table.Required("project"));
        }
        catch (InputException)
        {
            throw table.Wrong("project", "a project's key, such as SOC");
        }

        string type = table.Text("type") ?? JiraIssueStepSettings.DefaultType;
        if (type.Length > LongestType || type.Any(char.IsControl))
        {
            throw table.Wrong("type", "a kind of issue the project has, such as Task or Bug");
        }

        IReadOnlyList<string> labels = table.TextList("labels") ?? [];
        if (labels.Count > MostLabels || labels.Any(label => !JiraNewIssues.IsLabel(label)))
        {
            throw table.Wrong("labels", "a list of up to 10 labels, each one word with no spaces");
        }

        string? summary = table.Text("summary");
        if (summary is not null && !JiraWriting.IsSummary(summary))
        {
            throw table.Wrong("summary", "one line of up to 255 characters");
        }

        string? priority = table.Text("priority")?.Trim();
        if (priority is not null && (priority.Length is 0 or > LongestPriority || priority.Any(char.IsControl)))
        {
            throw table.Wrong("priority", "a priority's name as the project has it, such as High");
        }

        string? assignee = table.Text("assignee");
        if (assignee is not null && !JiraNewIssue.IsAssignee(assignee))
        {
            throw table.Wrong("assignee", "me, unassigned, or an Atlassian account ID");
        }

        string? assigneeName = table.Text("assignee_name");
        if (assigneeName is not null && (!JiraNewIssue.IsAccountId(assignee) || assignee is JiraNewIssue.Myself or JiraNewIssue.Nobody))
        {
            throw table.Wrong("assignee_name", "given only with an assignee's account ID");
        }

        if (assigneeName is not null && (assigneeName.Trim().Length is 0 or > LongestAssigneeName || assigneeName.Any(char.IsControl)))
        {
            throw table.Wrong("assignee_name", "the person's name, on one line");
        }

        return new JiraIssueStepSettings(basics, project, type, labels.Count == 0 ? null : labels)
        {
            Summary = summary,
            Description = Written(table, "description"),
            Results = table.Flag("results") ?? true,
            Once = table.OneOf("once", Onces) == "open" ? JiraOnce.WhileOpen : JiraOnce.PerDay,
            Priority = priority,
            Assignee = assignee,
            AssigneeName = assigneeName?.Trim(),
        };
    }

    // A Jira step's own text: one string or a list of lines, its line breaks made \n; null when it
    // is not there or holds nothing but spaces.
    private static string? Written(SettingsTable table, string key)
    {
        if (table.Lines(key) is not { } text)
        {
            return null;
        }

        if (!JiraWriting.IsText(text))
        {
            throw table.Wrong(key, $"text of up to {JiraWriting.LongestText} characters, with no control characters but tabs and line breaks");
        }

        return string.IsNullOrWhiteSpace(text) ? null : text.ReplaceLineEndings("\n");
    }

    // A Jira step's text names only what the runbook knows by name: its inputs, declared before its
    // steps, date and runbook. Any other name is far more often a typo than text.
    private static void Placeholders(SettingsTable table, StepSettings step, IReadOnlyList<RunInput>? inputs)
    {
        (string Key, string? Text)[] written = step switch
        {
            JiraIssueStepSettings raise => [("summary", raise.Summary), ("description", raise.Description)],
            JiraStepSettings record => [("comment", record.Comment)],
            HttpStepSettings http => [("path", http.Path), .. (http.Query ?? []).Select(parameter => ($"query.{parameter.Key}", (string?)parameter.Value))],
            _ => [],
        };
        string[] names = [.. (inputs ?? []).Select(input => input.Name)];
        foreach ((string key, string? text) in written)
        {
            if (text is not null && RunText.Unknown(text, names) is [string unknown, ..])
            {
                throw table.Wrong(key, $"text whose placeholders name the runbook's inputs, {{date}} or {{runbook}}: {RunText.Placeholder(unknown)} is none of them");
            }
        }
    }

    // A note is several lines of the person's own words: it goes only into a Jira comment or a new
    // issue's description, and the run report. A hunt is never given one, and a summary is one line.
    private static void Notes(SettingsTable table, StepSettings step, IReadOnlyList<RunInput>? inputs)
    {
        const string Where = "a note input goes only in a Jira comment, a new issue's description or the run report";
        foreach (string note in (inputs ?? []).Where(input => input.Kind == RunInputKind.Note).Select(input => input.Name))
        {
            if (step is HuntStepSettings hunt && HuntInput.IsNamedIn(hunt.Query, note))
            {
                throw table.Wrong("query", $"a query that doesn't use {note}: {Where}");
            }

            if (step is JiraIssueStepSettings { Summary: { } summary } && RunText.Names(summary).Contains(note, StringComparer.Ordinal))
            {
                throw table.Wrong("summary", $"a summary without {RunText.Placeholder(note)}: {Where}");
            }

            // A request is sent to a service outside the team's tools, and its address is kept in its logs.
            if (step is HttpStepSettings http)
            {
                if (RunText.Names(http.Path).Contains(note, StringComparer.Ordinal))
                {
                    throw table.Wrong("path", $"a path without {RunText.Placeholder(note)}: {Where}");
                }

                foreach ((string name, string value) in (http.Query ?? []).Where(parameter => RunText.Names(parameter.Value).Contains(note, StringComparer.Ordinal)))
                {
                    throw table.Wrong($"query.{name}", $"a value without {RunText.Placeholder(note)}: {Where}");
                }
            }
        }
    }

    [GeneratedRegex("^[a-z0-9][a-z0-9-]{0,63}\\z")]
    private static partial Regex IdShape();

    [GeneratedRegex("^[0-9a-f]{64}\\z")]
    private static partial Regex HashShape();

    [GeneratedRegex("^([0-9]{1,3})d\\z")]
    private static partial Regex DaysShape();

    [GeneratedRegex("^([0-9]{1,5})([hd])\\z")]
    private static partial Regex QuietShape();
}
