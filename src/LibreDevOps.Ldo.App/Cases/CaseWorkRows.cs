using System.Globalization;
using System.Text;
using LibreDevOps.Ldo.App.Approvals;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Cases;

namespace LibreDevOps.Ldo.App.Cases;

/// <summary>A task on the case chosen.</summary>
/// <param name="task">The task.</param>
/// <param name="zone">The person's time zone, for when it is due.</param>
public sealed class CaseTaskRowViewModel(CaseTask task, TimeZoneInfo zone)
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => Title;

    /// <summary>The task.</summary>
    public CaseTask Task { get; } = task;

    /// <summary>Its title.</summary>
    public string Title => Task.Title;

    /// <summary>How it stands, in words.</summary>
    public string StatusText => CaseWords.Spoken(Task.Status);

    /// <summary>Whether it is finished.</summary>
    public bool IsDone => Task.IsDone;

    /// <summary>What kind of work, its priority, who has it and when it is due, on one line.</summary>
    public string Subline => string.Join(
        "  ·  ",
        new[]
        {
            CaseWords.Spoken(Task.Category),
            CaseWords.Spoken(Task.Priority),
            Task.AssignedTo,
            Task.Due is { } due ? TimeZoneInfo.ConvertTime(due, zone).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) : string.Empty,
        }.Where(part => part.Length > 0 && part != "-"));

    /// <summary>What it asks, and what was said when it closed.</summary>
    public string Detail => string.Join(' ', new[] { Task.Description, Task.ClosingNotes }.Where(part => part.Length > 0));
}

/// <summary>Something that happened on the case chosen.</summary>
/// <param name="activity">The activity.</param>
/// <param name="now">The time now, for how long ago.</param>
public sealed class CaseActivityRowViewModel(CaseActivity activity, DateTimeOffset now)
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => AppTexts.SpokenFact.Format(new TextValue("label", Who), new TextValue("value", Text));

    /// <summary>The activity.</summary>
    public CaseActivity Activity { get; } = activity;

    /// <summary>Whether it is a comment.</summary>
    public bool IsComment => Activity.Kind == CaseActivityKind.Comment;

    /// <summary>Who.</summary>
    public string Who => Activity.CreatedBy.Length > 0 ? Activity.CreatedBy : "-";

    /// <summary>How long ago.</summary>
    public string WhenText { get; } = ApprovalRowViewModel.Ago(activity.Created, now);

    /// <summary>A comment's words, or what the audit log says was done.</summary>
    public string Text => IsComment ? Activity.Message : AppTexts.CasesAudit.Format(new TextValue("who", Who), new TextValue("action", CaseWords.Spoken(Activity.Action)));
}

/// <summary>Graph's names for statuses and the like, as words.</summary>
internal static class CaseWords
{
    /// <summary>"inProgress" as "In progress"; empty and notSet as a dash.</summary>
    /// <param name="value">Graph's name.</param>
    /// <returns>The words.</returns>
    public static string Spoken(string value)
    {
        if (value.Length == 0 || value == "notSet")
        {
            return "-";
        }

        StringBuilder words = new(value.Length + 4);
        foreach (char letter in value)
        {
            if (char.IsAsciiLetterUpper(letter) && words.Length > 0)
            {
                words.Append(' ').Append((char)(letter + ('a' - 'A')));
            }
            else
            {
                words.Append(words.Length == 0 ? char.ToUpperInvariant(letter) : letter);
            }
        }

        return words.ToString();
    }
}
