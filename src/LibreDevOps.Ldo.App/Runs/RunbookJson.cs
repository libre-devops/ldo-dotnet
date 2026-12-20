using System.Buffers;
using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using LibreDevOps.Ldo.Atlassian.Jira;
using LibreDevOps.Ldo.Core.Apis;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.MicrosoftCloud.Cases;
using LibreDevOps.Ldo.MicrosoftCloud.Defender;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.Incidents;
using LibreDevOps.Ldo.MicrosoftCloud.Pim;

namespace LibreDevOps.Ldo.App.Runs;

/// <summary>
/// Runbooks written as the settings file's <c>runbooks</c> table, the same keys a team writes by
/// hand: the person's own file, and the code behind a runbook to paste into a team's file.
/// </summary>
public static class RunbookJson
{
    // KQL is full of quotes and angle brackets: written as ' and > the code could not be
    // read. The file is read by this app and by people, and never put in a web page.
    private static readonly JsonWriterOptions Options = new() { Indented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>The runbooks as a settings file holding only them.</summary>
    /// <param name="runbooks">The runbooks.</param>
    /// <param name="version">Whether to say the file's version, as the person's own file does.</param>
    /// <param name="copiedFrom">Whether to write the team runbook each was copied from, as the person's own file alone does: never in the code the builder shows, nor in a file it exports.</param>
    /// <returns>The JSON.</returns>
    public static string Write(IEnumerable<RunbookSettings> runbooks, bool version = false, bool copiedFrom = false)
    {
        ArgumentNullException.ThrowIfNull(runbooks);
        ArrayBufferWriter<byte> buffer = new();
        using (Utf8JsonWriter json = new(buffer, Options))
        {
            json.WriteStartObject();
            if (version)
            {
                json.WriteNumber("version", 1);
            }

            json.WriteStartObject(RunbookSettings.Section);
            foreach (RunbookSettings runbook in runbooks)
            {
                Runbook(json, runbook, copiedFrom);
            }

            json.WriteEndObject();
            json.WriteEndObject();
        }

        return Encoding.UTF8.GetString(buffer.WrittenSpan) + "\n";
    }

    /// <summary>A step's kind, as the settings file names it.</summary>
    /// <param name="step">The step.</param>
    /// <returns>Its kind.</returns>
    public static string KindOf(StepSettings step) => step switch
    {
        SignInStepSettings => "sign-in",
        PimStepSettings => "pim",
        PimReadStepSettings => "pim-read",
        HuntStepSettings => "hunt",
        IncidentsStepSettings => "incidents",
        AlertsStepSettings => "alerts",
        DevicesStepSettings => "devices",
        ExpiryStepSettings => "expiry",
        ApprovalsStepSettings => "approvals",
        IngestionStepSettings => "ingestion",
        DefenderForCloudStepSettings => "defender-for-cloud",
        CasesStepSettings => "cases",
        PivotStepSettings => "pivot",
        DeviceChecksStepSettings => "device-checks",
        IncidentReadStepSettings => "incident",
        DetectionsStepSettings => "detections",
        ConditionalAccessStepSettings => "conditional-access",
        HttpStepSettings => "http",
        ManualStepSettings => "manual",
        JiraCheckStepSettings => "jira-check",
        JiraStepSettings => "jira",
        JiraIssueStepSettings => "jira-issue",
        _ => throw new ArgumentException($"The step {step.Basics.Id} is of a kind the settings file does not know.", nameof(step)),
    };

    /// <summary>An area, as the settings file names it.</summary>
    /// <param name="area">The area.</param>
    /// <returns>Its name.</returns>
    public static string AreaName(PimArea area) => area switch
    {
        PimArea.Entra => "entra",
        PimArea.Groups => "groups",
        PimArea.Azure or _ => "azure",
    };

    /// <summary>What a check expects, as the settings file names it, or null for anything.</summary>
    /// <param name="expect">What it expects.</param>
    /// <returns>Its name.</returns>
    public static string? ExpectName(HuntExpect expect) => expect switch
    {
        HuntExpect.NoRows => "none",
        HuntExpect.SomeRows => "some",
        HuntExpect.Anything or _ => null,
    };

    /// <summary>Whose incidents a check reads, as the settings file names it, or null for anyone's.</summary>
    /// <param name="owner">Whose.</param>
    /// <returns>Its name.</returns>
    public static string? OwnerName(IncidentOwner owner) => owner switch
    {
        IncidentOwner.Unassigned => "unassigned",
        IncidentOwner.Me => "me",
        IncidentOwner.Anyone or _ => null,
    };

    private static void Runbook(Utf8JsonWriter json, RunbookSettings runbook, bool copiedFrom)
    {
        json.WriteStartObject(runbook.Id);
        json.WriteString("name", runbook.Name);
        Optional(json, "purpose", runbook.Purpose);
        if (copiedFrom && runbook.CopiedFrom is { } copied)
        {
            json.WriteStartObject("copied_from");
            json.WriteString("id", copied.Id);
            json.WriteString("name", copied.Name);
            json.WriteString("hash", copied.Hash);
            json.WriteEndObject();
        }

        if (runbook.Inputs is { Count: > 0 } inputs)
        {
            json.WriteStartArray("inputs");
            foreach (RunInput input in inputs)
            {
                json.WriteStartObject();
                json.WriteString("as", input.Name);
                json.WriteString("kind", RunbookSettings.InputKindName(input.Kind));
                if (input.Optional)
                {
                    json.WriteBoolean("optional", true);
                }

                json.WriteEndObject();
            }

            json.WriteEndArray();
        }

        json.WriteStartArray("steps");
        foreach (StepSettings step in runbook.Steps)
        {
            Step(json, step);
        }

        json.WriteEndArray();
        json.WriteEndObject();
    }

    // One step as step, several as steps, and every step it waits for as neither.
    private static void OnlyIf(Utf8JsonWriter json, StepCondition condition)
    {
        json.WriteStartObject("only_if");
        if (condition.StepIds.Count == 1)
        {
            json.WriteString("step", condition.StepIds[0]);
        }
        else if (condition.StepIds.Count > 1)
        {
            Lines(json, "steps", condition.StepIds);
        }

        switch (condition.Test)
        {
            case StepTest.FoundSome:
                json.WriteString("found", "some");
                break;
            case StepTest.FoundNone:
                json.WriteString("found", "none");
                break;
            case StepTest.NeedsLook:
                json.WriteBoolean("needs_look", true);
                break;
            case StepTest.LooksFine:
            default:
                json.WriteBoolean("needs_look", false);
                break;
        }

        json.WriteEndObject();
    }

    private static void Step(Utf8JsonWriter json, StepSettings step)
    {
        StepBasics basics = step.Basics;
        json.WriteStartObject();
        json.WriteString("id", basics.Id);
        json.WriteString("kind", KindOf(step));
        Optional(json, "name", basics.Name);
        Optional(json, "purpose", basics.Purpose);
        if (basics.After.Count > 0 && step is not SignInStepSettings)
        {
            Lines(json, "after", basics.After);
        }

        if (basics.OnlyIf is { } condition)
        {
            OnlyIf(json, condition);
        }

        switch (step)
        {
            case SignInStepSettings signIn:
                Optional(json, "profile", signIn.Profile);
                break;
            case PimStepSettings pim:
                Pim(json, pim.Role);
                break;
            case HuntStepSettings hunt:
                Query(json, hunt.Query);
                json.WriteString("window", HuntWindows.Name(hunt.Window));
                Optional(json, "expect", ExpectName(hunt.Expect));
                Optional(json, "workspace", hunt.Workspace?.Value);
                if (hunt.Uses is { Count: > 0 } uses)
                {
                    json.WriteStartArray("use");
                    foreach (HuntUse use in uses)
                    {
                        json.WriteStartObject();
                        json.WriteString("step", use.Step);
                        json.WriteString("column", use.Column);
                        json.WriteString("as", use.Name);
                        json.WriteEndObject();
                    }

                    json.WriteEndArray();
                }

                break;
            case IncidentsStepSettings incidents:
                json.WriteString("window", incidents.AnyTime ? "any" : HuntWindows.Name(incidents.Window));
                Optional(json, "severity", incidents.Severity);
                json.WriteString("status", incidents.OpenOnly ? "open" : "any");
                Optional(json, "expect", ExpectName(incidents.Expect));

                // A step with none of these keys reads as before they were there, and is written so.
                Optional(json, "owner", OwnerName(incidents.Owner));
                if (incidents.ByUpdated && !incidents.AnyTime)
                {
                    json.WriteString("by", "updated");
                }

                if (incidents.Sources.Count > 0)
                {
                    Lines(json, "sources", incidents.Sources);
                }

                break;
            case AlertsStepSettings alerts:
                json.WriteString("window", HuntWindows.Name(alerts.Window));
                Optional(json, "severity", alerts.Severity);
                json.WriteString("status", alerts.OpenOnly ? "open" : "any");
                Optional(json, "expect", ExpectName(alerts.Expect));

                // Defender for Endpoint's alone, the default, is written as a step from before there was a choice.
                Optional(json, "source", alerts.Source == AlertSource.All ? "all" : null);
                break;
            case DevicesStepSettings devices:
                json.WriteString("older_than", $"{devices.Days.ToString(CultureInfo.InvariantCulture)}d");
                Optional(json, "expect", ExpectName(devices.Expect));
                break;
            case ExpiryStepSettings expiry:
                json.WriteString("within", $"{expiry.Days.ToString(CultureInfo.InvariantCulture)}d");
                if (expiry.ServicePrincipals)
                {
                    json.WriteBoolean("service_principals", true);
                }

                break;
            case DefenderForCloudStepSettings cloud:
                json.WriteString("severity", cloud.Severity);
                break;
            case CasesStepSettings cases:
                json.WriteString("show", cases.Show switch
                {
                    CaseFilter.Unassigned => "unassigned",
                    CaseFilter.AllOpen => "open",
                    CaseFilter.Overdue or _ => "sla",
                });
                break;
            case PivotStepSettings pivot:
                json.WriteString("type", pivot.Type switch
                {
                    PivotKind.Hash => "hash",
                    PivotKind.User => "user",
                    PivotKind.Ip or _ => "ip",
                });
                Optional(json, "indicators", pivot.Input is { } input ? RunText.Placeholder(input) : null);
                json.WriteString("window", HuntWindows.Name(pivot.Window));
                Uses(json, pivot.Uses);
                break;
            case DeviceChecksStepSettings check:
                if (check.Devices is { Count: > 0 } named)
                {
                    Lines(json, "devices", named);
                }

                if (check.Checks is { Count: > 0 } checks)
                {
                    Lines(json, "checks", checks);
                }

                Uses(json, check.Uses);
                break;
            case IncidentReadStepSettings read:
                json.WriteString("incident", RunText.Placeholder(read.Input));
                break;
            case DetectionsStepSettings detections:
                json.WriteString("status", detections.Status);
                break;
            case ConditionalAccessStepSettings access:
                json.WriteString("window", HuntWindows.Name(access.Window));
                json.WriteString("state", access.State);
                break;
            case HttpStepSettings http:
                json.WriteString("api", http.Api);
                json.WriteString("path", http.Path);
                if (http.Query is { Count: > 0 } query)
                {
                    json.WriteStartObject("query");
                    foreach ((string name, string value) in query)
                    {
                        json.WriteString(name, value);
                    }

                    json.WriteEndObject();
                }

                Optional(json, "rows", http.Rows);
                if (http.Columns is { Count: > 0 } columns)
                {
                    Lines(json, "columns", columns);
                }

                Optional(json, "expect", ApiExpects.Name(http.Expect));
                break;
            case IngestionStepSettings ingestion:
                Optional(json, "workspace", ingestion.Workspace?.Value);
                json.WriteString("window", $"{ingestion.Days.ToString(CultureInfo.InvariantCulture)}d");
                json.WriteString("quiet_after", $"{ingestion.QuietHours.ToString(CultureInfo.InvariantCulture)}h");
                break;
            case ManualStepSettings manual:
                Written(json, "instructions", manual.Instructions);
                Optional(json, "link", manual.Link?.AbsoluteUri);
                break;
            case JiraStepSettings jira:
                json.WriteString("issue", jira.Issue);
                Written(json, "comment", jira.Comment);
                if (!jira.Results)
                {
                    json.WriteBoolean("results", false);
                }

                break;
            case JiraIssueStepSettings raise:
                json.WriteString("project", raise.Project);
                if (raise.Type != JiraIssueStepSettings.DefaultType)
                {
                    json.WriteString("type", raise.Type);
                }

                Optional(json, "summary", raise.Summary);
                Written(json, "description", raise.Description);
                if (!raise.Results)
                {
                    json.WriteBoolean("results", false);
                }

                if (raise.Once == JiraOnce.WhileOpen)
                {
                    json.WriteString("once", "open");
                }

                Optional(json, "priority", raise.Priority);
                Optional(json, "assignee", raise.Assignee);
                Optional(json, "assignee_name", raise.AssigneeName);
                if (raise.Labels is { Count: > 0 } labels)
                {
                    json.WriteStartArray("labels");
                    foreach (string label in labels)
                    {
                        json.WriteStringValue(label);
                    }

                    json.WriteEndArray();
                }

                break;
            default:
                break;
        }

        json.WriteEndObject();
    }

    private static void Pim(Utf8JsonWriter json, PimStepRole role)
    {
        json.WriteString("area", AreaName(role.Area));
        json.WriteString("role", role.Role);
        Optional(json, "scope", role.Scope);
        json.WriteString("reason", role.Reason);
        Optional(json, "duration", role.Duration);
        Optional(json, "ticket", role.Ticket);
        Optional(json, "ticket_system", role.TicketSystem);
    }

    // A query of more than one line is written a line to an item, as a person would write it.
    private static void Query(Utf8JsonWriter json, string query)
    {
        string[] lines = query.ReplaceLineEndings("\n").Split('\n');
        if (lines.Length == 1)
        {
            json.WriteString("query", query);
        }
        else
        {
            Lines(json, "query", lines);
        }
    }

    // A Jira step's own text, or a manual check's instructions, as a query is: one string for a line, else a line to an item.
    private static void Written(Utf8JsonWriter json, string key, string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        string[] lines = text.ReplaceLineEndings("\n").Split('\n');
        if (lines.Length == 1)
        {
            json.WriteString(key, text);
        }
        else
        {
            Lines(json, key, lines);
        }
    }

    private static void Lines(Utf8JsonWriter json, string key, IEnumerable<string> lines)
    {
        json.WriteStartArray(key);
        foreach (string line in lines)
        {
            json.WriteStringValue(line);
        }

        json.WriteEndArray();
    }

    // A pivot's or a device check's columns of earlier steps, as a hunt's are written.
    private static void Uses(Utf8JsonWriter json, IReadOnlyList<HuntUse>? uses)
    {
        if (uses is not { Count: > 0 })
        {
            return;
        }

        json.WriteStartArray("use");
        foreach (HuntUse use in uses)
        {
            json.WriteStartObject();
            json.WriteString("step", use.Step);
            json.WriteString("column", use.Column);
            json.WriteString("as", use.Name);
            json.WriteEndObject();
        }

        json.WriteEndArray();
    }

    private static void Optional(Utf8JsonWriter json, string key, string? value)
    {
        if (!string.IsNullOrEmpty(value))
        {
            json.WriteString(key, value);
        }
    }
}
