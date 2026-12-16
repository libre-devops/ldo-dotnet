using LibreDevOps.Ldo.Core.Runbooks;

namespace LibreDevOps.Ldo.App.Runs;

/// <summary>One line of a step's detail: a label and its value.</summary>
/// <param name="fact">The fact.</param>
public sealed class StepFactViewModel(StepFact fact)
{
    /// <summary>What the value is.</summary>
    public string Label { get; } = fact.Label.ToString();

    /// <summary>The value.</summary>
    public string Value { get; } = fact.Value;

    /// <summary>Whether the value is code, to be shown as such.</summary>
    public bool IsCode { get; } = fact.IsCode;
}
