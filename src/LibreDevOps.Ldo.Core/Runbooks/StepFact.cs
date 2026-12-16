using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Core.Runbooks;

/// <summary>One thing worth showing about a step: what it will send, or what came back.</summary>
/// <param name="Label">What the value is, such as role or query.</param>
/// <param name="Value">The value, as text.</param>
/// <param name="IsCode">Whether the value is code (a query), to be shown as such.</param>
public sealed record StepFact(Phrase Label, string Value, bool IsCode = false);
