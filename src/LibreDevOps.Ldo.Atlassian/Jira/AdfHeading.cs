using System.Text.Json;

namespace LibreDevOps.Ldo.Atlassian.Jira;

/// <summary>A heading of plain text, at a level from 1, the largest, to 6.</summary>
public sealed class AdfHeading : AdfBlock
{
    /// <summary>Makes the heading.</summary>
    /// <param name="text">Its text.</param>
    /// <param name="level">Its level, from 1 to 6.</param>
    /// <exception cref="ArgumentOutOfRangeException">The level is not one of those.</exception>
    public AdfHeading(string text, int level)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentOutOfRangeException.ThrowIfLessThan(level, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(level, 6);
        Text = text;
        Level = level;
    }

    /// <summary>Its text.</summary>
    public string Text { get; }

    /// <summary>Its level, from 1 to 6.</summary>
    public int Level { get; }

    /// <inheritdoc />
    internal override void Write(Utf8JsonWriter json)
    {
        json.WriteStartObject();
        json.WriteString("type", "heading");
        json.WriteStartObject("attrs");
        json.WriteNumber("level", Level);
        json.WriteEndObject();
        json.WriteStartArray("content");
        WriteText(json, Text);
        json.WriteEndArray();
        json.WriteEndObject();
    }
}
