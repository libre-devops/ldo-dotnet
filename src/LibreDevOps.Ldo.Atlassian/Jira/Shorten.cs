namespace LibreDevOps.Ldo.Atlassian.Jira;

/// <summary>
/// Text cut to a length Jira takes: whole when it fits, else its start with "..." after it, so that a
/// reader can see it was cut. The same text always gives the same result.
/// </summary>
internal static class Shorten
{
    /// <summary>What ends a text that was cut: three full stops, not the single ellipsis character.</summary>
    public const string Mark = "...";

    /// <summary>The text whole when it has at most <paramref name="most" /> characters, else its start and <see cref="Mark" />, at most that many in all.</summary>
    /// <param name="text">The text.</param>
    /// <param name="most">The most characters it may have: at least as many as the mark when it has more.</param>
    /// <returns>The text, whole or cut.</returns>
    public static string To(string text, int most)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (text.Length <= most)
        {
            return text;
        }

        int keep = most - Mark.Length;

        // A character outside the Basic Multilingual Plane is two UTF-16 units: cutting between them
        // would leave half a character, which JSON can't carry.
        if (keep > 0 && char.IsHighSurrogate(text[keep - 1]))
        {
            keep--;
        }

        return text[..keep].TrimEnd() + Mark;
    }
}
