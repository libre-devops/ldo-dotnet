namespace LibreDevOps.Ldo.MicrosoftCloud.Kql;

/// <summary>One piece of a KQL query, by where it sits in the text.</summary>
/// <param name="Kind">What the piece is.</param>
/// <param name="Start">The index of its first character.</param>
/// <param name="Length">How many characters it has.</param>
public readonly record struct KqlToken(KqlTokenKind Kind, int Start, int Length);
