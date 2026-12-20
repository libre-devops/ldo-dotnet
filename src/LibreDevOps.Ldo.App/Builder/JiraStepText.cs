using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Atlassian.Jira;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Builder;

/// <summary>What the two Jira steps' cards share of a person's own text: its placeholders, what stops a save, and the text as the file keeps it.</summary>
internal static class JiraStepText
{
    /// <summary>The placeholders a runbook's text can use, as the line under a text box says them.</summary>
    /// <param name="inputs">The names of the runbook's inputs.</param>
    /// <returns>The line.</returns>
    public static string Placeholders(IReadOnlyList<string> inputs) =>
        AppTexts.BuilderJiraPlaceholders.Format(new TextValue("names", Known(inputs)));

    /// <summary>What stops a save in a text as written: a placeholder the runbook doesn't have; null when there is none.</summary>
    /// <param name="number">The step's number.</param>
    /// <param name="field">The text's label.</param>
    /// <param name="text">The text.</param>
    /// <param name="inputs">The names of the runbook's inputs.</param>
    /// <returns>The problem, or null.</returns>
    public static string? Unknown(int number, TextEntry field, string text, IReadOnlyList<string> inputs) =>
        RunText.Unknown(text, inputs) is [string name, ..]
            ? AppTexts.BuilderProblemPlaceholder.Format(new TextValue("number", number), new TextValue("field", field.Format()), new TextValue("placeholder", RunText.Placeholder(name)), new TextValue("names", Known(inputs)))
            : null;

    /// <summary>What stops a save in a description or a comment: too long, or a control character; null when there is none.</summary>
    /// <param name="number">The step's number.</param>
    /// <param name="field">The text's label.</param>
    /// <param name="text">The text.</param>
    /// <returns>The problem, or null.</returns>
    public static string? Shape(int number, TextEntry field, string text) => JiraWriting.IsText(text)
        ? null
        : AppTexts.BuilderProblemText.Format(new TextValue("number", number), new TextValue("field", field.Format()));

    /// <summary>A description or a comment as the file keeps it: its line breaks made \n, or null when it holds nothing but spaces.</summary>
    /// <param name="text">The text as typed.</param>
    /// <returns>The text, or null.</returns>
    public static string? Kept(string text) => string.IsNullOrWhiteSpace(text) ? null : text.ReplaceLineEndings("\n");

    private static string Known(IReadOnlyList<string> inputs) => string.Join(", ", RunText.Known(inputs).Select(RunText.Placeholder));
}
