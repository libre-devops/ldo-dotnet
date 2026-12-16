namespace LibreDevOps.Ldo.Core.Words;

/// <summary>A named value that fills a place in a piece of text.</summary>
/// <param name="Name">The place's name, as the template writes it between braces.</param>
/// <param name="Value">What goes there.</param>
public readonly record struct TextValue(string Name, object? Value);
