using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Runs;

/// <summary>One line of a step's detail: a label and its value, which may lead to a page.</summary>
/// <param name="fact">The fact.</param>
public sealed class StepFactViewModel(StepFact fact)
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => AppTexts.SpokenFact.Format(new TextValue("label", Label), new TextValue("value", Value));

    /// <summary>What the value is.</summary>
    public string Label { get; } = fact.Label.ToString();

    /// <summary>The value.</summary>
    public string Value { get; } = fact.Value;

    /// <summary>Whether the value is code, to be shown as such.</summary>
    public bool IsCode { get; } = fact.IsCode;

    /// <summary>The page the fact leads to, as the step built it, such as a Jira issue's; null for a fact that is only words.</summary>
    public Uri? Link { get; } = fact.Link is { } link && StepLinks.IsSafe(link) ? link : null;

    /// <summary>Whether the fact leads to a page, drawn as a button that opens it.</summary>
    public bool HasLink => Link is not null;

    /// <summary>What the link opens, such as OPS-123, for its button and for a message that it could not be opened.</summary>
    public string LinkTarget { get; } = fact.LinkName ?? fact.Value;

    /// <summary>The words on the button that opens the link, such as Open OPS-123; empty when there is none.</summary>
    public string LinkText => HasLink ? AppTexts.ResultsOpenLink.Format(new TextValue("name", LinkTarget)) : string.Empty;

    /// <summary>What a screen reader calls that button: its words, and that it opens the browser.</summary>
    public string LinkName => HasLink ? AppTexts.ResultsLeaves.Format(new TextValue("action", LinkText)) : string.Empty;
}
