namespace LibreDevOps.Ldo.Core.Words;

/// <summary>What a piece of text is for.</summary>
public enum TextKind
{
    /// <summary>A sentence a person reads.</summary>
    Sentence,

    /// <summary>A short label, kept in lower case and drawn in the fixed-width face.</summary>
    Label,

    /// <summary>A line that is there for its look, such as a prompt. A screen reader skips it.</summary>
    Decoration,
}
