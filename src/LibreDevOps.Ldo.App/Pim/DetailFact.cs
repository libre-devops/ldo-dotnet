namespace LibreDevOps.Ldo.App.Pim;

/// <summary>One line of the details panel: a label and what it holds.</summary>
/// <param name="Label">The label.</param>
/// <param name="Value">What it holds, or a dash.</param>
public sealed record DetailFact(string Label, string Value);
