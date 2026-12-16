using System.Text;
using System.Text.Json;
using LibreDevOps.Ldo.Core.Fields;

namespace LibreDevOps.Ldo.Atlassian.Jira;

/// <summary>
/// Atlassian Document Format, as far as plain text goes. Jira's REST API (v3) takes and gives a
/// comment as a document of nodes, never a string: a text is written as a paragraph a line, and a
/// document is read back to its lines, so a text that was sent compares equal to itself once read.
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
        List<string> found = [];
        foreach (string line in text.ReplaceLineEndings("\n").Split('\n'))
        {
            string trimmed = line.Trim();
            if (trimmed.Length > 0)
            {
                found.Add(trimmed);
            }
        }

        return found;
    }

    /// <summary>The text of a document: a line for each of its paragraphs, headings and code blocks, its formatting left behind.</summary>
    /// <param name="document">The document, as Jira gave it.</param>
    /// <returns>Its lines, joined by line breaks; empty for something that is not a document.</returns>
    public static string Text(JsonElement document)
    {
        StringBuilder text = new();
        Append(text, document);
        return string.Join('\n', Lines(text.ToString()));
    }

    /// <summary>Writes a text as a document of plain paragraphs, one a line, under the given name.</summary>
    /// <param name="json">The writer, inside an object.</param>
    /// <param name="name">The property's name.</param>
    /// <param name="text">The text, which has a line with something in it.</param>
    internal static void Write(Utf8JsonWriter json, string name, string text)
    {
        json.WriteStartObject(name);
        json.WriteString("type", "doc");
        json.WriteNumber("version", 1);
        json.WriteStartArray("content");
        foreach (string line in Lines(text))
        {
            json.WriteStartObject();
            json.WriteString("type", "paragraph");
            json.WriteStartArray("content");
            json.WriteStartObject();
            json.WriteString("type", "text");
            json.WriteString("text", line);
            json.WriteEndObject();
            json.WriteEndArray();
            json.WriteEndObject();
        }

        json.WriteEndArray();
        json.WriteEndObject();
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
