namespace LibreDevOps.Ldo.Demo.Jira;

/// <summary>One of the made-up Jira site's issues, dated from now.</summary>
/// <param name="Key">Its key.</param>
/// <param name="Summary">Its summary.</param>
/// <param name="Status">Its status.</param>
/// <param name="Category">Its status's category key: new, indeterminate or done.</param>
/// <param name="Type">Its type.</param>
/// <param name="Priority">Its priority.</param>
/// <param name="Assignee">Who has it, or null.</param>
/// <param name="Reporter">Who reported it.</param>
/// <param name="Labels">Its labels.</param>
/// <param name="CreatedDaysAgo">How many days ago it was made.</param>
/// <param name="UpdatedHoursAgo">How many hours ago it last changed, until it is changed here.</param>
internal sealed record DemoIssue(
    string Key,
    string Summary,
    string Status,
    string Category,
    string Type,
    string Priority,
    string? Assignee,
    string Reporter,
    IReadOnlyList<string> Labels,
    int CreatedDaysAgo,
    int UpdatedHoursAgo)
{
    /// <summary>When it was changed here, which is its last change from then on; null until it is.</summary>
    public DateTimeOffset? ChangedAt { get; init; }

    /// <summary>The description it was raised with here, as Jira's adf document; null for none.</summary>
    public string? Description { get; init; }

    /// <summary>When it last changed.</summary>
    /// <param name="now">The time now.</param>
    /// <returns>The time.</returns>
    public DateTimeOffset Updated(DateTimeOffset now) => ChangedAt ?? now.AddHours(-UpdatedHoursAgo);
}
