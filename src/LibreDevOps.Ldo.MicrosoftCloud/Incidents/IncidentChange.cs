using LibreDevOps.Ldo.Core.Changes;

namespace LibreDevOps.Ldo.MicrosoftCloud.Incidents;

/// <summary>
/// A row in a plan for an incident: the incident as read, and only what would change on it, sent
/// as one request. An incident whose fields change and that gets a comment has two rows, the
/// fields first, so a refused change leaves the comment unsent. Each field is null when it is
/// already as asked, or was not asked.
/// </summary>
public sealed record IncidentChange : PlannedChange
{
    /// <summary>The incident as read.</summary>
    public required Incident Incident { get; init; }

    /// <summary>Whether the row adds a comment, rather than changing fields.</summary>
    public bool IsComment => Comment is not null;

    /// <summary>The owner it would be given, empty for nobody.</summary>
    public string? Owner { get; init; }

    /// <summary>The status it would be given.</summary>
    public string? Status { get; init; }

    /// <summary>The classification it would be given, always with a determination.</summary>
    public string? Classification { get; init; }

    /// <summary>The determination it would be given.</summary>
    public string? Determination { get; init; }

    /// <summary>Why it was resolved, as it would be recorded.</summary>
    public string? ResolvingComment { get; init; }

    /// <summary>Its custom tags, whole, as they would be.</summary>
    public IReadOnlyList<string>? Tags { get; init; }

    /// <summary>The comment the row would add; null on a row that changes fields.</summary>
    public string? Comment { get; init; }

    /// <summary>Whether any field would change, so a PATCH would be sent.</summary>
    public bool ChangesFields => Owner is not null || Status is not null || Classification is not null || ResolvingComment is not null || Tags is not null;
}
