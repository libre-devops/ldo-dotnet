namespace LibreDevOps.Ldo.Atlassian.Jira;

/// <summary>
/// A document a Jira step would send, as a preview shows it on the step's panel: read from the very
/// blocks that would be sent, never written out again beside them. A heading or a paragraph is a
/// line of its own, and a table is a line for each of its rows, each value named by its column as
/// the Hunting page's comment lists rows (<see cref="JiraRows.Line" />).
/// </summary>
public static class JiraDrafts
{
    /// <summary>The document as a preview shows it.</summary>
    /// <param name="document">The document, as it would be sent.</param>
    /// <returns>Its lines, joined by line breaks; empty for a document with nothing in it.</returns>
    public static string Text(AdfDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        return string.Join('\n', document.Blocks.SelectMany(Lines));
    }

    private static IEnumerable<string> Lines(AdfBlock block) => block switch
    {
        AdfHeading heading => [heading.Text],
        AdfParagraph paragraph => [paragraph.Text],
        AdfTable table => table.Rows.Select(row => JiraRows.Line(table.Columns, row)),
        _ => [],
    };
}
