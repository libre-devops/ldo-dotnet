namespace LibreDevOps.Ldo.Core.Words;

/// <summary>A text entry with the values that fill it: what an error carries.</summary>
/// <param name="Entry">The text.</param>
/// <param name="Values">The values for its places.</param>
public sealed record Phrase(TextEntry Entry, IReadOnlyList<TextValue> Values)
{
    /// <summary>The entry's id. Code and tests compare this, never the sentence.</summary>
    public string Code => Entry.Id;

    /// <summary>Gives the filled text.</summary>
    /// <returns>The sentence as a person reads it.</returns>
    public override string ToString() => Entry.Format([.. Values]);
}
