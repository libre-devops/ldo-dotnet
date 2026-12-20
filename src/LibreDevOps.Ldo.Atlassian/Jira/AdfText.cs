using System.Text;
using System.Text.Json;
using LibreDevOps.Ldo.Core.Fields;

namespace LibreDevOps.Ldo.Atlassian.Jira;

/// <summary>
/// Atlassian Document Format, as far as plain text goes. Jira's REST API (v3) takes and gives a
/// comment as a document of nodes, never a string: the app writes one as an <see cref="AdfDocument" />,
/// and a document is read back to its lines, so a document that was sent compares equal to itself once read.
/// </summary>
public static class AdfText
{
    // The nodes that end a line: whatever follows one starts on the next.
    private static readonly HashSet<string> LineNodes = new(StringComparer.Ordinal) { "paragraph", "heading", "codeBlock" };

    // The inline nodes that stand for text they carry in attrs, and the attribute that holds it.
    private static readonly Dictionary<string, string> StandsFor = new(StringComparer.Ordinal)
    {
        ["mention"] = "text",
        ["emoji"] = "text",
        ["status"] = "text",
        ["inlineCard"] = "url",
    };

    /// <summary>The lines of a text that have something in them, each without the spaces around it.</summary>
    /// <param name="text">The text.</param>
    /// <returns>Its lines.</returns>
    public static IReadOnlyList<string> Lines(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return [.. text.ReplaceLineEndings("\n").Split('\n').Select(line => line.Trim()).Where(line => line.Length > 0)];
    }

    /// <summary>
    /// The text of a document: a line for each of its paragraphs, headings and code blocks (a table
    /// cell's paragraph among them) that has something in it, its formatting left behind.
    /// </summary>
    /// <param name="document">The document, as Jira gave it.</param>
    /// <returns>Its lines, joined by line breaks; empty for something that is not a document.</returns>
    public static string Text(JsonElement document)
    {
        StringBuilder text = new();
        Append(text, document);
        return string.Join('\n', Lines(text.ToString()));
    }

    // A parsed document is at most 64 deep (JsonDocument's own limit), so this recursion is bounded.
    private static void Append(StringBuilder text, JsonElement node)
    {
        if (node.ValueKind != JsonValueKind.Object)
        {
            return;
        }

        string kind = JsonFields.Text(node, "type");
        if (kind == "text")
        {
            _ = text.Append(JsonFields.Text(node, "text"));
            return;
        }

        if (kind == "hardBreak")
        {
            _ = text.Append('\n');
            return;
        }

        if (StandsFor.TryGetValue(kind, out string? attribute))
        {
            _ = text.Append(JsonFields.Text(JsonFields.Mapping(node, "attrs"), attribute));
            return;
        }

        foreach (JsonElement child in JsonFields.Items(node, "content"))
        {
            Append(text, child);
        }

        if (LineNodes.Contains(kind))
        {
            _ = text.Append('\n');
        }
    }
}
