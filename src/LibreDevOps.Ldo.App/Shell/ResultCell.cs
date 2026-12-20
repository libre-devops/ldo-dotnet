namespace LibreDevOps.Ldo.App.Shell;

/// <summary>A cell as drawn: its text, its column's width, and which column it is in.</summary>
/// <param name="Text">The text, as the service gave it: what a filter, a copy or a save takes.</param>
/// <param name="Width">The column's width, in pixels.</param>
/// <param name="Column">Which column it is in, counting from 0.</param>
public sealed record ResultCell(string Text, double Width, int Column)
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => Shown;

    /// <summary>The text as drawn: a time in UTC in the time zone chosen for times, anything else as it is.</summary>
    public string Shown { get; init; } = Text;

    /// <summary>What a screen reader says for it when it has the focus: its column's name and the text as drawn.</summary>
    public string Spoken { get; init; } = Text;

    /// <summary>The page its row leads to, as the step built it, or null; never taken from a cell's text.</summary>
    public Uri? Link { get; init; }
}
