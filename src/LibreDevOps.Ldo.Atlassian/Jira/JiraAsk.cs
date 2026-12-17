using LibreDevOps.Ldo.Atlassian.Words;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Atlassian.Jira;

/// <summary>
/// What to make of some issues, as <c>ldo jira assign</c>, <c>transition</c>, <c>label</c> and
/// <c>comment</c> ask it. Each part left null or empty leaves that alone.
/// </summary>
public sealed record JiraAsk
{
    // The longest label Jira takes.
    private const int LabelLength = 255;

    /// <summary>Who gets them: the start of a name or an email, as Jira shows it; empty for nobody; null to leave it.</summary>
    public string? Assignee { get; init; }

    /// <summary>Whether they go to whoever the token is for.</summary>
    public bool AssigneeIsMe { get; init; }

    /// <summary>The status to move them to, by its name, or null to leave it.</summary>
    public string? Status { get; init; }

    /// <summary>The transition to take there, by its name, when more than one leads there.</summary>
    public string? Via { get; init; }

    /// <summary>Labels to give them.</summary>
    public IReadOnlyList<string> AddLabels { get; init; } = [];

    /// <summary>Labels to take away.</summary>
    public IReadOnlyList<string> RemoveLabels { get; init; } = [];

    /// <summary>A comment to add, as plain text, or null for none.</summary>
    public string? Comment { get; init; }

    /// <summary>What is wrong with the ask, or null when it is something Jira would take.</summary>
    /// <returns>The problem, or null.</returns>
    public Phrase? Problem()
    {
        if (Assignee is null && !AssigneeIsMe && Status is null && Via is null && AddLabels.Count == 0 && RemoveLabels.Count == 0 && Comment is null)
        {
            return AtlassianTexts.AskNothing.With();
        }

        if (AssigneeIsMe && Assignee is not null)
        {
            return AtlassianTexts.AskTwoAssignees.With();
        }

        if (Assignee is not null && HasControl(Assignee))
        {
            return AtlassianTexts.AskPerson.With();
        }

        if (Via is not null && Status is null)
        {
            return AtlassianTexts.AskViaAlone.With();
        }

        if (Status is not null && (Status.Trim().Length == 0 || HasControl(Status)))
        {
            return AtlassianTexts.AskStatus.With();
        }

        if (Via is not null && (Via.Trim().Length == 0 || HasControl(Via)))
        {
            return AtlassianTexts.AskVia.With();
        }

        if (AddLabels.Concat(RemoveLabels).FirstOrDefault(label => !IsLabel(label)) is { } bad)
        {
            return AtlassianTexts.AskLabel.With(new TextValue("label", bad));
        }

        if (Cleaned(AddLabels).Intersect(Cleaned(RemoveLabels), StringComparer.Ordinal).ToList() is { Count: > 0 } both)
        {
            return AtlassianTexts.AskLabelBoth.With(new TextValue("labels", string.Join(", ", both)));
        }

        if (Comment is not null)
        {
            IReadOnlyList<string> lines = AdfText.Lines(Comment);
            if (lines.Count == 0)
            {
                return AtlassianTexts.CommentEmpty.With();
            }

            if (lines.Any(line => line.Any(letter => char.IsControl(letter) && letter != '\t')))
            {
                return AtlassianTexts.CommentControl.With();
            }
        }

        return null;
    }

    /// <summary>The ask as it is planned: its text trimmed, each label once, and the comment as it is sent.</summary>
    /// <returns>The ask, cleaned.</returns>
    /// <exception cref="ArgumentException">It has a problem: check it with <see cref="Problem"/> first.</exception>
    internal JiraAsk Clean() => Problem() is null
        ? this with
        {
            Assignee = Assignee?.Trim(),
            Status = Status?.Trim(),
            Via = Via?.Trim(),
            AddLabels = Cleaned(AddLabels),
            RemoveLabels = Cleaned(RemoveLabels),
            Comment = Comment is null ? null : string.Join('\n', AdfText.Lines(Comment)),
        }
        : throw new ArgumentException("Check the ask with Problem before planning.");

    // A label is one word: trimmed, it has no spaces or control characters, and Jira's length at most.
    private static bool IsLabel(string label)
    {
        string text = label.Trim();
        return text.Length is > 0 and <= LabelLength && !text.Any(letter => char.IsWhiteSpace(letter) || char.IsControl(letter));
    }

    private static List<string> Cleaned(IEnumerable<string> labels) => [.. labels.Select(label => label.Trim()).Distinct(StringComparer.Ordinal)];

    private static bool HasControl(string text) => text.Any(char.IsControl);
}
