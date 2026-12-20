using System.Text.Json;

namespace LibreDevOps.Ldo.Atlassian.Jira;

/// <summary>
/// One block of a document the app writes in Atlassian Document Format (<see cref="AdfDocument" />):
/// a paragraph, a heading or a table. Each holds plain text only, in text nodes, so a value from the
/// tenant is never a link, a mention or markup.
/// </summary>
public abstract class AdfBlock
{
    // The blocks are this assembly's own: a document's text is what Jira reads back from what they write.
    private protected AdfBlock()
    {
    }

    /// <summary>Writes the block as a node of a document's content.</summary>
    /// <param name="json">The writer, inside the content's array.</param>
    internal abstract void Write(Utf8JsonWriter json);

    /// <summary>Writes a text node, bold or not; nothing for empty text, since Jira refuses an empty text node.</summary>
    /// <param name="json">The writer, inside a content's array.</param>
    /// <param name="text">The text.</param>
    /// <param name="strong">Whether it is bold.</param>
    private protected static void WriteText(Utf8JsonWriter json, string text, bool strong = false)
    {
        if (text.Length == 0)
        {
            return;
        }

        json.WriteStartObject();
        json.WriteString("type", "text");
        json.WriteString("text", text);
        if (strong)
        {
            json.WriteStartArray("marks");
            json.WriteStartObject();
            json.WriteString("type", "strong");
            json.WriteEndObject();
            json.WriteEndArray();
        }

        json.WriteEndObject();
    }
}
