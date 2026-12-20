using System.Text.Json;

namespace LibreDevOps.Ldo.Atlassian.Jira;

/// <summary>
/// A paragraph of plain text whose first characters may be bold, as a check's name is in a record.
/// Empty, it is a paragraph with nothing in it, as an empty table cell is.
/// </summary>
public sealed class AdfParagraph : AdfBlock
{
    /// <summary>Makes the paragraph.</summary>
    /// <param name="text">Its text.</param>
    /// <param name="bold">How many of its first characters are bold: none unless given.</param>
    /// <exception cref="ArgumentOutOfRangeException">That is fewer than none, more than the text has, or would split a character in two.</exception>
    public AdfParagraph(string text, int bold = 0)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentOutOfRangeException.ThrowIfNegative(bold);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(bold, text.Length);

        // A character outside the Basic Multilingual Plane is two UTF-16 units: a bold run ending
        // between them would leave half a character in each text node, which JSON can't carry.
        if (bold > 0 && bold < text.Length && char.IsSurrogatePair(text[bold - 1], text[bold]))
        {
            throw new ArgumentOutOfRangeException(nameof(bold), bold, "The bold run would end inside a character.");
        }

        Text = text;
        Bold = bold;
    }

    /// <summary>Its text.</summary>
    public string Text { get; }

    /// <summary>How many of its first characters are bold.</summary>
    public int Bold { get; }

    /// <inheritdoc />
    internal override void Write(Utf8JsonWriter json)
    {
        json.WriteStartObject();
        json.WriteString("type", "paragraph");
        json.WriteStartArray("content");
        WriteText(json, Text[..Bold], strong: true);
        WriteText(json, Text[Bold..]);
        json.WriteEndArray();
        json.WriteEndObject();
    }
}
