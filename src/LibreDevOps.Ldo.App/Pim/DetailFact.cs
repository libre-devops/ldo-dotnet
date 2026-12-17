using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Pim;

/// <summary>One line of the details panel: a label and what it holds.</summary>
/// <param name="Label">The label.</param>
/// <param name="Value">What it holds, or a dash.</param>
public sealed record DetailFact(string Label, string Value)
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => AppTexts.SpokenFact.Format(new TextValue("label", Label), new TextValue("value", Value));
}
