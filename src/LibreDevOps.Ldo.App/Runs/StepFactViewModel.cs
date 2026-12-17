using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Runs;

/// <summary>One line of a step's detail: a label and its value.</summary>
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
}
