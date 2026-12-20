using LibreDevOps.Ldo.Atlassian.Words;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Atlassian.Jira;

/// <summary>
/// What a runbook can put on an issue type's create screen, from the fields Jira gives for it: the
/// one place the plan at run time and the builder both ask, so they never disagree. A runbook sets
/// the project, the issue type, the summary, the description, the labels, the priority and the
/// assignee; any other field the type requires without a default stops it creating the issue.
/// </summary>
public sealed class JiraCreateScreen
{
    /// <summary>The fields a runbook's step sets, by their ids.</summary>
    public static IReadOnlyList<string> Settable { get; } = ["project", "issuetype", "summary", "description", "labels", "priority", "assignee"];

    private readonly JiraField? priority;
    private readonly JiraField? assignee;
    private readonly JiraField? description;

    /// <summary>Reads what the fields say.</summary>
    /// <param name="fields">The type's fields, as <see cref="JiraClient.CreateFieldsAsync" /> gives them.</param>
    public JiraCreateScreen(IReadOnlyList<JiraField> fields)
    {
        ArgumentNullException.ThrowIfNull(fields);
        Fields = fields;
        priority = Field("priority");
        assignee = Field("assignee");
        description = Field("description");
        TakesLabels = Field("labels") is not null;
        Unsettable = [.. fields.Where(field => field.Needed && !Settable.Contains(field.Id, StringComparer.Ordinal)).Select(field => field.Name.Length > 0 ? field.Name : field.Id)];
    }

    /// <summary>Every field on the screen, as Jira gave them.</summary>
    public IReadOnlyList<JiraField> Fields { get; }

    /// <summary>Whether the type takes a priority.</summary>
    public bool TakesPriority => priority is not null;

    /// <summary>The priorities it takes, in Jira's order; none when it takes none.</summary>
    public IReadOnlyList<JiraFieldValue> Priorities => priority?.Allowed ?? [];

    /// <summary>The priority Jira gives an issue that is sent without one, when it says; else null.</summary>
    public JiraFieldValue? DefaultPriority => priority?.Default;

    /// <summary>Whether the type takes an assignee.</summary>
    public bool TakesAssignee => assignee is not null;

    /// <summary>Whether the type takes a description.</summary>
    public bool TakesDescription => description is not null;

    /// <summary>Whether the type can't be created without a description.</summary>
    public bool RequiresDescription => description?.Needed == true;

    /// <summary>Whether the type takes labels, by which the app finds the issues it created.</summary>
    public bool TakesLabels { get; }

    /// <summary>The names of the fields the type requires, with no default, that a runbook can't set; none when there are none.</summary>
    public IReadOnlyList<string> Unsettable { get; }

    /// <summary>A priority the type takes, by its name, whatever its case.</summary>
    /// <param name="name">The name.</param>
    /// <returns>The priority, or null when the type has none of that name.</returns>
    public JiraFieldValue? Priority(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return Priorities.FirstOrDefault(each => string.Equals(each.Name, name.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Why the type can't take an issue as a step asks for it, with what to do; null when it can.
    /// The plan throws it; the builder shows it on the step, so they say the same.
    /// </summary>
    /// <param name="project">The project's key.</param>
    /// <param name="type">The issue type's name.</param>
    /// <param name="priorityName">The priority asked for, or null for the project's default.</param>
    /// <param name="assigns">Whether the step asks for an assignee.</param>
    /// <param name="describes">Whether the issue has a description: the person's text or the check results.</param>
    /// <returns>The problem, or null.</returns>
    public ConfigException? Refuses(string project, string type, string? priorityName, bool assigns, bool describes)
    {
        // A screen with no fields says nothing about the type: an account that may not create issues
        // in the project can be given one. The create is left to say why, in Jira's own words.
        if (Fields.Count == 0)
        {
            return null;
        }

        TextValue[] where = [new("project", project), new("type", type)];
        if (Unsettable.Count > 0)
        {
            TextValue fields = new("fields", string.Join(", ", Unsettable));
            return new ConfigException(AtlassianTexts.RaiseUnsettable.With([.. where, fields]), AtlassianTexts.RaiseUnsettableHint.With(fields));
        }

        if (!TakesLabels)
        {
            return new ConfigException(AtlassianTexts.RaiseNoLabels.With(where), AtlassianTexts.RaiseNoLabelsHint.With());
        }

        if (priorityName is not null && !TakesPriority)
        {
            return new ConfigException(AtlassianTexts.RaiseNoPriority.With(where), AtlassianTexts.RaiseNoPriorityHint.With());
        }

        if (priorityName is not null && Priority(priorityName) is null)
        {
            return new ConfigException(
                AtlassianTexts.RaisePriorityMissing.With([.. where, new("priority", priorityName.Trim()), new("priorities", string.Join(", ", Priorities.Select(each => each.Name)))]),
                AtlassianTexts.RaisePriorityMissingHint.With());
        }

        if (assigns && !TakesAssignee)
        {
            return new ConfigException(AtlassianTexts.RaiseNoAssignee.With(where), AtlassianTexts.RaiseNoAssigneeHint.With());
        }

        if (describes && !TakesDescription)
        {
            return new ConfigException(AtlassianTexts.RaiseNoDescription.With(where), AtlassianTexts.RaiseNoDescriptionHint.With());
        }

        if (!describes && RequiresDescription)
        {
            return new ConfigException(AtlassianTexts.RaiseNeedsDescription.With(where), AtlassianTexts.RaiseNeedsDescriptionHint.With());
        }

        // A priority or an assignee the type requires with no default of its own, which the step leaves to it.
        JiraField? needed = priorityName is null && priority?.Needed == true ? priority
            : !assigns && assignee?.Needed == true ? assignee
            : null;
        if (needed is not null)
        {
            TextValue field = new("field", needed.Name.Length > 0 ? needed.Name : needed.Id);
            return new ConfigException(AtlassianTexts.RaiseNeeds.With([.. where, field]), AtlassianTexts.RaiseNeedsHint.With(field));
        }

        return null;
    }

    private JiraField? Field(string id) => Fields.FirstOrDefault(field => string.Equals(field.Id, id, StringComparison.Ordinal));
}
