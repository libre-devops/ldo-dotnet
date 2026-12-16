using System.Text.Json;
using LibreDevOps.Ldo.Core.Fields;

namespace LibreDevOps.Ldo.MicrosoftCloud.Cases;

/// <summary>A task on a case.</summary>
/// <param name="Id">Its ID.</param>
/// <param name="Title">Its title.</param>
/// <param name="Status">How it stands: new, inProgress, failed, partiallyCompleted, skipped, completed or notSet.</param>
/// <param name="Priority">Its priority: veryLow to critical, or notSet.</param>
/// <param name="Category">What kind of work: triage, contain, investigate, remediate, prevent or uncategorized.</param>
/// <param name="AssignedTo">Who it is assigned to.</param>
/// <param name="Due">When it is due.</param>
/// <param name="Description">What it asks.</param>
/// <param name="ClosingNotes">What was said when it was closed.</param>
/// <param name="Created">When it was made.</param>
/// <param name="CreatedBy">Who made it.</param>
public sealed record CaseTask(
    string Id,
    string Title,
    string Status,
    string Priority,
    string Category,
    string AssignedTo,
    DateTimeOffset? Due,
    string Description,
    string ClosingNotes,
    DateTimeOffset? Created,
    string CreatedBy)
{
    /// <summary>Whether it is finished, one way or another.</summary>
    public bool IsDone => Status is "completed" or "skipped" or "failed" or "partiallyCompleted";

    /// <summary>Reads a task as Graph sends it.</summary>
    /// <param name="item">The task's JSON.</param>
    /// <returns>The task.</returns>
    public static CaseTask Read(JsonElement item) => new(
        JsonFields.Text(item, "id"),
        JsonFields.Text(item, "displayName"),
        JsonFields.Text(item, "status"),
        JsonFields.Text(item, "priority"),
        JsonFields.Text(item, "category"),
        JsonFields.Text(item, "assignedTo"),
        JsonFields.When(item, "dueDateTime"),
        JsonFields.Text(item, "description"),
        JsonFields.Text(item, "closingNotes"),
        JsonFields.When(item, "createdDateTime"),
        JsonFields.Text(item, "createdBy"));
}

/// <summary>Which kind of activity: a comment someone wrote, or the audit log's record of a change.</summary>
public enum CaseActivityKind
{
    /// <summary>A kind this does not know.</summary>
    Other,

    /// <summary>A comment.</summary>
    Comment,

    /// <summary>The audit log's record of a change.</summary>
    AuditLog,
}

/// <summary>Something that happened on a case: a comment, or a change the audit log records.</summary>
/// <param name="Id">Its ID.</param>
/// <param name="Kind">Which kind.</param>
/// <param name="Message">A comment's words.</param>
/// <param name="Action">What the audit log says was done: create, update, delete, link, unlink, upload or download.</param>
/// <param name="Created">When.</param>
/// <param name="CreatedBy">Who.</param>
public sealed record CaseActivity(string Id, CaseActivityKind Kind, string Message, string Action, DateTimeOffset? Created, string CreatedBy)
{
    private const string Namespace = "#microsoft.graph.security.caseManagement.";

    /// <summary>Reads an activity as Graph sends it.</summary>
    /// <param name="item">The activity's JSON.</param>
    /// <returns>The activity.</returns>
    public static CaseActivity Read(JsonElement item) => new(
        JsonFields.Text(item, "id"),
        JsonFields.Text(item, "@odata.type") switch
        {
            Namespace + "comment" => CaseActivityKind.Comment,
            Namespace + "auditLog" => CaseActivityKind.AuditLog,
            _ => CaseActivityKind.Other,
        },
        JsonFields.Text(item, "message"),
        JsonFields.Text(item, "action"),
        JsonFields.When(item, "createdDateTime"),
        JsonFields.Text(item, "createdBy"));
}
