using System.Buffers;
using System.Text.Json;

namespace LibreDevOps.Ldo.Atlassian.Jira;

/// <summary>
/// A document in Atlassian Document Format, as the app writes a comment or a description: paragraphs,
/// headings and tables of plain text, in order. Its text is what <see cref="AdfText.Text" /> reads back
/// from the document as it is sent, so a comment that was sent compares equal to itself once Jira gives
/// it back. The same blocks always give the same document.
/// </summary>
public sealed class AdfDocument
{
    /// <summary>Makes the document.</summary>
    /// <param name="blocks">Its blocks, in order.</param>
    /// <exception cref="ArgumentException">A block is null.</exception>
    public AdfDocument(IEnumerable<AdfBlock> blocks)
    {
        ArgumentNullException.ThrowIfNull(blocks);
        Blocks = [.. blocks];
        if (Blocks.Any(block => block is null))
        {
            throw new ArgumentException("A document's blocks are never null.", nameof(blocks));
        }

        // The text is read from the document as it is written, not worked out beside it: whatever the
        // writer does to a value (a half character becomes the replacement character, say) is in it.
        using JsonDocument written = JsonDocument.Parse(Json());
        Text = AdfText.Text(written.RootElement);
    }

    /// <summary>A document with nothing in it: a description that is not sent.</summary>
    public static AdfDocument Empty { get; } = new([]);

    /// <summary>Its blocks, in order.</summary>
    public IReadOnlyList<AdfBlock> Blocks { get; }

    /// <summary>
    /// Its text, as Jira's copy of it reads back: a line for each paragraph, heading and table cell
    /// that has something in it, each trimmed, joined by line breaks. Comments are compared by it.
    /// </summary>
    public string Text { get; }

    /// <summary>A document of plain paragraphs: one for each line of the text that has something in it, trimmed.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The document; empty for text with nothing in it.</returns>
    public static AdfDocument Paragraphs(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return new(AdfText.Lines(text).Select(line => new AdfParagraph(line)));
    }

    /// <summary>The document as JSON, as it is sent.</summary>
    /// <returns>The JSON, UTF-8.</returns>
    public ReadOnlyMemory<byte> Json()
    {
        ArrayBufferWriter<byte> buffer = new();
        using (Utf8JsonWriter json = new(buffer))
        {
            WriteDocument(json);
        }

        return buffer.WrittenMemory;
    }

    /// <summary>Writes the document under the given name, as a comment's body or an issue's description.</summary>
    /// <param name="json">The writer, inside an object.</param>
    /// <param name="name">The property's name.</param>
    internal void Write(Utf8JsonWriter json, string name)
    {
        json.WritePropertyName(name);
        WriteDocument(json);
    }

    private void WriteDocument(Utf8JsonWriter json)
    {
        json.WriteStartObject();
        json.WriteString("type", "doc");
        json.WriteNumber("version", 1);
        json.WriteStartArray("content");
        foreach (AdfBlock block in Blocks)
        {
            block.Write(json);
        }

        json.WriteEndArray();
        json.WriteEndObject();
    }
}
